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

		[NativeExtern(NativeTarget.C, "il2x_gc_heap_size", Header = "il2x_gc.h")]
		private static extern nuint HeapSize();
	}
}
