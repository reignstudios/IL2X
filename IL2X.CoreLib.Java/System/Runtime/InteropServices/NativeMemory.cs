using IL2X;

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// The class of .NET that allocates native memory.
	/// A program of the Java target has no unsafe code: every member here but the ones with code is marked
	/// as such (<c>[NativeExtern(NativeTarget.Java, "unsafe")]</c>), so a program that calls one is told that
	/// it has unsafe code, and the method that calls it throws when it is reached.
	/// </summary>
	public static unsafe class NativeMemory
	{
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void* Alloc(nuint byteCount);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void* Alloc(nuint elementCount, nuint elementSize);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void* AllocZeroed(nuint byteCount);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void* AllocZeroed(nuint elementCount, nuint elementSize);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void* Realloc(void* ptr, nuint byteCount);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Free(void* ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void* AlignedAlloc(nuint byteCount, nuint alignment);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void* AlignedRealloc(void* ptr, nuint byteCount, nuint alignment);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void AlignedFree(void* ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Clear(void* ptr, nuint byteCount);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Fill(void* ptr, nuint byteCount, byte value);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(void* source, void* destination, nuint byteCount);
	}
}
