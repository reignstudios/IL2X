namespace System.Threading
{
	/// <summary>
	/// Reads and writes of a variable that other threads see in the order they happened.
	///
	/// A field that is declared <c>volatile</c> is a volatile field of the JVM, and the compiler reads it
	/// directly. Every other read and every write is a method of <see cref="Interlocked"/> and runs under
	/// its lock (see there for why).
	/// </summary>
	public static class Volatile
	{
		public static bool Read(ref readonly bool location) => Interlocked.VolatileRead(in location);
		public static sbyte Read(ref readonly sbyte location) => Interlocked.VolatileRead(in location);
		public static byte Read(ref readonly byte location) => Interlocked.VolatileRead(in location);
		public static short Read(ref readonly short location) => Interlocked.VolatileRead(in location);
		public static ushort Read(ref readonly ushort location) => Interlocked.VolatileRead(in location);
		public static int Read(ref readonly int location) => Interlocked.VolatileRead(in location);
		public static uint Read(ref readonly uint location) => Interlocked.VolatileRead(in location);
		public static long Read(ref readonly long location) => Interlocked.VolatileRead(in location);
		public static ulong Read(ref readonly ulong location) => Interlocked.VolatileRead(in location);
		public static nint Read(ref readonly nint location) => Interlocked.VolatileRead(in location);
		public static nuint Read(ref readonly nuint location) => Interlocked.VolatileRead(in location);
		public static float Read(ref readonly float location) => Interlocked.VolatileRead(in location);
		public static double Read(ref readonly double location) => Interlocked.VolatileRead(in location);

		public static void Write(ref bool location, bool value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref sbyte location, sbyte value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref byte location, byte value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref short location, short value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref ushort location, ushort value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref int location, int value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref uint location, uint value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref long location, long value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref ulong location, ulong value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref nint location, nint value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref nuint location, nuint value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref float location, float value) => Interlocked.VolatileWrite(ref location, value);
		public static void Write(ref double location, double value) => Interlocked.VolatileWrite(ref location, value);

		/// <summary>The volatile read of a reference of any type; also what the compiler calls for volatile fields of reference types.</summary>
		internal static object? ReadObject(ref object? location) => Interlocked.VolatileRead(in location);

		internal static void WriteObject(ref object? location, object? value) => Interlocked.VolatileWrite(ref location, value);

		public static T Read<T>(ref readonly T location) where T : class? => Interlocked.VolatileReadOf(in location);

		public static void Write<T>(ref T location, T value) where T : class? => Interlocked.VolatileWriteOf(ref location, value);

		public static void ReadBarrier() => Interlocked.MemoryBarrier();

		public static void WriteBarrier() => Interlocked.MemoryBarrier();
	}
}
