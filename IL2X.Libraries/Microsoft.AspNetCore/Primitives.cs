using System;
using System.Collections;
using System.Collections.Generic;

namespace Microsoft.Extensions.Primitives
{
	/// <summary>No text, one text or several: the value of a header or of a name in a query.</summary>
	public readonly struct StringValues : IEnumerable<string?>, IEquatable<StringValues>
	{
		public static readonly StringValues Empty = new StringValues(new string[0]);

		// one text, or an array of them, or nothing
		private readonly object? _values;

		public StringValues(string? value)
		{
			_values = value;
		}

		public StringValues(string?[]? values)
		{
			_values = values;
		}

		public static implicit operator StringValues(string? value) => new StringValues(value);
		public static implicit operator StringValues(string?[]? values) => new StringValues(values);
		public static implicit operator string?(StringValues values) => values.Text();
		public static implicit operator string?[]?(StringValues value) => value.ToArray();

		public int Count
		{
			get
			{
				if (_values == null) return 0;
				if (_values is string) return 1;
				return ((string?[])_values).Length;
			}
		}

		public string? this[int index]
		{
			get
			{
				if (_values is string text)
				{
					if (index == 0) return text;
				}
				else if (_values != null)
				{
					return ((string?[])_values)[index];
				}
				throw new IndexOutOfRangeException();
			}
		}

		/// <summary>The texts with a comma between them; null for none.</summary>
		private string? Text()
		{
			if (_values == null) return null;
			if (_values is string text) return text;

			var values = (string?[])_values;
			if (values.Length == 0) return null;
			if (values.Length == 1) return values[0];
			return string.Join(",", values);
		}

		/// <summary>The texts with a comma between them; empty for none.</summary>
		public override string ToString() => Text() ?? string.Empty;

		public string?[] ToArray()
		{
			if (_values == null) return new string?[0];
			if (_values is string text) return new string?[] { text };
			return (string?[])_values;
		}

		public static bool IsNullOrEmpty(StringValues value)
		{
			if (value._values == null) return true;
			if (value._values is string text) return text.Length == 0;

			var values = (string?[])value._values;
			return values.Length == 0 || (values.Length == 1 && string.IsNullOrEmpty(values[0]));
		}

		public static StringValues Concat(StringValues values1, StringValues values2)
		{
			int count1 = values1.Count;
			int count2 = values2.Count;
			if (count1 == 0) return values2;
			if (count2 == 0) return values1;

			var all = new string?[count1 + count2];
			for (int i = 0; i != count1; ++i) all[i] = values1[i];
			for (int i = 0; i != count2; ++i) all[count1 + i] = values2[i];
			return new StringValues(all);
		}

		public IEnumerator<string?> GetEnumerator()
		{
			int count = Count;
			for (int i = 0; i != count; ++i) yield return this[i];
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		public bool Equals(StringValues other)
		{
			int count = Count;
			if (count != other.Count) return false;
			for (int i = 0; i != count; ++i)
			{
				if (this[i] != other[i]) return false;
			}
			return true;
		}

		public bool Equals(string? other) => Equals(new StringValues(other));

		public override bool Equals(object? obj)
		{
			if (obj == null) return Count == 0;
			if (obj is string text) return Equals(new StringValues(text));
			if (obj is string?[] array) return Equals(new StringValues(array));
			return obj is StringValues values && Equals(values);
		}

		public override int GetHashCode()
		{
			int hash = 0;
			int count = Count;
			for (int i = 0; i != count; ++i) hash = hash * 31 + (this[i]?.GetHashCode() ?? 0);
			return hash;
		}

		public static bool operator ==(StringValues left, StringValues right) => left.Equals(right);
		public static bool operator !=(StringValues left, StringValues right) => !left.Equals(right);
		public static bool operator ==(StringValues left, string? right) => left.Equals(new StringValues(right));
		public static bool operator !=(StringValues left, string? right) => !left.Equals(new StringValues(right));
		public static bool operator ==(string? left, StringValues right) => right.Equals(new StringValues(left));
		public static bool operator !=(string? left, StringValues right) => !right.Equals(new StringValues(left));
	}
}
