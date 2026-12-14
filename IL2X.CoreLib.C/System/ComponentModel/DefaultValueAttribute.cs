using System.Globalization;

namespace System.ComponentModel
{
	/// <summary>The value a property, field or parameter has when nothing else is said.</summary>
	[AttributeUsage(AttributeTargets.All)]
	public class DefaultValueAttribute : Attribute
	{
		private object? _value;

		/// <summary>
		/// The value that the converter of the type makes of the text; null when the text cannot be converted.
		/// </summary>
		public DefaultValueAttribute(Type type, string? value)
		{
			if (type == null) return;

			try
			{
				if (TryConvert(type, value, out object? converted))
				{
					_value = converted;
				}
				else if (type.IsSubclassOf(typeof(Enum)) && value != null)
				{
					_value = Enum.Parse(type, value, true);
				}
				else if (type == typeof(TimeSpan) && value != null)
				{
					_value = TimeSpan.Parse(value);
				}
				else
				{
					_value = Convert.ChangeType(value, type, CultureInfo.InvariantCulture);
				}
			}
			catch
			{
			}
		}

		private static bool TryConvert(Type type, string? value, out object? converted)
		{
			converted = null;
			try
			{
				converted = TypeDescriptor.GetConverter(type).ConvertFromInvariantString(value!);
			}
			catch
			{
				return false;
			}
			return true;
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

		[CLSCompliant(false)]
		public DefaultValueAttribute(sbyte value) { _value = value; }

		[CLSCompliant(false)]
		public DefaultValueAttribute(ushort value) { _value = value; }

		[CLSCompliant(false)]
		public DefaultValueAttribute(uint value) { _value = value; }

		[CLSCompliant(false)]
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
