using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace System.Collections.Concurrent
{
	/// <summary>
	/// A thread-safe first-in first-out queue.
	/// Deviation from .NET: locking wraps a <see cref="Queue{T}"/> (correct, not lock-free).
	/// </summary>
	public class ConcurrentQueue<T>
	{
		private readonly object _lock = new object();
		private readonly Queue<T> _queue;

		public ConcurrentQueue()
		{
			_queue = new Queue<T>();
		}

		public ConcurrentQueue(IEnumerable<T> collection)
		{
			if (collection == null) throw new ArgumentNullException("collection");
			_queue = new Queue<T>(collection);
		}

		public int Count
		{
			get
			{
				lock (_lock) return _queue.Count;
			}
		}

		public bool IsEmpty
		{
			get
			{
				lock (_lock) return _queue.Count == 0;
			}
		}

		public void Enqueue(T item)
		{
			lock (_lock) _queue.Enqueue(item);
		}

		public bool TryDequeue([MaybeNullWhen(false)] out T result)
		{
			lock (_lock)
			{
				if (_queue.Count == 0)
				{
					result = default!;
					return false;
				}
				result = _queue.Dequeue();
				return true;
			}
		}

		public bool TryPeek([MaybeNullWhen(false)] out T result)
		{
			lock (_lock)
			{
				if (_queue.Count == 0)
				{
					result = default!;
					return false;
				}
				result = _queue.Peek();
				return true;
			}
		}

		public void Clear()
		{
			lock (_lock) _queue.Clear();
		}

		public T[] ToArray()
		{
			lock (_lock) return _queue.ToArray();
		}
	}
}
