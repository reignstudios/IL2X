using IL2X;

namespace System
{
	/// <summary>Managed view of the pluggable garbage collector.</summary>
	public enum GCCollectionMode
	{
		Default = 0,
		Forced = 1,
		Optimized = 2,
		Aggressive = 3
	}

	public static class GC
	{
		/// <summary>Forces a full collection. A no-op on GC backends that never collect.</summary>
		[NativeExtern(NativeTarget.C, "il2x_gc_collect", Header = "il2x_gc.h")]
		public static extern void Collect();

		/// <summary>
		/// Forces a collection. Deviation from .NET: the collectors IL2X supports have no generations the
		/// program can name, so every overload does what <see cref="Collect()"/> does: a full, blocking collection.
		/// </summary>
		public static void Collect(int generation) => Collect(generation, GCCollectionMode.Default, true, false);

		public static void Collect(int generation, GCCollectionMode mode) => Collect(generation, mode, true, false);

		public static void Collect(int generation, GCCollectionMode mode, bool blocking) => Collect(generation, mode, blocking, false);

		public static void Collect(int generation, GCCollectionMode mode, bool blocking, bool compacting)
		{
			if (generation < 0) throw new ArgumentOutOfRangeException("generation", "Value must be positive.");
			if (mode < GCCollectionMode.Default || mode > GCCollectionMode.Aggressive) throw new ArgumentOutOfRangeException("mode", "Enum value was out of legal range.");
			Collect();
		}

		/// <summary>
		/// Keeps an object alive up to this call. The call is one the C compiler cannot remove, so the
		/// reference is in use until here, which is what the collectors IL2X supports go by.
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_keep_alive", Header = "il2x_runtime.h")]
		public static extern void KeepAlive(object? obj);

		/// <summary>
		/// In .NET, waits until the finalizers of the objects found dead so far have run. Deviation from .NET:
		/// finalizers never run, so there is nothing to wait for.
		/// </summary>
		public static void WaitForPendingFinalizers()
		{
		}

		/// <summary>Always 0: there are no generations (see <see cref="Collect(int)"/>).</summary>
		public static int MaxGeneration => 0;

		/// <summary>Number of bytes currently reserved by the managed heap.</summary>
		public static long GetTotalMemory(bool forceFullCollection)
		{
			if (forceFullCollection) Collect();
			return (long)HeapSize();
		}

		/// <summary>
		/// In .NET, tells the collector about memory an object holds outside the managed heap, so that it
		/// collects sooner. Deviation from .NET: checked and otherwise ignored; when the collector runs only
		/// depends on the managed heap.
		/// </summary>
		public static void AddMemoryPressure(long bytesAllocated)
		{
			if (bytesAllocated <= 0) throw new ArgumentOutOfRangeException("bytesAllocated", "Positive number required.");
		}

		/// <summary>Takes back what <see cref="AddMemoryPressure"/> was told; ignored like it.</summary>
		public static void RemoveMemoryPressure(long bytesAllocated)
		{
			if (bytesAllocated <= 0) throw new ArgumentOutOfRangeException("bytesAllocated", "Positive number required.");
		}

		/// <summary>
		/// Does nothing. Deviation from .NET: finalizers are never run, so there is nothing to suppress;
		/// the method exists for the dispose pattern.
		/// </summary>
		public static void SuppressFinalize(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
		}

		/// <summary>
		/// An array of the given length. Deviation from .NET: the array is always zeroed; pinned is ignored.
		/// </summary>
		public static T[] AllocateUninitializedArray<T>(int length, bool pinned = false)
		{
			_ = pinned;
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (length == 0) return Array.Empty<T>();
			return new T[length];
		}

		[NativeExtern(NativeTarget.C, "il2x_gc_heap_size", Header = "il2x_gc.h")]
		private static extern nuint HeapSize();

		/// <summary>Full collections completed since process start (PortableGC; 0 on other backends).</summary>
		[NativeExtern(NativeTarget.C, "il2x_gc_collection_count", Header = "il2x_gc.h")]
		public static extern ulong CollectionCount();

		/// <summary>True when the linked PortableGC was built with <c>IL2X_GC_STRESS</c>.</summary>
		public static bool StressActive => StressActiveNative() != 0;

		[NativeExtern(NativeTarget.C, "il2x_gc_stress_active", Header = "il2x_gc.h")]
		private static extern int StressActiveNative();
	}
}
