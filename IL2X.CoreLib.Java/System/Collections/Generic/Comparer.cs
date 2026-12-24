using IL2X.Runtime;

namespace System.Collections.Generic
{
	/// <summary>
	/// Base of comparers that order values; <see cref="Default"/> is the comparer of T's own order.
	///
	/// Deviation from .NET: .NET picks the default comparer with reflection. Here it is picked without:
	///  - the primitive types and string are compared directly (no boxing). Strings are ordered by
	///    String.CompareTo, which is ordinal in IL2X and culture sensitive in .NET,
	///  - other value types use IComparable&lt;T&gt; when they implement it, which boxes the left operand of every
	///    comparison, otherwise the non generic IComparable (both operands are boxed),
	///  - reference types use IComparable&lt;T&gt; or IComparable, whichever the object at hand implements. .NET
	///    decides this on T instead of on the object.
	/// As in .NET, null is smaller than every object, and comparing values without one of the interfaces throws
	/// an ArgumentException.
	/// </summary>
	public abstract class Comparer<T> : IComparer, IComparer<T>
	{
		private static readonly Comparer<T> s_default = CreateDefault();

		public static Comparer<T> Default => s_default;

		public static Comparer<T> Create(Comparison<T> comparison)
		{
			if (comparison == null) throw new ArgumentNullException("comparison");
			return new ComparisonComparer<T>(comparison);
		}

		private static Comparer<T> CreateDefault()
		{
			// The type tests are constants of the instantiation: only the line that applies to T is compiled.
			if (typeof(T) == typeof(bool) || typeof(T) == typeof(char) || typeof(T) == typeof(string)
				|| typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte) || typeof(T) == typeof(short) || typeof(T) == typeof(ushort)
				|| typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(long) || typeof(T) == typeof(ulong)
				|| typeof(T) == typeof(nint) || typeof(T) == typeof(nuint) || typeof(T) == typeof(float) || typeof(T) == typeof(double))
			{
				return new IntrinsicComparer<T>();
			}

			// a Nullable<U>: compared as values of U, behind null
			if (ComparerHelpers.CreateNullableComparer<T>() is { } nullable) return (Comparer<T>)nullable;

			return new ObjectComparer<T>();
		}

		public abstract int Compare(T? x, T? y);

		int IComparer.Compare(object? x, object? y)
		{
			if (x == null) return y == null ? 0 : -1;
			if (y == null) return 1;
			if (x is T && y is T) return Compare((T)x, (T)y);
			throw new ArgumentException("Type of argument is not compatible with the generic comparer.");
		}
	}

	/// <summary>Default comparer of the types <see cref="ComparerHelpers.DefaultCompare"/> compares directly.</summary>
	internal sealed class IntrinsicComparer<T> : Comparer<T>
	{
		public override int Compare(T? x, T? y) => ComparerHelpers.DefaultCompare(x, y);
	}

	/// <summary>Default comparer of all other types.</summary>
	internal sealed class ObjectComparer<T> : Comparer<T>
	{
		// Only used for value types: T implements IComparable<T>. Found out once, with one boxed default value.
		private readonly bool _comparableValue = default(T) != null && (object)default(T)! is IComparable<T>;

		public override int Compare(T? x, T? y)
		{
			// a constant of the instantiation: false for value types, whose code below it is all that is compiled
			if (default(T) == null)
			{
				if (x == null) return y == null ? 0 : -1;
				if (y == null) return 1;
				if (x is IComparable<T> comparable) return comparable.CompareTo(y);
				if (x is IComparable left) return left.CompareTo(y);
				if (y is IComparable right) return -right.CompareTo(x);
				throw new ArgumentException("At least one object must implement IComparable.");
			}

			// boxes the left operand to get to the interface
			if (_comparableValue) return ((IComparable<T>)(object)x!).CompareTo(y!);

			object boxed = x!;
			if (boxed is IComparable comparableValue) return comparableValue.CompareTo(y);
			throw new ArgumentException("At least one object must implement IComparable.");
		}
	}

	/// <summary>Default comparer of a Nullable&lt;T&gt;: null is less than every value, and values compare like T.</summary>
	internal sealed class NullableComparer<T> : Comparer<T?> where T : struct
	{
		public override int Compare(T? x, T? y)
		{
			if (!x.HasValue) return y.HasValue ? -1 : 0;
			if (!y.HasValue) return 1;
			return ComparerHelpers.DefaultCompare(x.GetValueOrDefault(), y.GetValueOrDefault());
		}
	}

	internal sealed class ComparisonComparer<T> : Comparer<T>
	{
		private readonly Comparison<T> _comparison;

		internal ComparisonComparer(Comparison<T> comparison)
		{
			_comparison = comparison;
		}

		public override int Compare(T? x, T? y) => _comparison(x!, y!);
	}

	/// <summary>Compares objects by identity instead of with their Equals methods.</summary>
	public sealed class ReferenceEqualityComparer : IEqualityComparer<object?>, IEqualityComparer
	{
		private ReferenceEqualityComparer() { }

		public static ReferenceEqualityComparer Instance { get; } = new ReferenceEqualityComparer();

		public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

		/// <summary>The hash code Object.GetHashCode gives the object, whatever its class overrides.</summary>
		public int GetHashCode(object? obj) => obj == null ? 0 : System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
	}
}
