namespace System.Threading
{
	/// <summary>
	/// A lock that allows several readers or one writer.
	/// Deviation from .NET: upgradeable read takes the write path (exclusive). Recursion is not supported.
	/// </summary>
	public class ReaderWriterLockSlim : IDisposable
	{
		private readonly object _lock = new object();
		private int _readers;
		private bool _write;
		private bool _disposed;

		public ReaderWriterLockSlim()
		{
		}

		public ReaderWriterLockSlim(LockRecursionPolicy recursionPolicy)
		{
			_ = recursionPolicy;
		}

		public void EnterReadLock()
		{
			ThrowIfDisposed();
			lock (_lock)
			{
				while (_write) Monitor.Wait(_lock);
				++_readers;
			}
		}

		public void ExitReadLock()
		{
			ThrowIfDisposed();
			lock (_lock)
			{
				if (_readers <= 0) throw new SynchronizationLockException();
				--_readers;
				if (_readers == 0) Monitor.PulseAll(_lock);
			}
		}

		public void EnterWriteLock()
		{
			ThrowIfDisposed();
			lock (_lock)
			{
				while (_write || _readers != 0) Monitor.Wait(_lock);
				_write = true;
			}
		}

		public void ExitWriteLock()
		{
			ThrowIfDisposed();
			lock (_lock)
			{
				if (!_write) throw new SynchronizationLockException();
				_write = false;
				Monitor.PulseAll(_lock);
			}
		}

		/// <summary>Deviation from .NET: takes exclusive ownership like a write lock.</summary>
		public void EnterUpgradeableReadLock() => EnterWriteLock();

		public void ExitUpgradeableReadLock() => ExitWriteLock();

		public void Dispose()
		{
			_disposed = true;
		}

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException(nameof(ReaderWriterLockSlim));
		}
	}

	/// <summary>Whether a <see cref="ReaderWriterLockSlim"/> may be entered again on the same thread.</summary>
	public enum LockRecursionPolicy
	{
		NoRecursion = 0,
		SupportsRecursion = 1
	}
}
