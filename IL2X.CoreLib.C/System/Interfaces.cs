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

	/// <summary>A source of values that tells the observers that subscribed to it about each one.</summary>
	public interface IObservable<out T>
	{
		/// <summary>Adds an observer; disposing the result removes it again.</summary>
		IDisposable Subscribe(IObserver<T> observer);
	}

	/// <summary>What an <see cref="IObservable{T}"/> calls: for each value, and once when it ends, with or without an error.</summary>
	public interface IObserver<in T>
	{
		void OnCompleted();
		void OnError(Exception error);
		void OnNext(T value);
	}
}
