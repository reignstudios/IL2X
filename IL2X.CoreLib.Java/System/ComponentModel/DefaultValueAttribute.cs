namespace System.ComponentModel
{
	/// <summary>The value a property, field or parameter has when nothing else is said.</summary>
	[AttributeUsage(AttributeTargets.All)]
	public class DefaultValueAttribute : Attribute
	{
		private object? _value;

		/// <summary>
		/// The value the text is as the type. Deviation from .NET: this target has no type converters, so only
		/// a text stays a value; for every other type the value is null.
		/// </summary>
		public DefaultValueAttribute(Type type, string? value)
		{
			if (type == typeof(string)) _value = value;
		}

		public DefaultValueAttribute(char value) { _value = value; }

		public DefaultValueAttribute(byte value) { _value = value; }

		public DefaultValueAttribute(short value) { _value = value; }

		public DefaultValueAttribute(int value) { _value = value; }

		public DefaultValueAttribute(long value) { _value = value; }

		public DefaultValueAttribute(float value) { _value = value; }

		public DefaultValueAttribute(double value) { _value = value; }

		public DefaultValueAttribute(bool value) { _value = value; }

		public DefaultValueAttribute(string? value) { _value = value; }

		public DefaultValueAttribute(object? value) { _value = value; }

		public DefaultValueAttribute(sbyte value) { _value = value; }

		public DefaultValueAttribute(ushort value) { _value = value; }

		public DefaultValueAttribute(uint value) { _value = value; }

		public DefaultValueAttribute(ulong value) { _value = value; }

		public virtual object? Value => _value;

		public override bool Equals(object? obj)
		{
			if (obj == this) return true;
			if (obj is not DefaultValueAttribute other) return false;
			if (Value == null) return other.Value == null;
			return Value.Equals(other.Value);
		}

		public override int GetHashCode() => base.GetHashCode();

		protected void SetValue(object? value)
		{
			_value = value;
		}
	}
}
