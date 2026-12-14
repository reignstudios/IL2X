using System;
using Reflectable.Contracts;

// A plug-in: the program finds it by the name of its assembly, reads these attributes and creates the types
// they name. Nothing in the program refers to anything in this file.

[assembly: Greeter(typeof(Reflectable.Plugin.FriendlyGreeter), Priority = 2, Note = "the default")]
[assembly: Greeter(typeof(Reflectable.Plugin.FormalGreeter))]
[assembly: MadeBy("the plug-in team", 2024, 2026)]

namespace Reflectable.Plugin
{
	public sealed class FriendlyGreeter : IGreeter
	{
		private readonly string greeting;

		private FriendlyGreeter()
		{
			greeting = Phrases.Friendly;
		}

		public string Name => "friendly";

		public string Greet(string who) => greeting + ", " + who + "!";
	}

	public sealed class FormalGreeter : IGreeter
	{
		private readonly string title;

		public FormalGreeter()
		{
			title = "";
		}

		public FormalGreeter(string title)
		{
			this.title = title + " ";
		}

		public FormalGreeter(string title, int repeat)
		{
			this.title = "";
			for (int i = 0; i < repeat; ++i) this.title += title + " ";
		}

		public string Name => "formal";

		public string Greet(string who) => "Good day, " + title + who + ".";
	}

	internal static class Phrases
	{
		internal static readonly string Friendly = "Hi";
	}

	public abstract class Template
	{
		protected Template()
		{
		}
	}

	public struct Volume
	{
		public int Level;

		public Volume(int level)
		{
			Level = level;
		}

		public override string ToString() => "volume " + Level;
	}

	public enum Mood
	{
		Calm,
		Loud
	}

	public sealed class Picky
	{
		public Picky(int number)
		{
			Number = number;
		}

		public int Number { get; }
	}
}