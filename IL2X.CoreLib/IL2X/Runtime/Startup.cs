using System;

namespace IL2X.Runtime
{
	/// <summary>Helpers called by the generated program entry point.</summary>
	internal static unsafe class Startup
	{
		/// <summary>
		/// Converts the native argument vector into the <c>string[]</c> passed to Main.
		/// The first native argument (the program name) is skipped, matching .NET.
		/// </summary>
		internal static string[] CreateArguments(int argumentCount, byte** arguments)
		{
			int count = argumentCount > 1 ? argumentCount - 1 : 0;
			string[] result = new string[count];
			for (int i = 0; i != count; ++i) result[i] = String.CreateFromUtf8(arguments[i + 1]);
			return result;
		}
	}
}
