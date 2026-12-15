using System.Threading;
using IL2X.Runtime;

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
	/// Gives an object an identity that can be passed through native code as an integer, and keeps it alive
	/// unless the handle is a weak one: the target of a weak handle reads as null once the object has been
	/// collected.
	///
	/// The objects are held in a table of the core library; a handle is the number of a slot of that table,
	/// never an address, so native code cannot do anything with it but hand it back.
	///
	/// Deviations from .NET:
	/// - Objects never move in IL2X (the supported collectors do not move objects), so pinning is not needed.
	///   A pinned handle only differs in that <see cref="AddrOfPinnedObject"/> may be called on it, and like every
	///   handle it keeps the object alive while native code uses its address. Any object can be pinned; .NET
	///   refuses objects with fields native code cannot use as they are.
	/// - <see cref="AddrOfPinnedObject"/> returns the address of the first element of an array and of the first
	///   character of a string, like .NET. For every other object it is the address behind the object header,
	///   which is the first field unless that field needs more alignment than a pointer.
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
		/// The address of the data of the object of a pinned handle: the first element of an array, the first
		/// character of a string, otherwise the memory behind the object header. Zero when the handle holds null.
		/// </summary>
		public readonly unsafe IntPtr AddrOfPinnedObject()
		{
			nint handle = _handle;
			if (handle == 0) ThrowNotInitialized();
			if ((handle & 1) == 0) throw new InvalidOperationException("Handle is not pinned.");

			object? target = GCHandleTable.Get(Slot(handle));
			if (target == null) return 0;
			if (target is string text)
			{
				fixed (char* chars = &text.GetRawStringData()) return (IntPtr)chars;
			}
			return (IntPtr)InteropNative.ObjectData(target);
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
	/// There is no lock statement yet, so the table is guarded by a spin lock built on Interlocked. It is only
	/// held for a few instructions (and for growing the table), and never while code of the caller runs.
	/// </summary>
	internal static class GCHandleTable
	{
		private const int InUse = -2;
		private const int EndOfList = -1;

		private static object?[] s_targets = new object?[16];

		// per slot: InUse, or the next free slot (EndOfList for the last one) once the slot has been freed
		private static int[] s_next = new int[16];

		/// <summary>What the slot of a weak handle holds. No object of a program is of this type.</summary>
		private sealed class WeakTarget
		{
			// a weak slot of the collector, see WeakSlot
			private nint _target;

			internal WeakTarget(object? target, bool tracking)
			{
				if (tracking) WeakSlot.AddTracking(ref _target);
				else WeakSlot.Add(ref _target);
				WeakSlot.Set(ref _target, target);
			}

			internal object? Target
			{
				get => WeakSlot.Get(ref _target);
				set => WeakSlot.Set(ref _target, value);
			}
		}

		private static int s_used;                 // slots [0, s_used) have been handed out at least once
		private static int s_firstFree = EndOfList;
		private static int s_lock;

		private static void Lock()
		{
			while (Interlocked.CompareExchange(ref s_lock, 1, 0) != 0) RuntimeNative.TimeYield();
		}

		private static void Unlock() => Interlocked.Exchange(ref s_lock, 0);

		internal static int Add(object? target, GCHandleType type)
		{
			if (type <= GCHandleType.WeakTrackResurrection) target = new WeakTarget(target, type == GCHandleType.WeakTrackResurrection);
			Lock();
			try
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
			finally
			{
				Unlock();
			}
		}

		internal static void Remove(int slot)
		{
			Lock();
			try
			{
				CheckSlot(slot);
				s_targets[slot] = null;
				s_next[slot] = s_firstFree;
				s_firstFree = slot;
			}
			finally
			{
				Unlock();
			}
		}

		internal static object? Get(int slot)
		{
			Lock();
			try
			{
				CheckSlot(slot);
				object? target = s_targets[slot];
				return target is WeakTarget weak ? weak.Target : target;
			}
			finally
			{
				Unlock();
			}
		}

		internal static void Set(int slot, object? target)
		{
			Lock();
			try
			{
				CheckSlot(slot);
				if (s_targets[slot] is WeakTarget weak) weak.Target = target;
				else s_targets[slot] = target;
			}
			finally
			{
				Unlock();
			}
		}

		private static void CheckSlot(int slot)
		{
			if ((uint)slot >= (uint)s_used || s_next[slot] != InUse) throw new InvalidOperationException("Handle is not initialized.");
		}
	}
}
