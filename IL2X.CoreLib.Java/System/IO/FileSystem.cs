using System.Collections.Generic;
using System.Runtime.InteropServices;
using IL2X;
using IL2X.Java.IO;
using IL2X.Java.Lang;
using IL2X.Runtime;

namespace System.IO
{
	/// <summary>
	/// What the system says about a file or directory. Windows reports all of these; POSIX systems report
	/// ReadOnly (the owner may not write), Hidden (the name starts with a period), Directory and Normal.
	/// </summary>
	[Flags]
	public enum FileAttributes
	{
		None = 0x0000,
		ReadOnly = 0x0001,
		Hidden = 0x0002,
		System = 0x0004,
		Directory = 0x0010,
		Archive = 0x0020,
		Device = 0x0040,
		Normal = 0x0080,
		Temporary = 0x0100,
		SparseFile = 0x0200,
		ReparsePoint = 0x0400,
		Compressed = 0x0800,
		Offline = 0x1000,
		NotContentIndexed = 0x2000,
		Encrypted = 0x4000,
		IntegrityStream = 0x8000,
		NoScrubData = 0x20000
	}

	/// <summary>Whether a search looks into the directories of a directory as well.</summary>
	public enum SearchOption
	{
		TopDirectoryOnly = 0,
		AllDirectories = 1
	}

	/// <summary>What the system says about a file or directory; times count 100 nanoseconds since 1970 in UTC.</summary>
	internal struct FileInfoNative
	{
		internal long Length;
		internal long CreationTime;
		internal long LastAccessTime;
		internal long LastWriteTime;
		internal int Attributes;
	}

	/// <summary>
	/// Directories and information about files, asked of <c>java.io.File</c>. That class knows one time of a
	/// file, the one it was last written at, which is given for all three, and of the attributes whether the
	/// entry is a directory, hidden or not to be written.
	/// </summary>
	internal static class FileSystemNative
	{
		internal static int GetInfo(string path, out FileInfoNative info)
		{
			info = default;
			JavaFile entry = JavaFile.Create(Resolve(path));
			if (!entry.Exists()) return FileStatus.NotFound;
			Fill(entry, ref info);
			return FileStatus.Ok;
		}

		internal static void Fill(JavaFile entry, ref FileInfoNative info)
		{
			bool directory = entry.IsDirectory();
			long time = entry.LastModified() * 10000;
			info.Length = directory ? 0 : entry.Length();
			info.CreationTime = time;
			info.LastAccessTime = time;
			info.LastWriteTime = time;

			int attributes = directory ? (int)FileAttributes.Directory : 0;
			if (!entry.CanWrite()) attributes |= (int)FileAttributes.ReadOnly;
			if (entry.IsHidden()) attributes |= (int)FileAttributes.Hidden;
			info.Attributes = attributes == 0 ? (int)FileAttributes.Normal : attributes;
		}

		/// <summary>The names of the entries of a directory; null with the status of the failure.</summary>
		internal static string[]? DirectoryList(string path, out int status)
		{
			JavaFile directory = JavaFile.Create(Resolve(path));
			if (!directory.Exists() || !directory.IsDirectory())
			{
				status = FileStatus.NotFound;
				return null;
			}

			string[]? names = directory.List();
			status = names == null ? FileStatus.AccessDenied : FileStatus.Ok;
			return names;
		}

		internal static int DirectoryCreate(string path)
		{
			JavaFile directory = JavaFile.Create(Resolve(path));
			if (directory.Exists()) return FileStatus.Exists;
			if (directory.MakeDirectory()) return FileStatus.Ok;
			return FileStatus.NotFound;
		}

		internal static int DirectoryDelete(string path)
		{
			JavaFile directory = JavaFile.Create(Resolve(path));
			if (!directory.Exists() || !directory.IsDirectory()) return FileStatus.NotFound;
			if (directory.Delete()) return FileStatus.Ok;

			string[]? names = directory.List();
			return names != null && names.Length != 0 ? FileSystem.NotEmpty : FileStatus.AccessDenied;
		}

		// The JVM has one current directory, the one it was started in, and a program cannot change it. So the
		// current directory of the program is kept here, and once the program has changed it, every relative
		// path is made a full one before Java sees it.
		private static string? s_current;

		internal static string? DirectoryGetCurrent() => s_current ?? JavaProperties.Get("user.dir");

		internal static int DirectorySetCurrent(string path)
		{
			string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
			JavaFile directory = JavaFile.Create(full);
			if (!directory.Exists() || !directory.IsDirectory()) return FileStatus.NotFound;
			s_current = full;
			return FileStatus.Ok;
		}

		/// <summary>The path as Java has to be given it.</summary>
		internal static string Resolve(string path)
		{
			if (s_current == null || Path.IsPathFullyQualified(path)) return path;
			try
			{
				return Path.GetFullPath(path);
			}
			catch (Exception)
			{
				return path;
			}
		}
	}

	/// <summary>An entry of a directory as the system reports it.</summary>
	internal struct FileSystemEntry
	{
		internal string Name;
		internal FileInfoNative Info;

		internal bool IsDirectory => (Info.Attributes & (int)FileAttributes.Directory) != 0;
	}

	/// <summary>What Directory, File and the info classes share.</summary>
	internal static class FileSystem
	{
		internal const int NotEmpty = 6;
		private const long UnixEpochTicks = 621355968000000000;

		internal static readonly bool IsWindows = Path.DirectorySeparatorChar == '\\';

		internal static void ValidatePath(string path, string parameter)
		{
			if (path == null) throw new ArgumentNullException(parameter);
			if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", parameter);
			if (path.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.", parameter);
		}

		/// <summary>The status of asking the system about a path, and what it said.</summary>
		internal static int GetInfo(string path, out FileInfoNative info)
		{
			return FileSystemNative.GetInfo(path, out info);
		}

		internal static bool DirectoryExists(string? path)
		{
			if (path == null || path.Length == 0 || path.IndexOf('\0') >= 0) return false;
			return GetInfo(path, out FileInfoNative info) == FileStatus.Ok && (info.Attributes & (int)FileAttributes.Directory) != 0;
		}

		internal static DateTime ToDateTime(long time) => new DateTime(UnixEpochTicks + time, DateTimeKind.Utc);

		/// <summary>The time .NET gives for a path where nothing is: the start of the year 1601, in the units of <see cref="FileInfoNative"/>.</summary>
		internal const long MissingTime = -116444736000000000;

		internal static string CurrentDirectory
		{
			get
			{
				string? current = FileSystemNative.DirectoryGetCurrent();
				if (string.IsNullOrEmpty(current)) throw new PlatformNotSupportedException("The current directory is not known on this platform.");
				return current!;
			}
			set
			{
				ValidatePath(value, "value");
				int status = FileSystemNative.DirectorySetCurrent(value);
				if (status != FileStatus.Ok) throw DirectoryException(status, value);
			}
		}

		/// <summary>The exception for a function of directories that failed.</summary>
		internal static Exception DirectoryException(int status, string path)
		{
			switch (status)
			{
				case FileStatus.NotFound:
					// the path names a file: an error of its own in .NET, not a directory that is missing
					if (File.Exists(path)) return new IOException((IsWindows ? "The directory name is invalid. : '" : "Not a directory : '") + FullPathOrGiven(path) + "'");
					return new DirectoryNotFoundException("Could not find a part of the path '" + FullPathOrGiven(path) + "'.");
				case FileStatus.AccessDenied: return new UnauthorizedAccessException("Access to the path '" + FullPathOrGiven(path) + "' is denied.");
				case FileStatus.Exists: return new IOException("Cannot create '" + FullPathOrGiven(path) + "' because a file or directory with the same name already exists.");
				case NotEmpty: return new IOException("The directory is not empty. : '" + FullPathOrGiven(path) + "'");
				case FileStatus.Unsupported: return new PlatformNotSupportedException("Directories are not supported on this platform.");
				default: return new IOException("The directory '" + FullPathOrGiven(path) + "' could not be accessed.");
			}
		}

		/// <summary>
		/// Whether the directory a path is in is not there. False when it is, and when the platform cannot
		/// tell.
		/// </summary>
		internal static bool ParentMissing(string path)
		{
			string? parent;
			try
			{
				parent = Path.GetDirectoryName(Path.GetFullPath(path));
			}
			catch (Exception)
			{
				return false;
			}
			if (string.IsNullOrEmpty(parent)) return false;

			int status = GetInfo(parent!, out FileInfoNative info);
			if (status == FileStatus.NotFound) return true;
			return status == FileStatus.Ok && (info.Attributes & (int)FileAttributes.Directory) == 0;
		}

		internal static string FullPathOrGiven(string path)
		{
			try
			{
				return Path.GetFullPath(path);
			}
			catch (Exception)
			{
				return path;
			}
		}

		/// <summary>The entries of a directory in the order the system reports them.</summary>
		internal static List<FileSystemEntry> List(string path)
		{
			ValidatePath(path, "path");

			string[]? names = FileSystemNative.DirectoryList(path, out int status);
			if (names == null) throw DirectoryException(status, path);

			var entries = new List<FileSystemEntry>();
			for (int i = 0; i != names.Length; ++i)
			{
				FileSystemEntry entry;
				entry.Name = names[i];
				entry.Info = default;
				FileSystemNative.Fill(JavaFile.Create(FileSystemNative.Resolve(Path.Combine(path, names[i]))), ref entry.Info);
				entries.Add(entry);
			}
			return entries;
		}

		/// <summary>The paths of the entries of a directory that are files, directories or either, and whose names match a pattern.</summary>
		internal static string[] Search(string path, string searchPattern, SearchOption searchOption, bool files, bool directories)
		{
			if (searchPattern == null) throw new ArgumentNullException("searchPattern");
			if (searchOption != SearchOption.TopDirectoryOnly && searchOption != SearchOption.AllDirectories) throw new ArgumentOutOfRangeException("searchOption");

			if (searchPattern.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.", "searchPattern");
			ValidatePath(path, "path");

			// like .NET: a pattern with directories in it searches the directory it names
			int nameStart = searchPattern.LastIndexOf(Path.DirectorySeparatorChar);
			int alternative = searchPattern.LastIndexOf(Path.AltDirectorySeparatorChar);
			if (alternative > nameStart) nameStart = alternative;
			if (nameStart >= 0)
			{
				if (Path.IsPathRooted(searchPattern)) throw new ArgumentException("Second path fragment must not be a drive or UNC name.", "searchPattern");
				path = Path.Join(path, searchPattern.Substring(0, nameStart));
				searchPattern = searchPattern.Substring(nameStart + 1);
			}
			searchPattern = TranslatePattern(searchPattern);

			var results = new List<string>();
			Search(path, searchPattern, searchOption == SearchOption.AllDirectories, files, directories, results);
			return results.ToArray();
		}

		private static void Search(string path, string pattern, bool recursive, bool files, bool directories, List<string> results)
		{
			List<FileSystemEntry> entries = List(path);
			List<string>? inner = null;

			for (int i = 0; i != entries.Count; ++i)
			{
				FileSystemEntry entry = entries[i];
				string entryPath = Path.Combine(path, entry.Name);
				if (entry.IsDirectory && recursive) (inner ??= new List<string>()).Add(entryPath);

				if (entry.IsDirectory ? !directories : !files) continue;
				if (pattern != "*" && !Matches(pattern, 0, entry.Name, 0)) continue;
				results.Add(entryPath);
			}

			if (inner == null) return;
			for (int i = 0; i != inner.Count; ++i)
			{
				Search(inner[i], pattern, true, files, directories, results);
			}
		}

		/// <summary>
		/// A search pattern the way it is matched. Patterns are those of the Windows command line on every
		/// system, like in .NET: "*.*" and "." stand for every name, a '?' also for nothing at a period or
		/// at the end of the name, a period before a wildcard also for the end of a name without one
		/// ("name.*" finds "name"), and "*." at the end for the names without a period. The three become
		/// the characters '>', '"' and '<' in the pattern, which Windows uses for them.
		/// </summary>
		private static string TranslatePattern(string pattern)
		{
			if (pattern.Length == 0 || pattern == "*" || pattern == "*.*" || pattern == ".") return "*";
			if (pattern.IndexOf('.') < 0 && pattern.IndexOf('?') < 0) return pattern;

			var translated = new System.Text.StringBuilder(pattern.Length);
			for (int i = 0; i != pattern.Length; ++i)
			{
				char c = pattern[i];
				if (c == '?')
				{
					translated.Append('>');
				}
				else if (c == '.' && i >= 1 && i == pattern.Length - 1 && pattern[i - 1] == '*')
				{
					translated[translated.Length - 1] = '<';
				}
				else if (c == '.' && i < pattern.Length - 1 && (pattern[i + 1] == '?' || pattern[i + 1] == '*'))
				{
					translated.Append('"');
				}
				else
				{
					translated.Append(c);
				}
			}
			return translated.ToString();
		}

		/// <summary>Whether a name matches a translated pattern (see <see cref="TranslatePattern"/>). Case is ignored on Windows.</summary>
		private static bool Matches(string pattern, int patternIndex, string name, int nameIndex)
		{
			while (patternIndex != pattern.Length)
			{
				char c = pattern[patternIndex];
				bool finished = nameIndex == name.Length;
				if (c == '*' || c == '<')
				{
					// the rest of the pattern has to match some end of the name; '<' does not go past the
					// last period of the name
					++patternIndex;
					if (c == '*' && patternIndex == pattern.Length) return true;
					int last = c == '<' ? name.LastIndexOf('.') : -1;
					for (int i = nameIndex; i <= name.Length; ++i)
					{
						if (Matches(pattern, patternIndex, name, i)) return true;
						if (i == last) break;
					}
					return false;
				}

				if (c == '>')
				{
					// a character, or nothing at a period and at the end
					++patternIndex;
					if (!finished && name[nameIndex] != '.') ++nameIndex;
					continue;
				}

				if (c == '"')
				{
					// a period, or nothing at the end
					++patternIndex;
					if (finished) continue;
					if (name[nameIndex] != '.') return false;
					++nameIndex;
					continue;
				}

				if (finished) return false;
				char n = name[nameIndex];
				if (c != n && !(IsWindows && char.ToUpperInvariant(c) == char.ToUpperInvariant(n))) return false;
				++patternIndex;
				++nameIndex;
			}
			return nameIndex == name.Length;
		}

		internal static void CreateDirectory(string path)
		{
			ValidatePath(path, "path");
			if (DirectoryExists(path)) return;

			// the directories above it first
			string trimmed = Path.TrimEndingDirectorySeparator(path);
			string? parent = Path.GetDirectoryName(trimmed);
			if (!string.IsNullOrEmpty(parent) && parent != trimmed && !DirectoryExists(parent)) CreateDirectory(parent!);

			int status = FileSystemNative.DirectoryCreate(trimmed);
			if (status == FileStatus.Ok) return;

			// another thread or process may have created it in the meantime
			if (status == FileStatus.Exists && DirectoryExists(trimmed)) return;
			throw DirectoryException(status, path);
		}

		internal static void DeleteDirectory(string path, bool recursive)
		{
			ValidatePath(path, "path");

			if (recursive)
			{
				List<FileSystemEntry> entries = List(path);
				for (int i = 0; i != entries.Count; ++i)
				{
					string entryPath = Path.Combine(path, entries[i].Name);
					if (entries[i].IsDirectory) DeleteDirectory(entryPath, true);
					else File.Delete(entryPath);
				}
			}

			int status = FileSystemNative.DirectoryDelete(path);
			if (status != FileStatus.Ok) throw DirectoryException(status, path);
		}
	}

	/// <summary>
	/// Operations on directories by path.
	///
	/// Deviations from .NET:
	/// - Directories exist on Windows and POSIX systems; on other platforms the methods throw
	///   PlatformNotSupportedException and Exists is false.
	/// - The Enumerate... methods read the whole directory before they return, like the Get... methods.
	/// - Search patterns are the ones of .NET ('*' and '?' with the rules of the Windows command line);
	///   there are no EnumerationOptions.
	/// - Missing: Move, the times and their setters, GetLogicalDrives, symbolic links.
	/// </summary>
	public static class Directory
	{
		public static bool Exists(string? path) => FileSystem.DirectoryExists(path);

		/// <summary>Creates the directory and every directory of its path that does not exist yet.</summary>
		public static DirectoryInfo CreateDirectory(string path)
		{
			FileSystem.CreateDirectory(path);
			return new DirectoryInfo(path);
		}

		/// <summary>Deletes a directory that has no entries.</summary>
		public static void Delete(string path) => FileSystem.DeleteDirectory(path, false);

		/// <summary>Deletes a directory, with everything in it when recursive is set.</summary>
		public static void Delete(string path, bool recursive) => FileSystem.DeleteDirectory(path, recursive);

		public static string GetCurrentDirectory() => FileSystem.CurrentDirectory;

		public static void SetCurrentDirectory(string path)
		{
			if (path == null) throw new ArgumentNullException("path");
			FileSystem.CurrentDirectory = path;
		}

		public static DirectoryInfo? GetParent(string path)
		{
			FileSystem.ValidatePath(path, "path");
			string? parent = Path.GetDirectoryName(Path.GetFullPath(path));
			return parent == null ? null : new DirectoryInfo(parent);
		}

		public static string GetDirectoryRoot(string path)
		{
			FileSystem.ValidatePath(path, "path");
			return Path.GetPathRoot(Path.GetFullPath(path))!;
		}

		public static string[] GetFiles(string path) => FileSystem.Search(path, "*", SearchOption.TopDirectoryOnly, true, false);
		public static string[] GetFiles(string path, string searchPattern) => FileSystem.Search(path, searchPattern, SearchOption.TopDirectoryOnly, true, false);
		public static string[] GetFiles(string path, string searchPattern, SearchOption searchOption) => FileSystem.Search(path, searchPattern, searchOption, true, false);

		public static string[] GetDirectories(string path) => FileSystem.Search(path, "*", SearchOption.TopDirectoryOnly, false, true);
		public static string[] GetDirectories(string path, string searchPattern) => FileSystem.Search(path, searchPattern, SearchOption.TopDirectoryOnly, false, true);
		public static string[] GetDirectories(string path, string searchPattern, SearchOption searchOption) => FileSystem.Search(path, searchPattern, searchOption, false, true);

		public static string[] GetFileSystemEntries(string path) => FileSystem.Search(path, "*", SearchOption.TopDirectoryOnly, true, true);
		public static string[] GetFileSystemEntries(string path, string searchPattern) => FileSystem.Search(path, searchPattern, SearchOption.TopDirectoryOnly, true, true);
		public static string[] GetFileSystemEntries(string path, string searchPattern, SearchOption searchOption) => FileSystem.Search(path, searchPattern, searchOption, true, true);

		public static IEnumerable<string> EnumerateFiles(string path) => GetFiles(path);
		public static IEnumerable<string> EnumerateFiles(string path, string searchPattern) => GetFiles(path, searchPattern);
		public static IEnumerable<string> EnumerateFiles(string path, string searchPattern, SearchOption searchOption) => GetFiles(path, searchPattern, searchOption);

		public static IEnumerable<string> EnumerateDirectories(string path) => GetDirectories(path);
		public static IEnumerable<string> EnumerateDirectories(string path, string searchPattern) => GetDirectories(path, searchPattern);
		public static IEnumerable<string> EnumerateDirectories(string path, string searchPattern, SearchOption searchOption) => GetDirectories(path, searchPattern, searchOption);

		public static IEnumerable<string> EnumerateFileSystemEntries(string path) => GetFileSystemEntries(path);
		public static IEnumerable<string> EnumerateFileSystemEntries(string path, string searchPattern) => GetFileSystemEntries(path, searchPattern);
		public static IEnumerable<string> EnumerateFileSystemEntries(string path, string searchPattern, SearchOption searchOption) => GetFileSystemEntries(path, searchPattern, searchOption);
	}

	/// <summary>
	/// A file or a directory with what the system knows about it. The information is read when it is first
	/// asked for and kept until <see cref="Refresh"/>.
	///
	/// Deviations from .NET: the times cannot be set, attributes cannot be changed, and there are no links
	/// (LinkTarget, CreateAsSymbolicLink). On POSIX systems the time of creation is the time the status last
	/// changed.
	/// </summary>
	public abstract class FileSystemInfo
	{
		protected string FullPath = string.Empty;
		protected string OriginalPath = string.Empty;

		private FileInfoNative _info;
		private int _status = -1; // not read yet

		protected FileSystemInfo() { }

		public virtual string FullName => FullPath;
		public abstract string Name { get; }
		public abstract bool Exists { get; }
		public abstract void Delete();

		public string Extension
		{
			get
			{
				string name = Name;
				int period = name.LastIndexOf('.');
				return period < 0 ? string.Empty : name.Substring(period);
			}
		}

		/// <summary>Reads what the system knows about the path again.</summary>
		public void Refresh()
		{
			_status = FileSystem.GetInfo(FullPath, out _info);
		}

		internal void Invalidate() => _status = -1;

		/// <summary>The information, or null when there is nothing at the path.</summary>
		private protected bool TryGetInfo(out FileInfoNative info)
		{
			if (_status < 0) Refresh();
			info = _info;
			return _status == FileStatus.Ok;
		}

		private FileInfoNative Info
		{
			get
			{
				if (!TryGetInfo(out FileInfoNative info))
				{
					if (_status == FileStatus.Unsupported) throw new PlatformNotSupportedException("Information about files is not available on this platform.");
					throw new FileNotFoundException("Could not find file '" + FullPath + "'.", FullPath);
				}
				return info;
			}
		}

		private protected long LengthCore => Info.Length;

		/// <summary>What the system says about the entry; -1 (all bits) for a path where nothing is, like .NET.</summary>
		public FileAttributes Attributes
		{
			get
			{
				if (!TryGetInfo(out FileInfoNative info)) return (FileAttributes)(-1);
				return (FileAttributes)info.Attributes;
			}
		}

		// like .NET: the times of a path where nothing is are the start of the year 1601
		public DateTime CreationTimeUtc => FileSystem.ToDateTime(TryGetInfo(out FileInfoNative info) ? info.CreationTime : FileSystem.MissingTime);
		public DateTime CreationTime => CreationTimeUtc.ToLocalTime();
		public DateTime LastAccessTimeUtc => FileSystem.ToDateTime(TryGetInfo(out FileInfoNative info) ? info.LastAccessTime : FileSystem.MissingTime);
		public DateTime LastAccessTime => LastAccessTimeUtc.ToLocalTime();
		public DateTime LastWriteTimeUtc => FileSystem.ToDateTime(TryGetInfo(out FileInfoNative info) ? info.LastWriteTime : FileSystem.MissingTime);
		public DateTime LastWriteTime => LastWriteTimeUtc.ToLocalTime();

		/// <summary>The path the object was created with.</summary>
		public override string ToString() => OriginalPath;
	}

	/// <summary>A file by its path. See <see cref="FileSystemInfo"/> for the deviations from .NET; Move, Copy and Replace are missing.</summary>
	public sealed class FileInfo : FileSystemInfo
	{
		public FileInfo(string fileName)
		{
			FileSystem.ValidatePath(fileName, "fileName");
			OriginalPath = fileName;
			FullPath = Path.GetFullPath(fileName);
		}

		public override string Name => Path.GetFileName(OriginalPath)!;

		/// <summary>Whether there is a file at the path; false for a directory.</summary>
		public override bool Exists => TryGetInfo(out FileInfoNative info) && (info.Attributes & (int)FileAttributes.Directory) == 0;

		/// <summary>The size of the file in bytes.</summary>
		public long Length
		{
			get
			{
				if (TryGetInfo(out FileInfoNative info) && (info.Attributes & (int)FileAttributes.Directory) != 0)
				{
					throw new FileNotFoundException("Could not find file '" + FullPath + "'.", FullPath);
				}
				return LengthCore;
			}
		}

		public string? DirectoryName => Path.GetDirectoryName(FullPath);

		public DirectoryInfo? Directory
		{
			get
			{
				string? directory = DirectoryName;
				return directory == null ? null : new DirectoryInfo(directory);
			}
		}

		public bool IsReadOnly => (Attributes & FileAttributes.ReadOnly) != 0;

		public override void Delete()
		{
			File.Delete(FullPath);
			Invalidate();
		}

		public FileStream Create()
		{
			FileStream stream = File.Create(FullPath);
			Invalidate();
			return stream;
		}

		public FileStream Open(FileMode mode) => File.Open(FullPath, mode);
		public FileStream Open(FileMode mode, FileAccess access) => File.Open(FullPath, mode, access);
		public FileStream Open(FileMode mode, FileAccess access, FileShare share) => File.Open(FullPath, mode, access, share);
		public FileStream OpenRead() => File.OpenRead(FullPath);
		public FileStream OpenWrite() => File.OpenWrite(FullPath);
		public StreamReader OpenText() => File.OpenText(FullPath);

		public StreamWriter CreateText()
		{
			StreamWriter writer = File.CreateText(FullPath);
			Invalidate();
			return writer;
		}

		public StreamWriter AppendText()
		{
			StreamWriter writer = File.AppendText(FullPath);
			Invalidate();
			return writer;
		}
	}

	/// <summary>A directory by its path. See <see cref="FileSystemInfo"/> and <see cref="Directory"/> for the deviations from .NET.</summary>
	public sealed class DirectoryInfo : FileSystemInfo
	{
		public DirectoryInfo(string path)
		{
			FileSystem.ValidatePath(path, "path");
			OriginalPath = path;
			FullPath = Path.GetFullPath(path);
		}

		/// <summary>The last part of the path; the whole path for a root.</summary>
		public override string Name
		{
			get
			{
				string trimmed = Path.TrimEndingDirectorySeparator(FullPath);
				string? name = Path.GetFileName(trimmed);
				return !string.IsNullOrEmpty(name) ? name! : FullPath;
			}
		}

		public override bool Exists => TryGetInfo(out FileInfoNative info) && (info.Attributes & (int)FileAttributes.Directory) != 0;

		public DirectoryInfo? Parent
		{
			get
			{
				string? parent = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(FullPath));
				return parent == null ? null : new DirectoryInfo(parent);
			}
		}

		public DirectoryInfo Root => new DirectoryInfo(Path.GetPathRoot(FullPath)!);

		public void Create()
		{
			FileSystem.CreateDirectory(FullPath);
			Invalidate();
		}

		public DirectoryInfo CreateSubdirectory(string path)
		{
			if (path == null) throw new ArgumentNullException("path");
			string full = Path.Combine(FullPath, path);
			FileSystem.CreateDirectory(full);
			return new DirectoryInfo(full);
		}

		public override void Delete()
		{
			FileSystem.DeleteDirectory(FullPath, false);
			Invalidate();
		}

		public void Delete(bool recursive)
		{
			FileSystem.DeleteDirectory(FullPath, recursive);
			Invalidate();
		}

		public FileInfo[] GetFiles() => GetFiles("*", SearchOption.TopDirectoryOnly);
		public FileInfo[] GetFiles(string searchPattern) => GetFiles(searchPattern, SearchOption.TopDirectoryOnly);

		public FileInfo[] GetFiles(string searchPattern, SearchOption searchOption)
		{
			string[] paths = FileSystem.Search(FullPath, searchPattern, searchOption, true, false);
			FileInfo[] result = new FileInfo[paths.Length];
			for (int i = 0; i != paths.Length; ++i) result[i] = new FileInfo(paths[i]);
			return result;
		}

		public DirectoryInfo[] GetDirectories() => GetDirectories("*", SearchOption.TopDirectoryOnly);
		public DirectoryInfo[] GetDirectories(string searchPattern) => GetDirectories(searchPattern, SearchOption.TopDirectoryOnly);

		public DirectoryInfo[] GetDirectories(string searchPattern, SearchOption searchOption)
		{
			string[] paths = FileSystem.Search(FullPath, searchPattern, searchOption, false, true);
			DirectoryInfo[] result = new DirectoryInfo[paths.Length];
			for (int i = 0; i != paths.Length; ++i) result[i] = new DirectoryInfo(paths[i]);
			return result;
		}

		public FileSystemInfo[] GetFileSystemInfos() => GetFileSystemInfos("*", SearchOption.TopDirectoryOnly);
		public FileSystemInfo[] GetFileSystemInfos(string searchPattern) => GetFileSystemInfos(searchPattern, SearchOption.TopDirectoryOnly);

		public FileSystemInfo[] GetFileSystemInfos(string searchPattern, SearchOption searchOption)
		{
			string[] paths = FileSystem.Search(FullPath, searchPattern, searchOption, true, true);
			FileSystemInfo[] result = new FileSystemInfo[paths.Length];
			for (int i = 0; i != paths.Length; ++i)
			{
				if (FileSystem.DirectoryExists(paths[i])) result[i] = new DirectoryInfo(paths[i]);
				else result[i] = new FileInfo(paths[i]);
			}
			return result;
		}

		public IEnumerable<FileInfo> EnumerateFiles() => GetFiles();
		public IEnumerable<FileInfo> EnumerateFiles(string searchPattern) => GetFiles(searchPattern);
		public IEnumerable<FileInfo> EnumerateFiles(string searchPattern, SearchOption searchOption) => GetFiles(searchPattern, searchOption);
		public IEnumerable<DirectoryInfo> EnumerateDirectories() => GetDirectories();
		public IEnumerable<DirectoryInfo> EnumerateDirectories(string searchPattern) => GetDirectories(searchPattern);
		public IEnumerable<DirectoryInfo> EnumerateDirectories(string searchPattern, SearchOption searchOption) => GetDirectories(searchPattern, searchOption);
		public IEnumerable<FileSystemInfo> EnumerateFileSystemInfos() => GetFileSystemInfos();
	}
}
