using System.Collections.Generic;
using System.Globalization;

namespace System
{
	/// <summary>
	/// Compares strings in a particular way, for sorting and for collections of strings.
	///
	/// Deviations from .NET: the culture sensitive comparers compare the UTF-16 code units like the ordinal
	/// ones, see String; the non generic IComparer and IEqualityComparer do not exist, the methods for objects
	/// are there nevertheless.
	/// </summary>
	public abstract class StringComparer : IComparer<string?>, IEqualityComparer<string?>
	{
		private static StringComparer? s_ordinal;
		private static StringComparer? s_ordinalIgnoreCase;
		private static StringComparer? s_culture;
		private static StringComparer? s_cultureIgnoreCase;

		// Created on first use. Two threads may both create one; the instances have no state that changes, so either will do.
		public static StringComparer Ordinal => s_ordinal ??= new Comparer(StringComparison.Ordinal);
		public static StringComparer OrdinalIgnoreCase => s_ordinalIgnoreCase ??= new Comparer(StringComparison.OrdinalIgnoreCase);
		public static StringComparer InvariantCulture => s_culture ??= new Comparer(StringComparison.InvariantCulture);
		public static StringComparer InvariantCultureIgnoreCase => s_cultureIgnoreCase ??= new Comparer(StringComparison.InvariantCultureIgnoreCase);
		public static StringComparer CurrentCulture => InvariantCulture;
		public static StringComparer CurrentCultureIgnoreCase => InvariantCultureIgnoreCase;

		public static StringComparer FromComparison(StringComparison comparisonType)
		{
			switch (comparisonType)
			{
				case StringComparison.CurrentCulture: return CurrentCulture;
				case StringComparison.CurrentCultureIgnoreCase: return CurrentCultureIgnoreCase;
				case StringComparison.InvariantCulture: return InvariantCulture;
				case StringComparison.InvariantCultureIgnoreCase: return InvariantCultureIgnoreCase;
				case StringComparison.Ordinal: return Ordinal;
				case StringComparison.OrdinalIgnoreCase: return OrdinalIgnoreCase;
				default: throw new ArgumentException("The string comparison type passed in is currently not supported.", "comparisonType");
			}
		}

		public static StringComparer Create(CultureInfo culture, bool ignoreCase)
		{
			if (culture == null) throw new ArgumentNullException("culture");
			return ignoreCase ? InvariantCultureIgnoreCase : InvariantCulture;
		}

		public abstract int Compare(string? x, string? y);
		public abstract bool Equals(string? x, string? y);
		// the interface cannot say that its parameter must not be null: DisallowNullAttribute does not exist here
#pragma warning disable CS8767
		public abstract int GetHashCode(string obj);
#pragma warning restore CS8767

		public int Compare(object? x, object? y)
		{
			if (x == y) return 0;
			if (x == null) return -1;
			if (y == null) return 1;
			if (x is string && y is string) return Compare((string)x, (string)y);
			if (x is IComparable comparable) return comparable.CompareTo(y);
			throw new ArgumentException("At least one object must implement IComparable.");
		}

		public new bool Equals(object? x, object? y)
		{
			if (x == y) return true;
			if (x == null || y == null) return false;
			if (x is string && y is string) return Equals((string)x, (string)y);
			return x.Equals(y);
		}

		public int GetHashCode(object obj)
		{
			if (obj == null) throw new ArgumentNullException("obj");
			if (obj is string) return GetHashCode((string)obj);
			return obj.GetHashCode();
		}

		private sealed class Comparer : StringComparer
		{
			private readonly StringComparison _comparison;

			internal Comparer(StringComparison comparison)
			{
				_comparison = comparison;
			}

			public override int Compare(string? x, string? y) => string.Compare(x, y, _comparison);
			public override bool Equals(string? x, string? y) => string.Equals(x, y, _comparison);

			public override int GetHashCode(string obj)
			{
				if (obj == null) throw new ArgumentNullException("obj");
				return obj.GetHashCode(_comparison);
			}

			public override bool Equals(object? obj) => obj is Comparer && ((Comparer)obj)._comparison == _comparison;
			public override int GetHashCode() => (int)_comparison;
		}
	}
}
