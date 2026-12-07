using IL2X.Runtime;

namespace System.IO
{
	/// <summary>
	/// Operations on strings that hold the path of a file or directory. Nothing here touches the file system;
	/// GetFullPath asks for the current directory when a path is relative, and Exists asks for the path.
	///
	/// The rules are those of the system the program was compiled for, like in .NET: on Windows both '\' and
	/// '/' separate directories, paths can start with a drive ("C:"), a server and share ("\\server\share") or
	/// a device prefix ("\\?\", "\\.\"); everywhere else only '/' separates directories and a path is rooted
	/// when it starts with it.
	///
	/// Deviations from .NET:
	/// - GetFullPath does not know the current directories of drives other than the current one ("D:x" is
	///   taken as "D:\x" then), and leaves spaces and periods at the end of names alone.
	/// - GetRelativePath, GetTempPath, GetTempFileName and GetRandomFileName are missing.
	/// - Of the overloads for spans only GetFileName, GetExtension, GetFileNameWithoutExtension, GetDirectoryName,
	///   HasExtension, IsPathRooted, EndsInDirectorySeparator and Join exist; TryJoin is missing.
	/// </summary>
	public static class Path
	{
		private static readonly bool s_windows = InteropNative.OSPlatform() == OSInfoPlatform.Windows;

		/// <summary>
		/// Drive letters and '\' as separators. Windows only for the general case; Windows-hosted NaCl also
		/// sees "D:/..." paths, which <see cref="IsDriveAbsolute"/> / <see cref="IsDriveRooted"/> handle
		/// even when this flag is false (Emscripten MEMFS stays Unix-only).
		/// </summary>
		private static readonly bool s_driveLetters = s_windows;

		/// <summary>The character between directories: '\' on Windows, '/' everywhere else.</summary>
		public static readonly char DirectorySeparatorChar = s_windows ? '\\' : '/';

		/// <summary>The other character that separates directories: '/' on every system.</summary>
		public static readonly char AltDirectorySeparatorChar = '/';

		/// <summary>The character behind a drive: ':' on Windows, '/' everywhere else.</summary>
		public static readonly char VolumeSeparatorChar = s_windows ? ':' : '/';

		/// <summary>The character between the paths of a list like the PATH variable: ';' on Windows, ':' everywhere else.</summary>
		public static readonly char PathSeparator = s_windows ? ';' : ':';

		/// <summary>The characters a file name cannot contain.</summary>
		public static char[] GetInvalidFileNameChars()
		{
			if (!s_windows) return new char[] { '\0', '/' };

			char[] chars = new char[41];
			chars[0] = '\"';
			chars[1] = '<';
			chars[2] = '>';
			chars[3] = '|';
			chars[4] = '\0';
			for (int i = 1; i != 32; ++i) chars[4 + i] = (char)i;
			chars[36] = ':';
			chars[37] = '*';
			chars[38] = '?';
			chars[39] = '\\';
			chars[40] = '/';
			return chars;
		}

		/// <summary>The characters a path cannot contain.</summary>
		public static char[] GetInvalidPathChars()
		{
			if (!s_windows) return new char[] { '\0' };

			char[] chars = new char[33];
			chars[0] = '|';
			for (int i = 0; i != 32; ++i) chars[1 + i] = (char)i;
			return chars;
		}

		// ---- parts of a path ----

		/// <summary>The path with another extension, or without one when extension is null. The extension may start with the period.</summary>
		public static string? ChangeExtension(string? path, string? extension)
		{
			if (path == null) return null;

			int length = path.Length;
			if (length == 0) return string.Empty;

			for (int i = path.Length - 1; i >= 0; --i)
			{
				char c = path[i];
				if (c == '.')
				{
					length = i;
					break;
				}
				if (IsDirectoryOrVolumeSeparator(c)) break;
			}

			if (extension == null) return path.Substring(0, length);

			string start = path.Substring(0, length);
			return extension.Length != 0 && extension[0] == '.' ? start + extension : start + "." + extension;
		}

		/// <summary>
		/// The path of the directory a file or directory is in; null for a root, for null and for an empty path.
		/// Runs of separators become one, and on Windows every separator becomes '\'.
		/// </summary>
		public static string? GetDirectoryName(string? path)
		{
			if (path == null || IsEffectivelyEmpty(path.AsSpan())) return null;

			int end = GetDirectoryNameOffset(path.AsSpan());
			return end >= 0 ? NormalizeDirectorySeparators(path.Substring(0, end)) : null;
		}

		/// <summary>The directory part of a path as it is written, without changing separators; empty for a root.</summary>
		public static ReadOnlySpan<char> GetDirectoryName(ReadOnlySpan<char> path)
		{
			if (IsEffectivelyEmpty(path)) return ReadOnlySpan<char>.Empty;

			int end = GetDirectoryNameOffset(path);
			return end >= 0 ? path.Slice(0, end) : ReadOnlySpan<char>.Empty;
		}

		private static int GetDirectoryNameOffset(ReadOnlySpan<char> path)
		{
			int rootLength = GetRootLength(path);
			int end = path.Length;
			if (end <= rootLength) return -1;

			while (end > rootLength && !IsDirectorySeparator(path[--end])) { }

			// more than one separator in a row, like in "C:\foo\\bar"
			while (end > rootLength && IsDirectorySeparator(path[end - 1])) --end;
			return end;
		}

		/// <summary>The extension of the file name including the period; empty when there is none, null for null.</summary>
		public static string? GetExtension(string? path)
		{
			if (path == null) return null;
			return GetExtension(path.AsSpan()).ToString();
		}

		public static ReadOnlySpan<char> GetExtension(ReadOnlySpan<char> path)
		{
			int length = path.Length;
			for (int i = length - 1; i >= 0; --i)
			{
				char c = path[i];
				if (c == '.')
				{
					// a period at the end is not an extension
					return i != length - 1 ? path.Slice(i, length - i) : ReadOnlySpan<char>.Empty;
				}
				if (IsDirectoryOrVolumeSeparator(c)) break;
			}
			return ReadOnlySpan<char>.Empty;
		}

		/// <summary>What follows the last separator; null for null.</summary>
		public static string? GetFileName(string? path)
		{
			if (path == null) return null;

			ReadOnlySpan<char> result = GetFileName(path.AsSpan());
			return result.Length == path.Length ? path : result.ToString();
		}

		public static ReadOnlySpan<char> GetFileName(ReadOnlySpan<char> path)
		{
			int root = GetRootLength(path);

			int i = path.Length;
			while (i > 0 && !IsDirectorySeparator(path[i - 1])) --i;

			// the root is never part of the name, also when it has no separator ("C:name")
			return path.Slice(i < root ? root : i);
		}

		/// <summary>The file name up to its last period; null for null.</summary>
		public static string? GetFileNameWithoutExtension(string? path)
		{
			if (path == null) return null;

			ReadOnlySpan<char> result = GetFileNameWithoutExtension(path.AsSpan());
			return result.Length == path.Length ? path : result.ToString();
		}

		public static ReadOnlySpan<char> GetFileNameWithoutExtension(ReadOnlySpan<char> path)
		{
			ReadOnlySpan<char> fileName = GetFileName(path);
			int lastPeriod = fileName.LastIndexOf('.');
			return lastPeriod < 0 ? fileName : fileName.Slice(0, lastPeriod);
		}

		/// <summary>
		/// The root of a path ("C:\", "\\server\share", "/"); empty for a path without one, null for null and
		/// for an empty path.
		/// </summary>
		public static string? GetPathRoot(string? path)
		{
			if (path == null || IsEffectivelyEmpty(path.AsSpan())) return null;

			if (!s_driveLetters && !IsHostDriveAbsolute(path.AsSpan()))
				return IsPathRooted(path) ? "/" : string.Empty;

			int rootLength = GetRootLength(path.AsSpan());
			return NormalizeDirectorySeparators(rootLength == path.Length ? path : path.Substring(0, rootLength));
		}

		public static ReadOnlySpan<char> GetPathRoot(ReadOnlySpan<char> path)
		{
			if (IsEffectivelyEmpty(path)) return ReadOnlySpan<char>.Empty;

			if (!s_driveLetters && !IsHostDriveAbsolute(path))
				return IsPathRooted(path) ? "/".AsSpan() : ReadOnlySpan<char>.Empty;
			return path.Slice(0, GetRootLength(path));
		}

		/// <summary>Whether the file name has a period that is followed by something.</summary>
		public static bool HasExtension(string? path)
		{
			return path != null && HasExtension(path.AsSpan());
		}

		public static bool HasExtension(ReadOnlySpan<char> path)
		{
			for (int i = path.Length - 1; i >= 0; --i)
			{
				char c = path[i];
				if (c == '.') return i != path.Length - 1;
				if (IsDirectoryOrVolumeSeparator(c)) break;
			}
			return false;
		}

		/// <summary>Whether the path starts at a root: with a separator or, on Windows, a drive.</summary>
		public static bool IsPathRooted(string? path)
		{
			return path != null && IsPathRooted(path.AsSpan());
		}

		public static bool IsPathRooted(ReadOnlySpan<char> path)
		{
			int length = path.Length;
			// Windows sel_ldr NaCl normalizes cwd to "D:/...". Only that slash form is rooted here so
			// Unix Combine tests that pass "C:\b" as a literal segment still join (not replace).
			if (IsHostDriveAbsolute(path)) return true;
			if (!s_driveLetters) return length >= 1 && path[0] == '/';

			return (length >= 1 && IsDirectorySeparator(path[0])) ||
				(length >= 2 && IsValidDriveChar(path[0]) && path[1] == ':');
		}

		/// <summary>
		/// Whether the path says where it is without the current directory or drive: on Windows "C:\x" and
		/// "\\server\share" do, "\x" and "C:x" do not.
		/// </summary>
		public static bool IsPathFullyQualified(string path)
		{
			if (path == null) throw new ArgumentNullException("path");
			return IsPathFullyQualified(path.AsSpan());
		}

		public static bool IsPathFullyQualified(ReadOnlySpan<char> path)
		{
			// "D:/x" from Windows sel_ldr is fully qualified on NaCl too.
			if (IsHostDriveAbsolute(path)) return true;
			if (!s_driveLetters) return IsPathRooted(path);

			if (path.Length < 2) return false;
			if (IsDirectorySeparator(path[0]))
			{
				// only "\\server" and "\\?\" style paths say where they are
				return path[1] == '?' || IsDirectorySeparator(path[1]);
			}
			return path.Length >= 3 && path[1] == ':' && IsDirectorySeparator(path[2]) && IsValidDriveChar(path[0]);
		}

		public static bool EndsInDirectorySeparator(string? path)
		{
			return !string.IsNullOrEmpty(path) && IsDirectorySeparator(path![path.Length - 1]);
		}

		public static bool EndsInDirectorySeparator(ReadOnlySpan<char> path)
		{
			return path.Length > 0 && IsDirectorySeparator(path[path.Length - 1]);
		}

		/// <summary>The path without one separator at its end, unless the path is a root.</summary>
		public static string TrimEndingDirectorySeparator(string path)
		{
			if (EndsInDirectorySeparator(path) && path.Length != GetRootLength(path.AsSpan())) return path.Substring(0, path.Length - 1);
			return path;
		}

		public static ReadOnlySpan<char> TrimEndingDirectorySeparator(ReadOnlySpan<char> path)
		{
			if (EndsInDirectorySeparator(path) && path.Length != GetRootLength(path)) return path.Slice(0, path.Length - 1);
			return path;
		}

		// ---- putting paths together ----

		/// <summary>
		/// Puts paths together with a separator between them where there is none. A path that is rooted replaces
		/// everything in front of it; empty paths are left out.
		/// </summary>
		public static string Combine(string path1, string path2)
		{
			if (path1 == null) throw new ArgumentNullException("path1");
			if (path2 == null) throw new ArgumentNullException("path2");
			return CombineInternal(path1, path2, null, null);
		}

		public static string Combine(string path1, string path2, string path3)
		{
			if (path1 == null) throw new ArgumentNullException("path1");
			if (path2 == null) throw new ArgumentNullException("path2");
			if (path3 == null) throw new ArgumentNullException("path3");
			return CombineInternal(path1, path2, path3, null);
		}

		public static string Combine(string path1, string path2, string path3, string path4)
		{
			if (path1 == null) throw new ArgumentNullException("path1");
			if (path2 == null) throw new ArgumentNullException("path2");
			if (path3 == null) throw new ArgumentNullException("path3");
			if (path4 == null) throw new ArgumentNullException("path4");
			return CombineInternal(path1, path2, path3, path4);
		}

		public static string Combine(params string[] paths)
		{
			if (paths == null) throw new ArgumentNullException("paths");

			// everything in front of the last rooted path is dropped
			int first = 0;
			for (int i = 0; i != paths.Length; ++i)
			{
				if (paths[i] == null) throw new ArgumentNullException("paths");
				if (paths[i].Length != 0 && IsPathRooted(paths[i])) first = i;
			}

			string result = string.Empty;
			for (int i = first; i < paths.Length; ++i) result = JoinTwo(result, paths[i]);
			return result;
		}

		private static string CombineInternal(string path1, string path2, string? path3, string? path4)
		{
			string result = path1;
			result = path2.Length != 0 && IsPathRooted(path2) ? path2 : JoinTwo(result, path2);
			if (path3 != null) result = path3.Length != 0 && IsPathRooted(path3) ? path3 : JoinTwo(result, path3);
			if (path4 != null) result = path4.Length != 0 && IsPathRooted(path4) ? path4 : JoinTwo(result, path4);
			return result;
		}

		/// <summary>
		/// Puts paths together with a separator between them where there is none. Unlike <see cref="Combine(string, string)"/>
		/// a rooted path does not replace what is in front of it; null and empty paths are left out.
		/// </summary>
		public static string Join(string? path1, string? path2)
		{
			return JoinTwo(path1 ?? string.Empty, path2 ?? string.Empty);
		}

		public static string Join(string? path1, string? path2, string? path3)
		{
			return JoinTwo(JoinTwo(path1 ?? string.Empty, path2 ?? string.Empty), path3 ?? string.Empty);
		}

		public static string Join(string? path1, string? path2, string? path3, string? path4)
		{
			return JoinTwo(JoinTwo(JoinTwo(path1 ?? string.Empty, path2 ?? string.Empty), path3 ?? string.Empty), path4 ?? string.Empty);
		}

		public static string Join(params string?[] paths)
		{
			if (paths == null) throw new ArgumentNullException("paths");

			string result = string.Empty;
			for (int i = 0; i != paths.Length; ++i) result = JoinTwo(result, paths[i] ?? string.Empty);
			return result;
		}

		public static string Join(ReadOnlySpan<char> path1, ReadOnlySpan<char> path2)
		{
			return JoinTwo(path1.ToString(), path2.ToString());
		}

		public static string Join(ReadOnlySpan<char> path1, ReadOnlySpan<char> path2, ReadOnlySpan<char> path3)
		{
			return JoinTwo(JoinTwo(path1.ToString(), path2.ToString()), path3.ToString());
		}

		private static string JoinTwo(string first, string second)
		{
			if (first.Length == 0) return second;
			if (second.Length == 0) return first;

			if (IsDirectorySeparator(first[first.Length - 1]) || IsDirectorySeparator(second[0])) return first + second;
			return first + (s_windows ? "\\" : "/") + second;
		}

		// ---- full paths ----

		/// <summary>
		/// The path from its root, without "." and ".." in it: a relative path continues the current directory.
		/// On Windows every separator becomes '\'.
		/// </summary>
		public static string GetFullPath(string path)
		{
			if (path == null) throw new ArgumentNullException("path");
			if (IsEffectivelyEmpty(path.AsSpan())) throw new ArgumentException("The path is empty.", "path");
			if (path.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.", "path");

			// "\\?\": taken as it is
			if (s_windows && IsExtended(path.AsSpan())) return path;

			if (!IsPathFullyQualified(path))
			{
				string current = FileSystem.CurrentDirectory;
				bool driveAware = s_driveLetters || IsHostDriveAbsolute(current.AsSpan());
				if (driveAware && path.Length >= 1 && IsDirectorySeparator(path[0]))
				{
					// "\x" or "/x": from the root of the current drive
					path = JoinTwo(GetPathRoot(current) ?? string.Empty, path.Substring(1));
				}
				else if (driveAware && path.Length >= 2 && path[1] == ':' && (path.Length == 2 || path[2] != '\\'))
				{
					// "C:x" / "C:/x": from the current directory of the drive (NaCl host uses '/')
					bool sameDrive = current.Length >= 2 && current[1] == ':' && char.ToUpperInvariant(current[0]) == char.ToUpperInvariant(path[0]);
					string driveRoot = path.Substring(0, 2) + DirectorySeparatorChar;
					path = JoinTwo(sameDrive ? current : driveRoot, path.Substring(2));
				}
				else
				{
					path = JoinTwo(current, path);
				}
			}
			return RemoveRelativeSegments(path);
		}

		/// <summary>The path from a base path when it is relative; basePath has to be fully qualified.</summary>
		public static string GetFullPath(string path, string basePath)
		{
			if (path == null) throw new ArgumentNullException("path");
			if (basePath == null) throw new ArgumentNullException("basePath");
			if (!IsPathFullyQualified(basePath)) throw new ArgumentException("Basepath argument is not fully qualified.", "basePath");
			if (path.IndexOf('\0') >= 0 || basePath.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.");

			if (IsPathFullyQualified(path)) return GetFullPath(path);
			if (path.Length == 0) return RemoveRelativeSegments(basePath);

			bool driveAware = s_driveLetters || IsHostDriveAbsolute(basePath.AsSpan());
			if (driveAware && IsDirectorySeparator(path[0])) return RemoveRelativeSegments(JoinTwo(GetPathRoot(basePath) ?? string.Empty, path.Substring(1)));
			if (driveAware && path.Length >= 2 && path[1] == ':' && (path.Length == 2 || path[2] != '\\'))
			{
				bool sameDrive = basePath.Length >= 2 && basePath[1] == ':' && char.ToUpperInvariant(basePath[0]) == char.ToUpperInvariant(path[0]);
				string driveRoot = path.Substring(0, 2) + DirectorySeparatorChar;
				return RemoveRelativeSegments(JoinTwo(sameDrive ? basePath : driveRoot, path.Substring(2)));
			}
			return RemoveRelativeSegments(JoinTwo(basePath, path));
		}

		/// <summary>Whether a file or directory is at the path.</summary>
		public static bool Exists(string? path)
		{
			if (string.IsNullOrEmpty(path) || path!.IndexOf('\0') >= 0) return false;
			return FileSystem.GetInfo(path, out _) == IL2X.Runtime.FileStatus.Ok;
		}

		/// <summary>A rooted path without "." and ".." segments and without runs of separators; ".." at the root stays at the root.</summary>
		private static string RemoveRelativeSegments(string path)
		{
			int rootLength = GetRootLength(path.AsSpan());
			char separator = s_windows ? '\\' : '/';

			char[] result = new char[path.Length + 1];
			int used = 0;
			for (int i = 0; i != rootLength; ++i) result[used++] = IsDirectorySeparator(path[i]) ? separator : path[i];

			// a root like "\\server\share" has no separator at its end
			if (rootLength != 0 && rootLength < path.Length && !IsDirectorySeparator(path[rootLength - 1]) && IsDirectorySeparator(path[rootLength]))
			{
				result[used++] = separator;
			}
			int rootEnd = used;

			int index = rootLength;
			while (index < path.Length)
			{
				// one segment
				while (index < path.Length && IsDirectorySeparator(path[index])) ++index;
				int start = index;
				while (index < path.Length && !IsDirectorySeparator(path[index])) ++index;
				int length = index - start;
				if (length == 0) break;

				if (length == 1 && path[start] == '.') continue;
				if (length == 2 && path[start] == '.' && path[start + 1] == '.')
				{
					// back to the separator in front of the last segment
					if (used > rootEnd)
					{
						--used;
						while (used > rootEnd && result[used - 1] != separator) --used;
						if (used > rootEnd) --used;
					}
					continue;
				}

				if (used > rootEnd || (used != 0 && result[used - 1] != separator)) result[used++] = separator;
				for (int i = 0; i != length; ++i) result[used++] = path[start + i];
			}

			// a separator at the end of the path stays there
			if (path.Length > rootLength && IsDirectorySeparator(path[path.Length - 1]) && used > rootEnd) result[used++] = separator;
			return new string(result, 0, used);
		}

		// ---- the rules of the system ----

		private static bool IsDirectorySeparator(char c) => c == '/' || (s_driveLetters && c == '\\');

		private static bool IsDirectoryOrVolumeSeparator(char c) => c == '/' || (s_driveLetters && (c == '\\' || c == ':'));

		private static bool IsValidDriveChar(char c) => (uint)((c | 0x20) - 'a') <= (uint)('z' - 'a');

		/// <summary>
		/// Absolute host drive path as Windows sel_ldr presents it after '/' normalization ("D:/x").
		/// Backslash forms like "C:\b" stay unrooted on Unix so Path.Combine tests keep joining.
		/// </summary>
		private static bool IsHostDriveAbsolute(ReadOnlySpan<char> path) =>
			path.Length >= 3 && IsValidDriveChar(path[0]) && path[1] == ':' && path[2] == '/';

		/// <summary>Windows ignores a path of nothing but spaces like an empty one.</summary>
		private static bool IsEffectivelyEmpty(ReadOnlySpan<char> path)
		{
			if (path.IsEmpty) return true;
			if (!s_windows) return false;

			for (int i = 0; i != path.Length; ++i)
			{
				if (path[i] != ' ') return false;
			}
			return true;
		}

		/// <summary>"\\?\" and "\??\", which Windows takes as they are.</summary>
		private static bool IsExtended(ReadOnlySpan<char> path)
		{
			return path.Length >= 4 && path[0] == '\\' && (path[1] == '\\' || path[1] == '?') && path[2] == '?' && path[3] == '\\';
		}

		/// <summary>"\\?\" and "\\.\" with either separator.</summary>
		private static bool IsDevice(ReadOnlySpan<char> path)
		{
			return IsExtended(path) ||
				(path.Length >= 4 && IsDirectorySeparator(path[0]) && IsDirectorySeparator(path[1]) && (path[2] == '.' || path[2] == '?') && IsDirectorySeparator(path[3]));
		}

		/// <summary>"\\?\UNC\".</summary>
		private static bool IsDeviceUNC(ReadOnlySpan<char> path)
		{
			return path.Length >= 8 && IsDevice(path) && IsDirectorySeparator(path[7]) && path[4] == 'U' && path[5] == 'N' && path[6] == 'C';
		}

		/// <summary>The number of characters of the root of a path.</summary>
		private static int GetRootLength(ReadOnlySpan<char> path)
		{
			int length = path.Length;
			if (!s_driveLetters)
			{
				if (IsHostDriveAbsolute(path)) return 3;
				return length > 0 && path[0] == '/' ? 1 : 0;
			}

			int i = 0;
			bool deviceSyntax = IsDevice(path);
			bool deviceUnc = deviceSyntax && IsDeviceUNC(path);

			if ((!deviceSyntax || deviceUnc) && length > 0 && IsDirectorySeparator(path[0]))
			{
				if (deviceUnc || (length > 1 && IsDirectorySeparator(path[1])))
				{
					// "\\server\share" or "\\?\UNC\server\share": behind the prefix, up to the second separator
					i = deviceUnc ? 8 : 2;
					int n = 2;
					while (i < length && (!IsDirectorySeparator(path[i]) || --n > 0)) ++i;
				}
				else
				{
					// "\name": the root of the current drive
					i = 1;
				}
			}
			else if (deviceSyntax)
			{
				// "\\.\name\": up to and including the separator behind the name of the device
				i = 4;
				while (i < length && !IsDirectorySeparator(path[i])) ++i;
				if (i < length && i > 4 && IsDirectorySeparator(path[i])) ++i;
			}
			else if (length >= 2 && path[1] == ':' && IsValidDriveChar(path[0]))
			{
				// "C:" or "C:\"
				i = 2;
				if (length > 2 && IsDirectorySeparator(path[2])) ++i;
			}

			return i;
		}

		/// <summary>
		/// Runs of separators become one separator, and on Windows every separator becomes '\'. Two separators at
		/// the start of a Windows path stay: they mean a server or a device.
		/// </summary>
		private static string NormalizeDirectorySeparators(string path)
		{
			if (path.Length == 0) return path;

			bool normalized = true;
			for (int i = 0; i != path.Length; ++i)
			{
				char c = path[i];
				if (!IsDirectorySeparator(c)) continue;

				bool followedBySeparator = i + 1 < path.Length && IsDirectorySeparator(path[i + 1]);
				char preferred = DirectorySeparatorChar;
				if (s_driveLetters ? (c != preferred || (i > 0 && followedBySeparator)) : followedBySeparator)
				{
					normalized = false;
					break;
				}
			}
			if (normalized) return path;

			char[] result = new char[path.Length];
			int used = 0;
			int start = 0;
			if (s_windows && IsDirectorySeparator(path[0]))
			{
				start = 1;
				result[used++] = '\\';
			}

			for (int i = start; i != path.Length; ++i)
			{
				char c = path[i];
				if (IsDirectorySeparator(c))
				{
					if (i + 1 < path.Length && IsDirectorySeparator(path[i + 1])) continue;
					c = DirectorySeparatorChar;
				}
				result[used++] = c;
			}
			return new string(result, 0, used);
		}
	}
}
