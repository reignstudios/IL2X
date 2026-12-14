using System;

// What the program and its plug-ins agree on. The program knows nothing else about a plug-in.

namespace LoadedByName.Contracts
{
	public interface IPlatform
	{
		string Name { get; }
	}

	/// <summary>On an assembly: names the type of it that is the platform.</summary>
	[AttributeUsage(AttributeTargets.Assembly)]
	public sealed class PlatformAttribute : Attribute
	{
		public PlatformAttribute(Type type)
		{
			Type = type;
		}

		public Type Type { get; }
	}
}