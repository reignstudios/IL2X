using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// Information about the running program.
	///
	/// Deviations from .NET:
	/// - There are no switches or data: nothing can set them (no runtime configuration file), so
	///   <see cref="TryGetSwitch"/> finds nothing unless <see cref="SetSwitch"/> was called for the name before.
	/// - <see cref="TargetFrameworkName"/> is null.
	/// </summary>
	public static class AppContext
	{
		private static string? s_baseDirectory;

		// The switches set by the program, a short list: there is no dictionary in the core library yet.
		private static string[]? s_switchNames;
		private static bool[]? s_switchValues;
		private static int s_switchCount;

		/// <summary>
		/// The directory of the executable, with a directory separator at the end like in .NET.
		/// An empty string on a platform that cannot tell where the executable is.
		/// </summary>
		public static unsafe string BaseDirectory
		{
			get
			{
				string? directory = s_baseDirectory;
				if (directory != null) return directory;

				char[] path = new char[1024];
				int length;
				fixed (char* buffer = path)
				{
					length = InteropNative.ExecutablePath(buffer, path.Length);
				}

				// up to and including the last separator; nothing when there is none
				int end = length;
				while (end > 0 && path[end - 1] != '/' && path[end - 1] != '\\') --end;

				directory = new string(path, 0, end);
				s_baseDirectory = directory;
				return directory;
			}
		}

		/// <summary>The name of the framework the program was built for: unknown here.</summary>
		public static string? TargetFrameworkName => null;

		/// <summary>The value of a named setting of the runtime: there are none.</summary>
		public static object? GetData(string name)
		{
			if (name == null) throw new ArgumentNullException("name");
			return null;
		}

		/// <summary>Gets a switch <see cref="SetSwitch"/> has set. False, with isEnabled false, for every other name.</summary>
		public static bool TryGetSwitch(string switchName, out bool isEnabled)
		{
			if (switchName == null) throw new ArgumentNullException("switchName");
			if (switchName.Length == 0) throw new ArgumentException("Empty name is not legal.", "switchName");

			string[]? names = s_switchNames;
			bool[]? values = s_switchValues;
			if (names != null && values != null)
			{
				for (int i = 0; i < s_switchCount; ++i)
				{
					if (names[i] == switchName)
					{
						isEnabled = values[i];
						return true;
					}
				}
			}

			isEnabled = false;
			return false;
		}

		/// <summary>Sets a switch. Not thread safe: switches are meant to be set when the program starts.</summary>
		public static void SetSwitch(string switchName, bool isEnabled)
		{
			if (switchName == null) throw new ArgumentNullException("switchName");
			if (switchName.Length == 0) throw new ArgumentException("Empty name is not legal.", "switchName");

			string[] names = s_switchNames ??= new string[4];
			bool[] values = s_switchValues ??= new bool[4];

			for (int i = 0; i < s_switchCount; ++i)
			{
				if (names[i] == switchName)
				{
					values[i] = isEnabled;
					return;
				}
			}

			if (s_switchCount == names.Length)
			{
				Array.Resize(ref names, names.Length * 2);
				Array.Resize(ref values, values.Length * 2);
				s_switchNames = names;
				s_switchValues = values;
			}

			names[s_switchCount] = switchName;
			values[s_switchCount] = isEnabled;
			++s_switchCount;
		}
	}
}
