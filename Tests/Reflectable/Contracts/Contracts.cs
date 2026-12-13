using System;

// What the program and its plug-ins agree on. The program knows nothing else about a plug-in.

namespace Reflectable.Contracts
{
	public interface IGreeter
	{
		string Name { get; }

		string Greet(string who);
	}

	/// <summary>On an assembly: names a type of it that greets.</summary>
	[AttributeUsage(AttributeTargets.Assembly, AllowMultiple = true)]
	public sealed class GreeterAttribute : Attribute
	{
		public GreeterAttribute(Type type)
		{
			Type = type;
		}

		public Type Type { get; }

		public int Priority { get; set; }

		public string? Note;
	}

	/// <summary>On an assembly: who made it.</summary>
	[AttributeUsage(AttributeTargets.Assembly)]
	public sealed class MadeByAttribute : Attribute
	{
		public MadeByAttribute(string name, params int[] years)
		{
			Name = name;
			Years = years;
		}

		public string Name { get; }

		public int[] Years { get; }
	}
}