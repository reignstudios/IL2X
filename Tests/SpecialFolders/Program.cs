using System;
using System.IO;

// Environment.GetFolderPath: where the system keeps the folders of the user and its own.
//
// The paths differ from machine to machine, so the test prints what must hold on each of them: a folder is
// where the environment variable of the system says, it exists, two names mean the same folder.
//
// ExpectedOutput.txt is what the same program prints when it runs on .NET. The hosted targets have no such
// folders; ExpectedOutput.hosted.txt is the first part of it and the line that says so.

internal static class Program
{
	private static bool Same(string path, string variable)
	{
		string? value = Environment.GetEnvironmentVariable(variable);
		return path.Length != 0 && value != null && string.Equals(path.TrimEnd('\\', '/'), value.TrimEnd('\\', '/'), StringComparison.OrdinalIgnoreCase);
	}

	private static void Values()
	{
		Console.WriteLine("-- the values");

		var folders = new (string Name, Environment.SpecialFolder Folder)[]
		{
			("Desktop", Environment.SpecialFolder.Desktop),
			("Programs", Environment.SpecialFolder.Programs),
			("Personal", Environment.SpecialFolder.Personal),
			("MyDocuments", Environment.SpecialFolder.MyDocuments),
			("Favorites", Environment.SpecialFolder.Favorites),
			("Startup", Environment.SpecialFolder.Startup),
			("Recent", Environment.SpecialFolder.Recent),
			("SendTo", Environment.SpecialFolder.SendTo),
			("StartMenu", Environment.SpecialFolder.StartMenu),
			("MyMusic", Environment.SpecialFolder.MyMusic),
			("MyVideos", Environment.SpecialFolder.MyVideos),
			("DesktopDirectory", Environment.SpecialFolder.DesktopDirectory),
			("MyComputer", Environment.SpecialFolder.MyComputer),
			("NetworkShortcuts", Environment.SpecialFolder.NetworkShortcuts),
			("Fonts", Environment.SpecialFolder.Fonts),
			("Templates", Environment.SpecialFolder.Templates),
			("CommonStartMenu", Environment.SpecialFolder.CommonStartMenu),
			("CommonPrograms", Environment.SpecialFolder.CommonPrograms),
			("CommonStartup", Environment.SpecialFolder.CommonStartup),
			("CommonDesktopDirectory", Environment.SpecialFolder.CommonDesktopDirectory),
			("ApplicationData", Environment.SpecialFolder.ApplicationData),
			("PrinterShortcuts", Environment.SpecialFolder.PrinterShortcuts),
			("LocalApplicationData", Environment.SpecialFolder.LocalApplicationData),
			("InternetCache", Environment.SpecialFolder.InternetCache),
			("Cookies", Environment.SpecialFolder.Cookies),
			("History", Environment.SpecialFolder.History),
			("CommonApplicationData", Environment.SpecialFolder.CommonApplicationData),
			("Windows", Environment.SpecialFolder.Windows),
			("System", Environment.SpecialFolder.System),
			("ProgramFiles", Environment.SpecialFolder.ProgramFiles),
			("MyPictures", Environment.SpecialFolder.MyPictures),
			("UserProfile", Environment.SpecialFolder.UserProfile),
			("SystemX86", Environment.SpecialFolder.SystemX86),
			("ProgramFilesX86", Environment.SpecialFolder.ProgramFilesX86),
			("CommonProgramFiles", Environment.SpecialFolder.CommonProgramFiles),
			("CommonProgramFilesX86", Environment.SpecialFolder.CommonProgramFilesX86),
			("CommonTemplates", Environment.SpecialFolder.CommonTemplates),
			("CommonDocuments", Environment.SpecialFolder.CommonDocuments),
			("CommonAdminTools", Environment.SpecialFolder.CommonAdminTools),
			("AdminTools", Environment.SpecialFolder.AdminTools),
			("CommonMusic", Environment.SpecialFolder.CommonMusic),
			("CommonPictures", Environment.SpecialFolder.CommonPictures),
			("CommonVideos", Environment.SpecialFolder.CommonVideos),
			("Resources", Environment.SpecialFolder.Resources),
			("LocalizedResources", Environment.SpecialFolder.LocalizedResources),
			("CommonOemLinks", Environment.SpecialFolder.CommonOemLinks),
			("CDBurning", Environment.SpecialFolder.CDBurning),
		};

		string line = "";
		foreach (var (name, folder) in folders)
		{
			string part = name + "=" + (int)folder;
			if (line.Length + part.Length > 100)
			{
				Console.WriteLine(line);
				line = "";
			}
			line += (line.Length != 0 ? " " : "") + part;
		}
		Console.WriteLine(line);

		Console.WriteLine((int)Environment.SpecialFolderOption.None + " " + (int)Environment.SpecialFolderOption.Create + " " + (int)Environment.SpecialFolderOption.DoNotVerify);
		Console.WriteLine(Environment.SpecialFolder.LocalApplicationData + " " + Environment.SpecialFolderOption.DoNotVerify);

		// every one can be asked for, whatever the system says
		int asked = 0;
		foreach (var (_, folder) in folders)
		{
			if (Environment.GetFolderPath(folder) != null && Environment.GetFolderPath(folder, Environment.SpecialFolderOption.DoNotVerify) != null) asked++;
		}
		Console.WriteLine("asked: " + asked);

		foreach (int wrong in new[] { -1, 1, 3, 4, 10, 12, 15, 18, 29, 30, 31, 49, 52, 60, 0x8000 })
		{
			try
			{
				Environment.GetFolderPath((Environment.SpecialFolder)wrong);
				Console.WriteLine(wrong + ": a folder");
			}
			catch (ArgumentOutOfRangeException exception)
			{
				Console.WriteLine(wrong + ": " + exception.GetType().Name + " " + exception.ParamName);
			}
		}

		try
		{
			Environment.GetFolderPath(Environment.SpecialFolder.Desktop, (Environment.SpecialFolderOption)1);
		}
		catch (ArgumentOutOfRangeException exception)
		{
			Console.WriteLine("option: " + exception.GetType().Name + " " + exception.ParamName);
		}
	}

	private static void Folders()
	{
		Console.WriteLine("-- the folders");

		// a browser has no folders; Native Client counts as Linux, without a user and so without a home directory
		bool windows = OperatingSystem.IsWindows();
		string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
		if (profile.Length == 0 || Environment.GetEnvironmentVariable(windows ? "USERPROFILE" : "HOME") == null)
		{
			Console.WriteLine("no folders of a user here");
			return;
		}

		Console.WriteLine("profile: " + Same(profile, windows ? "USERPROFILE" : "HOME") + " " + Directory.Exists(profile) + " " + Path.IsPathRooted(profile));

		string data = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.DoNotVerify);
		string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify);
		Console.WriteLine("data: " + Path.IsPathRooted(data) + " " + Path.IsPathRooted(local) + " " + (data != local));

		string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop, Environment.SpecialFolderOption.DoNotVerify);
		Console.WriteLine("desktop: " + (desktop.Length != 0) + " " + (desktop == Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolderOption.DoNotVerify)));

		Console.WriteLine("documents: " + (Environment.GetFolderPath(Environment.SpecialFolder.Personal, Environment.SpecialFolderOption.DoNotVerify) ==
			Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments, Environment.SpecialFolderOption.DoNotVerify)));

		// not a folder of the file system
		Console.WriteLine("computer: [" + Environment.GetFolderPath(Environment.SpecialFolder.MyComputer) + "]");

		// what exists is the same with and without a look at the disk
		string verified = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.None);
		Console.WriteLine("verified: " + (verified == Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.DoNotVerify)) + " " +
			(verified == Environment.GetFolderPath(Environment.SpecialFolder.UserProfile, Environment.SpecialFolderOption.Create)));

		// the folders of the system: Windows names them in its environment, the others have fixed places
		string system = Environment.GetFolderPath(Environment.SpecialFolder.System);
		string windowsFolder = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
		string common = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData, Environment.SpecialFolderOption.DoNotVerify);
		if (windows)
		{
			Console.WriteLine("system: " + Same(windowsFolder, "windir") + " " + system.StartsWith(windowsFolder, StringComparison.OrdinalIgnoreCase) + " " +
				Directory.Exists(system) + " " + (Path.GetPathRoot(system) == Path.GetPathRoot(windowsFolder)));
			Console.WriteLine("common: " + Same(common, "ProgramData") + " " + Same(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ProgramFiles") + " " +
				Same(data, "APPDATA") + " " + Same(local, "LOCALAPPDATA"));
		}
		else
		{
			Console.WriteLine("system: " + (windowsFolder.Length == 0) + " " + (common == "/usr/share") + " " + Directory.Exists("/") + " " + (Path.GetPathRoot(profile) == "/"));
			Console.WriteLine("common: " + (Environment.GetFolderPath(Environment.SpecialFolder.CommonTemplates, Environment.SpecialFolderOption.DoNotVerify) == "/usr/share/templates") + " " +
				(Environment.GetFolderPath(Environment.SpecialFolder.Fonts, Environment.SpecialFolderOption.DoNotVerify) == Path.Combine(profile, ".fonts")) + " " +
				data.StartsWith("/") + " " + local.StartsWith("/"));
		}

		// what Avalonia's file dialog does to find the drive to start on
		Console.WriteLine("root: " + (Path.GetPathRoot(windows ? system : profile)!.Length == (windows ? 3 : 1)));
	}

	private static void Main()
	{
		Values();
		Folders();
	}
}
