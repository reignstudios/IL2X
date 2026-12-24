using IL2X;

namespace System
{
	/// <summary>
	/// The base of the enums. An enum as an object is an object of the class of its type, which holds the
	/// number; the names of its members come from the Type of the enum.
	/// </summary>
	public abstract partial class Enum : ValueType, IComparable, IFormattable
	{
		// What the class of every enum has, written by the compiler (JavaTypeEmitter.EmitEnumMethods).

		/// <summary>The number of the enum as 64 bits: a signed one with its sign, an unsigned one without.</summary>
		[NativeExtern(NativeTarget.Java, "virtual System/Enum.$bits()J")]
		internal static extern long Bits(Enum value);

		/// <summary>A new object of the same enum type with another number.</summary>
		[NativeExtern(NativeTarget.Java, "virtual System/Enum.$with(J)LSystem/Enum;")]
		private static extern Enum With(Enum like, long bits);

		private RuntimeType Described => (RuntimeType)GetType();

		/// <summary>The enum is marked [Flags].</summary>
		internal static bool IsFlags(Type enumType) => Require(enumType).IsFlagsEnum;

		private static RuntimeType Require(Type enumType)
		{
			if (enumType is null) throw new ArgumentNullException("enumType");
			if (!enumType.IsEnum) throw new ArgumentException("Type provided must be an Enum.", "enumType");
			return (RuntimeType)enumType;
		}

		private static bool IsUnsigned64(RuntimeType type) => type.GetEnumUnderlyingType().FullName == "System.UInt64";

		private static string Digits(RuntimeType type, long bits) => IsUnsigned64(type) ? ((ulong)bits).ToString() : bits.ToString();

		private static string? NameOf(RuntimeType type, long bits)
		{
			long[] values = type.EnumValues;
			for (int i = 0; i != values.Length; ++i)
			{
				if (values[i] == bits) return type.EnumNames[i];
			}
			return null;
		}

		/// <summary>The names of the flags a number is made of, or null when it is not made of flags of the enum alone.</summary>
		private static string? FlagNames(RuntimeType type, long bits)
		{
			if (bits == 0) return null;
			long[] values = type.EnumValues;
			string[] names = type.EnumNames;

			// the members are in the order of their values: the largest flags are taken first, as .NET does
			string? text = null;
			long left = bits;
			for (int i = values.Length - 1; i >= 0 && left != 0; --i)
			{
				long value = values[i];
				if (value == 0 || (left & value) != value) continue;
				left &= ~value;
				text = text == null ? names[i] : names[i] + ", " + text;
			}
			return left == 0 ? text : null;
		}

		private static string Format(RuntimeType type, long bits)
		{
			return NameOf(type, bits) ?? (type.IsFlagsEnum ? FlagNames(type, bits) : null) ?? Digits(type, bits);
		}

		public override string ToString() => Format(Described, Bits(this));

		public string ToString(string? format, IFormatProvider? provider) => ToString(format);

		public string ToString(string? format)
		{
			if (format == null || format.Length == 0) return ToString();
			if (format.Length == 1)
			{
				RuntimeType type = Described;
				long bits = Bits(this);
				switch (format[0])
				{
					case 'G':
					case 'g':
						return Format(type, bits);
					case 'D':
					case 'd':
						return Digits(type, bits);
					case 'F':
					case 'f':
						return NameOf(type, bits) ?? FlagNames(type, bits) ?? Digits(type, bits);
					case 'X':
					case 'x':
						return Hex(bits, HexDigits(type));
				}
			}
			throw new FormatException("Format string can be only \"G\", \"g\", \"X\", \"x\", \"F\", \"f\", \"D\" or \"d\".");
		}

		private static int HexDigits(RuntimeType type)
		{
			switch (type.GetEnumUnderlyingType().FullName)
			{
				case "System.SByte":
				case "System.Byte":
					return 2;
				case "System.Int16":
				case "System.UInt16":
				case "System.Char":
					return 4;
				case "System.Int32":
				case "System.UInt32":
					return 8;
				default:
					return 16;
			}
		}

		private static string Hex(long bits, int digits)
		{
			char[] text = new char[digits];
			for (int i = digits - 1; i >= 0; --i)
			{
				int digit = (int)bits & 0xF;
				text[i] = (char)(digit < 10 ? '0' + digit : 'A' + digit - 10);
				bits >>= 4;
			}
			return new string(text);
		}

		public override bool Equals(object? obj)
		{
			return obj is Enum other && ReferenceEquals(other.GetType(), GetType()) && Bits(other) == Bits(this);
		}

		public override int GetHashCode()
		{
			long bits = Bits(this);
			return HexDigits(Described) == 16 ? (int)bits ^ (int)(bits >> 32) : (int)bits;
		}

		public int CompareTo(object? target)
		{
			if (target == null) return 1;
			if (target is not Enum other || !ReferenceEquals(other.GetType(), GetType()))
			{
				throw new ArgumentException("Object must be the same type as the enum. The type passed in was '" + target.GetType().ToString() + "'; the enum type was '" + GetType().ToString() + "'.");
			}

			long left = Bits(this), right = Bits(other);
			if (left == right) return 0;

			// as .NET has it: the difference for an enum that is stored in 8 or 16 bits, else -1 or 1
			if (HexDigits(Described) <= 4) return (int)(left - right);
			if (IsUnsigned64(Described)) return (ulong)left < (ulong)right ? -1 : 1;
			return left < right ? -1 : 1;
		}

		public bool HasFlag(Enum flag)
		{
			if (flag is null) throw new ArgumentNullException("flag");
			if (!ReferenceEquals(flag.GetType(), GetType()))
			{
				throw new ArgumentException("The argument type, '" + flag.GetType().ToString() + "', is not the same as the enum type '" + GetType().ToString() + "'.");
			}
			long bits = Bits(flag);
			return (Bits(this) & bits) == bits;
		}

		// ---- the members of an enum type ----

		public static Type GetUnderlyingType(Type enumType) => Require(enumType).GetEnumUnderlyingType();
		public static string[] GetNames(Type enumType) => Require(enumType).GetEnumNames();
		public static Array GetValues(Type enumType) => Require(enumType).GetEnumValues();

		public static string[] GetNames<TEnum>() where TEnum : struct, Enum => GetNames(typeof(TEnum));
		public static TEnum[] GetValues<TEnum>() where TEnum : struct, Enum => (TEnum[])GetValues(typeof(TEnum));

		/// <summary>The number an object stands for: an enum of the type, or a number of the type it is stored as.</summary>
		private static long BitsOf(RuntimeType type, object value)
		{
			if (value is null) throw new ArgumentNullException("value");
			if (value is Enum member)
			{
				if (!ReferenceEquals(member.GetType(), type)) throw new ArgumentException("Object must be the same type as the enum. The type passed in was '" + value.GetType().ToString() + "'; the enum type was '" + type.ToString() + "'.");
				return Bits(member);
			}
			if (value is int int32) return int32;
			if (value is uint uint32) return uint32;
			if (value is long int64) return int64;
			if (value is ulong uint64) return (long)uint64;
			if (value is short int16) return int16;
			if (value is ushort uint16) return uint16;
			if (value is sbyte int8) return int8;
			if (value is byte uint8) return uint8;
			throw new ArgumentException("The value passed in must be an enum base or an underlying type for an enum, such as an Int32.", "value");
		}

		public static string? GetName(Type enumType, object value)
		{
			RuntimeType type = Require(enumType);
			return NameOf(type, BitsOf(type, value));
		}

		public static string? GetName<TEnum>(TEnum value) where TEnum : struct, Enum
		{
			return NameOf((RuntimeType)typeof(TEnum), Bits(value));
		}

		public static bool IsDefined(Type enumType, object value)
		{
			RuntimeType type = Require(enumType);
			if (value is string name)
			{
				string[] names = type.EnumNames;
				for (int i = 0; i != names.Length; ++i)
				{
					if (names[i] == name) return true;
				}
				return false;
			}
			return NameOf(type, BitsOf(type, value)) != null;
		}

		public static bool IsDefined<TEnum>(TEnum value) where TEnum : struct, Enum
		{
			return NameOf((RuntimeType)typeof(TEnum), Bits(value)) != null;
		}

		// ---- from text ----

		private static bool TryParseBits(RuntimeType type, string? value, bool ignoreCase, out long bits, out bool wrongFormat)
		{
			bits = 0;
			wrongFormat = false;
			if (value == null) return false;
			value = value.Trim();
			if (value.Length == 0) return false;

			// a number, with or without a sign
			char first = value[0];
			if (char.IsAsciiDigit(first) || first == '-' || first == '+')
			{
				bool negative = first == '-';
				int start = first == '-' || first == '+' ? 1 : 0;
				if (start == value.Length) return false;
				ulong number = 0;
				for (int i = start; i != value.Length; ++i)
				{
					int digit = value[i] - '0';
					if ((uint)digit > 9) return false;
					number = number * 10 + (ulong)digit;
				}
				bits = negative ? -(long)number : (long)number;
				return true;
			}

			string[] names = type.EnumNames;
			long[] values = type.EnumValues;
			string[] parts = value.Split(',');
			for (int p = 0; p != parts.Length; ++p)
			{
				string part = parts[p].Trim();
				bool found = false;
				for (int i = 0; i != names.Length; ++i)
				{
					if (!string.Equals(names[i], part, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal)) continue;
					bits |= values[i];
					found = true;
					break;
				}
				if (!found)
				{
					wrongFormat = true;
					return false;
				}
			}
			return true;
		}

		private static long ParseBits(RuntimeType type, string value, bool ignoreCase)
		{
			if (value is null) throw new ArgumentNullException("value");
			if (TryParseBits(type, value, ignoreCase, out long bits, out _)) return bits;
			if (value.Trim().Length == 0) throw new ArgumentException("Must specify valid information for parsing in the string.", "value");
			throw new ArgumentException("Requested value '" + value + "' was not found.");
		}

		/// <summary>
		/// The value of an enum that is only known as a Type, in a box. Deviation from .NET: only for an enum
		/// the program names (typeof) or boxes a value of; the jar has the class of the boxes of no other
		/// enum, and NotSupportedException is thrown.
		/// </summary>
		private static object Box(RuntimeType type, long bits)
		{
			object? like = IL2X.Runtime.ReflectionNative.BoxBytesOrNull(type);
			if (like == null)
			{
				throw new NotSupportedException("A value of the enum " + type.ToString() + " can only be made from its Type in a program that names the type (typeof) or boxes a value of it.");
			}
			return With((Enum)like, bits);
		}

		public static object ToObject(Type enumType, long value) => Box(Require(enumType), value);
		public static object ToObject(Type enumType, int value) => Box(Require(enumType), value);
		public static object ToObject(Type enumType, ulong value) => Box(Require(enumType), (long)value);

		/// <summary>The value of an enum for an integer or for a value of an enum, in a box.</summary>
		public static object ToObject(Type enumType, object value)
		{
			RuntimeType type = Require(enumType);
			if (value == null) throw new ArgumentNullException("value");

			switch (value)
			{
				case int i: return Box(type, i);
				case uint u: return Box(type, u);
				case long l: return Box(type, l);
				case ulong ul: return Box(type, (long)ul);
				case short s: return Box(type, s);
				case ushort us: return Box(type, us);
				case byte b: return Box(type, b);
				case sbyte sb: return Box(type, sb);
				case char c: return Box(type, c);
				case bool flag: return Box(type, flag ? 1 : 0);
				case Enum e: return Box(type, Bits(e));
				default: throw new ArgumentException("The value passed in must be an enum base or an underlying type for an enum, such as an Int32.", "value");
			}
		}

		public static object Parse(Type enumType, string value) => Parse(enumType, value, false);

		public static object Parse(Type enumType, string value, bool ignoreCase)
		{
			RuntimeType type = Require(enumType);
			return Box(type, ParseBits(type, value, ignoreCase));
		}

		public static bool TryParse(Type enumType, string? value, out object? result) => TryParse(enumType, value, false, out result);

		public static bool TryParse(Type enumType, string? value, bool ignoreCase, out object? result)
		{
			RuntimeType type = Require(enumType);
			if (!TryParseBits(type, value, ignoreCase, out long bits, out _))
			{
				result = null;
				return false;
			}
			result = Box(type, bits);
			return true;
		}

		public static bool TryParse(Type enumType, ReadOnlySpan<char> value, out object? result) => TryParse(enumType, value.ToString(), false, out result);

		public static bool TryParse(Type enumType, ReadOnlySpan<char> value, bool ignoreCase, out object? result) => TryParse(enumType, value.ToString(), ignoreCase, out result);

		public static TEnum Parse<TEnum>(string value) where TEnum : struct => Parse<TEnum>(value, false);

		public static TEnum Parse<TEnum>(string value, bool ignoreCase) where TEnum : struct
		{
			RuntimeType type = Require(typeof(TEnum));
			return (TEnum)(object)With((Enum)(object)default(TEnum), ParseBits(type, value, ignoreCase));
		}

		public static bool TryParse<TEnum>(string? value, out TEnum result) where TEnum : struct => TryParse(value, false, out result);

		public static bool TryParse<TEnum>(ReadOnlySpan<char> value, out TEnum result) where TEnum : struct => TryParse(value.ToString(), false, out result);

		public static bool TryParse<TEnum>(ReadOnlySpan<char> value, bool ignoreCase, out TEnum result) where TEnum : struct => TryParse(value.ToString(), ignoreCase, out result);

		public static bool TryParse<TEnum>(string? value, bool ignoreCase, out TEnum result) where TEnum : struct
		{
			RuntimeType type = Require(typeof(TEnum));
			if (!TryParseBits(type, value, ignoreCase, out long bits, out _))
			{
				result = default;
				return false;
			}
			result = (TEnum)(object)With((Enum)(object)default(TEnum), bits);
			return true;
		}
	}
}
