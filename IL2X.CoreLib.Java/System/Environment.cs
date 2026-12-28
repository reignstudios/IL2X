using IL2X.Java.Lang;

namespace System
{
	public static class Environment
	{
		/// <summary>What ends a line on the system the program runs on: the line separator of the JVM.</summary>
		public static string NewLine { get; } = JavaSystem.LineSeparator();

		public static void Exit(int exitCode) => JavaSystem.Exit(exitCode);

		/// <summary>The number of the thread that runs. A program of this target has one thread so far.</summary>
		public static int CurrentManagedThreadId => System.Threading.Thread.CurrentThread.ManagedThreadId;

		/// <summary>
		/// The directory relative paths start from: the one the JVM was started in, until the program sets
		/// another. Java itself cannot change it, so the core library keeps it.
		/// </summary>
		public static string CurrentDirectory
		{
			get => System.IO.FileSystem.CurrentDirectory;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				System.IO.FileSystem.CurrentDirectory = value;
			}
		}

		public static int TickCount => (int)(JavaSystem.NanoTime() / 1000000);

		// Read by the main of the jar when Main returns nothing, in a program that sets it.
		private static int s_exitCode;

		/// <summary>
		/// What the program returns to the operating system when Main returns nothing; 0 unless the program
		/// set it. A Main that returns a number returns that number, whatever this is.
		/// </summary>
		public static int ExitCode
		{
			get => s_exitCode;
			set => s_exitCode = value;
		}

		/// <summary>
		/// In a program that starts itself always false: it ends without a phase in which it is being shut
		/// down. In a library (--output-type library) whether the host has asked the program to end
		/// (IL2X_Shutdown of the class IL2X.Main): the request stays, and Main is what ends the program.
		/// </summary>
		public static bool HasShutdownStarted => IL2X.Runtime.RuntimeNative.IsLibrary && IL2X.Runtime.LibraryShutdown.s_requested;

		/// <summary>The number of processors the JVM can use.</summary>
		public static int ProcessorCount => JavaRuntime.Current().AvailableProcessors();

		/// <summary>The operating system the JVM runs on and its version, from the properties os.name and os.version.</summary>
		public static OperatingSystem OSVersion => OperatingSystem.Current;

		/// <summary>The version of .NET whose libraries the core library follows: there is no runtime with a version of its own.</summary>
		public static Version Version => new Version(10, 0, 0);

		/// <summary>True: a native integer has 64 bits on this target, whatever the JVM is.</summary>
		public static bool Is64BitProcess => true;

		public static bool Is64BitOperatingSystem => true;

		/// <summary>The value of an environment variable of the process, or null when there is no such variable.</summary>
		public static string? GetEnvironmentVariable(string variable)
		{
			if (variable == null) throw new ArgumentNullException("variable");
			if (variable.Length == 0 || variable.IndexOf('\0') >= 0 || variable.IndexOf('=') >= 0) return null;
			return JavaProperties.Variable(variable);
		}

		/// <summary>
		/// What the program was started with: element 0 is the program, the arguments Main gets come after it.
		/// A new array every time, like .NET. Element 0 is the class path of the JVM: the jar as it was named
		/// to <c>java -jar</c>.
		/// </summary>
		public static string[] GetCommandLineArgs() => IL2X.Runtime.Startup.GetCommandLineArgs();
		public static long TickCount64 => JavaSystem.NanoTime() / 1000000;

		/// <summary>
		/// The number of the process. Java has a call for it only since Java 9, so it is read from the name
		/// the JVM gives itself, which begins with the number on every JVM this was tried on; 0 where it does not.
		/// </summary>
		public static int ProcessId
		{
			get
			{
				string name = JavaProperties.MachineName(JavaProperties.Machine());
				int id = 0;
				for (int i = 0; i != name.Length && char.IsAsciiDigit(name[i]); ++i) id = id * 10 + (name[i] - '0');
				return id;
			}
		}

		// ---- special folders ----

		/// <summary>The folders the system has a place for. The numbers are those Windows knows them by.</summary>
		public enum SpecialFolder
		{
			ApplicationData = 26,
			CommonApplicationData = 35,
			LocalApplicationData = 28,
			Cookies = 33,
			Desktop = 0,
			Favorites = 6,
			History = 34,
			InternetCache = 32,
			Programs = 2,
			MyComputer = 17,
			MyMusic = 13,
			MyPictures = 39,
			MyVideos = 14,
			Recent = 8,
			SendTo = 9,
			StartMenu = 11,
			Startup = 7,
			System = 37,
			Templates = 21,
			DesktopDirectory = 16,
			Personal = 5,
			MyDocuments = 5,
			ProgramFiles = 38,
			CommonProgramFiles = 43,
			AdminTools = 48,
			CDBurning = 59,
			CommonAdminTools = 47,
			CommonDocuments = 46,
			CommonMusic = 53,
			CommonOemLinks = 58,
			CommonPictures = 54,
			CommonStartMenu = 22,
			CommonPrograms = 23,
			CommonStartup = 24,
			CommonDesktopDirectory = 25,
			CommonTemplates = 45,
			CommonVideos = 55,
			Fonts = 20,
			NetworkShortcuts = 19,
			PrinterShortcuts = 27,
			UserProfile = 40,
			CommonProgramFilesX86 = 44,
			ProgramFilesX86 = 42,
			Resources = 56,
			LocalizedResources = 57,
			SystemX86 = 41,
			Windows = 36
		}

		/// <summary>What <see cref="GetFolderPath(SpecialFolder, SpecialFolderOption)"/> does about a folder that does not exist.</summary>
		public enum SpecialFolderOption
		{
			/// <summary>The result is "".</summary>
			None = 0,

			/// <summary>The folder is created.</summary>
			Create = 0x8000,

			/// <summary>The path is returned without a look at the disk.</summary>
			DoNotVerify = 0x4000
		}

		/// <summary>The path of a special folder; "" when the system has no such folder or the folder does not exist.</summary>
		public static string GetFolderPath(SpecialFolder folder) => GetFolderPath(folder, SpecialFolderOption.None);

		/// <summary>
		/// The path of a special folder; "" when the system has no such folder.
		///
		/// Java has no call for these folders, so they are put together of what the environment says. On
		/// Windows: the variables of the system (USERPROFILE, APPDATA, LOCALAPPDATA, ProgramData,
		/// ProgramFiles, SystemRoot, PUBLIC) and the names the folders have below them. On every other system
		/// the folders of the XDG rules, like in .NET: the home directory is the environment variable HOME,
		/// and the folders of the user are XDG_CONFIG_HOME, XDG_DATA_HOME, XDG_DESKTOP_DIR and the others, or
		/// their usual names in the home directory.
		///
		/// Deviations from .NET: on Windows a folder the user has moved (documents kept in a cloud folder) is
		/// still looked for at its usual place, and the folders that are no directories are "". Outside
		/// Windows the file user-dirs.dirs and the user database are not read, and macOS has the same folders
		/// as Linux and not those of its Library directory.
		/// </summary>
		public static string GetFolderPath(SpecialFolder folder, SpecialFolderOption option)
		{
			if (!IsSpecialFolder((int)folder)) throw new ArgumentOutOfRangeException("folder", "Illegal enum value: " + ((int)folder).ToString() + ".");
			if (option != SpecialFolderOption.None && option != SpecialFolderOption.Create && option != SpecialFolderOption.DoNotVerify)
			{
				throw new ArgumentOutOfRangeException("option", "Illegal enum value: " + ((int)option).ToString() + ".");
			}

			string path = System.IO.Path.DirectorySeparatorChar == '\\' ? WindowsFolderPath(folder) : XdgFolderPath(folder);
			if (path.Length == 0) return path;

			if (option == SpecialFolderOption.None)
			{
				if (!System.IO.Directory.Exists(path)) return "";
			}
			else if (option == SpecialFolderOption.Create)
			{
				System.IO.Directory.CreateDirectory(path);
			}
			return path;
		}

		// a folder below the one a variable of Windows names; "" without the variable
		private static string Below(string variable, string? name = null)
		{
			string? root = GetEnvironmentVariable(variable);
			if (string.IsNullOrEmpty(root)) return "";
			return name == null ? root! : System.IO.Path.Combine(root!, name);
		}

		private static string WindowsFolderPath(SpecialFolder folder)
		{
			const string menu = "Microsoft\\Windows\\Start Menu";
			switch (folder)
			{
				case SpecialFolder.UserProfile: return Below("USERPROFILE");
				case SpecialFolder.Desktop:
				case SpecialFolder.DesktopDirectory: return Below("USERPROFILE", "Desktop");
				case SpecialFolder.MyDocuments: return Below("USERPROFILE", "Documents");
				case SpecialFolder.MyMusic: return Below("USERPROFILE", "Music");
				case SpecialFolder.MyVideos: return Below("USERPROFILE", "Videos");
				case SpecialFolder.MyPictures: return Below("USERPROFILE", "Pictures");
				case SpecialFolder.Favorites: return Below("USERPROFILE", "Favorites");
				case SpecialFolder.ApplicationData: return Below("APPDATA");
				case SpecialFolder.LocalApplicationData: return Below("LOCALAPPDATA");
				case SpecialFolder.CommonApplicationData: return Below("ProgramData");
				case SpecialFolder.StartMenu: return Below("APPDATA", menu);
				case SpecialFolder.Programs: return Below("APPDATA", menu + "\\Programs");
				case SpecialFolder.Startup: return Below("APPDATA", menu + "\\Programs\\Startup");
				case SpecialFolder.Recent: return Below("APPDATA", "Microsoft\\Windows\\Recent");
				case SpecialFolder.SendTo: return Below("APPDATA", "Microsoft\\Windows\\SendTo");
				case SpecialFolder.Templates: return Below("APPDATA", "Microsoft\\Windows\\Templates");
				case SpecialFolder.NetworkShortcuts: return Below("APPDATA", "Microsoft\\Windows\\Network Shortcuts");
				case SpecialFolder.PrinterShortcuts: return Below("APPDATA", "Microsoft\\Windows\\Printer Shortcuts");
				case SpecialFolder.AdminTools: return Below("APPDATA", menu + "\\Programs\\Administrative Tools");
				case SpecialFolder.InternetCache: return Below("LOCALAPPDATA", "Microsoft\\Windows\\INetCache");
				case SpecialFolder.Cookies: return Below("LOCALAPPDATA", "Microsoft\\Windows\\INetCookies");
				case SpecialFolder.History: return Below("LOCALAPPDATA", "Microsoft\\Windows\\History");
				case SpecialFolder.CDBurning: return Below("LOCALAPPDATA", "Microsoft\\Windows\\Burn\\Burn");
				case SpecialFolder.CommonStartMenu: return Below("ProgramData", menu);
				case SpecialFolder.CommonPrograms: return Below("ProgramData", menu + "\\Programs");
				case SpecialFolder.CommonStartup: return Below("ProgramData", menu + "\\Programs\\Startup");
				case SpecialFolder.CommonAdminTools: return Below("ProgramData", menu + "\\Programs\\Administrative Tools");
				case SpecialFolder.CommonTemplates: return Below("ProgramData", "Microsoft\\Windows\\Templates");
				case SpecialFolder.CommonDesktopDirectory: return Below("PUBLIC", "Desktop");
				case SpecialFolder.CommonDocuments: return Below("PUBLIC", "Documents");
				case SpecialFolder.CommonMusic: return Below("PUBLIC", "Music");
				case SpecialFolder.CommonPictures: return Below("PUBLIC", "Pictures");
				case SpecialFolder.CommonVideos: return Below("PUBLIC", "Videos");
				case SpecialFolder.Windows: return Below("SystemRoot");
				case SpecialFolder.System: return Below("SystemRoot", "System32");
				case SpecialFolder.SystemX86: return Below("SystemRoot", "SysWOW64");
				case SpecialFolder.Fonts: return Below("SystemRoot", "Fonts");
				case SpecialFolder.Resources: return Below("SystemRoot", "Resources");
				case SpecialFolder.ProgramFiles: return Below("ProgramFiles");
				case SpecialFolder.ProgramFilesX86: return Below("ProgramFiles(x86)");
				case SpecialFolder.CommonProgramFiles: return Below("CommonProgramFiles");
				case SpecialFolder.CommonProgramFilesX86: return Below("CommonProgramFiles(x86)");
			}
			return "";
		}

		private static bool IsSpecialFolder(int folder)
		{
			if (folder < 0 || folder > 59) return false;
			switch (folder)
			{
				case 1: case 3: case 4: case 10: case 12: case 15: case 18:
				case 29: case 30: case 31: case 49: case 50: case 51: case 52:
					return false;
			}
			return true;
		}

		private static string XdgFolderPath(SpecialFolder folder)
		{
			if (folder == SpecialFolder.CommonApplicationData) return "/usr/share";
			if (folder == SpecialFolder.CommonTemplates) return "/usr/share/templates";

			string? home = GetEnvironmentVariable("HOME");
			if (string.IsNullOrEmpty(home)) home = "/";

			switch (folder)
			{
				case SpecialFolder.UserProfile: return home;
				case SpecialFolder.Templates: return XdgUserFolder(home, "XDG_TEMPLATES_DIR", "Templates");
				case SpecialFolder.Desktop:
				case SpecialFolder.DesktopDirectory: return XdgUserFolder(home, "XDG_DESKTOP_DIR", "Desktop");
				case SpecialFolder.MyDocuments: return XdgUserFolder(home, "XDG_DOCUMENTS_DIR", "Documents");
				case SpecialFolder.MyMusic: return XdgUserFolder(home, "XDG_MUSIC_DIR", "Music");
				case SpecialFolder.MyVideos: return XdgUserFolder(home, "XDG_VIDEOS_DIR", "Videos");
				case SpecialFolder.MyPictures: return XdgUserFolder(home, "XDG_PICTURES_DIR", "Pictures");
				case SpecialFolder.Fonts: return System.IO.Path.Combine(home, ".fonts");
				case SpecialFolder.ApplicationData: return XdgUserFolder(home, "XDG_CONFIG_HOME", ".config");
				case SpecialFolder.LocalApplicationData: return XdgUserFolder(home, "XDG_DATA_HOME", System.IO.Path.Combine(".local", "share"));
			}
			return "";
		}

		// the variable when it holds an absolute path, else the usual name in the home directory
		private static string XdgUserFolder(string home, string variable, string usual)
		{
			string? path = GetEnvironmentVariable(variable);
			return path != null && path.Length != 0 && path[0] == '/' ? path : System.IO.Path.Combine(home, usual);
		}
	}
}
