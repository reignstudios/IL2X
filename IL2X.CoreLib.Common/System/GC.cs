using IL2X;
using IL2X.Runtime;
using System.Threading;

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
		/// <summary>
		/// Forces a full collection. A no-op on GC backends that never collect. The finalizers it finds due run
		/// on their thread as in .NET; in a program that cannot start threads they run before this returns,
		/// unless the program is inside a <c>lock</c>.
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_collect", Header = "il2x_finalizer.h")]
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
		/// Waits until the finalizers of the objects found dead so far have run. Returns at once on the thread
		/// that runs them. In a program that cannot start threads the finalizers run here, on the calling
		/// thread, also when the program is inside a <c>lock</c> (the finalizer thread of .NET runs them while
		/// the program waits there too), but not inside a finalizer.
		/// Deviation from .NET in such a program: a finalizer that takes a lock the caller holds gets it,
		/// because it runs on the thread that holds it; in .NET the two threads wait for each other forever.
		/// </summary>
		public static void WaitForPendingFinalizers()
		{
			if (!FinalizerNative.Busy()) return;

			int ticket = SyncNative.AnyBegin();
			while (FinalizerNative.Busy()) ticket = SyncNative.AnyWait(ticket, Timeout.Infinite);
			SyncNative.AnyEnd();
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
		/// The bytes of all objects the calling thread has created since it began. The number only grows:
		/// what a collection frees is not taken off. Deviation from .NET: the collector counts an object by
		/// the bytes it keeps for it (see SPEC.md, "GC.GetAllocatedBytesForCurrentThread"), so the number for
		/// one object is not the one .NET gives.
		/// </summary>
		public static long GetAllocatedBytesForCurrentThread() => (long)ThreadAllocated();

		[NativeExtern(NativeTarget.C, "il2x_gc_thread_allocated", Header = "il2x_gc.h")]
		private static extern ulong ThreadAllocated();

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

		/// <summary>The finalizer of the object is not run when the object is found dead.</summary>
		public static void SuppressFinalize(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			FinalizerNative.Suppress(obj);
		}

		/// <summary>
		/// The finalizer of the object is run when the object is found dead, also when it has run before or
		/// was suppressed. Deviation from .NET: registering an object several times makes its finalizer run once.
		/// </summary>
		public static void ReRegisterForFinalize(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			FinalizerNative.Register(obj);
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
