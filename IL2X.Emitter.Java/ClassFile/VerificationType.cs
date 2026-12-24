using System.Collections.Concurrent;

namespace IL2X.Emitter.Java.ClassFile;

/// <summary>The kinds of values the verifier of the JVM tells apart. The numbers are the tags of a stack map frame.</summary>
public enum VerificationKind : byte
{
	/// <summary>Nothing that can be used: the second half of a long or a double, or a variable without a value.</summary>
	Top = 0,

	/// <summary>boolean, byte, char, short and int: the JVM computes with all of them as int.</summary>
	Integer = 1,
	Float = 2,
	Double = 3,
	Long = 4,

	/// <summary>The reference null, which fits every class.</summary>
	Null = 5,

	/// <summary>The object of a constructor before the constructor of its base class was called.</summary>
	UninitializedThis = 6,

	/// <summary>A reference to an object or an array.</summary>
	Object = 7,

	/// <summary>What <c>new</c> gives until the constructor was called.</summary>
	Uninitialized = 8
}

/// <summary>The type of a value on the operand stack or in a local variable, as the verifier of the JVM sees it.</summary>
public readonly struct VerificationType : IEquatable<VerificationType>
{
	private VerificationType(VerificationKind kind, string? className = null, int newSite = -1)
	{
		Kind = kind;
		ClassName = className;
		NewSite = newSite;
	}

	public VerificationKind Kind { get; }

	/// <summary>Of an <see cref="VerificationKind.Object"/>: the internal name of its class, or the descriptor of its array type.</summary>
	public string? ClassName { get; }

	/// <summary>Of an <see cref="VerificationKind.Uninitialized"/>: the number of the <c>new</c> instruction that made it.</summary>
	internal int NewSite { get; }

	public static VerificationType Top => new(VerificationKind.Top);
	public static VerificationType Integer => new(VerificationKind.Integer);
	public static VerificationType Float => new(VerificationKind.Float);
	public static VerificationType Long => new(VerificationKind.Long);
	public static VerificationType Double => new(VerificationKind.Double);
	public static VerificationType Null => new(VerificationKind.Null);
	public static VerificationType UninitializedThis => new(VerificationKind.UninitializedThis);

	public static VerificationType Object(string className) => new(VerificationKind.Object, className);

	internal static VerificationType Uninitialized(int newSite) => new(VerificationKind.Uninitialized, null, newSite);

	/// <summary>A long or a double: two entries of the operand stack and two local variables.</summary>
	public bool IsWide => Kind is VerificationKind.Long or VerificationKind.Double;

	public int Slots => IsWide ? 2 : 1;

	public bool IsReference => Kind is VerificationKind.Null or VerificationKind.Object or VerificationKind.Uninitialized or VerificationKind.UninitializedThis;

	public bool Equals(VerificationType other) => Kind == other.Kind && ClassName == other.ClassName && NewSite == other.NewSite;
	public override bool Equals(object? obj) => obj is VerificationType other && Equals(other);
	public override int GetHashCode() => HashCode.Combine(Kind, ClassName, NewSite);
	public static bool operator ==(VerificationType left, VerificationType right) => left.Equals(right);
	public static bool operator !=(VerificationType left, VerificationType right) => !left.Equals(right);

	public override string ToString() => Kind switch
	{
		VerificationKind.Object => ClassName!,
		VerificationKind.Uninitialized => "new#" + NewSite,
		_ => Kind.ToString().ToLowerInvariant()
	};
}

/// <summary>The parameters and the result of a method, read from its descriptor.</summary>
public sealed class MethodSignature
{
	internal MethodSignature(VerificationType[] parameters, VerificationType? result)
	{
		Parameters = parameters;
		Result = result;
		foreach (var parameter in parameters) ParameterSlots += parameter.Slots;
	}

	public IReadOnlyList<VerificationType> Parameters { get; }

	/// <summary>Null for a method that returns nothing.</summary>
	public VerificationType? Result { get; }

	/// <summary>The local variables the parameters take, the object of an instance method not counted.</summary>
	public int ParameterSlots { get; }
}

/// <summary>
/// Reads the descriptors of the JVM: <c>I</c>, <c>Ljava/lang/String;</c>, <c>[J</c> for a field,
/// <c>(ILjava/lang/Object;)V</c> for a method.
/// </summary>
public static class Descriptors
{
	private static readonly ConcurrentDictionary<string, MethodSignature> signatures = new();

	/// <summary>The type the verifier gives a value with this field descriptor.</summary>
	public static VerificationType TypeOf(string descriptor)
	{
		int end = 0;
		var type = Read(descriptor, ref end);
		if (end != descriptor.Length) throw new ArgumentException($"'{descriptor}' is not the descriptor of one type");
		return type;
	}

	public static MethodSignature Method(string descriptor) => signatures.GetOrAdd(descriptor, static text =>
	{
		if (text.Length < 3 || text[0] != '(') throw new ArgumentException($"'{text}' is not the descriptor of a method");
		var parameters = new List<VerificationType>();
		int position = 1;
		while (position < text.Length && text[position] != ')') parameters.Add(Read(text, ref position));
		if (position >= text.Length - 1) throw new ArgumentException($"'{text}' is not the descriptor of a method");
		++position;
		if (text[position] == 'V' && position == text.Length - 1) return new MethodSignature([.. parameters], null);
		var result = Read(text, ref position);
		if (position != text.Length) throw new ArgumentException($"'{text}' is not the descriptor of a method");
		return new MethodSignature([.. parameters], result);
	});

	/// <summary>The descriptor of a class given by its internal name, or of an array type given by its descriptor.</summary>
	public static string OfClass(string className) => className.StartsWith('[') ? className : "L" + className + ";";

	/// <summary>The name a class constant has for a reference type: the internal name of a class, the descriptor of an array type.</summary>
	public static string ClassNameOf(string descriptor) => descriptor[0] switch
	{
		'L' => descriptor[1..^1],
		'[' => descriptor,
		_ => throw new ArgumentException($"'{descriptor}' is not the descriptor of a reference type")
	};

	public static bool IsReference(string descriptor) => descriptor[0] is 'L' or '[';

	private static VerificationType Read(string text, ref int position)
	{
		int start = position;
		if (position >= text.Length) throw new ArgumentException($"'{text}' ends in the middle of a type");
		switch (text[position++])
		{
			case 'Z' or 'B' or 'C' or 'S' or 'I': return VerificationType.Integer;
			case 'J': return VerificationType.Long;
			case 'F': return VerificationType.Float;
			case 'D': return VerificationType.Double;
			case 'L':
			{
				int end = text.IndexOf(';', position);
				if (end < 0) throw new ArgumentException($"'{text}' has a class name without its end");
				string name = text[position..end];
				position = end + 1;
				return VerificationType.Object(name);
			}
			case '[':
			{
				while (position < text.Length && text[position] == '[') ++position;
				Read(text, ref position);
				return VerificationType.Object(text[start..position]);
			}
			default: throw new ArgumentException($"'{text}' is not a descriptor: '{text[start]}' names no type");
		}
	}
}
