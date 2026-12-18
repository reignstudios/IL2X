namespace System
{
	/// <summary>
	/// A value of a value type, or no value. Like in .NET, a Nullable&lt;T&gt; as an object is its value in a
	/// box, or null: the compiler calls <see cref="Box"/> and <see cref="Unbox"/> where IL boxes and unboxes
	/// one (the names of the two methods are relied on by the compiler).
	/// </summary>
	public struct Nullable<T> where T : struct
	{
		private readonly bool hasValue;
		internal T value;

		/// <summary>What 'box Nullable&lt;T&gt;' does.</summary>
		internal static object? Box(T? value) => value.hasValue ? (object)value.value : null;

		/// <summary>What 'unbox.any Nullable&lt;T&gt;' does. Only a box of exactly a T has a value for it: not an enum for its underlying type.</summary>
		internal static T? Unbox(object? boxed)
		{
			if (boxed == null) return default(T?);
			if (boxed is T) return new T?((T)boxed);
			throw new InvalidCastException();
		}

		public Nullable(T value)
		{
			this.value = value;
			hasValue = true;
		}

		public readonly bool HasValue => hasValue;

		public readonly T Value
		{
			get
			{
				if (!hasValue) throw new InvalidOperationException("Nullable object must have a value.");
				return value;
			}
		}

		public readonly T GetValueOrDefault() => value;

		public readonly T GetValueOrDefault(T defaultValue) => hasValue ? value : defaultValue;

		public override bool Equals(object? other)
		{
			if (!hasValue) return other == null;
			if (other == null) return false;
			return value.Equals(other);
		}

		public override int GetHashCode() => hasValue ? value.GetHashCode() : 0;

		/// <summary>The text of the value, and an empty string when there is none.</summary>
		public override string ToString() => hasValue ? value.ToString() ?? "" : "";

		public static implicit operator T?(T value) => new T?(value);

		public static explicit operator T(T? value) => value!.Value;
	}

	public static class Nullable
	{
		/// <summary>The T of a type that is a Nullable&lt;T&gt;; null for every other type.</summary>
		public static Type? GetUnderlyingType(Type nullableType)
		{
			if (nullableType == null) throw new ArgumentNullException("nullableType");
			return nullableType.NullableUnderlyingType;
		}

		public static bool Equals<T>(T? n1, T? n2) where T : struct
		{
			if (n1.HasValue) return n2.HasValue && System.Collections.Generic.EqualityComparer<T>.Default.Equals(n1.GetValueOrDefault(), n2.GetValueOrDefault());
			return !n2.HasValue;
		}

		public static int Compare<T>(T? n1, T? n2) where T : struct
		{
			if (n1.HasValue) return n2.HasValue ? System.Collections.Generic.Comparer<T>.Default.Compare(n1.GetValueOrDefault(), n2.GetValueOrDefault()) : 1;
			return n2.HasValue ? -1 : 0;
		}
	}
}
