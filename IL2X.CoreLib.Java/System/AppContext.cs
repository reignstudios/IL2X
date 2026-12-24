using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// Information about the running program.
	///
	/// Deviations from .NET:
	/// - There are no switches or data: nothing can set them (no runtime configuration file), so
	///   <see cref="TryGetSwitch"/> finds nothing unless <see cref="SetSwitch"/> was called for the name before,
	///   and <see cref="GetData"/> nothing unless <see cref="SetData"/> was.
	/// - <see cref="TargetFrameworkName"/> is null.
	/// </summary>
	public static class AppContext
	{
		private static string? s_baseDirectory;

		// The switches set by the program, a short list: there is no dictionary in the core library yet.
		private static string[]? s_switchNames;
		private static bool[]? s_switchValues;
		private static int s_switchCount;

		private static string[]? s_dataNames;
		private static object?[]? s_dataValues;
		private static int s_dataCount;

		/// <summary>
		/// The directory of the jar, with a directory separator at the end like in .NET: the JVM names the
		/// jar it was started with (java -jar) as its class path. An empty string when it names none.
		/// </summary>
		public static string BaseDirectory
		{
			get
			{
				string? directory = s_baseDirectory;
				if (directory != null) return directory;

				string path = IL2X.Java.Lang.JavaProperties.Get("java.class.path") ?? string.Empty;
				if (path.Length != 0) path = System.IO.Path.GetFullPath(path);

				// up to and including the last separator; nothing when there is none
				int end = path.Length;
				while (end > 0 && path[end - 1] != '/' && path[end - 1] != '\\') --end;

				directory = path.Substring(0, end);
				s_baseDirectory = directory;
				return directory;
			}
		}

		/// <summary>The name of the framework the program was built for: unknown here.</summary>
		public static string? TargetFrameworkName => null;

		/// <summary>The value <see cref="SetData"/> has stored for a name; null for every other name, the runtime has no settings of its own.</summary>
		public static object? GetData(string name)
		{
			if (name == null) throw new ArgumentNullException("name");

			string[]? names = s_dataNames;
			object?[]? values = s_dataValues;
			if (names != null && values != null)
			{
				for (int i = 0; i < s_dataCount; ++i)
				{
					if (names[i] == name) return values[i];
				}
			}
			return null;
		}

		/// <summary>Stores a value for a name. Not thread safe: data is meant to be set when the program starts.</summary>
		public static void SetData(string name, object? data)
		{
			if (name == null) throw new ArgumentNullException("name");

			string[] names = s_dataNames ??= new string[4];
			object?[] values = s_dataValues ??= new object?[4];

			for (int i = 0; i < s_dataCount; ++i)
			{
				if (names[i] == name)
				{
					values[i] = data;
					return;
				}
			}

			if (s_dataCount == names.Length)
			{
				Array.Resize(ref names, names.Length * 2);
				Array.Resize(ref values, values.Length * 2);
				s_dataNames = names;
				s_dataValues = values;
			}

			names[s_dataCount] = name;
			values[s_dataCount] = data;
			++s_dataCount;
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
