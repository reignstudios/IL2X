namespace System.IO
{
	/// <summary>
	/// In .NET, a stream over memory at an address. A program of the Java target has no such memory: the
	/// constructors take a pointer, so a program that creates one has unsafe code, and no object of the class
	/// ever exists.
	/// </summary>
	public class UnmanagedMemoryStream : Stream
	{
		[CLSCompliant(false)]
		public unsafe UnmanagedMemoryStream(byte* pointer, long length)
		{
			throw new PlatformNotSupportedException();
		}

		[CLSCompliant(false)]
		public unsafe UnmanagedMemoryStream(byte* pointer, long length, long capacity, FileAccess access)
		{
			throw new PlatformNotSupportedException();
		}

		public override bool CanRead => false;
		public override bool CanSeek => false;
		public override bool CanWrite => false;
		public override long Length => throw new PlatformNotSupportedException();

		public override long Position
		{
			get => throw new PlatformNotSupportedException();
			set => throw new PlatformNotSupportedException();
		}

		public long Capacity => throw new PlatformNotSupportedException();

		/// <summary>The address of the position in .NET. A program that reads it has unsafe code.</summary>
		[CLSCompliant(false)]
		public unsafe byte* PositionPointer
		{
			get => throw new PlatformNotSupportedException();
			set => throw new PlatformNotSupportedException();
		}

		public override void Flush() => throw new PlatformNotSupportedException();
		public override int Read(byte[] buffer, int offset, int count) => throw new PlatformNotSupportedException();
		public override long Seek(long offset, SeekOrigin origin) => throw new PlatformNotSupportedException();
		public override void SetLength(long value) => throw new PlatformNotSupportedException();
		public override void Write(byte[] buffer, int offset, int count) => throw new PlatformNotSupportedException();
	}
}
