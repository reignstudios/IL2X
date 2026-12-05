namespace System
{
	/// <summary>
	/// Deviation from .NET: boxing a Nullable&lt;T&gt; boxes the struct itself instead of the underlying value.
	/// </summary>
	public struct Nullable<T> where T : struct
	{
		private readonly bool hasValue;
		internal T value;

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
}
