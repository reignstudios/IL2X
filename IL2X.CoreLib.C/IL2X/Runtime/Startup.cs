using System;

namespace IL2X.Runtime
{
	/// <summary>
	/// Helpers called by the generated program entry point.
	///
	/// The arguments of the program are the zero terminated texts the entry point of C is given: UTF-16 on
	/// Windows, where the entry point is wmain (the texts of main are in the code page of the system and lose
	/// every character that is not in it), and UTF-8 everywhere else.
	/// </summary>
	internal static unsafe class Startup
	{
		// What the entry point was given, for Environment.GetCommandLineArgs. The generated entry point sets
		// the fields before anything else runs, and only in a program that reads them.
		private static int s_argumentCount;
		private static void** s_arguments;
		private static bool s_argumentsUtf16;

		// Whether Main carries [STAThread], for Thread.GetApartmentState; set like the fields above.
		private static bool s_mainSingleThreaded;

		/// <summary>The apartment Main declares for the main thread: [STAThread], or the multithreaded one.</summary>
		internal static System.Threading.ApartmentState MainApartmentState =>
			s_mainSingleThreaded ? System.Threading.ApartmentState.STA : System.Threading.ApartmentState.MTA;

		/// <summary>
		/// Converts the native argument vector into the <c>string[]</c> passed to Main.
		/// The first native argument (the program name) is skipped, matching .NET.
		/// </summary>
		internal static string[] CreateArguments(int argumentCount, void** arguments, bool utf16)
		{
			return Convert(argumentCount, arguments, utf16, 1);
		}

		/// <summary>Environment.GetCommandLineArgs: the program and its arguments, a new array every time.</summary>
		internal static string[] GetCommandLineArgs()
		{
			return Convert(s_argumentCount, s_arguments, s_argumentsUtf16, 0);
		}

		private static string[] Convert(int argumentCount, void** arguments, bool utf16, int first)
		{
			int count = argumentCount > first ? argumentCount - first : 0;
			string[] result = new string[count];
			for (int i = 0; i != count; ++i)
			{
				void* argument = arguments[i + first];
				result[i] = utf16 ? new string((char*)argument) : String.CreateFromUtf8((byte*)argument);
			}
			return result;
		}
	}
}
