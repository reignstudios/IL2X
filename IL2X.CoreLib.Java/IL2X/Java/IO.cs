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

	[JavaClass("java/io/InputStream")]
	internal abstract class InputStream
	{
		internal InputStream() { }

		/// <summary>The next byte, 0 to 255, or -1 at the end of the stream.</summary>
		[NativeExtern(NativeTarget.Java, "read()I")]
		internal extern int Read();

		/// <summary>The number of bytes that can be read without waiting, as far as the stream knows.</summary>
		[NativeExtern(NativeTarget.Java, "available")]
		internal extern int Available();
	}

	[JavaClass("java/io/FileInputStream")]
	internal sealed class FileInputStream : InputStream
	{
		private FileInputStream() { }

		[NativeExtern(NativeTarget.Java, "new java/io/FileInputStream")]
		internal static extern FileInputStream Create(FileDescriptor descriptor);
	}

	[JavaClass("java/io/BufferedInputStream")]
	internal sealed class BufferedInputStream : InputStream
	{
		private BufferedInputStream() { }

		[NativeExtern(NativeTarget.Java, "new java/io/BufferedInputStream")]
		internal static extern BufferedInputStream Create(InputStream stream, int size);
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

	/// <summary><c>java.io.File</c>: a path, and what the system says about what is there.</summary>
	[JavaClass("java/io/File")]
	internal sealed class JavaFile
	{
		private JavaFile() { }

		[NativeExtern(NativeTarget.Java, "new java/io/File")]
		internal static extern JavaFile Create(string path);

		internal static extern char SeparatorChar
		{
			[NativeExtern(NativeTarget.Java, "getstatic java/io/File.separatorChar")]
			get;
		}

		[NativeExtern(NativeTarget.Java, "exists")]
		internal extern bool Exists();

		[NativeExtern(NativeTarget.Java, "isFile")]
		internal extern bool IsFile();

		[NativeExtern(NativeTarget.Java, "isDirectory")]
		internal extern bool IsDirectory();

		[NativeExtern(NativeTarget.Java, "isHidden")]
		internal extern bool IsHidden();

		[NativeExtern(NativeTarget.Java, "canWrite")]
		internal extern bool CanWrite();

		[NativeExtern(NativeTarget.Java, "length")]
		internal extern long Length();

		/// <summary>Milliseconds since 1970 in UTC; 0 when nothing is at the path.</summary>
		[NativeExtern(NativeTarget.Java, "lastModified")]
		internal extern long LastModified();

		[NativeExtern(NativeTarget.Java, "delete")]
		internal extern bool Delete();

		[NativeExtern(NativeTarget.Java, "mkdir")]
		internal extern bool MakeDirectory();

		/// <summary>Makes an empty file; false when something is at the path already.</summary>
		[NativeExtern(NativeTarget.Java, "createNewFile")]
		internal extern bool CreateNewFile();

		/// <summary>The names of the entries of a directory; null when the path is no directory or cannot be read.</summary>
		[NativeExtern(NativeTarget.Java, "list()[Ljava/lang/String;")]
		internal extern string[]? List();

		[NativeExtern(NativeTarget.Java, "getAbsolutePath")]
		internal extern string GetAbsolutePath();
	}

	/// <summary><c>java.io.RandomAccessFile</c>: an open file with a position.</summary>
	[JavaClass("java/io/RandomAccessFile")]
	internal sealed class RandomAccessFile
	{
		private RandomAccessFile() { }

		/// <param name="mode">"r" to read, "rw" to read and write (the file is created when it is not there).</param>
		[NativeExtern(NativeTarget.Java, "new java/io/RandomAccessFile(Ljava/lang/String;Ljava/lang/String;)V")]
		internal static extern RandomAccessFile Create(string path, string mode);

		/// <summary>The number of bytes read, -1 at the end of the file.</summary>
		[NativeExtern(NativeTarget.Java, "read([BII)I")]
		internal extern int Read(byte[] buffer, int offset, int count);

		[NativeExtern(NativeTarget.Java, "write([BII)V")]
		internal extern void Write(byte[] buffer, int offset, int count);

		[NativeExtern(NativeTarget.Java, "seek")]
		internal extern void Seek(long position);

		[NativeExtern(NativeTarget.Java, "getFilePointer")]
		internal extern long GetFilePointer();

		[NativeExtern(NativeTarget.Java, "length")]
		internal extern long Length();

		[NativeExtern(NativeTarget.Java, "setLength")]
		internal extern void SetLength(long length);

		[NativeExtern(NativeTarget.Java, "close")]
		internal extern void Close();
	}
}
