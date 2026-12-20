using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace System.Collections.Concurrent
{
	/// <summary>
	/// A thread-safe collection whose consumers wait while it is empty and whose producers wait while it is
	/// full. It can be closed for adding; consumers then end when the last item is taken.
	/// Deviation from .NET: the items are always kept first-in first-out (there is no constructor that takes
	/// another collection to store them in), and a cancellation token is looked at before a wait and every
	/// 50 milliseconds during it.
	/// </summary>
	public class BlockingCollection<T> : IEnumerable<T>, IReadOnlyCollection<T>, IDisposable
	{
		private const int CancellationPollMilliseconds = 50;

		private readonly object _lock = new object();
		private readonly Queue<T> _items = new Queue<T>();
		private readonly int _boundedCapacity;
		private bool _addingCompleted;
		private bool _disposed;

		/// <summary>A collection without an upper bound.</summary>
		public BlockingCollection()
		{
			_boundedCapacity = -1;
		}

		/// <summary>A collection that holds at most <paramref name="boundedCapacity"/> items.</summary>
		public BlockingCollection(int boundedCapacity)
		{
			if (boundedCapacity < 1) throw new ArgumentOutOfRangeException("boundedCapacity");
			_boundedCapacity = boundedCapacity;
		}

		/// <summary>The most items the collection holds; -1 without a bound.</summary>
		public int BoundedCapacity
		{
			get
			{
				CheckDisposed();
				return _boundedCapacity;
			}
		}

		public int Count
		{
			get
			{
				CheckDisposed();
				lock (_lock) return _items.Count;
			}
		}

		/// <summary>Whether <see cref="CompleteAdding"/> was called.</summary>
		public bool IsAddingCompleted
		{
			get
			{
				CheckDisposed();
				lock (_lock) return _addingCompleted;
			}
		}

		/// <summary>Whether adding is completed and no item is left.</summary>
		public bool IsCompleted
		{
			get
			{
				CheckDisposed();
				lock (_lock) return _addingCompleted && _items.Count == 0;
			}
		}

		/// <summary>No more items are accepted; waiting producers and consumers are woken up.</summary>
		public void CompleteAdding()
		{
			CheckDisposed();
			lock (_lock)
			{
				_addingCompleted = true;
				Monitor.PulseAll(_lock);
			}
		}

		/// <summary>Adds the item; waits while the collection is full.</summary>
		public void Add(T item) => TryAdd(item, Timeout.Infinite, CancellationToken.None);

		public void Add(T item, CancellationToken cancellationToken) => TryAdd(item, Timeout.Infinite, cancellationToken);

		/// <summary>Adds the item when there is room for it right now.</summary>
		public bool TryAdd(T item) => TryAdd(item, 0, CancellationToken.None);

		public bool TryAdd(T item, TimeSpan timeout) => TryAdd(item, Milliseconds(timeout), CancellationToken.None);

		public bool TryAdd(T item, int millisecondsTimeout) => TryAdd(item, millisecondsTimeout, CancellationToken.None);

		public bool TryAdd(T item, int millisecondsTimeout, CancellationToken cancellationToken)
		{
			CheckDisposed();
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			cancellationToken.ThrowIfCancellationRequested();

			long start = Environment.TickCount64;
			lock (_lock)
			{
				while (true)
				{
					if (_addingCompleted) throw new InvalidOperationException("The collection has been marked as complete with regards to additions.");
					if (_boundedCapacity < 0 || _items.Count < _boundedCapacity)
					{
						_items.Enqueue(item);
						Monitor.PulseAll(_lock);
						return true;
					}
					if (!WaitForChange(start, millisecondsTimeout, cancellationToken)) return false;
				}
			}
		}

		/// <summary>Removes the oldest item; waits while the collection is empty. Throws when adding is completed and nothing is left.</summary>
		public T Take()
		{
			if (!TryTake(out T? item, Timeout.Infinite, CancellationToken.None))
			{
				throw new InvalidOperationException("The collection argument is empty and has been marked as complete with regards to additions.");
			}
			return item;
		}

		public T Take(CancellationToken cancellationToken)
		{
			if (!TryTake(out T? item, Timeout.Infinite, cancellationToken))
			{
				throw new InvalidOperationException("The collection argument is empty and has been marked as complete with regards to additions.");
			}
			return item;
		}

		/// <summary>Removes the oldest item when there is one right now.</summary>
		public bool TryTake([MaybeNullWhen(false)] out T item) => TryTake(out item, 0, CancellationToken.None);

		public bool TryTake([MaybeNullWhen(false)] out T item, TimeSpan timeout) => TryTake(out item, Milliseconds(timeout), CancellationToken.None);

		public bool TryTake([MaybeNullWhen(false)] out T item, int millisecondsTimeout) => TryTake(out item, millisecondsTimeout, CancellationToken.None);

		public bool TryTake([MaybeNullWhen(false)] out T item, int millisecondsTimeout, CancellationToken cancellationToken)
		{
			CheckDisposed();
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			cancellationToken.ThrowIfCancellationRequested();

			long start = Environment.TickCount64;
			lock (_lock)
			{
				while (true)
				{
					if (_items.Count != 0)
					{
						item = _items.Dequeue();
						Monitor.PulseAll(_lock);
						return true;
					}
					if (_addingCompleted || !WaitForChange(start, millisecondsTimeout, cancellationToken))
					{
						item = default;
						return false;
					}
				}
			}
		}

		/// <summary>
		/// The items in the order they are taken: every step removes one and waits while there is none.
		/// The enumeration ends when adding is completed and nothing is left.
		/// </summary>
		public IEnumerable<T> GetConsumingEnumerable() => GetConsumingEnumerable(CancellationToken.None);

		public IEnumerable<T> GetConsumingEnumerable(CancellationToken cancellationToken)
		{
			while (TryTake(out T? item, Timeout.Infinite, cancellationToken)) yield return item;
		}

		/// <summary>A copy of the items, oldest first; nothing is removed.</summary>
		public T[] ToArray()
		{
			CheckDisposed();
			lock (_lock) return _items.ToArray();
		}

		public void CopyTo(T[] array, int index)
		{
			CheckDisposed();
			lock (_lock) _items.CopyTo(array, index);
		}

		/// <summary>The items at the time of the call; nothing is removed.</summary>
		public IEnumerator<T> GetEnumerator() => ((IEnumerable<T>)ToArray()).GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			_disposed = true;
		}

		private void CheckDisposed()
		{
			if (_disposed) throw new ObjectDisposedException("BlockingCollection");
		}

		private static int Milliseconds(TimeSpan timeout)
		{
			long milliseconds = (long)timeout.TotalMilliseconds;
			if (milliseconds < Timeout.Infinite || milliseconds > int.MaxValue) throw new ArgumentOutOfRangeException("timeout");
			return (int)milliseconds;
		}

		/// <summary>Waits, with the lock held, for another thread to change the collection; false when the time is over.</summary>
		private bool WaitForChange(long start, int millisecondsTimeout, CancellationToken cancellationToken)
		{
			int wait = Timeout.Infinite;
			if (millisecondsTimeout != Timeout.Infinite)
			{
				long left = millisecondsTimeout - (Environment.TickCount64 - start);
				if (left <= 0) return false;
				wait = (int)left;
			}

			if (cancellationToken.CanBeCanceled)
			{
				if (wait == Timeout.Infinite || wait > CancellationPollMilliseconds) wait = CancellationPollMilliseconds;
				Monitor.Wait(_lock, wait);
				cancellationToken.ThrowIfCancellationRequested();
			}
			else Monitor.Wait(_lock, wait);

			return true;
		}
	}
}
