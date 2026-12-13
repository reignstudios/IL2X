using LoadedByName.Contracts;

// A plug-in the program loads by the name of its assembly. Nothing in the program refers to this file.

[assembly: Platform(typeof(LoadedByName.Second.SecondPlatform))]

namespace LoadedByName.Second
{
	public sealed class SecondPlatform : IPlatform
	{
		private SecondPlatform()
		{
		}

		public string Name => "second";
	}

	internal static class SecondDetails
	{
	}
}