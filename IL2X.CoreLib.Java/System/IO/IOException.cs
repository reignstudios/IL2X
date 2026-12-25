namespace System.IO
{
	public class IOException : SystemException
	{
		public IOException() : base("I/O error occurred.") { }
		public IOException(string? message) : base(message) { }
		public IOException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class FileNotFoundException : IOException
	{
		private readonly string? _fileName;

		public FileNotFoundException() : base("Unable to find the specified file.") { }
		public FileNotFoundException(string? message) : base(message) { }
		public FileNotFoundException(string? message, Exception? innerException) : base(message, innerException) { }

		public FileNotFoundException(string? message, string? fileName) : base(message)
		{
			_fileName = fileName;
		}

		public string? FileName => _fileName;
	}

	public class DirectoryNotFoundException : IOException
	{
		public DirectoryNotFoundException() : base("Attempted to access a path that is not on the disk.") { }
		public DirectoryNotFoundException(string? message) : base(message) { }
		public DirectoryNotFoundException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	public class EndOfStreamException : IOException
	{
		public EndOfStreamException() : base("Attempted to read past the end of the stream.") { }
		public EndOfStreamException(string? message) : base(message) { }
		public EndOfStreamException(string? message, Exception? innerException) : base(message, innerException) { }
	}
}
