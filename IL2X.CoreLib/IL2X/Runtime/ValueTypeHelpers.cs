namespace IL2X.Runtime
{
	/// <summary>
	/// Building blocks of the Equals and GetHashCode methods the compiler generates for value types that do
	/// not override them. .NET implements those defaults with reflection; ahead of time they are generated
	/// per type instead: fields are compared, and hashed, one by one with these helpers.
	/// </summary>
	internal static class ValueTypeHelpers
	{
		internal static bool FieldEquals<T>(T left, T right)
		{
			if (left == null) return right == null;
			return left.Equals(right);
		}

		internal static int CombineHash<T>(int hash, T value)
		{
			return hash * 31 + (value == null ? 0 : value.GetHashCode());
		}
	}
}
