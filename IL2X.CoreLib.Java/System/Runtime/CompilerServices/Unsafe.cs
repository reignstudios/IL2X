using IL2X;

namespace System.Runtime.CompilerServices
{
	/// <summary>
	/// The class of .NET that reads and writes memory without the checks of the language.
	/// A program of the Java target has no unsafe code: every member here but the ones with code is marked
	/// as such (<c>[NativeExtern(NativeTarget.Java, "unsafe")]</c>), so a program that calls one is told that
	/// it has unsafe code, and the method that calls it throws when it is reached.
	/// </summary>
	public static unsafe class Unsafe
	{
		/// <summary>The object as an object of the type. Deviation from .NET: the cast is checked.</summary>
		public static T As<T>(object? o) where T : class? => (T)o!;

		/// <summary>Tells the compiler that the variable is assigned. Deviation from .NET: it is set to its default value.</summary>
		public static void SkipInit<T>(out T value) => value = default!;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int SizeOf<T>();

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T Add<T>(ref T source, int elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T Subtract<T>(ref T source, int elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void* AsPointer<T>(ref readonly T value);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T AsRef<T>(void* source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T AsRef<T>(scoped ref readonly T source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref TTo As<TFrom, TTo>(ref TFrom source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern bool AreSame<T>(ref readonly T left, ref readonly T right);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T NullRef<T>();

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern bool IsNullRef<T>(ref readonly T source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern T Read<T>(void* source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Write<T>(void* destination, T value);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern T ReadUnaligned<T>(void* source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern T ReadUnaligned<T>(scoped ref readonly byte source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteUnaligned<T>(void* destination, T value);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteUnaligned<T>(ref byte destination, T value);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T Add<T>(ref T source, nuint elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern TTo BitCast<TFrom, TTo>(TFrom source) where TFrom : struct where TTo : struct;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T Add<T>(ref T source, nint elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void* Add<T>(void* source, int elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T Subtract<T>(ref T source, nint elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T Subtract<T>(ref T source, nuint elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void* Subtract<T>(void* source, int elementOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T AddByteOffset<T>(ref T source, nint byteOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T AddByteOffset<T>(ref T source, nuint byteOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T SubtractByteOffset<T>(ref T source, nint byteOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T SubtractByteOffset<T>(ref T source, nuint byteOffset);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern nint ByteOffset<T>(ref readonly T origin, ref readonly T target);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern bool IsAddressGreaterThan<T>(ref readonly T left, ref readonly T right);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern bool IsAddressLessThan<T>(ref readonly T left, ref readonly T right);

		/// <summary>
		/// A reference to the value in a box. That is the unbox instruction of IL, which C# cannot write,
		/// and safe: the compiler writes what it writes for the instruction.
		/// </summary>
		[NativeExtern(NativeTarget.Java, "unbox")]
		public static extern ref T Unbox<T>(object box) where T : struct;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy<T>(void* destination, ref readonly T source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy<T>(ref T destination, void* source);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void CopyBlock(void* destination, void* source, uint byteCount);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void CopyBlock(ref byte destination, ref readonly byte source, uint byteCount);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void CopyBlockUnaligned(void* destination, void* source, uint byteCount);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void CopyBlockUnaligned(ref byte destination, ref readonly byte source, uint byteCount);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void InitBlock(void* startAddress, byte value, uint byteCount);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void InitBlock(ref byte startAddress, byte value, uint byteCount);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void InitBlockUnaligned(void* startAddress, byte value, uint byteCount);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void InitBlockUnaligned(ref byte startAddress, byte value, uint byteCount);
	}
}
