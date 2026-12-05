namespace System.Collections
{
	public interface IEnumerable
	{
		IEnumerator GetEnumerator();
	}

	public interface IEnumerator
	{
		object? Current { get; }
		bool MoveNext();
		void Reset();
	}
}

namespace System.Collections.Generic
{
	// Deviation from .NET: variance is declared for source compatibility but not honored by runtime casts yet,
	// so an IEnumerable<string> cannot be cast to IEnumerable<object>.

	public interface IEnumerable<out T> : IEnumerable
	{
		new IEnumerator<T> GetEnumerator();
	}

	public interface IEnumerator<out T> : IDisposable, IEnumerator
	{
		new T Current { get; }
	}
}
