using IL2X;

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// The members of MemoryMarshal that take the memory of a span or an array for memory of another type, or
	/// for an address. A span of this target is a part of an array, which has neither.
	/// A program of the Java target has no unsafe code: every member here but the ones with code is marked
	/// as such (<c>[NativeExtern(NativeTarget.Java, "unsafe")]</c>), so a program that calls one is told that
	/// it has unsafe code, and the method that calls it throws when it is reached.
	/// </summary>
	public static unsafe partial class MemoryMarshal
	{
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Span<byte> AsBytes<T>(Span<T> span) where T : struct;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ReadOnlySpan<byte> AsBytes<T>(ReadOnlySpan<T> span) where T : struct;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Span<TTo> Cast<TFrom, TTo>(Span<TFrom> span) where TFrom : struct where TTo : struct;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ReadOnlySpan<TTo> Cast<TFrom, TTo>(ReadOnlySpan<TFrom> span) where TFrom : struct where TTo : struct;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Span<T> CreateSpan<T>(scoped ref T reference, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ReadOnlySpan<T> CreateReadOnlySpan<T>(scoped ref readonly T reference, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ReadOnlySpan<byte> CreateReadOnlySpanFromNullTerminated(byte* value);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ReadOnlySpan<char> CreateReadOnlySpanFromNullTerminated(char* value);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T GetReference<T>(Span<T> span);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T GetReference<T>(ReadOnlySpan<T> span);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T GetArrayDataReference<T>(T[] array);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref byte GetArrayDataReference(Array array);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern T Read<T>(ReadOnlySpan<byte> source) where T : struct;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern bool TryRead<T>(ReadOnlySpan<byte> source, out T value) where T : struct;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Write<T>(Span<byte> destination, in T value) where T : struct;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern bool TryWrite<T>(Span<byte> destination, in T value) where T : struct;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref T AsRef<T>(Span<byte> span) where T : struct;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern ref readonly T AsRef<T>(ReadOnlySpan<byte> span) where T : struct;
	}
}
