using System.Runtime.CompilerServices;
using IL2X;
using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// Base of all value types.
	/// Deviation from .NET: Equals and GetHashCode are not implemented here with reflection. The compiler
	/// generates field by field overrides for every value type that does not override them itself
	/// (see IL2X.Runtime.ValueTypeHelpers), which gives the same results for Equals; hash codes differ.
	/// </summary>
	public abstract class ValueType
	{
	}

	/// <summary>
	/// Base of all enums. Equals and GetHashCode are generated like those of other value types.
	/// Deviations from .NET: the names of the members are part of the program only when it uses them (ToString,
	/// GetNames, ...), and not at all when type names are stripped from the build: ToString returns the number then.
	/// GetNames and GetValues return nothing then. GetValues(Type) needs a type the compiler knows (typeof(E)),
	/// because the array it returns is of that type. Parsing finds nothing by name then either (numbers still parse).
	/// The underlying type is known by its size and sign only: an enum of char or bool, which C# cannot declare,
	/// is taken for one of ushort or byte.
	/// </summary>
	public abstract unsafe partial class Enum : ValueType, IComparable
	{
		/// <summary>The name of the member with the value, the names of the set members of a [Flags] enum, or the number.</summary>
		public override string ToString()
		{
			void* type = RuntimeNative.ObjectType(this);
			uint flags = ReflectionNative.EnumTypeFlags(type);
			bool isUnsigned = (flags & ReflectionNative.EnumUnsigned) != 0;
			long value = ReflectionNative.BoxedIntegerValue(this, !isUnsigned);
			int count = ReflectionNative.EnumCount(type);

			for (int i = 0; i != count; ++i)
			{
				if (ReflectionNative.EnumValue(type, i) == value) return String.CreateFromUtf8(ReflectionNative.EnumName(type, i));
			}

			if ((flags & ReflectionNative.EnumFlags) != 0 && value != 0)
			{
				// like .NET: the members with the largest values first, as long as all of their bits are set
				string? result = null;
				ulong remaining = (ulong)value;
				while (remaining != 0)
				{
					int best = -1;
					ulong bestValue = 0;
					for (int i = 0; i != count; ++i)
					{
						ulong member = (ulong)ReflectionNative.EnumValue(type, i);
						if (member > bestValue && (remaining & member) == member)
						{
							best = i;
							bestValue = member;
						}
					}
					if (best < 0) break;

					string name = String.CreateFromUtf8(ReflectionNative.EnumName(type, best));
					result = result == null ? name : name + ", " + result;
					remaining &= ~bestValue;
				}
				if (remaining == 0 && result != null) return result;
			}

			return isUnsigned ? ((ulong)value).ToString() : value.ToString();
		}

		/// <summary>"G" and "F": like ToString(); "D": the number; "X": the number in hexadecimal digits, two for each byte.</summary>
		public string ToString(string? format)
		{
			if (format == null || format.Length == 0) return ToString();
			if (format.Length == 1)
			{
				void* type = RuntimeNative.ObjectType(this);
				bool isUnsigned = (ReflectionNative.EnumTypeFlags(type) & ReflectionNative.EnumUnsigned) != 0;
				switch (format[0])
				{
					case 'G':
					case 'g':
					case 'F':
					case 'f':
						return ToString();
					case 'D':
					case 'd':
					{
						long value = ReflectionNative.BoxedIntegerValue(this, !isUnsigned);
						return isUnsigned ? ((ulong)value).ToString() : value.ToString();
					}
					case 'X':
					case 'x':
						return ((ulong)ReflectionNative.BoxedIntegerValue(this, false)).ToString("X" + (ReflectionNative.TypeValueSize(type) * 2).ToString());
				}
			}
			throw new FormatException("Format string can be only \"G\", \"g\", \"X\", \"x\", \"F\", \"f\", \"D\" or \"d\".");
		}

		/// <summary>Compares the numbers of two values of the same enum.</summary>
		public int CompareTo(object? target)
		{
			if (target == null) return 1;
			void* type = RuntimeNative.ObjectType(this);
			if (RuntimeNative.ObjectType(target) != type)
			{
				throw new ArgumentException("Object must be the same type as the enum. The type passed in was '" + target.GetType().ToString()
					+ "'; the enum type was '" + GetType().ToString() + "'.");
			}

			if ((ReflectionNative.EnumTypeFlags(type) & ReflectionNative.EnumUnsigned) != 0)
			{
				ulong a = (ulong)ReflectionNative.BoxedIntegerValue(this, false);
				ulong b = (ulong)ReflectionNative.BoxedIntegerValue(target, false);
				return a < b ? -1 : a > b ? 1 : 0;
			}

			long x = ReflectionNative.BoxedIntegerValue(this, true);
			long y = ReflectionNative.BoxedIntegerValue(target, true);
			return x < y ? -1 : x > y ? 1 : 0;
		}

		/// <summary>The integer type the values of an enum are stored as (see the class for the limits of this).</summary>
		public static Type GetUnderlyingType(Type enumType)
		{
			void* type = EnumHandle(enumType);
			bool isUnsigned = (ReflectionNative.EnumTypeFlags(type) & ReflectionNative.EnumUnsigned) != 0;
			switch (ReflectionNative.TypeValueSize(type))
			{
				case 1: return isUnsigned ? typeof(byte) : typeof(sbyte);
				case 2: return isUnsigned ? typeof(ushort) : typeof(short);
				case 4: return isUnsigned ? typeof(uint) : typeof(int);
				default: return isUnsigned ? typeof(ulong) : typeof(long);
			}
		}

		/// <summary>A value of an enum type that is only known when the program runs, in a box.</summary>
		internal static object BoxValue(void* type, long value)
		{
			switch (ReflectionNative.TypeValueSize(type))
			{
				case 1:
				{
					byte bits = (byte)value;
					return ReflectionNative.BoxBytes(type, &bits, 1);
				}
				case 2:
				{
					ushort bits = (ushort)value;
					return ReflectionNative.BoxBytes(type, &bits, 2);
				}
				case 4:
				{
					uint bits = (uint)value;
					return ReflectionNative.BoxBytes(type, &bits, 4);
				}
				default:
					return ReflectionNative.BoxBytes(type, &value, 8);
			}
		}

		public static object ToObject(Type enumType, long value) => BoxValue(EnumHandle(enumType), value);
		public static object ToObject(Type enumType, int value) => BoxValue(EnumHandle(enumType), value);
		public static object ToObject(Type enumType, ulong value) => BoxValue(EnumHandle(enumType), (long)value);

		/// <summary>The value of an enum for an integer or for a value of an enum, in a box.</summary>
		public static object ToObject(Type enumType, object value)
		{
			void* type = EnumHandle(enumType);
			if (value == null) throw new ArgumentNullException("value");

			switch (value)
			{
				case int i: return BoxValue(type, i);
				case uint u: return BoxValue(type, u);
				case long l: return BoxValue(type, l);
				case ulong ul: return BoxValue(type, (long)ul);
				case short s: return BoxValue(type, s);
				case ushort us: return BoxValue(type, us);
				case byte b: return BoxValue(type, b);
				case sbyte sb: return BoxValue(type, sb);
				case char c: return BoxValue(type, c);
				case bool flag: return BoxValue(type, flag ? 1 : 0);
				case Enum e: return BoxValue(type, ReflectionNative.BoxedIntegerValue(e, true));
				default: throw new ArgumentException("The value passed in must be an enum base or an underlying type for an enum, such as an Int32.", "value");
			}
		}

		// ---- parsing ----

		/// <summary>
		/// The number of the text: a number, the name of a member, or names separated by commas, the values of
		/// which are combined. Like .NET, a number that no member has is a value of the enum as well.
		/// </summary>
		private static bool TryParseNumber(void* type, string? text, bool ignoreCase, out long result, out bool overflow)
		{
			result = 0;
			overflow = false;
			if (text == null) return false;

			int start = 0;
			int end = text.Length;
			while (start != end && char.IsWhiteSpace(text[start])) ++start;
			while (end != start && char.IsWhiteSpace(text[end - 1])) --end;
			if (start == end) return false;

			bool isUnsigned = (ReflectionNative.EnumTypeFlags(type) & ReflectionNative.EnumUnsigned) != 0;
			char first = text[start];
			if ((first >= '0' && first <= '9') || first == '-' || first == '+')
			{
				string number = text.Substring(start, end - start);
				int bits = ReflectionNative.TypeValueSize(type) * 8;
				if (isUnsigned)
				{
					if (ulong.TryParse(number, out ulong unsignedValue))
					{
						if (bits < 64 && unsignedValue >> bits != 0)
						{
							overflow = true;
							return false;
						}
						result = (long)unsignedValue;
						return true;
					}
				}
				else if (long.TryParse(number, out long signedValue))
				{
					if (bits < 64 && (signedValue < -(1L << (bits - 1)) || signedValue > (1L << (bits - 1)) - 1))
					{
						overflow = true;
						return false;
					}
					result = signedValue;
					return true;
				}
				// not a number: perhaps a name after all, like .NET
			}

			int count = ReflectionNative.EnumCount(type);
			string[] names = new string[count];
			for (int i = 0; i != count; ++i) names[i] = String.CreateFromUtf8(ReflectionNative.EnumName(type, i));

			long combined = 0;
			int position = start;
			while (true)
			{
				int comma = text.IndexOf(',', position, end - position);
				int nameEnd = comma >= 0 ? comma : end;
				int nameStart = position;
				while (nameStart != nameEnd && char.IsWhiteSpace(text[nameStart])) ++nameStart;
				while (nameEnd != nameStart && char.IsWhiteSpace(text[nameEnd - 1])) --nameEnd;

				int found = -1;
				for (int i = 0; i != count && found < 0; ++i)
				{
					string name = names[i];
					if (name.Length == nameEnd - nameStart
						&& string.Compare(name, 0, text, nameStart, name.Length, ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) == 0)
					{
						found = i;
					}
				}
				if (found < 0) return false;

				combined |= ReflectionNative.EnumValue(type, found);
				if (comma < 0) break;
				position = comma + 1;
			}

			result = combined;
			return true;
		}

		public static bool TryParse(Type enumType, string? value, bool ignoreCase, out object? result)
		{
			void* type = EnumHandle(enumType);
			if (TryParseNumber(type, value, ignoreCase, out long number, out _))
			{
				result = BoxValue(type, number);
				return true;
			}
			result = null;
			return false;
		}

		public static bool TryParse(Type enumType, string? value, out object? result) => TryParse(enumType, value, false, out result);

		public static bool TryParse<TEnum>(string? value, bool ignoreCase, out TEnum result) where TEnum : struct
		{
			result = default;
			if (!TryParseNumber(EnumHandle(typeof(TEnum)), value, ignoreCase, out long number, out _)) return false;

			switch (Unsafe.SizeOf<TEnum>())
			{
				case 1: Unsafe.As<TEnum, byte>(ref result) = (byte)number; break;
				case 2: Unsafe.As<TEnum, ushort>(ref result) = (ushort)number; break;
				case 4: Unsafe.As<TEnum, uint>(ref result) = (uint)number; break;
				default: Unsafe.As<TEnum, long>(ref result) = number; break;
			}
			return true;
		}

		public static bool TryParse<TEnum>(string? value, out TEnum result) where TEnum : struct => TryParse(value, false, out result);

		public static bool TryParse<TEnum>(ReadOnlySpan<char> value, bool ignoreCase, out TEnum result) where TEnum : struct => TryParse(value.ToString(), ignoreCase, out result);

		public static bool TryParse<TEnum>(ReadOnlySpan<char> value, out TEnum result) where TEnum : struct => TryParse(value.ToString(), false, out result);

		public static bool TryParse(Type enumType, ReadOnlySpan<char> value, bool ignoreCase, out object? result) => TryParse(enumType, value.ToString(), ignoreCase, out result);

		public static bool TryParse(Type enumType, ReadOnlySpan<char> value, out object? result) => TryParse(enumType, value.ToString(), false, out result);

		public static object Parse(Type enumType, string value, bool ignoreCase)
		{
			void* type = EnumHandle(enumType);
			if (value == null) throw new ArgumentNullException("value");
			if (TryParseNumber(type, value, ignoreCase, out long number, out bool overflow)) return BoxValue(type, number);
			if (overflow) throw new OverflowException("Value was either too large or too small for the enum.");
			throw new ArgumentException(value.Trim().Length == 0 ? "Must specify valid information for parsing in the string." : "Requested value '" + value + "' was not found.", "value");
		}

		public static object Parse(Type enumType, string value) => Parse(enumType, value, false);

		public static TEnum Parse<TEnum>(string value, bool ignoreCase) where TEnum : struct
		{
			if (value == null) throw new ArgumentNullException("value");
			if (TryParse(value, ignoreCase, out TEnum result)) return result;

			TryParseNumber(EnumHandle(typeof(TEnum)), value, ignoreCase, out _, out bool overflow);
			if (overflow) throw new OverflowException("Value was either too large or too small for the enum.");
			throw new ArgumentException(value.Trim().Length == 0 ? "Must specify valid information for parsing in the string." : "Requested value '" + value + "' was not found.", "value");
		}

		public static TEnum Parse<TEnum>(string value) where TEnum : struct => Parse<TEnum>(value, false);

		/// <summary>The names of the members of an enum, ordered by their values taken as unsigned numbers, like in .NET.</summary>
		public static string[] GetNames(Type enumType)
		{
			void* type = EnumHandle(enumType);
			int[] order = MembersByValue(type);
			string[] names = new string[order.Length];
			for (int i = 0; i != order.Length; ++i) names[i] = String.CreateFromUtf8(ReflectionNative.EnumName(type, order[i]));
			return names;
		}

		public static string[] GetNames<TEnum>() where TEnum : struct, Enum => GetNames(typeof(TEnum));

		/// <summary>
		/// The name of the member of an enum with a value, or null when there is none. The value is one of the
		/// enum or an integer.
		/// </summary>
		public static string? GetName(Type enumType, object value)
		{
			void* type = EnumHandle(enumType);
			if (value == null) throw new ArgumentNullException("value");

			long number;
			if (value is Enum)
			{
				if (RuntimeNative.ObjectType(value) != type) throw new ArgumentException("Object must be the same type as the enum.", "value");
				number = ReflectionNative.BoxedIntegerValue(value, (ReflectionNative.EnumTypeFlags(type) & ReflectionNative.EnumUnsigned) == 0);
			}
			else
			{
				switch (value)
				{
					case int i: number = i; break;
					case uint u: number = u; break;
					case long l: number = l; break;
					case ulong ul: number = (long)ul; break;
					case short s: number = s; break;
					case ushort us: number = us; break;
					case byte b: number = b; break;
					case sbyte sb: number = sb; break;
					default: throw new ArgumentException("The value passed in must be an enum base or an underlying type for an enum, such as an Int32.", "value");
				}
			}

			int count = ReflectionNative.EnumCount(type);
			for (int i = 0; i != count; ++i)
			{
				if (ReflectionNative.EnumValue(type, i) == number) return String.CreateFromUtf8(ReflectionNative.EnumName(type, i));
			}
			return null;
		}

		public static string? GetName<TEnum>(TEnum value) where TEnum : struct, Enum => GetName(typeof(TEnum), value);

		/// <summary>Whether an enum has a member with the value (one of the enum or an integer) or, for a string, with that name.</summary>
		public static bool IsDefined(Type enumType, object value)
		{
			if (value is string name)
			{
				string[] names = GetNames(enumType);
				for (int i = 0; i != names.Length; ++i)
				{
					if (names[i] == name) return true;
				}
				return false;
			}
			return GetName(enumType, value) != null;
		}

		public static bool IsDefined<TEnum>(TEnum value) where TEnum : struct, Enum => GetName(typeof(TEnum), value) != null;

		/// <summary>The values of the members of an enum, ordered as unsigned numbers, like in .NET.</summary>
		public static TEnum[] GetValues<TEnum>() where TEnum : struct, Enum
		{
			void* type = EnumHandle(typeof(TEnum));
			int[] order = MembersByValue(type);
			TEnum[] values = new TEnum[order.Length];
			for (int i = 0; i != order.Length; ++i)
			{
				long value = ReflectionNative.EnumValue(type, order[i]);
				switch (Unsafe.SizeOf<TEnum>())
				{
					case 1: Unsafe.As<TEnum, byte>(ref values[i]) = (byte)value; break;
					case 2: Unsafe.As<TEnum, ushort>(ref values[i]) = (ushort)value; break;
					case 4: Unsafe.As<TEnum, uint>(ref values[i]) = (uint)value; break;
					default: Unsafe.As<TEnum, long>(ref values[i]) = value; break;
				}
			}
			return values;
		}

		/// <summary>
		/// The values of the members of an enum as an array of the enum type.
		/// Deviation from .NET: only supported where the argument is typeof(E); the compiler calls
		/// <see cref="GetValues{TEnum}()"/> then. An array of a type that is only known when the program runs cannot be created.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.EnumGetValues)]
		public static Array GetValues(Type enumType)
		{
			EnumHandle(enumType);
			throw new NotSupportedException("Enum.GetValues(Type) is only supported where the type is known when the program is compiled (typeof(X)); use Enum.GetValues<TEnum>().");
		}

		/// <summary>Whether an enum is one of flags ([Flags]), whose values are combinations of its members.</summary>
		internal static bool IsFlags(Type enumType) => (ReflectionNative.EnumTypeFlags(EnumHandle(enumType)) & ReflectionNative.EnumFlags) != 0;

		private static void* EnumHandle(Type enumType)
		{
			if (enumType == null) throw new ArgumentNullException("enumType");
			if (!enumType.IsEnum) throw new ArgumentException("Type provided must be an Enum.", "enumType");
			return enumType._handle;
		}

		/// <summary>The indices of the members of an enum, ordered by value; members with the same value stay in declaration order.</summary>
		private static int[] MembersByValue(void* type)
		{
			int count = ReflectionNative.EnumCount(type);
			int[] order = new int[count];
			for (int i = 0; i != count; ++i)
			{
				ulong value = (ulong)ReflectionNative.EnumValue(type, i);
				int position = i;
				while (position != 0 && (ulong)ReflectionNative.EnumValue(type, order[position - 1]) > value)
				{
					order[position] = order[position - 1];
					--position;
				}
				order[position] = i;
			}
			return order;
		}

		/// <summary>All bits of the flag are set in this value.</summary>
		public bool HasFlag(Enum flag)
		{
			if (flag == null) throw new ArgumentNullException(nameof(flag));
			if (RuntimeNative.ObjectType(flag) != RuntimeNative.ObjectType(this)) throw new ArgumentException("The flag is of another enum type.", nameof(flag));

			long bits = ReflectionNative.BoxedIntegerValue(flag, false);
			return (ReflectionNative.BoxedIntegerValue(this, false) & bits) == bits;
		}
	}

	public struct Void
	{
	}
}
