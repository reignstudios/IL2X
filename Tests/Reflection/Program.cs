using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

// What IL2X keeps of reflection: types as objects (name, kind, GUID, assembly), the assemblies of the program
// with their manifest resources, objects created from typeof(X), and structures converted by type.

[Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c")]
internal class WithGuid
{
}

namespace Reflection.Data
{
	internal class Marker
	{
	}
}

internal class Outer
{
	internal class Inner
	{
	}
}

internal class Widget
{
	public readonly string Description;

	public Widget()
	{
		Description = "default";
	}

	public Widget(IntPtr handle)
	{
		Description = "handle " + handle.ToString();
	}

	public Widget(string name, int count)
	{
		Description = "name " + (name ?? "null") + " count " + count;
	}

	public Widget(Widget other, object anything)
	{
		Description = "copy of [" + (other != null ? other.Description : "null") + "] with " + (anything ?? "null");
	}

	// never chosen: not public
	internal Widget(double value)
	{
		Description = "internal";
	}
}

internal abstract class Shape
{
}

internal struct Point
{
	public int X;
	public int Y;

	public Point(int x, int y)
	{
		X = x;
		Y = y;
	}
}

// native memory: a 4 byte number, a 4 byte flag, a 1 byte flag and six UTF-16 characters, 24 bytes with padding
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
internal struct Mixed
{
	public int Number;
	public bool Flag;
	[MarshalAs(UnmanagedType.U1)] public bool ByteFlag;
	[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 6)] public string Tag;
}

[StructLayout(LayoutKind.Sequential)]
internal struct Blittable
{
	public short A;
	public int B;
	public double C;
}

[StructLayout(LayoutKind.Sequential)]
internal class Header
{
	public int Size;
	public bool Valid;
	[MarshalAs(UnmanagedType.LPStr)] public string Name = "";
}

internal delegate int Combine(int a, int b);

internal enum Level : byte
{
	Low = 1,
	High = 200,
	Medium = 50
}

internal enum Signed
{
	Zero = 0,
	Minus = -1,
	Two = 2,
	AlsoTwo = 2,
	One = 1
}

// an attribute nothing has
internal sealed class UnusedAttribute : Attribute
{
}

internal class FieldsBase
{
	public int PublicBase;
	protected long ProtectedBase;
	private short privateBase;
	public static string StaticBase = "";
	protected static int ProtectedStaticBase;

	public long Sum => PublicBase + ProtectedBase + privateBase + ProtectedStaticBase;
}

internal unsafe class FieldsDerived : FieldsBase
{
	public string? Name;
	private double secret;
	internal readonly Point Location;
	public const int Constant = 5;
	public static readonly Level Shared = Level.High;
	public int* Pointer;
	public Level[]? Levels;

	public double Secret => secret;
}

internal struct Notification
{
	public int Size;
	public Level Kind;
	public Guid Class;
	public char Name;
}

internal struct WithReference
{
	public int Number;
	public string Text;
}

internal static class Program
{
	// a type the compiler does not see where it is asked for its GUID
	private static Type s_withGuid = typeof(WithGuid);

	private static int Main()
	{
		Types();
		Assemblies();
		Resources();
		Creation();
		Structures();
		Versions();
		Enums();
		Fields();
		Attributes();
		DelegatesByType();
		MissingMembers();
		return 7;
	}

	// Questions about members with the same answer whether a type keeps its members or not: there is none.
	private static void MissingMembers()
	{
		Console.WriteLine("-- members that are not there --");
		var found = new List<MethodBase>();
		foreach (object value in new object[] { new Widget(), new Point(), DayOfWeek.Friday })
		{
			Type type = value.GetType();
			MethodInfo? method = type.GetMethod("NoSuchMethod", BindingFlags.Public | BindingFlags.Static);
			if (method != null) found.Add(method);
			Console.WriteLine(type.Name + ": " + (type.GetMethod("NoSuchMethod") == null) + " " + (type.GetMethod("NoSuchMethod", BindingFlags.NonPublic | BindingFlags.Instance) == null)
				+ " " + (type.GetMethod("NoSuchMethod", new[] { typeof(int) }) == null) + " " + (type.GetProperty("NoSuchProperty") == null) + " " + (type.GetField("NoSuchField") == null)
				+ " " + (type.GetConstructor(new[] { typeof(Guid), typeof(Guid) }) == null) + " " + type.GetMember("NoSuchMember").Length);
		}
		Console.WriteLine("found: " + found.Count);
	}

	private static string Describe(Type type)
	{
		TypeInfo info = type.GetTypeInfo();
		return type.Name + ": value " + info.IsValueType + ", generic " + info.IsGenericType + ", primitive " + info.IsPrimitive;
	}

	private static void Types()
	{
		Console.WriteLine("-- types --");
		Console.WriteLine(Describe(typeof(int)));
		Console.WriteLine(Describe(typeof(double)));
		Console.WriteLine(Describe(typeof(IntPtr)));
		Console.WriteLine(Describe(typeof(string)));
		Console.WriteLine(Describe(typeof(Point)));
		Console.WriteLine(Describe(typeof(DayOfWeek)));
		Console.WriteLine(Describe(typeof(List<int>)));
		Console.WriteLine(Describe(typeof(int[])));
		Console.WriteLine(Describe(typeof(WithGuid)));
		Console.WriteLine("guid: " + s_withGuid.GUID.ToString() + " " + s_withGuid.GetTypeInfo().GUID.ToString("N"));

		// the same answers where the compiler knows the type
		Console.WriteLine("constant: " + typeof(Point).GetTypeInfo().IsValueType + " " + typeof(string).GetTypeInfo().IsValueType
			+ " " + typeof(Dictionary<string, int>).GetTypeInfo().IsGenericType + " " + typeof(char).GetTypeInfo().IsPrimitive
			+ " " + typeof(WithGuid).GUID.ToString("B"));
		Console.WriteLine("same object: " + ReferenceEquals(typeof(Point), typeof(Point).GetTypeInfo()) + " " + (typeof(Point).GetTypeInfo().AsType() == typeof(Point)));

		// names that are constants are looked up by the compiler
		Type? byName = Type.GetType("Outer+Inner");
		Console.WriteLine("by name: " + (byName == typeof(Outer.Inner)) + " " + (byName != null ? byName.FullName : "null"));
		Type? qualified = Type.GetType("Widget, Reflection");
		Console.WriteLine("with assembly: " + (qualified == typeof(Widget)));
		Console.WriteLine("core type: " + (Type.GetType("System.Int32") == typeof(int)));
		Console.WriteLine("no such type: " + (Type.GetType("Mono.Runtime") == null) + " " + (Type.GetType("Widget, NoSuchAssembly") == null));
	}

	private static void Assemblies()
	{
		Console.WriteLine("-- assemblies --");
		Assembly assembly = typeof(Program).Assembly;
		Console.WriteLine(assembly.FullName);
		Console.WriteLine(assembly.GetName().Name + " " + assembly.GetName().Version);
		Console.WriteLine(assembly.ManifestModule.Name + " " + typeof(Widget).GetTypeInfo().Module.Name + " " + ((MemberInfo)typeof(Widget)).Name);

		Console.WriteLine("same: " + ReferenceEquals(assembly, typeof(Widget).Assembly) + " " + ReferenceEquals(assembly, new Widget().GetType().Assembly)
			+ " " + ReferenceEquals(assembly, Assembly.GetExecutingAssembly()) + " " + ReferenceEquals(assembly, Assembly.GetEntryAssembly())
			+ " " + ReferenceEquals(assembly, typeof(Point[]).Assembly));
		Console.WriteLine("core library: " + ReferenceEquals(typeof(int).Assembly, typeof(string).Assembly) + " " + ReferenceEquals(typeof(List<Widget>).Assembly, typeof(object).Assembly)
			+ " " + ReferenceEquals(assembly, typeof(int).Assembly));
		Console.WriteLine("qualified name: " + typeof(Widget).AssemblyQualifiedName);

		var name = new AssemblyName("Some.Library, Version=1.2.3.4, Culture=neutral, PublicKeyToken=null");
		Console.WriteLine(name.Name + " | " + name.Version + " | " + name.FullName);
	}

	private static void Resources()
	{
		Console.WriteLine("-- resources --");
		Assembly assembly = typeof(Program).Assembly;

		string[] names = assembly.GetManifestResourceNames();
		Array.Sort(names, StringComparer.Ordinal);
		Console.WriteLine(string.Join(", ", names));

		// small: part of the executable
		using (Stream? stream = assembly.GetManifestResourceStream("Reflection.Small.txt"))
		{
			if (stream == null) Console.WriteLine("Small.txt is missing");
			else
			{
				using var reader = new StreamReader(stream, Encoding.UTF8);
				Console.WriteLine(stream.Length + ": " + reader.ReadToEnd().Trim());
			}
		}

		// larger than the limit of this test: a file next to the executable
		using (Stream? stream = assembly.GetManifestResourceStream("Reflection.Data.Large.bin"))
		{
			if (stream == null) Console.WriteLine("Large.bin is missing");
			else
			{
				long sum = 0;
				int count = 0;
				for (int value = stream.ReadByte(); value >= 0; value = stream.ReadByte())
				{
					sum += value * (count % 7 + 1);
					++count;
				}
				Console.WriteLine(stream.Length + ": " + count + " bytes, checksum " + sum + ", seekable " + stream.CanSeek + ", writable " + stream.CanWrite);

				stream.Position = 10;
				Console.WriteLine("at 10: " + stream.ReadByte());
			}
		}

		using (Stream? stream = assembly.GetManifestResourceStream("Reflection.Empty.dat"))
		{
			Console.WriteLine(stream == null ? "Empty.dat is missing" : "empty: " + stream.Length + " " + stream.ReadByte());
		}

		// the namespace of the type is put in front of the name
		using (Stream? stream = assembly.GetManifestResourceStream(typeof(Reflection.Data.Marker), "Large.bin"))
		{
			Console.WriteLine("by type: " + (stream != null ? stream.Length.ToString() : "missing") + " " + (assembly.GetManifestResourceStream(typeof(Program), "Small.txt") == null));
		}

		Console.WriteLine("no such resource: " + (assembly.GetManifestResourceStream("Reflection.small.txt") == null));
		Console.WriteLine("core library: " + (typeof(int).Assembly.GetManifestResourceStream("Reflection.Small.txt") == null));
		try
		{
			assembly.GetManifestResourceStream((string)null!);
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("null name: ArgumentNullException");
		}
	}

	private static T Create<T>(params object?[] arguments) where T : class
	{
		// typeof(T) is known to the compiler in every instantiation
		return (T)Activator.CreateInstance(typeof(T), arguments)!;
	}

	private static void Creation()
	{
		Console.WriteLine("-- creation --");
		Console.WriteLine(((Widget)Activator.CreateInstance(typeof(Widget))!).Description);
		Console.WriteLine(((Widget)Activator.CreateInstance(typeof(Widget), new IntPtr(42))!).Description);
		Console.WriteLine(((Widget)Activator.CreateInstance(typeof(Widget), "gear", 3)!).Description);
		Console.WriteLine(((Widget)Activator.CreateInstance(typeof(Widget), null, 2.5)!).Description);
		Console.WriteLine(Create<Widget>(new IntPtr(7)).Description);
		Console.WriteLine(Create<Widget>(new Widget("inner", 1), 2.5).Description);
		Console.WriteLine(Create<StringBuilder>("built").Append('!').ToString());

		object point = Activator.CreateInstance(typeof(Point))!;
		Console.WriteLine(point.GetType().Name + " " + ((Point)point).X + " " + ((Point)point).Y);
		point = Activator.CreateInstance(typeof(Point), 3, 4)!;
		Console.WriteLine(((Point)point).X + " " + ((Point)point).Y);

		try
		{
			Activator.CreateInstance(typeof(Widget), 1.5);
		}
		catch (MissingMethodException)
		{
			Console.WriteLine("not public: MissingMethodException");
		}

		try
		{
			Activator.CreateInstance(typeof(Widget), "gear", "three");
		}
		catch (MissingMethodException)
		{
			Console.WriteLine("wrong arguments: MissingMethodException");
		}

		try
		{
			Activator.CreateInstance(typeof(Shape));
		}
		catch (MissingMethodException)
		{
			Console.WriteLine("abstract: MissingMethodException");
		}
	}

	private static string Hex(IntPtr memory, int count)
	{
		var text = new StringBuilder();
		for (int i = 0; i != count; ++i)
		{
			if (i != 0 && i % 4 == 0) text.Append(' ');
			text.Append(Marshal.ReadByte(memory, i).ToString("X2"));
		}
		return text.ToString();
	}

	private static unsafe void Structures()
	{
		Console.WriteLine("-- structures --");
		Console.WriteLine("sizes: " + Marshal.SizeOf(typeof(Mixed)) + " " + Marshal.SizeOf<Mixed>() + " " + Marshal.SizeOf(new Mixed()) + " " + Marshal.SizeOf((object)new Mixed())
			+ " | " + Marshal.SizeOf(typeof(Blittable)) + " " + Marshal.SizeOf<Blittable>() + " " + Marshal.SizeOf((object)new Blittable())
			+ " | " + Marshal.SizeOf(typeof(int)) + " " + Marshal.SizeOf(typeof(Point))
			+ " | " + (Marshal.SizeOf(typeof(Header)) == 8 + IntPtr.Size) + " " + (Marshal.SizeOf<Header>() == 8 + IntPtr.Size));

		IntPtr memory = Marshal.AllocHGlobal(64);
		for (int i = 0; i != 64; ++i) Marshal.WriteByte(memory, i, 0xEE);

		// ---- a structure with another layout in native memory ----
		var mixed = new Mixed { Number = 0x01020304, Flag = true, ByteFlag = true, Tag = "abcdefgh" };
		Marshal.StructureToPtr(mixed, memory, false);
		Console.WriteLine("written: " + Hex(memory, 28));

		Marshal.WriteInt32(memory, 0, 77);
		Marshal.WriteInt32(memory, 4, 0);
		Marshal.WriteInt16(memory, 12, (short)'X');
		var read = Marshal.PtrToStructure<Mixed>(memory);
		Console.WriteLine("read: " + read.Number + " " + read.Flag + " " + read.ByteFlag + " " + read.Tag);

		object boxed = Marshal.PtrToStructure(memory, typeof(Mixed))!;
		Console.WriteLine("boxed: " + boxed.GetType().Name + " " + ((Mixed)boxed).Number + " " + ((Mixed)boxed).Tag);

		Marshal.StructureToPtr((object)new Mixed { Number = 5, Flag = true, Tag = "z" }, memory, false);
		Console.WriteLine("written as object: " + Hex(memory, 24));
		Marshal.DestroyStructure(memory, typeof(Mixed));
		Marshal.DestroyStructure<Mixed>(memory);

		// ---- a structure that is the same in native memory ----
		Marshal.StructureToPtr(new Blittable { A = 0x1122, B = 0x33445566, C = 1.0 }, memory, false);
		Console.WriteLine("blittable: " + Hex(memory, 16));
		var blittable = (Blittable)Marshal.PtrToStructure(memory, typeof(Blittable))!;
		Console.WriteLine(blittable.A + " " + blittable.B + " " + blittable.C + " " + Marshal.PtrToStructure<Blittable>(memory).B);
		Console.WriteLine("null address: " + (Marshal.PtrToStructure(IntPtr.Zero, typeof(Blittable)) == null) + " " + (Marshal.PtrToStructure(IntPtr.Zero, typeof(Mixed)) == null));

		// ---- a class with a layout ----
		var header = new Header { Size = 12, Valid = true, Name = "head" };
		Marshal.StructureToPtr(header, memory, false);
		Console.WriteLine("class: " + Hex(memory, 8) + " " + Marshal.PtrToStringAnsi(Marshal.ReadIntPtr(memory, 8)));
		Marshal.WriteInt32(memory, 0, 99);
		Header copy = Marshal.PtrToStructure<Header>(memory)!;
		Console.WriteLine(copy.Size + " " + copy.Valid + " " + copy.Name + " " + ReferenceEquals(copy, header));
		object asObject = Marshal.PtrToStructure(memory, typeof(Header))!;
		Console.WriteLine(asObject.GetType().Name + " " + ((Header)asObject).Size);
		Marshal.DestroyStructure<Header>(memory);
		Console.WriteLine("null class: " + (Marshal.PtrToStructure<Header>(IntPtr.Zero) == null));

		Marshal.FreeHGlobal(memory);
	}

	private static Type s_levelType = typeof(Level);

	private static void Enums()
	{
		Console.WriteLine("-- enums --");
		Console.WriteLine(string.Join(", ", Enum.GetNames(typeof(Level))) + " | " + string.Join(", ", Enum.GetNames(s_levelType)) + " | " + string.Join(", ", Enum.GetNames<Signed>()));

		var levels = (Level[])Enum.GetValues(typeof(Level));
		var text = new StringBuilder();
		foreach (Level level in levels) text.Append((int)level).Append(' ');
		foreach (Signed value in Enum.GetValues<Signed>()) text.Append((int)value).Append(' ');
		Console.WriteLine(text.Append(levels.GetType().Name).ToString());

		try
		{
			Enum.GetNames(typeof(Point));
		}
		catch (ArgumentException)
		{
			Console.WriteLine("not an enum: ArgumentException");
		}
	}

	private static string Describe(FieldInfo[] fields, bool withTypes)
	{
		var lines = new List<string>();
		foreach (FieldInfo field in fields)
		{
			string line = field.DeclaringType!.Name + "." + field.Name;
			if (withTypes)
			{
				line += ":" + field.FieldType.Name + (field.IsPublic ? " public" : "") + (field.IsPrivate ? " private" : "") + (field.IsStatic ? " static" : "")
					+ (field.IsInitOnly ? " readonly" : "") + (field.IsLiteral ? " const" : "");
			}
			lines.Add(line);
		}

		// the order of the fields is not part of what .NET promises
		lines.Sort(StringComparer.Ordinal);
		return lines.Count + ": " + string.Join(", ", lines);
	}

	// what OpenTK.BlittableValueType does
	private static bool IsBlittable(Type type)
	{
		if (type.GetTypeInfo().IsPrimitive) return true;
		if (!type.GetTypeInfo().IsValueType) return false;

		foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
		{
			if (!IsBlittable(field.FieldType)) return false;
		}
		return true;
	}

	private static void Fields()
	{
		Console.WriteLine("-- fields --");
		Type type = new FieldsDerived().GetType();
		const BindingFlags all = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

		Console.WriteLine("default " + Describe(type.GetFields(), false));
		Console.WriteLine("instance " + Describe(type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), false));
		Console.WriteLine("declared " + Describe(type.GetFields(all | BindingFlags.DeclaredOnly), false));
		Console.WriteLine("non public " + Describe(type.GetFields(BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic), false));
		Console.WriteLine("flat " + Describe(type.GetFields(all | BindingFlags.FlattenHierarchy), false));
		Console.WriteLine("static " + Describe(TypeExtensions.GetFields(type, BindingFlags.Static | BindingFlags.Public), false));
		Console.WriteLine("nothing " + Describe(type.GetFields(BindingFlags.Public), false) + " " + Describe(typeof(Program).GetFields(BindingFlags.Instance | BindingFlags.Public), false));
		Console.WriteLine("base " + Describe(typeof(FieldsBase).GetFields(all), true));
		Console.WriteLine("struct " + Describe(typeof(Notification).GetFields(), true));
		Console.WriteLine("enum " + Describe(typeof(Level).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic), true));

		FieldInfo? name = type.GetField("Name");
		FieldInfo? secret = type.GetField("secret", BindingFlags.Instance | BindingFlags.NonPublic);
		FieldInfo? levels = type.GetField("Levels");
		Console.WriteLine(name + " | " + secret + " | " + levels!.FieldType.Name + " " + levels.FieldType.GetElementType() + " | " + type.GetField("PublicBase")!.DeclaringType!.Name
			+ " | " + (type.GetField("secret") == null) + " " + (type.GetField("privateBase", all) == null) + " " + (type.GetField("Missing", all) == null)
			+ " | " + name!.Equals(type.GetField("Name")) + " " + name.Equals(secret) + " " + name.Module.Name);

		int declared = 0;
		foreach (FieldInfo field in typeof(FieldsBase).GetTypeInfo().DeclaredFields) ++declared;
		Console.WriteLine("declared fields: " + declared);

		Console.WriteLine("blittable: " + IsBlittable(typeof(Notification)) + " " + IsBlittable(typeof(WithReference)) + " " + IsBlittable(typeof(Guid)) + " " + IsBlittable(typeof(Level))
			+ " " + IsBlittable(typeof(double)) + " " + IsBlittable(typeof(string)));
	}

	private static void Attributes()
	{
		Console.WriteLine("-- attributes --");
		TypeInfo info = new Widget().GetType().GetTypeInfo();

		// StructLayout is not stored as an attribute, and nothing has the other one: the answers are empty
		var layouts = (StructLayoutAttribute[])CustomAttributeExtensions.GetCustomAttributes(typeof(Mixed).GetTypeInfo(), typeof(StructLayoutAttribute), true);
		Console.WriteLine("layout attributes: " + layouts.Length + " " + layouts.GetType().Name);

		object[] unused = info.GetCustomAttributes(typeof(UnusedAttribute), false);
		int count = 0;
		foreach (UnusedAttribute attribute in info.GetCustomAttributes<UnusedAttribute>()) ++count;
		Console.WriteLine("unused: " + unused.Length + " " + unused.GetType().Name + " " + count + " " + (info.GetCustomAttribute<UnusedAttribute>() == null)
			+ " " + (CustomAttributeExtensions.GetCustomAttribute(info, typeof(UnusedAttribute)) == null) + " " + info.IsDefined(typeof(UnusedAttribute), true)
			+ " " + CustomAttributeExtensions.IsDefined(info, typeof(UnusedAttribute)) + " " + (typeof(Program).Assembly.GetCustomAttribute<UnusedAttribute>() == null));
	}

	// the type is not known where the delegate is made
	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Delegate FromPointer(IntPtr function, Type type) => Marshal.GetDelegateForFunctionPointer(function, type);

	private static void DelegatesByType()
	{
		Console.WriteLine("-- delegates by type --");
		Combine add = (a, b) => a + b * 10;
		IntPtr function = Marshal.GetFunctionPointerForDelegate(add);

		Delegate made = FromPointer(function, typeof(Combine));
		Console.WriteLine(made.GetType().Name + " " + ((Combine)made)(3, 4) + " " + ((Combine)Marshal.GetDelegateForFunctionPointer(function, typeof(Combine)))(5, 6)
			+ " " + Marshal.GetDelegateForFunctionPointer<Combine>(function)(7, 8));

		try
		{
			FromPointer(function, typeof(Widget));
		}
		catch (ArgumentException)
		{
			Console.WriteLine("not a delegate type: ArgumentException");
		}

		try
		{
			FromPointer(IntPtr.Zero, typeof(Combine));
		}
		catch (ArgumentNullException)
		{
			Console.WriteLine("no function: ArgumentNullException");
		}

		GC.Collect(2, GCCollectionMode.Forced, true, true);
		GC.KeepAlive(add);
		Console.WriteLine("generations: " + (GC.MaxGeneration >= 0));
	}

	private static void Versions()
	{
		Console.WriteLine("-- versions --");
		var version = new Version(1, 2, 3, 4);
		Console.WriteLine(version + " " + version.ToString(2) + " " + new Version(5, 6) + " " + new Version("7.8.9") + " " + new Version());
		Console.WriteLine(version.Major + " " + version.Minor + " " + version.Build + " " + version.Revision + " " + new Version(5, 6).Build);
		Console.WriteLine((new Version(1, 2) < new Version(1, 10)) + " " + (new Version(2, 0) == new Version("2.0")) + " " + new Version(1, 2).CompareTo(new Version(1, 2, 0))
			+ " " + new Version(3, 1).Equals(new Version(3, 1)) + " " + (new Version(3, 1).GetHashCode() == new Version(3, 1).GetHashCode()));
		Console.WriteLine(Version.TryParse("1.2.3.4.5", out _) + " " + Version.TryParse("1", out _) + " " + Version.TryParse("1.-2", out _) + " " + Version.TryParse(" 4 . 5 ", out Version? parsed) + " " + parsed);
		try
		{
			Version.Parse("x.y");
		}
		catch (Exception exception)
		{
			Console.WriteLine(exception.GetType().Name);
		}
	}
}
