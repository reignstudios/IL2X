// The properties of the types a program is published with as reflectable (--reflect): a type can be asked
// for them by flags and by name, and they can be read and written. Type.GetMember(s) finds members of any kind.
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Model
{
	public enum Mode { Off, On }

	public abstract class Item
	{
		private int hits;

		public string Name { get; set; } = "item";
		public int Id { get; protected set; }
		public abstract double Price { get; }
		public virtual string Label => "item " + Name;
		public static int Count { get; set; }
		protected Mode Mode { get; set; } = Mode.On;
		private string Secret => "secret of " + Name;
		internal int Hits { get => ++hits; }
		public object Tag { set { Name = "tagged " + value; } }
	}

	public sealed class Book : Item
	{
		private readonly string[] pages = { "one", "two", "three" };

		public Book() { Id = 7; }

		public override double Price => 12.5;
		public override string Label => "book " + Name;
		public int? Year { get; set; }
		public List<string> Authors { get; } = new List<string>();
		public new int Count => pages.Length;
		public string Broken => throw new InvalidOperationException("broken on purpose");

		public string this[int page]
		{
			get => pages[page];
			set => pages[page] = value;
		}
	}

	public struct Size
	{
		public int Width { get; set; }
		public int Height { get; set; }
		public readonly int Area => Width * Height;
		public static Size Empty => default;
	}
}

internal static class Program
{
	private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

	private static void Main()
	{
		Listing();
		Searching();
		Reading();
		Writing();
		Members();
		Errors();
	}

	// .NET lists the members of a type in an order of its own
	private static void Print(string title, PropertyInfo[] properties)
	{
		var lines = new List<string>();
		foreach (PropertyInfo property in properties)
		{
			MethodInfo? getter = property.GetMethod, setter = property.SetMethod;
			lines.Add("  " + property.DeclaringType!.Name + ": " + property
				+ " [" + (property.CanRead ? "get" : "") + (property.CanRead && getter!.IsPublic ? "+" : "") + (property.CanWrite ? " set" : "") + (property.CanWrite && setter!.IsPublic ? "+" : "")
				+ ((getter ?? setter)!.IsStatic ? " static" : "") + "] " + property.PropertyType.Name + " " + property.MemberType);
		}
		lines.Sort(string.CompareOrdinal);
		Console.WriteLine(title + " (" + lines.Count + ")");
		foreach (string line in lines) Console.WriteLine(line);
	}

	private static void Listing()
	{
		Console.WriteLine("-- listing");
		Print("Item, declared", typeof(Model.Item).GetProperties(All | BindingFlags.DeclaredOnly));
		Print("Book, declared", typeof(Model.Book).GetProperties(All | BindingFlags.DeclaredOnly));
		Print("Size, declared", typeof(Model.Size).GetProperties(All | BindingFlags.DeclaredOnly));
		Print("Book, public", typeof(Model.Book).GetProperties());
		Print("Book, public instance", typeof(Model.Book).GetProperties(BindingFlags.Public | BindingFlags.Instance));
		Print("Book, not public", typeof(Model.Book).GetProperties(BindingFlags.NonPublic | BindingFlags.Instance));
		Print("Book, static", typeof(Model.Book).GetProperties(BindingFlags.Public | BindingFlags.Static));
		Print("Book, static of base classes too", typeof(Model.Book).GetProperties(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy));
		Print("Mode", typeof(Model.Mode).GetProperties(All));
	}

	private static string Found(PropertyInfo? property) => property == null ? "none" : property.DeclaringType!.Name + "." + property.Name;

	private static void Searching()
	{
		Console.WriteLine("-- searching");
		Type book = typeof(Model.Book);
		Console.WriteLine(Found(book.GetProperty("Name")));
		Console.WriteLine(Found(book.GetProperty("name")));
		Console.WriteLine(Found(book.GetProperty("Price")));
		Console.WriteLine(Found(book.GetProperty("Label")));
		Console.WriteLine(Found(book.GetProperty("Secret", BindingFlags.NonPublic | BindingFlags.Instance)));
		Console.WriteLine(Found(typeof(Model.Item).GetProperty("Secret", BindingFlags.NonPublic | BindingFlags.Instance)));
		Console.WriteLine(Found(book.GetProperty("Mode", BindingFlags.NonPublic | BindingFlags.Instance)));
		Console.WriteLine(Found(book.GetProperty("Mode")));
		Console.WriteLine(Found(book.GetProperty("Item")));
		Console.WriteLine(Found(book.GetProperty("Item", new[] { typeof(int) })));
		Console.WriteLine(Found(book.GetProperty("Item", typeof(string), new[] { typeof(int) })));
		Console.WriteLine(Found(book.GetProperty("Item", typeof(int), new[] { typeof(int) })));
		Console.WriteLine(Found(book.GetProperty("Year", typeof(int?))));
		Console.WriteLine(Found(book.GetProperty("Year", typeof(int))));

		PropertyInfo id = book.GetProperty("Id")!;
		Console.WriteLine(id.GetGetMethod() + " | " + (id.GetSetMethod() == null ? "no public setter" : "?") + " | " + id.GetSetMethod(true) + " | " + id.GetAccessors(true).Length);
		PropertyInfo item = book.GetProperty("Item")!;
		Console.WriteLine(item.GetIndexParameters().Length + " " + item.GetIndexParameters()[0].Name + " " + item.GetIndexParameters()[0].ParameterType.Name);
		Console.WriteLine("same property: " + (book.GetProperty("Name") == book.GetProperty("Name", BindingFlags.Public | BindingFlags.Instance)) + " " + (book.GetProperty("Name") == book.GetProperty("Id")));
	}

	private static void Reading()
	{
		Console.WriteLine("-- reading");
		var book = new Model.Book { Name = "novel" };
		book.Authors.Add("someone");
		Type type = typeof(Model.Book);

		Console.WriteLine(type.GetProperty("Name")!.GetValue(book));
		Console.WriteLine(type.GetProperty("Id")!.GetValue(book));
		Console.WriteLine(type.GetProperty("Price")!.GetValue(book));
		Console.WriteLine(typeof(Model.Item).GetProperty("Price")!.GetValue(book));
		Console.WriteLine(typeof(Model.Item).GetProperty("Label")!.GetValue(book));
		Console.WriteLine(type.GetProperty("Year")!.GetValue(book) == null ? "no year" : "?");
		Console.WriteLine(((List<string>)type.GetProperty("Authors")!.GetValue(book)!).Count);
		Console.WriteLine(type.GetProperty("Count")!.GetValue(book));
		Console.WriteLine(type.GetProperty("Mode", All)!.GetValue(book));
		Console.WriteLine(typeof(Model.Item).GetProperty("Secret", All)!.GetValue(book));
		Console.WriteLine(type.GetProperty("Hits", All)!.GetValue(book) + " " + type.GetProperty("Hits", All)!.GetValue(book));
		Console.WriteLine(type.GetProperty("Item")!.GetValue(book, new object[] { 1 }));

		Model.Item.Count = 5;
		Console.WriteLine(typeof(Model.Item).GetProperty("Count")!.GetValue(null));

		object size = new Model.Size { Width = 3, Height = 4 };
		Console.WriteLine(typeof(Model.Size).GetProperty("Area")!.GetValue(size) + " " + ((Model.Size)typeof(Model.Size).GetProperty("Empty")!.GetValue(null)!).Area);
	}

	private static void Writing()
	{
		Console.WriteLine("-- writing");
		var book = new Model.Book();
		Type type = typeof(Model.Book);

		type.GetProperty("Name")!.SetValue(book, "atlas");
		type.GetProperty("Id")!.SetValue(book, 99);
		type.GetProperty("Year")!.SetValue(book, 1999);
		type.GetProperty("Mode", All)!.SetValue(book, Model.Mode.Off);
		type.GetProperty("Item")!.SetValue(book, "zwei", new object[] { 1 });
		typeof(Model.Item).GetProperty("Count")!.SetValue(null, 11);
		Console.WriteLine(book.Name + " " + book.Id + " " + book.Year + " " + book[1] + " " + Model.Item.Count + " " + type.GetProperty("Mode", All)!.GetValue(book));

		type.GetProperty("Year")!.SetValue(book, null);
		type.GetProperty("Tag")!.SetValue(book, 5);
		Console.WriteLine((book.Year == null) + " " + book.Name);

		// a value is written in its box
		object size = new Model.Size();
		typeof(Model.Size).GetProperty("Width")!.SetValue(size, 6);
		typeof(Model.Size).GetProperty("Height")!.SetValue(size, (short)7);
		Console.WriteLine(((Model.Size)size).Area);
	}

	private static void Members()
	{
		Console.WriteLine("-- members");
		Type size = typeof(Model.Size);
		var lines = new List<string>();
		foreach (MemberInfo member in size.GetMembers(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
		{
			lines.Add("  " + member.MemberType + " " + member.Name);
		}
		lines.Sort(string.CompareOrdinal);
		foreach (string line in lines) Console.WriteLine(line);

		Console.WriteLine(size.GetMember("Width").Length + " " + size.GetMember("Width")[0].MemberType + " " + size.GetMember("get_Width").Length
			+ " " + size.GetMember("Width", MemberTypes.Method, BindingFlags.Public | BindingFlags.Instance).Length
			+ " " + size.GetMember("Width", MemberTypes.Property | MemberTypes.Field, BindingFlags.Public | BindingFlags.Instance).Length
			+ " " + size.GetMember("Nothing").Length);
	}

	private static void Errors()
	{
		Console.WriteLine("-- errors");
		var book = new Model.Book();
		Type type = typeof(Model.Book);

		try
		{
			type.GetProperty("Broken")!.GetValue(book);
		}
		catch (TargetInvocationException exception)
		{
			Console.WriteLine("an exception of the getter: " + exception.InnerException!.GetType().Name);
		}
		Try("no setter", () => type.GetProperty("Price")!.SetValue(book, 1.0));
		Try("no getter", () => type.GetProperty("Tag")!.GetValue(book));
		Try("no target", () => type.GetProperty("Name")!.GetValue(null));
		Try("another target", () => type.GetProperty("Name")!.GetValue("text"));
		Try("a number for a string", () => type.GetProperty("Name")!.SetValue(book, 5));
		Try("no index", () => type.GetProperty("Item")!.GetValue(book));
		Try("an index out of range", () => type.GetProperty("Item")!.GetValue(book, new object[] { 9 }));
	}

	private static void Try(string what, Action action)
	{
		try
		{
			action();
			Console.WriteLine(what + ": ok");
		}
		catch (Exception exception)
		{
			Console.WriteLine(what + ": " + exception.GetType().Name);
		}
	}
}
