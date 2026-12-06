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
	/// because the array it returns is of that type. Parsing and the format strings of ToString are not supported.
	/// </summary>
	public abstract unsafe class Enum : ValueType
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
