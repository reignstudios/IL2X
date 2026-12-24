namespace IL2X.Java.IO
{
	// Classes of java.io, as far as the core library uses them (see JavaClassAttribute).

	[JavaClass("java/io/FileDescriptor")]
	internal sealed class FileDescriptor
	{
		private FileDescriptor() { }

		internal static extern FileDescriptor In
		{
			[NativeExtern(NativeTarget.Java, "getstatic java/io/FileDescriptor.in")]
			get;
		}

		internal static extern FileDescriptor Out
		{
			[NativeExtern(NativeTarget.Java, "getstatic java/io/FileDescriptor.out")]
			get;
		}

		internal static extern FileDescriptor Error
		{
			[NativeExtern(NativeTarget.Java, "getstatic java/io/FileDescriptor.err")]
			get;
		}
	}

	[JavaClass("java/io/OutputStream")]
	internal abstract class OutputStream
	{
		internal OutputStream() { }

		[NativeExtern(NativeTarget.Java, "flush")]
		internal extern void Flush();

		[NativeExtern(NativeTarget.Java, "close")]
		internal extern void Close();
	}

	[JavaClass("java/io/FileOutputStream")]
	internal sealed class FileOutputStream : OutputStream
	{
		private FileOutputStream() { }

		[NativeExtern(NativeTarget.Java, "new java/io/FileOutputStream")]
		internal static extern FileOutputStream Create(FileDescriptor descriptor);
	}

	[JavaClass("java/io/BufferedOutputStream")]
	internal sealed class BufferedOutputStream : OutputStream
	{
		private BufferedOutputStream() { }

		[NativeExtern(NativeTarget.Java, "new java/io/BufferedOutputStream")]
		internal static extern BufferedOutputStream Create(OutputStream stream, int size);
	}

	[JavaClass("java/io/PrintStream")]
	internal sealed class PrintStream : OutputStream
	{
		private PrintStream() { }

		/// <summary>A stream that writes text in the named encoding. It keeps nothing back when <see cref="OutputStream.Flush"/> has returned.</summary>
		[NativeExtern(NativeTarget.Java, "new java/io/PrintStream")]
		internal static extern PrintStream Create(OutputStream stream, bool autoFlush, string encoding);

		[NativeExtern(NativeTarget.Java, "print")]
		internal extern void Print(string text);

		[NativeExtern(NativeTarget.Java, "print")]
		internal extern void Print(char value);
	}
}
