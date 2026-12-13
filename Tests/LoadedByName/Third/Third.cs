using LoadedByName.Contracts;

// A plug-in the program loads by the name of its assembly. Nothing in the program refers to this file.

[assembly: Platform(typeof(LoadedByName.Third.ThirdPlatform))]

namespace LoadedByName.Third
{
	public sealed class ThirdPlatform : IPlatform
	{
		private ThirdPlatform()
		{
		}

		public string Name => "third";
	}

	internal static class ThirdDetails
	{
	}
}