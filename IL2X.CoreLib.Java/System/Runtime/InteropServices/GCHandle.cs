using System.Threading;
using IL2X.Java.Lang.Ref;

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// What a <see cref="GCHandle"/> does with its object: the weak kinds do not keep it alive, the others do.
	/// A WeakTrackResurrection handle still has its object while the finalizer of the object runs and when the
	/// finalizer has made the object reachable again; a Weak handle is empty from the moment the finalizer is due.
	/// </summary>
	public enum GCHandleType
	{
		Weak = 0,
		WeakTrackResurrection = 1,
		Normal = 2,
		Pinned = 3
	}

	/// <summary>
	/// Gives an object an identity that is an integer, and keeps it alive unless the handle is a weak one: the
	/// target of a weak handle reads as null once the object has been collected.
	///
	/// The objects are held in a table of the core library; a handle is the number of a slot of that table,
	/// never an address.
	///
	/// Deviations from .NET:
	/// - A pinned handle is a normal one: a program of this target has no addresses of objects, and
	///   <see cref="AddrOfPinnedObject"/> throws. Any object can be pinned; .NET refuses objects with fields
	///   native code cannot use as they are.
	/// - A handle that tracks resurrection is empty from the moment the finalizer of its object is due.
	/// - A handle that was freed is recognized as long as its slot is not used again; .NET does not check at all.
	/// </summary>
	public struct GCHandle : IEquatable<GCHandle>
	{
		// (slot + 1) * 2, plus 1 when the handle is pinned; 0 is "not allocated"
		private IntPtr _handle;

		private GCHandle(IntPtr handle)
		{
			_handle = handle;
		}

		public static GCHandle Alloc(object? value) => Alloc(value, GCHandleType.Normal);

		public static GCHandle Alloc(object? value, GCHandleType type)
		{
			if ((uint)type > (uint)GCHandleType.Pinned) throw new ArgumentOutOfRangeException("type", "Enum value was out of legal range.");

			nint handle = ((nint)GCHandleTable.Add(value, type) + 1) << 1;
			if (type == GCHandleType.Pinned) handle |= 1;
			return new GCHandle(handle);
		}

		/// <summary>Releases the handle. A copy of the handle must not be used afterwards.</summary>
		public void Free()
		{
			// atomic like in .NET, so two threads that free the same variable do not both release the slot
			nint handle = Interlocked.Exchange(ref _handle, 0);
			if (handle == 0) ThrowNotInitialized();
			GCHandleTable.Remove(Slot(handle));
		}

		public object? Target
		{
			readonly get
			{
				if (_handle == 0) ThrowNotInitialized();
				return GCHandleTable.Get(Slot(_handle));
			}
			set
			{
				if (_handle == 0) ThrowNotInitialized();
				GCHandleTable.Set(Slot(_handle), value);
			}
		}

		public readonly bool IsAllocated => _handle != 0;

		/// <summary>
		/// In .NET, the address of the data of the object of a pinned handle. Deviation from .NET: a program
		/// of this target has no addresses of objects, so this throws for every handle that holds an object.
		/// </summary>
		public readonly IntPtr AddrOfPinnedObject()
		{
			nint handle = _handle;
			if (handle == 0) ThrowNotInitialized();
			if ((handle & 1) == 0) throw new InvalidOperationException("Handle is not pinned.");
			if (GCHandleTable.Get(Slot(handle)) == null) return 0;
			throw new PlatformNotSupportedException("GCHandle.AddrOfPinnedObject is not supported on the Java target: an object has no address there.");
		}

		public static explicit operator GCHandle(IntPtr value) => FromIntPtr(value);
		public static explicit operator IntPtr(GCHandle value) => ToIntPtr(value);

		/// <summary>The handle of a value <see cref="ToIntPtr"/> returned.</summary>
		public static GCHandle FromIntPtr(IntPtr value)
		{
			if (value == 0) ThrowNotInitialized();
			return new GCHandle(value);
		}

		/// <summary>The handle as an integer, for passing it through native code. It is not an address.</summary>
		public static IntPtr ToIntPtr(GCHandle value) => value._handle;

		public override readonly int GetHashCode() => _handle.GetHashCode();
		public override readonly bool Equals(object? o) => o is GCHandle other && _handle == other._handle;
		public readonly bool Equals(GCHandle other) => _handle == other._handle;

		public static bool operator ==(GCHandle a, GCHandle b) => a._handle == b._handle;
		public static bool operator !=(GCHandle a, GCHandle b) => a._handle != b._handle;

		private static int Slot(nint handle) => (int)(handle >> 1) - 1;

		private static void ThrowNotInitialized() => throw new InvalidOperationException("Handle is not initialized.");
	}

	/// <summary>
	/// The objects of all handles. The table is a static field, which is what makes the garbage collector see
	/// the objects. The slot of a weak handle holds a <see cref="WeakTarget"/> instead of the object, which
	/// refers to it without keeping it alive. Slots that are free are chained through <see cref="s_next"/>.
	///
	/// The table is guarded by a lock that is never held while code of the caller runs.
	/// </summary>
	internal static class GCHandleTable
	{
		private const int InUse = -2;
		private const int EndOfList = -1;

		private static object?[] s_targets = new object?[16];

		// per slot: InUse, or the next free slot (EndOfList for the last one) once the slot has been freed
		private static int[] s_next = new int[16];

		/// <summary>
		/// What the slot of a weak handle holds. No object of a program is of this type.
		/// Deviation from .NET: a handle that tracks resurrection is empty from the moment the finalizer of
		/// its object is due, like one that does not (see System.WeakReference).
		/// </summary>
		private sealed class WeakTarget
		{
			private JavaWeakReference? _target;

			internal WeakTarget(object? target)
			{
				Target = target;
			}

			internal object? Target
			{
				get
				{
					JavaWeakReference? target = _target;
					return target?.Get();
				}
				set => _target = value == null ? null : JavaWeakReference.Create(value);
			}
		}

		private static int s_used;                 // slots [0, s_used) have been handed out at least once
		private static int s_firstFree = EndOfList;
		private static readonly object s_gate = new object();

		internal static int Add(object? target, GCHandleType type)
		{
			if (type <= GCHandleType.WeakTrackResurrection) target = new WeakTarget(target);
			lock (s_gate)
			{
				int slot = s_firstFree;
				if (slot != EndOfList)
				{
					s_firstFree = s_next[slot];
				}
				else
				{
					slot = s_used;
					if (slot == s_targets.Length)
					{
						// both arrays are complete before either replaces the old one
						var targets = new object?[slot * 2];
						var next = new int[slot * 2];
						Array.Copy(s_targets, 0, targets, 0, slot);
						Array.Copy(s_next, 0, next, 0, slot);
						s_targets = targets;
						s_next = next;
					}
					s_used = slot + 1;
				}

				s_targets[slot] = target;
				s_next[slot] = InUse;
				return slot;
			}
		}

		internal static void Remove(int slot)
		{
			lock (s_gate)
			{
				CheckSlot(slot);
				s_targets[slot] = null;
				s_next[slot] = s_firstFree;
				s_firstFree = slot;
			}
		}

		internal static object? Get(int slot)
		{
			lock (s_gate)
			{
				CheckSlot(slot);
				object? target = s_targets[slot];
				return target is WeakTarget weak ? weak.Target : target;
			}
		}

		internal static void Set(int slot, object? target)
		{
			lock (s_gate)
			{
				CheckSlot(slot);
				if (s_targets[slot] is WeakTarget weak) weak.Target = target;
				else s_targets[slot] = target;
			}
		}

		private static void CheckSlot(int slot)
		{
			if ((uint)slot >= (uint)s_used || s_next[slot] != InUse) throw new InvalidOperationException("Handle is not initialized.");
		}
	}
}
