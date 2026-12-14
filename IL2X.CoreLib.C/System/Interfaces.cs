namespace System
{
	public interface IDisposable
	{
		void Dispose();
	}

	public interface IEquatable<T>
	{
		bool Equals(T other);
	}

	public interface IComparable<in T>
	{
		int CompareTo(T other);
	}

	/// <summary>
	/// Order between objects of any type; the argument is boxed when it is a value. As in .NET, the primitive
	/// types, string and the tuples implement it next to the generic interface.
	/// </summary>
	public interface IComparable
	{
		int CompareTo(object? obj);
	}

	public interface ICloneable
	{
		object Clone();
	}
}
