using IL2X.Runtime;

namespace System
{
	/// <summary>What kind of value a type holds, for the types <see cref="Convert"/> converts between.</summary>
	public enum TypeCode
	{
		Empty = 0,
		Object = 1,
		DBNull = 2,
		Boolean = 3,
		Char = 4,
		SByte = 5,
		Byte = 6,
		Int16 = 7,
		UInt16 = 8,
		Int32 = 9,
		UInt32 = 10,
		Int64 = 11,
		UInt64 = 12,
		Single = 13,
		Double = 14,
		Decimal = 15,
		DateTime = 16,
		String = 18
	}

	/// <summary>
	/// A value that can be converted to the base types: what <see cref="Convert.ChangeType(object, Type)"/> asks.
	/// The numbers, bool, char, string, DateTime, DBNull and the enums implement it. Format providers are ignored.
	/// </summary>
	public interface IConvertible
	{
		TypeCode GetTypeCode();
		bool ToBoolean(IFormatProvider? provider);
		char ToChar(IFormatProvider? provider);
		sbyte ToSByte(IFormatProvider? provider);
		byte ToByte(IFormatProvider? provider);
		short ToInt16(IFormatProvider? provider);
		ushort ToUInt16(IFormatProvider? provider);
		int ToInt32(IFormatProvider? provider);
		uint ToUInt32(IFormatProvider? provider);
		long ToInt64(IFormatProvider? provider);
		ulong ToUInt64(IFormatProvider? provider);
		float ToSingle(IFormatProvider? provider);
		double ToDouble(IFormatProvider? provider);
		decimal ToDecimal(IFormatProvider? provider);
		DateTime ToDateTime(IFormatProvider? provider);
		string ToString(IFormatProvider? provider);
		object ToType(Type conversionType, IFormatProvider? provider);
	}

	public readonly partial struct Boolean : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.Boolean;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => this;
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'Boolean' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct Char : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.Char;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => this;
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'Char' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct SByte : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.SByte;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => this;
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'SByte' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct Byte : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.Byte;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => this;
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'Byte' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct Int16 : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.Int16;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => this;
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'Int16' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct UInt16 : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.UInt16;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => this;
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'UInt16' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct Int32 : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.Int32;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => this;
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'Int32' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct UInt32 : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.UInt32;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => this;
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'UInt32' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct Int64 : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.Int64;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => this;
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'Int64' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct UInt64 : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.UInt64;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => this;
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'UInt64' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct Single : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.Single;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => this;
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'Single' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct Double : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.Double;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => this;
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'Double' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly unsafe partial struct Decimal : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.Decimal;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => this;
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'Decimal' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public readonly partial struct DateTime : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.DateTime;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'Boolean'.");
		char IConvertible.ToChar(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'Char'.");
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'SByte'.");
		byte IConvertible.ToByte(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'Byte'.");
		short IConvertible.ToInt16(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'Int16'.");
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'UInt16'.");
		int IConvertible.ToInt32(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'Int32'.");
		uint IConvertible.ToUInt32(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'UInt32'.");
		long IConvertible.ToInt64(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'Int64'.");
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'UInt64'.");
		float IConvertible.ToSingle(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'Single'.");
		double IConvertible.ToDouble(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'Double'.");
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'DateTime' to 'Decimal'.");
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => this;
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public sealed unsafe partial class String : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.String;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => Convert.ToBoolean(this);
		char IConvertible.ToChar(IFormatProvider? provider) => Convert.ToChar(this);
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => Convert.ToSByte(this);
		byte IConvertible.ToByte(IFormatProvider? provider) => Convert.ToByte(this);
		short IConvertible.ToInt16(IFormatProvider? provider) => Convert.ToInt16(this);
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => Convert.ToUInt16(this);
		int IConvertible.ToInt32(IFormatProvider? provider) => Convert.ToInt32(this);
		uint IConvertible.ToUInt32(IFormatProvider? provider) => Convert.ToUInt32(this);
		long IConvertible.ToInt64(IFormatProvider? provider) => Convert.ToInt64(this);
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => Convert.ToUInt64(this);
		float IConvertible.ToSingle(IFormatProvider? provider) => Convert.ToSingle(this);
		double IConvertible.ToDouble(IFormatProvider? provider) => Convert.ToDouble(this);
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => Convert.ToDecimal(this);
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => Convert.ToDateTime(this);
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public abstract unsafe partial class Enum : IConvertible
	{
		/// <summary>The number of the value, and whether its type is unsigned.</summary>
		private long Number(out bool isUnsigned)
		{
			isUnsigned = (ReflectionNative.EnumTypeFlags(RuntimeNative.ObjectType(this)) & ReflectionNative.EnumUnsigned) != 0;
			return ReflectionNative.BoxedIntegerValue(this, !isUnsigned);
		}

		/// <summary>The type code of the integer type the values are stored as.</summary>
		public TypeCode GetTypeCode()
		{
			void* type = RuntimeNative.ObjectType(this);
			bool isUnsigned = (ReflectionNative.EnumTypeFlags(type) & ReflectionNative.EnumUnsigned) != 0;
			switch (ReflectionNative.TypeValueSize(type))
			{
				case 1: return isUnsigned ? TypeCode.Byte : TypeCode.SByte;
				case 2: return isUnsigned ? TypeCode.UInt16 : TypeCode.Int16;
				case 4: return isUnsigned ? TypeCode.UInt32 : TypeCode.Int32;
				default: return isUnsigned ? TypeCode.UInt64 : TypeCode.Int64;
			}
		}

		bool IConvertible.ToBoolean(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToBoolean((ulong)number) : Convert.ToBoolean(number);
		}

		char IConvertible.ToChar(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToChar((ulong)number) : Convert.ToChar(number);
		}

		sbyte IConvertible.ToSByte(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToSByte((ulong)number) : Convert.ToSByte(number);
		}

		byte IConvertible.ToByte(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToByte((ulong)number) : Convert.ToByte(number);
		}

		short IConvertible.ToInt16(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToInt16((ulong)number) : Convert.ToInt16(number);
		}

		ushort IConvertible.ToUInt16(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToUInt16((ulong)number) : Convert.ToUInt16(number);
		}

		int IConvertible.ToInt32(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToInt32((ulong)number) : Convert.ToInt32(number);
		}

		uint IConvertible.ToUInt32(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToUInt32((ulong)number) : Convert.ToUInt32(number);
		}

		long IConvertible.ToInt64(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToInt64((ulong)number) : Convert.ToInt64(number);
		}

		ulong IConvertible.ToUInt64(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToUInt64((ulong)number) : Convert.ToUInt64(number);
		}

		float IConvertible.ToSingle(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToSingle((ulong)number) : Convert.ToSingle(number);
		}

		double IConvertible.ToDouble(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToDouble((ulong)number) : Convert.ToDouble(number);
		}

		decimal IConvertible.ToDecimal(IFormatProvider? provider)
		{
			long number = Number(out bool isUnsigned);
			return isUnsigned ? Convert.ToDecimal((ulong)number) : Convert.ToDecimal(number);
		}

		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Invalid cast from 'Enum' to 'DateTime'.");
		string IConvertible.ToString(IFormatProvider? provider) => ToString();
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}

	public sealed partial class DBNull : IConvertible
	{
		public TypeCode GetTypeCode() => TypeCode.DBNull;
		bool IConvertible.ToBoolean(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		char IConvertible.ToChar(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		sbyte IConvertible.ToSByte(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		byte IConvertible.ToByte(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		short IConvertible.ToInt16(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		ushort IConvertible.ToUInt16(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		int IConvertible.ToInt32(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		uint IConvertible.ToUInt32(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		long IConvertible.ToInt64(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		ulong IConvertible.ToUInt64(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		float IConvertible.ToSingle(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		double IConvertible.ToDouble(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		decimal IConvertible.ToDecimal(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new InvalidCastException("Object cannot be cast from DBNull to other types.");
		public string ToString(IFormatProvider? provider) => string.Empty;
		object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => Convert.DefaultToType(this, conversionType, provider);
	}
}
