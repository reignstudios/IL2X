// The custom attributes of the types a program is published with as reflectable (--reflect), and of their
// fields, properties, methods and parameters, asked for at run time: the attribute types are not known where
// the questions are asked.
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Model
{
	[AttributeUsage(AttributeTargets.All)]
	public sealed class NoteAttribute : Attribute
	{
		public NoteAttribute(string text) { Text = text; }
		public string Text { get; }
		public int Order { get; set; }
		public double Weight;
	}

	[AttributeUsage(AttributeTargets.Class, Inherited = false)]
	public sealed class LocalAttribute : Attribute
	{
	}

	[AttributeUsage(AttributeTargets.All)]
	public class KindAttribute : Attribute
	{
		public KindAttribute(Type type, params string[] names) { Type = type; Names = names; }
		public Type Type { get; }
		public string[] Names { get; }
		public Options Options { get; set; }
		public object? Value { get; set; }
	}

	public sealed class SpecialKindAttribute : KindAttribute
	{
		public SpecialKindAttribute() : base(typeof(int)) { }
	}

	[Flags]
	public enum Options
	{
		None = 0,
		[Note("the first")] First = 1,
		Second = 2
	}

	public enum Plain { One }

	[Note("a document", Order = 1), Local]
	public class Document
	{
		[Note("the title", Weight = 0.5)] public string Title = "untitled";
		public int Plain;
		[Kind(typeof(string), "a", "b", Options = Options.First | Options.Second, Value = 5)] public static int Count;

		[Note("the pages", Order = 3)] public int Pages { get; set; }
		public int Unmarked { get; set; }

		[Note("prints")]
		public void Print([Note("where")] string target, int copies) { }

		[SpecialKind]
		public Document() { }
	}

	[Kind(typeof(Document), Value = "text")]
	public class Report : Document
	{
		[Note("the number"), SpecialKind] public int Number { get; set; }
	}

	[Note("a report again")]
	public sealed class Summary : Report
	{
	}

	[Note("a pair")]
	public struct Pair
	{
		[Note("x")] public int X;
		public int Y;
	}

	// not reflectable, and without attributes
	public class Unmarked
	{
		public int Value;
	}
}

internal static class Program
{
	private static void Main()
	{
		Types();
		Members();
		Questions();
	}

	private static string Text(object attribute)
	{
		switch (attribute)
		{
			case Model.NoteAttribute note:
				return "Note(\"" + note.Text + "\"" + (note.Order != 0 ? ", Order = " + note.Order : "") + (note.Weight != 0 ? ", Weight = " + note.Weight : "") + ")";
			case Model.KindAttribute kind:
				return kind.GetType().Name.Replace("Attribute", "") + "(" + kind.Type.Name + (kind.Names.Length != 0 ? ", " + string.Join("+", kind.Names) : "")
					+ (kind.Options != 0 ? ", Options = " + kind.Options : "") + (kind.Value != null ? ", Value = " + kind.Value + " (" + kind.Value.GetType().Name + ")" : "") + ")";
			default:
				return attribute.GetType().Name.Replace("Attribute", "");
		}
	}

	// the attributes compilers add for themselves are not part of a compiled program, and .NET gives no order
	private static string List(IEnumerable<object> attributes)
	{
		var texts = new List<string>();
		foreach (object attribute in attributes)
		{
			string? space = attribute.GetType().Namespace;
			if (space == "Model" || attribute is FlagsAttribute) texts.Add(Text(attribute));
		}
		texts.Sort(string.CompareOrdinal);
		return texts.Count == 0 ? "none" : string.Join(", ", texts);
	}

	private static void Types()
	{
		Console.WriteLine("-- types");
		Type[] types = { typeof(Model.Document), typeof(Model.Report), typeof(Model.Summary), typeof(Model.Pair), typeof(Model.Options), typeof(Model.Plain), typeof(Model.Unmarked), typeof(string), typeof(int[]) };
		foreach (Type type in types)
		{
			Console.WriteLine(type.Name + ": " + List(type.GetCustomAttributes(false)));
			Console.WriteLine(type.Name + ", inherited too: " + List(type.GetCustomAttributes(true)));
		}
	}

	private static void Members()
	{
		Console.WriteLine("-- members");
		Type document = typeof(Model.Document);
		Console.WriteLine("Title: " + List(document.GetField("Title")!.GetCustomAttributes(false)));
		Console.WriteLine("Plain: " + List(document.GetField("Plain")!.GetCustomAttributes(true)));
		Console.WriteLine("Count: " + List(document.GetField("Count")!.GetCustomAttributes(false)));
		Console.WriteLine("Pages: " + List(document.GetProperty("Pages")!.GetCustomAttributes(false)));
		Console.WriteLine("Unmarked: " + List(document.GetProperty("Unmarked")!.GetCustomAttributes(false)));
		Console.WriteLine("Number: " + List(typeof(Model.Report).GetProperty("Number")!.GetCustomAttributes(true)));
		Console.WriteLine("Pages through Report: " + List(typeof(Model.Report).GetProperty("Pages")!.GetCustomAttributes(true)));

		MethodInfo print = document.GetMethod("Print")!;
		Console.WriteLine("Print: " + List(print.GetCustomAttributes(false)));
		Console.WriteLine("  target: " + List(print.GetParameters()[0].GetCustomAttributes(false)));
		Console.WriteLine("  copies: " + List(print.GetParameters()[1].GetCustomAttributes(false)));
		Console.WriteLine(".ctor: " + List(document.GetConstructor(Type.EmptyTypes)!.GetCustomAttributes(false)));
		Console.WriteLine("get_Pages: " + List(document.GetMethod("get_Pages")!.GetCustomAttributes(false)));

		Console.WriteLine("Pair.X: " + List(typeof(Model.Pair).GetField("X")!.GetCustomAttributes(false)));
		Console.WriteLine("Pair.Y: " + List(typeof(Model.Pair).GetField("Y")!.GetCustomAttributes(false)));
		Console.WriteLine("Options.First: " + List(typeof(Model.Options).GetField("First")!.GetCustomAttributes(false)));
		Console.WriteLine("Options.Second: " + List(typeof(Model.Options).GetField("Second")!.GetCustomAttributes(false)));
		Console.WriteLine("Unmarked.Value: " + List(typeof(Model.Unmarked).GetField("Value")!.GetCustomAttributes(false)));
	}

	// the type that is asked for is only known at run time
	private static Type Note() => Environment.TickCount == int.MinValue ? typeof(object) : typeof(Model.NoteAttribute);
	private static Type Kind() => Environment.TickCount == int.MinValue ? typeof(object) : typeof(Model.KindAttribute);
	private static Type Local() => Environment.TickCount == int.MinValue ? typeof(object) : typeof(Model.LocalAttribute);
	private static Type Flags() => Environment.TickCount == int.MinValue ? typeof(object) : typeof(FlagsAttribute);

	private static void Questions()
	{
		Console.WriteLine("-- questions");
		Type document = typeof(Model.Document), report = typeof(Model.Report), summary = typeof(Model.Summary);

		Console.WriteLine("of a type: " + List(document.GetCustomAttributes(Note(), false)) + " | " + List(report.GetCustomAttributes(Note(), false)) + " | " + List(report.GetCustomAttributes(Note(), true)));
		Console.WriteLine("of a base type of the attribute: " + List(typeof(Model.Report).GetProperty("Number")!.GetCustomAttributes(Kind(), false)) + " | " + List(document.GetCustomAttributes(typeof(Attribute), false)));
		Console.WriteLine("is defined: " + document.IsDefined(Note(), false) + " " + report.IsDefined(Note(), false) + " " + report.IsDefined(Note(), true)
			+ " " + document.IsDefined(Local(), true) + " " + report.IsDefined(Local(), true) + " " + typeof(Model.Unmarked).IsDefined(Note(), true) + " " + typeof(string).IsDefined(Note(), true));
		Console.WriteLine("flags: " + typeof(Model.Options).IsDefined(Flags(), false) + " " + typeof(Model.Plain).IsDefined(Flags(), false));

		// the nearest one wins
		Console.WriteLine("nearest: " + List(summary.GetCustomAttributes(Note(), true)) + " | " + List(summary.GetCustomAttributes(Kind(), true)));

		// the other ways to ask
		FieldInfo title = document.GetField("Title")!;
		PropertyInfo pages = document.GetProperty("Pages")!;
		Console.WriteLine("generic: " + Text(document.GetCustomAttribute<Model.NoteAttribute>()!) + " | " + Text(title.GetCustomAttribute<Model.NoteAttribute>()!)
			+ " | " + (pages.GetCustomAttribute<Model.KindAttribute>() == null ? "none" : "?") + " | " + List(pages.GetCustomAttributes<Model.NoteAttribute>(false)));
		Console.WriteLine("by type: " + Text(title.GetCustomAttribute(Note())!) + " | " + List(pages.GetCustomAttributes(Note(), true)) + " | " + title.IsDefined(Note()) + " " + title.IsDefined(Kind()));
		Console.WriteLine("Attribute: " + List(Attribute.GetCustomAttributes(report, Kind())) + " | " + List(Attribute.GetCustomAttributes(title)) + " | " + (Attribute.GetCustomAttribute(pages, Kind()) == null ? "none" : "?")
			+ " | " + Attribute.IsDefined(pages, Note()) + " | " + List(Attribute.GetCustomAttributes(document.GetMethod("Print")!.GetParameters()[0], Note())));
		Console.WriteLine("provider: " + List(((ICustomAttributeProvider)pages).GetCustomAttributes(Note(), false)) + " | " + ((ICustomAttributeProvider)document).IsDefined(Local(), false));

		// every question gets objects of its own
		Console.WriteLine("new objects: " + !ReferenceEquals(document.GetCustomAttributes(Note(), false)[0], document.GetCustomAttributes(Note(), false)[0]));
		Console.WriteLine("type id: " + (((Attribute)document.GetCustomAttributes(Note(), false)[0]).TypeId == (object)typeof(Model.NoteAttribute)));
	}
}
