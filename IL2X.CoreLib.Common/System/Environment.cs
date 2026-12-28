using System.Threading;
using IL2X.Runtime;

namespace System
{
	public static class Environment
	{
		/// <summary>
		/// The number of the running thread: 1 for the main thread.
		/// The C# compiler reads it in the code it generates for iterators.
		/// </summary>
		public static int CurrentManagedThreadId => Thread.CurrentThread.ManagedThreadId;

		// Read by the generated entry point when Main returns nothing, in a program that sets it.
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
		/// Whether the program has been asked to end. In a program that is built as a library it is true from
		/// the moment its host application calls IL2X_Shutdown: the program then finishes its work and returns
		/// from Main. Nothing else follows from the request, so a program that does not look is not ended.
		/// In a program that starts itself it is always false: such a program ends without a phase in which
		/// it is being shut down.
		/// </summary>
		public static bool HasShutdownStarted => RuntimeNative.IsLibrary && RuntimeNative.ShutdownRequested();

		/// <summary>The number of processors the program can use; 1 on platforms that cannot tell.</summary>
		public static int ProcessorCount => RuntimeNative.EnvironmentProcessorCount();

		/// <summary>
		/// The number the system gave the process of the program. In the browser and in Native Client, where
		/// there are no processes, it is 42, as in .NET in the browser.
		/// </summary>
		public static int ProcessId => RuntimeNative.ProcessId();

		/// <summary>The operating system the program runs on and its version (the release of the kernel outside Windows).</summary>
		public static OperatingSystem OSVersion => OperatingSystem.Current;

		/// <summary>
		/// The version of the runtime.
		/// Deviation from .NET: there is no runtime with a version of its own; it is the version of .NET whose
		/// libraries the core library follows.
		/// </summary>
		public static Version Version => new Version(10, 0, 0);

		/// <summary>Whether the program is a 64-bit one.</summary>
		public static bool Is64BitProcess => IntPtr.Size == 8;

		/// <summary>
		/// Whether the operating system is a 64-bit one.
		/// Deviation from .NET: the same as <see cref="Is64BitProcess"/>, so a 32-bit program says false on a 64-bit system.
		/// </summary>
		public static bool Is64BitOperatingSystem => IntPtr.Size == 8;

		/// <summary>
		/// The value of an environment variable of the process, or null when there is no such variable.
		/// Deviation from .NET: a variable that is set to nothing gives "" on every system.
		/// </summary>
		public static unsafe string? GetEnvironmentVariable(string variable)
		{
			if (variable == null) throw new ArgumentNullException("variable");
			if (variable.Length == 0 || variable.IndexOf('\0') >= 0 || variable.IndexOf('=') >= 0) return null;

			fixed (char* name = &variable.GetRawStringData())
			{
				char* buffer = stackalloc char[256];
				int length = RuntimeNative.EnvironmentGetVariable(name, variable.Length, buffer, 256);
				if (length < 0) return null;
				if (length <= 256) return new string(buffer, 0, length);

				// the value can change between the two calls: ask until it fits
				while (true)
				{
					char[] larger = new char[length];
					fixed (char* chars = larger)
					{
						int again = RuntimeNative.EnvironmentGetVariable(name, variable.Length, chars, larger.Length);
						if (again < 0) return null;
						if (again <= larger.Length) return new string(chars, 0, again);
						length = again;
					}
				}
			}
		}

		/// <summary>
		/// What the program was started with: element 0 is the program, the arguments Main gets come after it.
		/// A new array every time, like .NET.
		///
		/// Element 0 is the program as the system names it to the entry point of C: on Windows the way it was
		/// written on the command line (a full path when the program that started it gave one), under Node the
		/// path of the .js file of the program, under sel_ldr the .nexe file as it was given.
		/// Deviation from .NET: started with 'dotnet App.dll', .NET gives the path of App.dll.
		/// </summary>
		public static string[] GetCommandLineArgs() => Startup.GetCommandLineArgs();

		/// <summary>The end of a line on the system the program runs on: "\r\n" on Windows and "\n" everywhere else, like .NET.</summary>
		public static string NewLine => InteropNative.OSPlatform() == OSInfoPlatform.Windows ? "\r\n" : "\n";

		/// <summary>The directory relative paths start from. Deviation from .NET: only known on Windows and POSIX systems.</summary>
		public static string CurrentDirectory
		{
			get => System.IO.FileSystem.CurrentDirectory;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				System.IO.FileSystem.CurrentDirectory = value;
			}
		}

		/// <summary>Milliseconds on a clock that only moves forward. Deviation from .NET: counted from an arbitrary point, not from the start of the system.</summary>
		public static long TickCount64 => RuntimeNative.TimeTicks() / RuntimeNative.TimeTicksPerSecond() * 1000 + RuntimeNative.TimeTicks() % RuntimeNative.TimeTicksPerSecond() * 1000 / RuntimeNative.TimeTicksPerSecond();

		public static int TickCount => (int)TickCount64;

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
		/// On Windows the system is asked (SHGetFolderPath). On Linux, macOS and FreeBSD the folders are those
		/// of the XDG rules, like in .NET: the home directory is the environment variable HOME, and the
		/// folders of the user are XDG_CONFIG_HOME, XDG_DATA_HOME, XDG_DESKTOP_DIR and the others, or their
		/// usual names in the home directory. Everywhere else, and so on the hosted targets, the result is "".
		///
		/// Deviations from .NET: outside Windows the file user-dirs.dirs and the user database are not read,
		/// and macOS has the same folders as Linux and not those of its Library directory.
		/// </summary>
		public static unsafe string GetFolderPath(SpecialFolder folder, SpecialFolderOption option)
		{
			if (!IsSpecialFolder((int)folder)) throw new ArgumentOutOfRangeException("folder", "Illegal enum value: " + ((int)folder).ToString() + ".");
			if (option != SpecialFolderOption.None && option != SpecialFolderOption.Create && option != SpecialFolderOption.DoNotVerify)
			{
				throw new ArgumentOutOfRangeException("option", "Illegal enum value: " + ((int)option).ToString() + ".");
			}

			int platform = InteropNative.OSPlatform();
			if (platform == OSInfoPlatform.Windows)
			{
				char* buffer = stackalloc char[260];
				int length = RuntimeNative.FolderPath((int)folder, (int)option, buffer);
				return length > 0 ? new string(buffer, 0, length) : "";
			}

			if (platform != OSInfoPlatform.Linux && platform != OSInfoPlatform.OSX && platform != OSInfoPlatform.FreeBSD) return "";

			string path = XdgFolderPath(folder);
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
