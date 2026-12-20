using System.Threading;
using System.Threading.Tasks;

namespace System
{
	/// <summary>Something whose release may have to wait: what <c>await using</c> calls.</summary>
	public interface IAsyncDisposable
	{
		ValueTask DisposeAsync();
	}
}

namespace System.Collections.Generic
{
	/// <summary>A sequence whose elements may have to be waited for: what <c>await foreach</c> goes through.</summary>
	public interface IAsyncEnumerable<out T>
	{
		IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default);
	}

	public interface IAsyncEnumerator<out T> : IAsyncDisposable
	{
		/// <summary>Goes to the next element: false when there is none.</summary>
		ValueTask<bool> MoveNextAsync();

		T Current { get; }
	}
}
