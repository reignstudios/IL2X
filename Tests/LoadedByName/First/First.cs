using LoadedByName.Contracts;

// A plug-in the program loads by the name of its assembly. Nothing in the program refers to this file.

[assembly: Platform(typeof(LoadedByName.First.FirstPlatform))]

namespace LoadedByName.First
{
	public sealed class FirstPlatform : IPlatform
	{
		private FirstPlatform()
		{
		}

		public string Name => "first";
	}

	internal static class FirstDetails
	{
	}
}