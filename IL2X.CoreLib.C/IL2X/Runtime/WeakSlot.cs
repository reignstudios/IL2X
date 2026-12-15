using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// The weak slots of the garbage collector (il2x_gc.h): a field of an object that refers to a target without
	/// keeping it alive, and that the collector empties when it frees the target.
	///
	/// The field is a nint, so the collector does not follow it, and it is only read and written here: what it
	/// holds is up to the collector. The object that has the field adds it once, before the first Set.
	/// </summary>
	internal static unsafe class WeakSlot
	{
		internal static void Add(ref nint slot)
		{
			fixed (nint* address = &slot) Add(address);
		}

		/// <summary>
		/// Adds a slot that follows its target for as long as the target exists: it is still there while the
		/// finalizer of the target runs and afterwards, when the finalizer has kept the object alive. A slot
		/// added with <see cref="Add(ref nint)"/> is empty from the moment the finalizer is due.
		/// </summary>
		internal static void AddTracking(ref nint slot)
		{
			fixed (nint* address = &slot) AddTracking(address);
		}

		internal static void Set(ref nint slot, object? target)
		{
			fixed (nint* address = &slot) Set(address, target);
		}

		/// <summary>The target; null when there is none or it has been collected.</summary>
		internal static object? Get(ref nint slot)
		{
			fixed (nint* address = &slot) return Get(address);
		}

		/// <summary>
		/// Adds two slots of one object as an ephemeron, instead of adding each: the collector keeps the target
		/// of the value slot alive as long as the target of the key slot is, and empties both when the key
		/// is collected.
		/// </summary>
		internal static void AddEphemeron(ref nint key, ref nint value)
		{
			fixed (nint* keyAddress = &key, valueAddress = &value) AddEphemeron(keyAddress, valueAddress);
		}

		[NativeExtern(NativeTarget.C, "il2x_gc_weak_add", Header = "il2x_gc.h")]
		private static extern void Add(nint* slot);

		[NativeExtern(NativeTarget.C, "il2x_gc_weak_add_tracking", Header = "il2x_gc.h")]
		private static extern void AddTracking(nint* slot);

		[NativeExtern(NativeTarget.C, "il2x_gc_ephemeron_add", Header = "il2x_gc.h")]
		private static extern void AddEphemeron(nint* keySlot, nint* valueSlot);

		[NativeExtern(NativeTarget.C, "il2x_gc_weak_set", Header = "il2x_gc.h")]
		private static extern void Set(nint* slot, object? target);

		[NativeExtern(NativeTarget.C, "il2x_gc_weak_get", Header = "il2x_gc.h")]
		private static extern object? Get(nint* slot);
	}
}
