using IL2X;
using System.Runtime.CompilerServices;

namespace System.Collections.Generic
{
	/// <summary>
	/// Base of equality comparers; <see cref="Default"/> is the comparer of T's own notion of equality.
	///
	/// Deviation from .NET: .NET picks the default comparer with reflection. Here it is picked without:
	///  - the primitive types and string are compared directly (no boxing),
	///  - other value types use IEquatable&lt;T&gt; when they implement it, otherwise Equals(object). Both box one
	///    operand per comparison, which also holds for enums (they cannot be told apart from other structs).
	///    Hash codes are computed without boxing,
	///  - reference types use IEquatable&lt;T&gt; when the object at hand implements it, otherwise Equals(object).
	///    .NET decides this on T instead of on the object, which differs for objects of a class derived from T
	///    that implements IEquatable&lt;T&gt; itself.
	/// Nullable&lt;T&gt; has no comparer of its own and does not compare correctly as long as it is boxed as a struct
	/// (see System.Nullable).
	/// </summary>
	public abstract class EqualityComparer<T> : IEqualityComparer<T>, IEqualityComparer
	{
		private static readonly EqualityComparer<T> s_default = CreateDefault();

		public static EqualityComparer<T> Default => s_default;

		/// <summary>A comparer made of delegates. Without getHashCode, asking for a hash code throws.</summary>
		public static EqualityComparer<T> Create(Func<T?, T?, bool> equals, Func<T, int>? getHashCode = null)
		{
			if (equals == null) throw new ArgumentNullException("equals");
			return new DelegateEqualityComparer<T>(equals, getHashCode);
		}

		private static EqualityComparer<T> CreateDefault()
		{
			// The type tests are constants of the instantiation: only the line that applies to T is compiled.
			if (typeof(T) == typeof(bool) || typeof(T) == typeof(char) || typeof(T) == typeof(string)
				|| typeof(T) == typeof(sbyte) || typeof(T) == typeof(byte) || typeof(T) == typeof(short) || typeof(T) == typeof(ushort)
				|| typeof(T) == typeof(int) || typeof(T) == typeof(uint) || typeof(T) == typeof(long) || typeof(T) == typeof(ulong)
				|| typeof(T) == typeof(nint) || typeof(T) == typeof(nuint) || typeof(T) == typeof(float) || typeof(T) == typeof(double))
			{
				return new IntrinsicEqualityComparer<T>();
			}

			return new ObjectEqualityComparer<T>();
		}

		public abstract bool Equals(T? x, T? y);

		public abstract int GetHashCode(T obj);

		bool IEqualityComparer.Equals(object? x, object? y)
		{
			if (x == y) return true;
			if (x == null || y == null) return false;
			if (x is T && y is T) return Equals((T)x, (T)y);
			throw new ArgumentException("Type of argument is not compatible with the generic comparer.");
		}

		int IEqualityComparer.GetHashCode(object obj)
		{
			if (obj == null) return 0;
			if (obj is T) return GetHashCode((T)obj);
			throw new ArgumentException("Type of argument is not compatible with the generic comparer.");
		}
	}

	/// <summary>Default comparer of the types <see cref="ComparerHelpers.DefaultEquals"/> compares directly.</summary>
	internal sealed class IntrinsicEqualityComparer<T> : EqualityComparer<T>
	{
		public override bool Equals(T? x, T? y) => ComparerHelpers.DefaultEquals(x, y);
		public override int GetHashCode(T obj) => ComparerHelpers.DefaultHashCode(obj);
	}

	/// <summary>Default comparer of all other types.</summary>
	internal sealed class ObjectEqualityComparer<T> : EqualityComparer<T>
	{
		// Only used for value types: T implements IEquatable<T>. Found out once, with one boxed default value.
		private readonly bool _equatableValue = default(T) != null && (object)default(T)! is IEquatable<T>;

		public override bool Equals(T? x, T? y)
		{
			// a constant of the instantiation: false for value types, whose code below it is all that is compiled
			if (default(T) == null)
			{
				if (x == null) return y == null;
				if (y == null) return false;
				if (x is IEquatable<T> equatable) return equatable.Equals(y);
				return x.Equals(y);
			}

			// Both ways box one operand: the left one to get to the interface, or the right one as the argument
			// of Equals(object).
			if (_equatableValue) return ((IEquatable<T>)(object)x!).Equals(y!);
			return x!.Equals(y);
		}

		public override int GetHashCode(T obj) => obj == null ? 0 : obj.GetHashCode();
	}

	internal sealed class DelegateEqualityComparer<T> : EqualityComparer<T>
	{
		private readonly Func<T?, T?, bool> _equals;
		private readonly Func<T, int>? _getHashCode;

		internal DelegateEqualityComparer(Func<T?, T?, bool> equals, Func<T, int>? getHashCode)
		{
			_equals = equals;
			_getHashCode = getHashCode;
		}

		public override bool Equals(T? x, T? y) => _equals(x, y);

		public override int GetHashCode(T obj)
		{
			if (_getHashCode == null) throw new NotSupportedException("The comparer was created without a function for hash codes.");
			return _getHashCode(obj);
		}
	}

	/// <summary>
	/// Equality and order of the default comparers as static methods, for the collections of the core library.
	/// For the primitive types and string a call compiles to the comparison itself: the type tests are constants
	/// per instantiation, and the conversions from T to the type that was tested for cost nothing.
	/// </summary>
	internal static class ComparerHelpers
	{
		/// <summary>The same result as EqualityComparer&lt;T&gt;.Default.Equals(x, y).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static bool DefaultEquals<T>(T? x, T? y)
		{
			if (typeof(T) == typeof(int)) return (int)(object)x! == (int)(object)y!;
			if (typeof(T) == typeof(uint)) return (uint)(object)x! == (uint)(object)y!;
			if (typeof(T) == typeof(long)) return (long)(object)x! == (long)(object)y!;
			if (typeof(T) == typeof(ulong)) return (ulong)(object)x! == (ulong)(object)y!;
			if (typeof(T) == typeof(short)) return (short)(object)x! == (short)(object)y!;
			if (typeof(T) == typeof(ushort)) return (ushort)(object)x! == (ushort)(object)y!;
			if (typeof(T) == typeof(sbyte)) return (sbyte)(object)x! == (sbyte)(object)y!;
			if (typeof(T) == typeof(byte)) return (byte)(object)x! == (byte)(object)y!;
			if (typeof(T) == typeof(char)) return (char)(object)x! == (char)(object)y!;
			if (typeof(T) == typeof(bool)) return (bool)(object)x! == (bool)(object)y!;
			if (typeof(T) == typeof(nint)) return (nint)(object)x! == (nint)(object)y!;
			if (typeof(T) == typeof(nuint)) return (nuint)(object)x! == (nuint)(object)y!;

			// like Single.Equals and Double.Equals: NaN equals NaN
			if (typeof(T) == typeof(float))
			{
				float left = (float)(object)x!;
				float right = (float)(object)y!;
				return left == right || (float.IsNaN(left) && float.IsNaN(right));
			}
			if (typeof(T) == typeof(double))
			{
				double left = (double)(object)x!;
				double right = (double)(object)y!;
				return left == right || (double.IsNaN(left) && double.IsNaN(right));
			}

			if (typeof(T) == typeof(string)) return string.Equals(Unsafe.As<T?, string?>(ref x), Unsafe.As<T?, string?>(ref y));

			return EqualityComparer<T>.Default.Equals(x, y);
		}

		/// <summary>The same result as EqualityComparer&lt;T&gt;.Default.GetHashCode(value); 0 for null.</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static int DefaultHashCode<T>(T value)
		{
			// bound at compile time for value types (no boxing), a virtual call for reference types
			return value == null ? 0 : value.GetHashCode();
		}

		/// <summary>See <see cref="RuntimeIntrinsics.NullableComparer"/>.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.NullableComparer)]
		internal static extern object? CreateNullableComparer<T>();

		/// <summary>The same result as Comparer&lt;T&gt;.Default.Compare(x, y).</summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		internal static int DefaultCompare<T>(T? x, T? y)
		{
			if (typeof(T) == typeof(int))
			{
				int left = (int)(object)x!;
				int right = (int)(object)y!;
				return left < right ? -1 : (left > right ? 1 : 0);
			}
			if (typeof(T) == typeof(uint))
			{
				uint left = (uint)(object)x!;
				uint right = (uint)(object)y!;
				return left < right ? -1 : (left > right ? 1 : 0);
			}
			if (typeof(T) == typeof(long))
			{
				long left = (long)(object)x!;
				long right = (long)(object)y!;
				return left < right ? -1 : (left > right ? 1 : 0);
			}
			if (typeof(T) == typeof(ulong))
			{
				ulong left = (ulong)(object)x!;
				ulong right = (ulong)(object)y!;
				return left < right ? -1 : (left > right ? 1 : 0);
			}
			if (typeof(T) == typeof(nint))
			{
				nint left = (nint)(object)x!;
				nint right = (nint)(object)y!;
				return left < right ? -1 : (left > right ? 1 : 0);
			}
			if (typeof(T) == typeof(nuint))
			{
				nuint left = (nuint)(object)x!;
				nuint right = (nuint)(object)y!;
				return left < right ? -1 : (left > right ? 1 : 0);
			}

			// the small integer types return the difference, like their CompareTo methods
			if (typeof(T) == typeof(short)) return (short)(object)x! - (short)(object)y!;
			if (typeof(T) == typeof(ushort)) return (ushort)(object)x! - (ushort)(object)y!;
			if (typeof(T) == typeof(sbyte)) return (sbyte)(object)x! - (sbyte)(object)y!;
			if (typeof(T) == typeof(byte)) return (byte)(object)x! - (byte)(object)y!;
			if (typeof(T) == typeof(char)) return (char)(object)x! - (char)(object)y!;
			if (typeof(T) == typeof(bool))
			{
				bool left = (bool)(object)x!;
				return left == (bool)(object)y! ? 0 : (left ? 1 : -1);
			}

			// NaN is smaller than every other value and equal to itself
			if (typeof(T) == typeof(float))
			{
				float left = (float)(object)x!;
				float right = (float)(object)y!;
				if (left < right) return -1;
				if (left > right) return 1;
				if (left == right) return 0;
				return float.IsNaN(left) ? (float.IsNaN(right) ? 0 : -1) : 1;
			}
			if (typeof(T) == typeof(double))
			{
				double left = (double)(object)x!;
				double right = (double)(object)y!;
				if (left < right) return -1;
				if (left > right) return 1;
				if (left == right) return 0;
				return double.IsNaN(left) ? (double.IsNaN(right) ? 0 : -1) : 1;
			}

			if (typeof(T) == typeof(string))
			{
				string? left = Unsafe.As<T?, string?>(ref x);
				string? right = Unsafe.As<T?, string?>(ref y);
				if ((object?)left == (object?)right) return 0;
				if (left == null) return -1;
				return left.CompareTo(right);
			}

			return Comparer<T>.Default.Compare(x, y);
		}
	}
}
