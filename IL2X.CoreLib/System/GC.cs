using IL2X;

namespace System
{
	/// <summary>Managed view of the pluggable garbage collector.</summary>
	public static class GC
	{
		/// <summary>Forces a full collection. A no-op on GC backends that never collect.</summary>
		[NativeExtern(NativeTarget.C, "il2x_gc_collect", Header = "il2x_gc.h")]
		public static extern void Collect();

		/// <summary>Number of bytes currently reserved by the managed heap.</summary>
		public static long GetTotalMemory(bool forceFullCollection)
		{
			if (forceFullCollection) Collect();
			return (long)HeapSize();
		}

		/// <summary>
		/// Does nothing. Deviation from .NET: finalizers are never run, so there is nothing to suppress;
		/// the method exists for the dispose pattern.
		/// </summary>
		public static void SuppressFinalize(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
		}

		[NativeExtern(NativeTarget.C, "il2x_gc_heap_size", Header = "il2x_gc.h")]
		private static extern nuint HeapSize();
	}
}
