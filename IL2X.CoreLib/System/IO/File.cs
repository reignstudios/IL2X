using System.Collections.Generic;
using System.Text;
using IL2X.Runtime;

namespace System.IO
{
	/// <summary>
	/// Operations on files by path.
	/// Deviations from .NET: only what the C library of the target can do is available; paths are used as given,
	/// relative to the current directory of the process. Text is UTF-8 (or ASCII), a byte order mark is skipped
	/// when reading and never written, and lines written end with Environment.NewLine, which is "\n" here.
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

		/// <summary>
		/// Deletes the file. Nothing happens when it does not exist; like in .NET it is an error when the
		/// directory it would be in does not exist, and when the path is the one of a directory.
		/// </summary>
		public static void Delete(string path)
		{
			ValidatePath(path);
			if (FileSystem.GetInfo(path, out FileInfoNative info) == FileStatus.Ok && (info.Attributes & (int)FileAttributes.Directory) != 0)
			{
				throw CreateException(FileStatus.AccessDenied, path, false);
			}

			int status;
			fixed (char* chars = &path.GetRawStringData())
			{
				status = RuntimeNative.FileDelete(chars, path.Length);
			}
			if (status == FileStatus.NotFound)
			{
				if (FileSystem.ParentMissing(path)) throw CreateException(status, path, false);
				return;
			}
			if (status != FileStatus.Ok) throw CreateException(status, path, false);
		}

		public static FileStream Create(string path) => new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);

		public static FileStream OpenRead(string path) => new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

		public static FileStream OpenWrite(string path) => new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

		public static FileStream Open(string path, FileMode mode) => new FileStream(path, mode, mode == FileMode.Append ? FileAccess.Write : FileAccess.ReadWrite, FileShare.None);

		public static FileStream Open(string path, FileMode mode, FileAccess access) => new FileStream(path, mode, access, FileShare.None);

		public static FileStream Open(string path, FileMode mode, FileAccess access, FileShare share) => new FileStream(path, mode, access, share);

		/// <summary>A reader for the UTF-8 text of the file.</summary>
		public static StreamReader OpenText(string path) => new StreamReader(path);

		/// <summary>A writer of UTF-8 text for the file, which is created or replaced.</summary>
		public static StreamWriter CreateText(string path) => new StreamWriter(path, false);

		/// <summary>A writer of UTF-8 text that adds to the end of the file, which is created when it does not exist.</summary>
		public static StreamWriter AppendText(string path) => new StreamWriter(path, true);

		/// <summary>The UTF-8 text of the file.</summary>
		public static string ReadAllText(string path) => ReadAllText(path, Encoding.UTF8);

		public static string ReadAllText(string path, Encoding encoding)
		{
			ValidatePath(path);
			if (encoding == null) throw new ArgumentNullException("encoding");

			using (var reader = new StreamReader(path, encoding, true))
			{
				return reader.ReadToEnd();
			}
		}

		/// <summary>The lines of the UTF-8 text of the file, without their ends.</summary>
		public static string[] ReadAllLines(string path) => ReadAllLines(path, Encoding.UTF8);

		public static string[] ReadAllLines(string path, Encoding encoding)
		{
			ValidatePath(path);
			if (encoding == null) throw new ArgumentNullException("encoding");

			string[] lines = new string[16];
			int count = 0;
			using (var reader = new StreamReader(path, encoding, true))
			{
				string? line;
				while ((line = reader.ReadLine()) != null)
				{
					if (count == lines.Length) Array.Resize(ref lines, count * 2);
					lines[count++] = line;
				}
			}

			if (count != lines.Length) Array.Resize(ref lines, count);
			return lines;
		}

		/// <summary>Creates or replaces the file with the text as UTF-8. Null writes an empty file.</summary>
		public static void WriteAllText(string path, string? contents) => WriteAllText(path, contents, Encoding.Default);

		public static void WriteAllText(string path, string? contents, Encoding encoding)
		{
			ValidatePath(path);
			if (encoding == null) throw new ArgumentNullException("encoding");

			using (var writer = new StreamWriter(path, false, encoding))
			{
				writer.Write(contents);
			}
		}

		/// <summary>Adds the text as UTF-8 to the end of the file, which is created when it does not exist.</summary>
		public static void AppendAllText(string path, string? contents) => AppendAllText(path, contents, Encoding.Default);

		public static void AppendAllText(string path, string? contents, Encoding encoding)
		{
			ValidatePath(path);
			if (encoding == null) throw new ArgumentNullException("encoding");

			using (var writer = new StreamWriter(path, true, encoding))
			{
				writer.Write(contents);
			}
		}

		/// <summary>Creates or replaces the file with the lines as UTF-8, each followed by an end of line.</summary>
		public static void WriteAllLines(string path, string[] contents) => WriteAllLines(path, contents, Encoding.Default);

		public static void WriteAllLines(string path, string[] contents, Encoding encoding)
		{
			ValidatePath(path);
			if (contents == null) throw new ArgumentNullException("contents");
			if (encoding == null) throw new ArgumentNullException("encoding");

			using (var writer = new StreamWriter(path, false, encoding))
			{
				for (int i = 0; i < contents.Length; ++i) writer.WriteLine(contents[i]);
			}
		}

		public static void WriteAllLines(string path, IEnumerable<string> contents) => WriteAllLines(path, contents, Encoding.Default);

		public static void WriteAllLines(string path, IEnumerable<string> contents, Encoding encoding)
		{
			ValidatePath(path);
			if (contents == null) throw new ArgumentNullException("contents");
			if (encoding == null) throw new ArgumentNullException("encoding");

			using (var writer = new StreamWriter(path, false, encoding))
			{
				foreach (string line in contents) writer.WriteLine(line);
			}
		}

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

		/// <summary>What the system says about a file or directory. Deviation from .NET: only on Windows and POSIX systems.</summary>
		public static FileAttributes GetAttributes(string path)
		{
			ValidatePath(path);
			int status = FileSystem.GetInfo(path, out FileInfoNative info);
			if (status != FileStatus.Ok) throw CreateException(status, path, false);
			return (FileAttributes)info.Attributes;
		}

		public static DateTime GetLastWriteTimeUtc(string path) => FileSystem.ToDateTime(GetTimes(path).LastWriteTime);
		public static DateTime GetLastWriteTime(string path) => GetLastWriteTimeUtc(path).ToLocalTime();
		public static DateTime GetCreationTimeUtc(string path) => FileSystem.ToDateTime(GetTimes(path).CreationTime);
		public static DateTime GetCreationTime(string path) => GetCreationTimeUtc(path).ToLocalTime();
		public static DateTime GetLastAccessTimeUtc(string path) => FileSystem.ToDateTime(GetTimes(path).LastAccessTime);
		public static DateTime GetLastAccessTime(string path) => GetLastAccessTimeUtc(path).ToLocalTime();

		/// <summary>What the system knows about a path; like .NET, the times of a path where nothing is are the start of the year 1601.</summary>
		private static FileInfoNative GetTimes(string path)
		{
			ValidatePath(path);
			int status = FileSystem.GetInfo(path, out FileInfoNative info);
			if (status == FileStatus.NotFound)
			{
				info = default;
				info.CreationTime = FileSystem.MissingTime;
				info.LastAccessTime = FileSystem.MissingTime;
				info.LastWriteTime = FileSystem.MissingTime;
				return info;
			}
			if (status != FileStatus.Ok) throw CreateException(status, path, false);
			return info;
		}

		private static void ValidatePath(string path)
		{
			if (path == null) throw new ArgumentNullException("path");
			if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "path");
			if (path.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.", "path");
		}

		/// <summary>
		/// The exception for a failed native file function, with the full path in its message like in .NET.
		/// The C library reports a missing file and a missing directory alike: it is the directory that is
		/// missing when the file was to be created, and when the directory of the path is not there (on
		/// platforms without directories nobody can tell, and the file is reported as not found).
		/// </summary>
		internal static Exception CreateException(int status, string path, bool creating)
		{
			bool directoryMissing = status == FileStatus.NotFound && (creating || FileSystem.ParentMissing(path));
			path = FileSystem.FullPathOrGiven(path);
			switch (status)
			{
				case FileStatus.NotFound:
					if (directoryMissing) return new DirectoryNotFoundException("Could not find a part of the path '" + path + "'.");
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
