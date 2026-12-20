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
	// Deviation from .NET: variance is declared for source compatibility but only honored by runtime casts for
	// arrays (a string[] is an IEnumerable<object>); a List<string> cannot be cast to IEnumerable<object>.

	public interface IEnumerable<out T> : IEnumerable
	{
		new IEnumerator<T> GetEnumerator();
	}

	public interface IEnumerator<out T> : IDisposable, IEnumerator
	{
		new T Current { get; }
	}
}
