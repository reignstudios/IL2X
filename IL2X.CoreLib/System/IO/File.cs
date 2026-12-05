using IL2X.Runtime;

namespace System.IO
{
	/// <summary>
	/// Operations on files by path.
	/// Deviation from .NET: only what the C library of the target can do is available; paths are used as given,
	/// relative to the current directory of the process.
	/// </summary>
	public static unsafe class File
	{
		public static bool Exists(string? path)
		{
			if (path == null || path.Length == 0 || path.IndexOf('\0') >= 0) return false;
			fixed (char* chars = &path.GetRawStringData())
			{
				return RuntimeNative.FileExists(chars, path.Length);
			}
		}

		/// <summary>Deletes the file. Nothing happens when it does not exist.</summary>
		public static void Delete(string path)
		{
			ValidatePath(path);

			int status;
			fixed (char* chars = &path.GetRawStringData())
			{
				status = RuntimeNative.FileDelete(chars, path.Length);
			}
			if (status != FileStatus.Ok && status != FileStatus.NotFound) throw CreateException(status, path, false);
		}

		public static FileStream Create(string path) => new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);

		public static FileStream OpenRead(string path) => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

		public static FileStream OpenWrite(string path) => new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

		public static byte[] ReadAllBytes(string path)
		{
			ValidatePath(path);

			// no buffer: the data is read straight into the result
			using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
			{
				long length = stream.Length;
				if (length > int.MaxValue) throw new IOException("The file is too long. This operation is currently limited to supporting files less than 2 gigabytes in size.");

				byte[] bytes = new byte[(int)length];
				int position = 0;
				while (position != bytes.Length)
				{
					int read = stream.Read(bytes, position, bytes.Length - position);
					if (read == 0) throw new EndOfStreamException();
					position += read;
				}
				return bytes;
			}
		}

		public static void WriteAllBytes(string path, byte[] bytes)
		{
			ValidatePath(path);
			if (bytes == null) throw new ArgumentNullException("bytes");

			using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Read, 1))
			{
				stream.Write(bytes, 0, bytes.Length);
			}
		}

		private static void ValidatePath(string path)
		{
			if (path == null) throw new ArgumentNullException("path");
			if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "path");
			if (path.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.", "path");
		}

		/// <summary>
		/// The exception for a failed native file function.
		/// Deviation from .NET: the C library reports a missing file and a missing directory alike. When the file
		/// was to be created it is the directory that is missing; otherwise the file is reported as not found.
		/// </summary>
		internal static Exception CreateException(int status, string path, bool creating)
		{
			switch (status)
			{
				case FileStatus.NotFound:
					if (creating) return new DirectoryNotFoundException("Could not find a part of the path '" + path + "'.");
					return new FileNotFoundException("Could not find file '" + path + "'.", path);

				case FileStatus.AccessDenied:
					return new UnauthorizedAccessException("Access to the path '" + path + "' is denied.");

				case FileStatus.Exists:
					return new IOException("The file '" + path + "' already exists.");

				default:
					return new IOException("The file '" + path + "' could not be accessed.");
			}
		}
	}
}
