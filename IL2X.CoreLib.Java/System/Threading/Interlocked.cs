using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace System.Threading
{
	/// <summary>
	/// Operations on a variable that no other thread can come between.
	///
	/// The class files of this target use nothing a JVM got after Java 8, and such a JVM has no instruction
	/// and no method that compares and exchanges a variable it is given a reference to. So every method here
	/// is a synchronized static method of this class: one lock for all of them, and for the volatile reads
	/// and writes of <see cref="Volatile"/>, which are methods of this class too.
	///
	/// Deviations from .NET:
	/// - The operations are atomic to each other, to Volatile.Read and Volatile.Write and to the reads and
	///   writes of fields declared volatile. A plain write to the same variable by another thread, which no
	///   program should rely on in .NET either, can be lost when it falls between the two halves of an
	///   operation.
	/// - The operations take a lock: they are slower than in .NET, and threads wait for each other.
	/// </summary>
	public static class Interlocked
	{
		// ---- int ----

		public static int Increment(ref int location) => Add(ref location, 1);
		public static int Decrement(ref int location) => Add(ref location, unchecked((int)-1));

		/// <summary>Adds value to the variable and returns the sum.</summary>
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static int Add(ref int location1, int value)
		{
			int sum = unchecked((int)(location1 + value));
			location1 = sum;
			return sum;
		}

		/// <summary>Returns what the variable held before.</summary>
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static int And(ref int location1, int value)
		{
			int before = location1;
			location1 = before & value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static int Or(ref int location1, int value)
		{
			int before = location1;
			location1 = before | value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static int Exchange(ref int location1, int value)
		{
			int before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static int CompareExchange(ref int location1, int value, int comparand)
		{
			int before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		// ---- long ----

		public static long Increment(ref long location) => Add(ref location, 1);
		public static long Decrement(ref long location) => Add(ref location, unchecked((long)-1));

		/// <summary>Adds value to the variable and returns the sum.</summary>
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static long Add(ref long location1, long value)
		{
			long sum = unchecked((long)(location1 + value));
			location1 = sum;
			return sum;
		}

		/// <summary>Returns what the variable held before.</summary>
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static long And(ref long location1, long value)
		{
			long before = location1;
			location1 = before & value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static long Or(ref long location1, long value)
		{
			long before = location1;
			location1 = before | value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static long Read(ref readonly long location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static long Exchange(ref long location1, long value)
		{
			long before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static long CompareExchange(ref long location1, long value, long comparand)
		{
			long before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		// ---- uint ----

		public static uint Increment(ref uint location) => Add(ref location, 1);
		public static uint Decrement(ref uint location) => Add(ref location, unchecked((uint)-1));

		/// <summary>Adds value to the variable and returns the sum.</summary>
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static uint Add(ref uint location1, uint value)
		{
			uint sum = unchecked((uint)(location1 + value));
			location1 = sum;
			return sum;
		}

		/// <summary>Returns what the variable held before.</summary>
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static uint And(ref uint location1, uint value)
		{
			uint before = location1;
			location1 = before & value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static uint Or(ref uint location1, uint value)
		{
			uint before = location1;
			location1 = before | value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static uint Exchange(ref uint location1, uint value)
		{
			uint before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static uint CompareExchange(ref uint location1, uint value, uint comparand)
		{
			uint before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		// ---- ulong ----

		public static ulong Increment(ref ulong location) => Add(ref location, 1);
		public static ulong Decrement(ref ulong location) => Add(ref location, unchecked((ulong)-1));

		/// <summary>Adds value to the variable and returns the sum.</summary>
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static ulong Add(ref ulong location1, ulong value)
		{
			ulong sum = unchecked((ulong)(location1 + value));
			location1 = sum;
			return sum;
		}

		/// <summary>Returns what the variable held before.</summary>
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static ulong And(ref ulong location1, ulong value)
		{
			ulong before = location1;
			location1 = before & value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static ulong Or(ref ulong location1, ulong value)
		{
			ulong before = location1;
			location1 = before | value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static ulong Read(ref readonly ulong location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static ulong Exchange(ref ulong location1, ulong value)
		{
			ulong before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static ulong CompareExchange(ref ulong location1, ulong value, ulong comparand)
		{
			ulong before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		// ---- nint ----

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static nint Exchange(ref nint location1, nint value)
		{
			nint before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static nint CompareExchange(ref nint location1, nint value, nint comparand)
		{
			nint before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		// ---- nuint ----

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static nuint Exchange(ref nuint location1, nuint value)
		{
			nuint before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static nuint CompareExchange(ref nuint location1, nuint value, nuint comparand)
		{
			nuint before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		// ---- byte ----

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static byte Exchange(ref byte location1, byte value)
		{
			byte before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static byte CompareExchange(ref byte location1, byte value, byte comparand)
		{
			byte before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		// ---- sbyte ----

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static sbyte Exchange(ref sbyte location1, sbyte value)
		{
			sbyte before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static sbyte CompareExchange(ref sbyte location1, sbyte value, sbyte comparand)
		{
			sbyte before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		// ---- short ----

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static short Exchange(ref short location1, short value)
		{
			short before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static short CompareExchange(ref short location1, short value, short comparand)
		{
			short before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		// ---- ushort ----

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static ushort Exchange(ref ushort location1, ushort value)
		{
			ushort before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static ushort CompareExchange(ref ushort location1, ushort value, ushort comparand)
		{
			ushort before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		// ---- floating point: compared by value, as .NET does ----

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static float Exchange(ref float location1, float value)
		{
			float before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static float CompareExchange(ref float location1, float value, float comparand)
		{
			float before = location1;
			if (before == comparand) location1 = value;
			return before;
		}
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static double Exchange(ref double location1, double value)
		{
			double before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static double CompareExchange(ref double location1, double value, double comparand)
		{
			double before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		// ---- references ----

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static object? Exchange(ref object? location1, object? value)
		{
			object? before = location1;
			location1 = value;
			return before;
		}

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static object? CompareExchange(ref object? location1, object? value, object? comparand)
		{
			object? before = location1;
			if (before == comparand) location1 = value;
			return before;
		}

		/// <summary>
		/// Stores value in the variable and returns what it held before. T is a reference type or, like in
		/// .NET 9, a primitive type or an enum.
		/// </summary>
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static T Exchange<T>(ref T location1, T value)
		{
			if (default(T) != null && !typeof(T).IsPrimitive && !typeof(T).IsEnum) throw new NotSupportedException("The specified type must be a reference type, a primitive type, or an enum type.");
			T before = location1;
			location1 = value;
			return before;
		}

		/// <summary>
		/// Stores value in the variable when it holds comparand; references are compared by identity and values
		/// by their value. Returns what the variable held before.
		/// </summary>
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static T CompareExchange<T>(ref T location1, T value, T comparand)
		{
			if (default(T) != null && !typeof(T).IsPrimitive && !typeof(T).IsEnum) throw new NotSupportedException("The specified type must be a reference type, a primitive type, or an enum type.");
			T before = location1;
			bool same = default(T) == null ? (object?)before == (object?)comparand : EqualityComparer<T>.Default.Equals(before, comparand);
			if (same) location1 = value;
			return before;
		}

		/// <summary>Taking and giving back the lock of this class is what orders the reads and writes of a thread for the others.</summary>
		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		public static void MemoryBarrier()
		{
		}

		public static void MemoryBarrierProcessWide() => MemoryBarrier();

		// ---- what Volatile reads and writes with: under the lock of this class, so that no write is lost beside an exchange ----

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static bool VolatileRead(ref readonly bool location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref bool location, bool value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static sbyte VolatileRead(ref readonly sbyte location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref sbyte location, sbyte value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static byte VolatileRead(ref readonly byte location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref byte location, byte value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static short VolatileRead(ref readonly short location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref short location, short value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static ushort VolatileRead(ref readonly ushort location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref ushort location, ushort value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static int VolatileRead(ref readonly int location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref int location, int value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static uint VolatileRead(ref readonly uint location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref uint location, uint value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static long VolatileRead(ref readonly long location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref long location, long value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static ulong VolatileRead(ref readonly ulong location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref ulong location, ulong value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static nint VolatileRead(ref readonly nint location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref nint location, nint value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static nuint VolatileRead(ref readonly nuint location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref nuint location, nuint value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static float VolatileRead(ref readonly float location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref float location, float value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static double VolatileRead(ref readonly double location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref double location, double value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static object? VolatileRead(ref readonly object? location) => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWrite(ref object? location, object? value) => location = value;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static T VolatileReadOf<T>(ref readonly T location) where T : class? => location;

		[MethodImpl(MethodImplOptions.Synchronized | MethodImplOptions.NoInlining)]
		internal static void VolatileWriteOf<T>(ref T location, T value) where T : class? => location = value;
	}
}
