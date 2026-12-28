using IL2X.Java.IO;
using IL2X.Java.Lang;

namespace IL2X.Runtime
{
	/// <summary>
	/// What the classes of System ask the runtime for under these names in every core library; here the JVM answers.
	/// </summary>
	internal static class RuntimeNative
	{
		/// <summary>
		/// Whether the program is built as a library a host application loads (--output-type library). The
		/// compiler puts the answer in where this is read, so the code behind a false answer is not part of a program.
		/// </summary>
		internal static extern bool IsLibrary { [RuntimeIntrinsic(RuntimeIntrinsics.ProgramIsLibrary)] get; }

		/// <summary>A clock that never goes backwards, in units of 100 nanoseconds.</summary>
		internal static long TimeTicks() => JavaSystem.NanoTime() / 100;

		internal static long TimeTicksPerSecond() => 10000000;

		/// <summary>The hash code of an object that does not depend on its content.</summary>
		internal static int ObjectHashCode(object obj) => JavaSystem.IdentityHashCode(obj);

		// ---- files: an open file is a RandomAccessFile of Java; the status results are the FileStatus constants,
		// modes and origins the values of the System.IO enums ----

		/// <param name="mode">A value of System.IO.FileMode.</param>
		/// <param name="access">A value of System.IO.FileAccess.</param>
		internal static int FileOpen(string path, int mode, int access, out RandomAccessFile? file)
		{
			const int CreateNew = 1, Create = 2, Open = 3, Truncate = 5, Append = 6;
			file = null;

			path = System.IO.FileSystemNative.Resolve(path);
			JavaFile entry = JavaFile.Create(path);
			bool exists = entry.Exists();
			if (exists && entry.IsDirectory()) return FileStatus.AccessDenied;
			if (exists && mode == CreateNew) return FileStatus.Exists;
			if (!exists && (mode == Open || mode == Truncate)) return FileStatus.NotFound;

			bool writes = (access & 2) != 0;
			if (exists && writes && !entry.CanWrite()) return FileStatus.AccessDenied;

			RandomAccessFile opened;
			try
			{
				// Java makes a file only when it opens it to write
				if (!exists && !writes) entry.CreateNewFile();

				// Java has no mode that only writes
				opened = RandomAccessFile.Create(path, writes ? "rw" : "r");
			}
			catch (System.Exception)
			{
				// what Java says is a text for a person; the two cases that are left are a directory that is
				// missing and a file the system does not let the program have
				return exists ? FileStatus.AccessDenied : FileStatus.NotFound;
			}

			try
			{
				if (mode == Create || mode == Truncate) opened.SetLength(0);
				else if (mode == Append) opened.Seek(opened.Length());
			}
			catch (System.Exception)
			{
				FileClose(opened);
				return FileStatus.Error;
			}

			file = opened;
			return FileStatus.Ok;
		}

		internal static bool FileClose(RandomAccessFile file)
		{
			try
			{
				file.Close();
				return true;
			}
			catch (System.Exception)
			{
				return false;
			}
		}

		/// <summary>The number of bytes read, 0 at the end of the file, -1 on failure.</summary>
		internal static int FileRead(RandomAccessFile file, byte[] buffer, int offset, int count)
		{
			try
			{
				int read = file.Read(buffer, offset, count);
				return read < 0 ? 0 : read;
			}
			catch (System.Exception)
			{
				return -1;
			}
		}

		internal static bool FileWrite(RandomAccessFile file, byte[] buffer, int offset, int count)
		{
			try
			{
				file.Write(buffer, offset, count);
				return true;
			}
			catch (System.Exception)
			{
				return false;
			}
		}

		/// <summary>The new position, -1 on failure.</summary>
		/// <param name="origin">A value of System.IO.SeekOrigin.</param>
		internal static long FileSeek(RandomAccessFile file, long offset, int origin)
		{
			try
			{
				long position = origin == 0 ? offset : (origin == 1 ? file.GetFilePointer() + offset : file.Length() + offset);
				if (position < 0) return -1;
				file.Seek(position);
				return position;
			}
			catch (System.Exception)
			{
				return -1;
			}
		}

		/// <summary>The length of the file, -1 on failure.</summary>
		internal static long FileLength(RandomAccessFile file)
		{
			try
			{
				return file.Length();
			}
			catch (System.Exception)
			{
				return -1;
			}
		}

		internal static int FileSetLength(RandomAccessFile file, long length)
		{
			try
			{
				long position = file.GetFilePointer();
				file.SetLength(length);

				// Java moves the position to the end when the file became shorter; .NET leaves that to the caller
				file.Seek(position);
				return FileStatus.Ok;
			}
			catch (System.Exception)
			{
				return FileStatus.Error;
			}
		}

		/// <summary>A RandomAccessFile has no buffer of its own: what was written is with the system.</summary>
		internal static bool FileFlush(RandomAccessFile file) => true;

		internal static bool FileExists(string path)
		{
			// Java takes "file.txt/" for the file
			char last = path[path.Length - 1];
			if (last == '/' || last == JavaFile.SeparatorChar) return false;
			return JavaFile.Create(System.IO.FileSystemNative.Resolve(path)).IsFile();
		}

		internal static int FileDelete(string path)
		{
			JavaFile entry = JavaFile.Create(System.IO.FileSystemNative.Resolve(path));
			if (!entry.Exists()) return FileStatus.NotFound;
			return entry.Delete() ? FileStatus.Ok : FileStatus.AccessDenied;
		}
	}

	/// <summary>The results of the file functions.</summary>
	internal static class FileStatus
	{
		internal const int Ok = 0;
		internal const int NotFound = 1;
		internal const int AccessDenied = 2;
		internal const int Exists = 3;
		internal const int Error = 4;
		internal const int Unsupported = 5;
	}
}
