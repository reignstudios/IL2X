using System.Runtime.CompilerServices;
using System.Threading;
using IL2X.Java.Lang;
using IL2X.Java.Lang.Ref;
using IL2X.Runtime;

namespace System
{
	/// <summary>Specifies the behavior for a forced garbage collection.</summary>
	public enum GCCollectionMode
	{
		Default = 0,
		Forced = 1,
		Optimized = 2,
		Aggressive = 3
	}

	/// <summary>
	/// The collector is the one of the JVM, and a finalizer runs because the JVM calls the <c>finalize</c> of
	/// its object (IL2X.Runtime.FinalizerNative). What differs from .NET is said at each member.
	/// </summary>
	public static class GC
	{
		// The JVM hands the references it emptied and the objects whose finalize is due to a thread of its
		// own after a collection, so "the collection is done" has to be waited for: a reference to an object
		// nobody holds is made before the collection, and the JVM puts it into a queue when that thread has
		// begun with what the collection found.
		private static readonly ReferenceQueue s_emptied = ReferenceQueue.Create();

		// the reference that is waited for: the JVM puts only a reference somebody holds into its queue
		private static JavaWeakReference? s_sentinel;

		// false once a collection that was asked for did not happen (a JVM can be told to ignore the call)
		private static bool s_collects = true;

		// a collection has been asked for since the finalizers were last waited for
		private static bool s_collected;

		private static long s_collections;

		[MethodImpl(MethodImplOptions.NoInlining)]
		private static JavaWeakReference Sentinel() => JavaWeakReference.Create(new object(), s_emptied);

		private static void CollectAndWait()
		{
			if (!s_collects)
			{
				JavaRuntime.Current().Collect();
				return;
			}

			lock (s_emptied)
			{
				while (s_emptied.Poll() != null) { }
				s_sentinel = Sentinel();
				JavaRuntime.Current().Collect();
				if (s_emptied.Remove(2000) == null) s_collects = false;
				s_sentinel = null;
			}
		}

		/// <summary>
		/// Forces a full collection: asks the JVM for one and waits until it has found what is dead.
		/// Deviation from .NET: a JVM that was told to ignore such calls (<c>-XX:+DisableExplicitGC</c>) does not collect.
		/// </summary>
		public static void Collect()
		{
			CollectAndWait();
			Interlocked.Increment(ref s_collections);

			// The value of a ConditionalWeakTable is held by its table until the entry of its freed key is
			// taken out, and a value can be what keeps the key of another entry alive: in .NET one collection
			// frees all of it, here each round frees one more link of such a chain.
			for (int round = 0; round < 8 && System.Runtime.CompilerServices.ConditionalWeakEntries.TidyAll(); round++) CollectAndWait();
			s_collected = true;
		}

		/// <summary>
		/// Forces a collection. Deviation from .NET: the program cannot name the generations of the JVM, so
		/// every overload does what <see cref="Collect()"/> does.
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
		/// Keeps an object alive up to this call: the method is never made part of its caller, so the caller
		/// holds the reference until here.
		/// </summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		public static void KeepAlive(object? obj) { }

		/// <summary>
		/// Waits until the finalizers of the objects found dead so far have run. Returns at once on a thread
		/// that runs a finalizer.
		/// </summary>
		public static void WaitForPendingFinalizers()
		{
			if (FinalizerNative.OnFinalizerThread) return;

			// what the last collection found is all with the thread of the JVM that calls finalize once that
			// thread has begun with what a later collection found
			if (s_collected)
			{
				s_collected = false;
				CollectAndWait();
			}

			// The JVM calls the finalize methods that are due, which puts the objects into the queue of the
			// thread that runs finalizers. A second round, because the thread of the JVM may have taken an
			// object from its own list and not yet called its finalize when the first call returns.
			for (int round = 0; round < 2; round++)
			{
				JavaRuntime.Current().RunFinalization();
				while (FinalizerNative.Busy) JavaThread.Sleep(1);
			}
		}

		/// <summary>Always 0: there are no generations the program can name (see <see cref="Collect(int)"/>).</summary>
		public static int MaxGeneration => 0;

		/// <summary>The collections the program asked for, as the collector of IL2X counts its own.</summary>
		public static ulong CollectionCount() => (ulong)Interlocked.Read(ref s_collections);

		/// <summary>False: the stress builds are builds of the collector of IL2X, and the collector here is the one of the JVM.</summary>
		public static bool StressActive => false;

		/// <summary>The collections the program asked for. Deviation from .NET: the ones the JVM began itself are not counted.</summary>
		public static int CollectionCount(int generation)
		{
			if (generation < 0) throw new ArgumentOutOfRangeException("generation");
			return generation == 0 ? (int)Interlocked.Read(ref s_collections) : 0;
		}

		/// <summary>Number of bytes of the heap of the JVM that are in use.</summary>
		public static long GetTotalMemory(bool forceFullCollection)
		{
			if (forceFullCollection) Collect();
			JavaRuntime runtime = JavaRuntime.Current();
			return runtime.TotalMemory() - runtime.FreeMemory();
		}

		/// <summary>
		/// The bytes of all objects the calling thread has created since it began, as the JVM counts them
		/// (<c>com.sun.management.ThreadMXBean</c>, which HotSpot and the JVMs made of it have; see SPEC.md,
		/// "GC.GetAllocatedBytesForCurrentThread"). The JVM answers -1 where it does not count, which is 0 here.
		/// </summary>
		public static long GetAllocatedBytesForCurrentThread()
		{
			// asked for once: the JVM makes objects each time it is asked for the bean, which would be counted
			object threads = s_threads ??= JavaManagement.Threads();
			long bytes = JavaManagement.AllocatedByCurrentThread(threads);
			return bytes < 0 ? 0 : bytes;
		}

		private static object? s_threads;

		/// <summary>
		/// In .NET, tells the collector about memory an object holds outside the managed heap, so that it
		/// collects sooner. Deviation from .NET: checked and otherwise ignored.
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

		/// <summary>An array of the given length; pinned is ignored, since the program has no addresses of objects.</summary>
		public static T[] AllocateArray<T>(int length, bool pinned = false)
		{
			_ = pinned;
			if (length < 0) throw new ArgumentOutOfRangeException("length");
			if (length == 0) return Array.Empty<T>();
			return new T[length];
		}
	}
}
