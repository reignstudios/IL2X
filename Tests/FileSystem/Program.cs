using System;
using System.Collections.Generic;
using System.IO;

// Directories, the lists of what is in them, and the information about files and directories
// (Directory, DirectoryInfo, FileInfo, Path). Everything happens in a directory of its own below the
// current one; paths are shown from there, with '/' between their parts.
internal static class Program
{
	private const string Root = "il2x_file_system_test";
	private static string s_start = "";

	private static int Main()
	{
		try
		{
			s_start = Directory.GetCurrentDirectory();
			if (Directory.Exists(Root)) Directory.Delete(Root, true);

			Create();
			Lists();
			Patterns();
			Infos();
			Current();
			Paths();
			Errors();
			Remove();
		}
		catch (Exception e)
		{
			Console.WriteLine("FAILED: " + e);
			return 1;
		}
		finally
		{
			try
			{
				Directory.SetCurrentDirectory(s_start);
				if (Directory.Exists(Root)) Directory.Delete(Root, true);
			}
			catch (Exception)
			{
			}
		}

		Console.WriteLine("done");
		return 0;
	}

	/// <summary>A path the way it is shown: without the directory the program started in, with '/'.</summary>
	private static string Show(string? path)
	{
		if (path == null) return "(null)";
		if (path.StartsWith(s_start, StringComparison.Ordinal))
		{
			path = "<start>" + path.Substring(s_start.Length);
		}
		return path.Replace(Path.DirectorySeparatorChar, '/');
	}

	private static string Show(string[] paths)
	{
		Array.Sort(paths, StringComparer.Ordinal);
		string text = paths.Length + ":";
		foreach (string path in paths) text += " " + Show(path);
		return text;
	}

	private static string Names(FileSystemInfo[] infos)
	{
		var names = new string[infos.Length];
		for (int i = 0; i != infos.Length; ++i) names[i] = infos[i].Name + (infos[i] is DirectoryInfo ? "/" : "");
		Array.Sort(names, StringComparer.Ordinal);
		return names.Length + ": " + string.Join(" ", names);
	}

	private static void Write(string path, string text)
	{
		File.WriteAllText(path, text);
	}

	private static void Create()
	{
		Console.WriteLine("-- create");
		Console.WriteLine("exists before: " + Directory.Exists(Root));

		DirectoryInfo created = Directory.CreateDirectory(Root + "/a/b/c");
		Console.WriteLine("created: " + created.Name + " " + created.Exists + " " + Show(created.FullName));
		Console.WriteLine("exists: " + Directory.Exists(Root) + " " + Directory.Exists(Root + "/a") + " " + Directory.Exists(Root + "/a/b/c") + " " + Directory.Exists(Root + "/a/b/c/d"));

		DirectoryInfo again = Directory.CreateDirectory(Root + "/a/b");
		Console.WriteLine("created again: " + again.Name + " " + again.Exists);
		Directory.CreateDirectory(Root + "/empty");
		Directory.CreateDirectory(Root + "/with space/inner");

		Write(Root + "/one.txt", "1");
		Write(Root + "/two.dat", "22");
		Write(Root + "/three", "333");
		Write(Root + "/a/four.txt", "4444");
		Write(Root + "/a/b/five.txt", "55555");
		Write(Root + "/a/b/c/six.text", "666666");
		Write(Root + "/with space/se ven.txt", "7777777");
		// Apostrophes are ASCII: U+2019 (’) makes Windows sel_ldr readdir fail with errno 75 (EOVERFLOW)
		// once such a name exists in the directory, which would break the whole FileSystem suite on NaCl.
		Write(Root + "/t\u00E9st 'q'.txt", "88888888");

		Console.WriteLine("file exists: " + File.Exists(Root + "/one.txt") + " " + File.Exists(Root + "/nothing.txt") + " " + File.Exists(Root + "/a") + " " + File.Exists(Root + "/a/b/five.txt"));
		Console.WriteLine("directory exists for a file: " + Directory.Exists(Root + "/one.txt"));
		Console.WriteLine("with a separator at the end: " + Directory.Exists(Root + "/a/") + " " + File.Exists(Root + "/one.txt/"));
		Console.WriteLine("empty and null: " + Directory.Exists("") + " " + File.Exists("") + " " + Directory.Exists(null) + " " + File.Exists(null));
	}

	private static void Lists()
	{
		Console.WriteLine("-- lists");
		Console.WriteLine("files: " + Show(Directory.GetFiles(Root)).Replace("\u00E9", "(e)"));
		Console.WriteLine("directories: " + Show(Directory.GetDirectories(Root)));
		Console.WriteLine("entries: " + Show(Directory.GetFileSystemEntries(Root)).Replace("\u00E9", "(e)"));
		Console.WriteLine("files of a: " + Show(Directory.GetFiles(Root + "/a")));
		Console.WriteLine("files of a/: " + Show(Directory.GetFiles(Root + "/a/")));
		Console.WriteLine("files of empty: " + Show(Directory.GetFiles(Root + "/empty")));
		Console.WriteLine("directories of empty: " + Show(Directory.GetDirectories(Root + "/empty")));
		Console.WriteLine("all files: " + Show(Directory.GetFiles(Root, "*", SearchOption.AllDirectories)).Replace("\u00E9", "(e)"));
		Console.WriteLine("all directories: " + Show(Directory.GetDirectories(Root, "*", SearchOption.AllDirectories)));
		Console.WriteLine("all entries of a: " + Show(Directory.GetFileSystemEntries(Root + "/a", "*", SearchOption.AllDirectories)));

		string full = Path.GetFullPath(Root + "/a");
		Console.WriteLine("from a full path: " + Show(Directory.GetFiles(full)));

		int count = 0;
		foreach (string file in Directory.EnumerateFiles(Root, "*.txt", SearchOption.AllDirectories)) ++count;
		Console.WriteLine("enumerated: " + count);
		count = 0;
		foreach (string directory in Directory.EnumerateDirectories(Root)) ++count;
		Console.WriteLine("enumerated directories: " + count);
	}

	private static void Patterns()
	{
		Console.WriteLine("-- patterns");
		foreach (string pattern in new string[] { "*", "*.txt", "*.dat", "*.t*", "t*", "?ne.txt", "???.txt", "o*e.txt", "one.txt", "three", "three.*", "*.", "*e*", "*.tx", "nothing*", "*.txt*", "t?o.d?t" })
		{
			Console.WriteLine("'" + pattern + "': " + Show(Directory.GetFiles(Root, pattern)).Replace("\u00E9", "(e)"));
		}
		Console.WriteLine("'*.txt' everywhere: " + Show(Directory.GetFiles(Root, "*.txt", SearchOption.AllDirectories)).Replace("\u00E9", "(e)"));
		Console.WriteLine("'f*' everywhere: " + Show(Directory.GetFiles(Root, "f*", SearchOption.AllDirectories)));
		Console.WriteLine("directories 'a*': " + Show(Directory.GetDirectories(Root, "a*")));
		Console.WriteLine("directories '*p*' everywhere: " + Show(Directory.GetDirectories(Root, "*p*", SearchOption.AllDirectories)));
		Console.WriteLine("directories 'c' everywhere: " + Show(Directory.GetDirectories(Root, "c", SearchOption.AllDirectories)));
		Console.WriteLine("entries '*i*' everywhere: " + Show(Directory.GetFileSystemEntries(Root, "*i*", SearchOption.AllDirectories)));
	}

	private static void Infos()
	{
		Console.WriteLine("-- infos");
		var file = new FileInfo(Root + "/a/b/five.txt");
		Console.WriteLine("file: " + file.Name + " '" + file.Extension + "' " + file.Length + " " + file.Exists + " " + Show(file.FullName));
		Console.WriteLine("  directory name: " + Show(file.DirectoryName) + ", directory: " + file.Directory!.Name + " " + file.Directory.Exists);
		Console.WriteLine("  text: " + Show(file.ToString()));
		Console.WriteLine("  is a directory: " + ((file.Attributes & FileAttributes.Directory) != 0) + ", read only: " + file.IsReadOnly);
		Console.WriteLine("  written just now: " + Recent(file.LastWriteTimeUtc) + " " + Recent(file.LastWriteTime.ToUniversalTime()) + " " + Recent(File.GetLastWriteTimeUtc(file.FullName)));
		Console.WriteLine("  created just now: " + Recent(file.CreationTimeUtc));
		using (StreamReader reader = file.OpenText()) Console.WriteLine("  content: " + reader.ReadToEnd());

		var missing = new FileInfo(Root + "/nothing.bin");
		Console.WriteLine("missing: " + missing.Name + " '" + missing.Extension + "' " + missing.Exists + " " + missing.LastWriteTimeUtc.Year);
		try
		{
			Console.WriteLine("  length: " + missing.Length);
		}
		catch (Exception e)
		{
			Console.WriteLine("  length: " + e.GetType().Name);
		}
		try
		{
			Console.WriteLine("  attributes: " + (int)missing.Attributes);
		}
		catch (Exception e)
		{
			Console.WriteLine("  attributes: " + e.GetType().Name);
		}

		// what is known is kept until Refresh
		using (StreamWriter writer = missing.CreateText()) writer.Write("now here");
		Console.WriteLine("  created: " + missing.Exists);
		missing.Refresh();
		Console.WriteLine("  refreshed: " + missing.Exists + " " + missing.Length);
		missing.Delete();
		missing.Refresh();
		Console.WriteLine("  deleted: " + missing.Exists + " " + File.Exists(missing.FullName));

		var noExtension = new FileInfo(Root + "/three");
		Console.WriteLine("no extension: " + noExtension.Name + " '" + noExtension.Extension + "' " + noExtension.Length);
		var asFile = new FileInfo(Root + "/a");
		Console.WriteLine("a directory as a file: " + asFile.Exists + " " + ((asFile.Attributes & FileAttributes.Directory) != 0));

		var directory = new DirectoryInfo(Root + "/a/b");
		Console.WriteLine("directory: " + directory.Name + " " + directory.Exists + " " + Show(directory.FullName) + " parent " + directory.Parent!.Name + " " + Show(directory.Parent.FullName));
		Console.WriteLine("  is a directory: " + ((directory.Attributes & FileAttributes.Directory) != 0));
		Console.WriteLine("  files: " + Names(directory.GetFiles()));
		Console.WriteLine("  directories: " + Names(directory.GetDirectories()));
		Console.WriteLine("  infos: " + Names(directory.GetFileSystemInfos()));
		Console.WriteLine("  all infos: " + Names(new DirectoryInfo(Root + "/a").GetFileSystemInfos("*", SearchOption.AllDirectories)));
		Console.WriteLine("  files '*.text' everywhere: " + Names(new DirectoryInfo(Root).GetFiles("*.text", SearchOption.AllDirectories)));
		foreach (FileInfo found in directory.GetFiles()) Console.WriteLine("  found: " + found.Name + " " + found.Length + " " + Show(found.FullName) + " " + Show(found.DirectoryName));

		var withSlash = new DirectoryInfo(Root + "/a/b/");
		Console.WriteLine("with a separator at the end: '" + withSlash.Name + "' " + withSlash.Exists + " parent " + withSlash.Parent!.Name);
		var asDirectory = new DirectoryInfo(Root + "/one.txt");
		Console.WriteLine("a file as a directory: " + asDirectory.Exists + " '" + asDirectory.Extension + "'");
		var nowhere = new DirectoryInfo(Root + "/nowhere/deeper");
		Console.WriteLine("missing directory: " + nowhere.Name + " " + nowhere.Exists + " parent " + nowhere.Parent!.Name + " " + nowhere.Parent.Exists);

		DirectoryInfo sub = new DirectoryInfo(Root + "/empty").CreateSubdirectory("x/y");
		Console.WriteLine("subdirectory: " + sub.Name + " " + sub.Exists + " " + Show(sub.FullName));
		nowhere.Create();
		nowhere.Refresh();
		Console.WriteLine("created: " + nowhere.Exists + " " + Directory.Exists(Root + "/nowhere"));

		DirectoryInfo? parent = Directory.GetParent(Root + "/a/b/five.txt");
		Console.WriteLine("parent of a path: " + parent!.Name + " " + Show(parent.FullName));
		Console.WriteLine("parent of the parent: " + Directory.GetParent(parent.FullName)!.Name);

		Console.WriteLine("attributes of a path: " + ((File.GetAttributes(Root + "/a") & FileAttributes.Directory) != 0) + " " + ((File.GetAttributes(Root + "/one.txt") & FileAttributes.Directory) != 0));
	}

	private static bool Recent(DateTime time)
	{
		TimeSpan age = DateTime.UtcNow - time;
		return age.TotalMinutes < 5 && age.TotalMinutes > -5;
	}

	private static void Current()
	{
		Console.WriteLine("-- current directory");
		Console.WriteLine("is the start: " + (Directory.GetCurrentDirectory() == s_start) + " " + (Environment.CurrentDirectory == s_start));
		Directory.SetCurrentDirectory(Root + "/a");
		Console.WriteLine("now: " + Show(Directory.GetCurrentDirectory()));
		Console.WriteLine("relative: " + File.Exists("four.txt") + " " + File.Exists("b/five.txt") + " " + File.Exists("../one.txt") + " " + File.Exists("one.txt"));
		Console.WriteLine("full path: " + Show(Path.GetFullPath("b/../four.txt")) + " " + Show(new FileInfo("four.txt").FullName));
		Console.WriteLine("files of '.': " + Show(Directory.GetFiles(".")) + ", of 'b': " + Show(Directory.GetFiles("b")) + ", of '..': " + Directory.GetFiles("..").Length);
		Environment.CurrentDirectory = "..";
		Console.WriteLine("now: " + Show(Directory.GetCurrentDirectory()));
		Directory.SetCurrentDirectory(s_start);
		Console.WriteLine("back: " + (Directory.GetCurrentDirectory() == s_start));
	}

	private static void Paths()
	{
		Console.WriteLine("-- paths");
		foreach (string path in new string[] { "folder/file.txt", "file.tar.gz", "folder.with.dots/file", "folder/", "/rooted/file.e", ".hidden", "name.", "a/b/c/d.e.f", "", "plain", "a//b.txt", "../up.txt", "sp ace/na me.t x" })
		{
			Console.WriteLine("'" + path + "': name '" + Path.GetFileName(path) + "' extension '" + Path.GetExtension(path) + "' without '" + Path.GetFileNameWithoutExtension(path)
				+ "' directory '" + Show(Path.GetDirectoryName(path)) + "' has extension " + Path.HasExtension(path) + " rooted " + Path.IsPathRooted(path));
		}

		Console.WriteLine("combine: " + Show(Path.Combine("a", "b")) + " " + Show(Path.Combine("a/", "b")) + " " + Show(Path.Combine("a", "/b")) + " " + Show(Path.Combine("", "b")) + " " + Show(Path.Combine("a", "")) + " "
			+ Show(Path.Combine("a", "b", "c")) + " " + Show(Path.Combine("a", "b", "c", "d")) + " " + Show(Path.Combine(new string[] { "a", "b", "c", "d", "e" })) + " " + Show(Path.Combine("a", "..", "b")));
		Console.WriteLine("join: " + Show(Path.Join("a", "b")) + " " + Show(Path.Join("a/", "/b")) + " " + Show(Path.Join("a", "b", "c")) + " " + Show(Path.Join("", "b")));
		Console.WriteLine("change extension: " + Path.ChangeExtension("a/file.txt", ".dat") + " " + Path.ChangeExtension("a/file.txt", "dat") + " " + Path.ChangeExtension("a/file", ".x") + " " + Path.ChangeExtension("a/file.txt", null) + " " + Path.ChangeExtension("a/file.txt", "") + " " + Path.ChangeExtension("a.b/file", "c"));
		Console.WriteLine("ends in a separator: " + Path.EndsInDirectorySeparator("a/") + " " + Path.EndsInDirectorySeparator("a") + " " + Path.EndsInDirectorySeparator("") + ", trimmed: " + Path.TrimEndingDirectorySeparator("a/b/") + " " + Path.TrimEndingDirectorySeparator("a/b") + " " + Path.TrimEndingDirectorySeparator("/"));
		Console.WriteLine("full: " + Show(Path.GetFullPath("x/y/../z/./w.txt")) + " " + Show(Path.GetFullPath("x/")) + " " + Show(Path.GetFullPath(".")) + " " + Show(Path.GetFullPath(Path.Combine(s_start, "p", "..", "q"))));
		Console.WriteLine("full is rooted: " + Path.IsPathRooted(Path.GetFullPath("x")) + " " + Path.IsPathFullyQualified(Path.GetFullPath("x")) + " " + Path.IsPathFullyQualified("x/y"));
		Console.WriteLine("root of relative: '" + Path.GetPathRoot("x/y") + "', root of full is its start: " + s_start.StartsWith(Path.GetPathRoot(s_start)!, StringComparison.Ordinal) + " " + (Path.GetPathRoot(s_start)!.Length > 0));
		Console.WriteLine("exists: " + Path.Exists(Root) + " " + Path.Exists(Root + "/one.txt") + " " + Path.Exists(Root + "/nothing") + " " + Path.Exists(""));
		Console.WriteLine("separators: " + (Path.DirectorySeparatorChar == '/' || Path.DirectorySeparatorChar == '\\') + " " + Path.AltDirectorySeparatorChar);
	}

	private static string Try(Action action)
	{
		try
		{
			action();
			return "fine";
		}
		catch (Exception e)
		{
			return e.GetType().Name;
		}
	}

	private static void Errors()
	{
		Console.WriteLine("-- errors");
		Console.WriteLine("files of a missing directory: " + Try(() => Directory.GetFiles(Root + "/nothing")));
		Console.WriteLine("directories of a missing directory: " + Try(() => Directory.GetDirectories(Root + "/nothing/deeper")));
		Console.WriteLine("files of a file: " + Try(() => Directory.GetFiles(Root + "/one.txt")));
		Console.WriteLine("files of null: " + Try(() => Directory.GetFiles(null!)));
		Console.WriteLine("files of '': " + Try(() => Directory.GetFiles("")));
		Console.WriteLine("pattern null: " + Try(() => Directory.GetFiles(Root, null!)));
		Console.WriteLine("infos of a missing directory: " + Try(() => new DirectoryInfo(Root + "/nothing").GetFiles()));
		Console.WriteLine("delete a directory that is not empty: " + Try(() => Directory.Delete(Root + "/a")));
		Console.WriteLine("delete a missing directory: " + Try(() => Directory.Delete(Root + "/nothing")));
		Console.WriteLine("delete a missing directory and all in it: " + Try(() => Directory.Delete(Root + "/nothing", true)));
		Console.WriteLine("delete a missing file: " + Try(() => File.Delete(Root + "/nothing.txt")));
		Console.WriteLine("delete a file in a missing directory: " + Try(() => File.Delete(Root + "/nothing/file.txt")));
		Console.WriteLine("delete a directory as a file: " + Try(() => File.Delete(Root + "/a")));
		Console.WriteLine("delete a file as a directory: " + Try(() => Directory.Delete(Root + "/one.txt")));
		Console.WriteLine("create a directory where a file is: " + Try(() => Directory.CreateDirectory(Root + "/one.txt")));
		Console.WriteLine("create a directory below a file: " + Try(() => Directory.CreateDirectory(Root + "/one.txt/below")));
		Console.WriteLine("create a directory '': " + Try(() => Directory.CreateDirectory("")));
		Console.WriteLine("open a missing file: " + Try(() => new FileStream(Root + "/nothing.txt", FileMode.Open, FileAccess.Read, FileShare.Read).Dispose()));
		Console.WriteLine("open a file in a missing directory: " + Try(() => new FileStream(Root + "/nothing/file.txt", FileMode.Open, FileAccess.Read, FileShare.Read).Dispose()));
		Console.WriteLine("create a file in a missing directory: " + Try(() => File.WriteAllText(Root + "/nothing/file.txt", "x")));
		Console.WriteLine("open a directory: " + Try(() => new FileStream(Root + "/a", FileMode.Open, FileAccess.Read, FileShare.Read).Dispose()));
		Console.WriteLine("attributes of a missing file: " + Try(() => File.GetAttributes(Root + "/nothing.txt")));
		Console.WriteLine("attributes in a missing directory: " + Try(() => File.GetAttributes(Root + "/nothing/file.txt")));
		Console.WriteLine("current directory that is missing: " + Try(() => Directory.SetCurrentDirectory(Root + "/nothing")));
		Console.WriteLine("file info of '': " + Try(() => new FileInfo("")));
		Console.WriteLine("directory info of null: " + Try(() => new DirectoryInfo(null!)));
		Console.WriteLine("time of a missing file: " + File.GetLastWriteTimeUtc(Root + "/nothing.txt").Year);
		Console.WriteLine("still the start: " + (Directory.GetCurrentDirectory() == s_start));
	}

	private static void Remove()
	{
		Console.WriteLine("-- remove");
		Directory.Delete(Root + "/empty/x/y");
		Console.WriteLine("empty directory: " + Directory.Exists(Root + "/empty/x/y") + " " + Directory.Exists(Root + "/empty/x"));

		var directory = new DirectoryInfo(Root + "/with space");
		Console.WriteLine("not empty: " + Try(() => directory.Delete()));
		directory.Delete(true);
		Console.WriteLine("with all in it: " + Directory.Exists(Root + "/with space") + " " + directory.Exists);
		directory.Refresh();
		Console.WriteLine("refreshed: " + directory.Exists);

		File.Delete(Root + "/one.txt");
		new FileInfo(Root + "/two.dat").Delete();
		Console.WriteLine("files: " + Show(Directory.GetFiles(Root)).Replace("\u00E9", "(e)"));

		Directory.Delete(Root, true);
		Console.WriteLine("all: " + Directory.Exists(Root) + " " + File.Exists(Root + "/a/four.txt"));
	}
}
