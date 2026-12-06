namespace System
{
	/// <summary>An operation was cancelled through a <see cref="System.Threading.CancellationToken"/>.</summary>
	public class OperationCanceledException : SystemException
	{
		private readonly System.Threading.CancellationToken _cancellationToken;

		public OperationCanceledException() : base("The operation was canceled.") { }
		public OperationCanceledException(string? message) : base(message) { }
		public OperationCanceledException(string? message, Exception? innerException) : base(message, innerException) { }

		public OperationCanceledException(System.Threading.CancellationToken token) : this()
		{
			_cancellationToken = token;
		}

		public OperationCanceledException(string? message, System.Threading.CancellationToken token) : base(message)
		{
			_cancellationToken = token;
		}

		public OperationCanceledException(string? message, Exception? innerException, System.Threading.CancellationToken token) : base(message, innerException)
		{
			_cancellationToken = token;
		}

		/// <summary>The token the operation was cancelled through, or a token that cannot be cancelled.</summary>
		public System.Threading.CancellationToken CancellationToken => _cancellationToken;
	}

	/// <summary>The base .NET once meant for the exceptions of programs; thrown by Mutex.ReleaseMutex.</summary>
	public class ApplicationException : Exception
	{
		public ApplicationException() : base("Error in the application.") { }
		public ApplicationException(string? message) : base(message) { }
		public ApplicationException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	/// <summary>The time allotted for an operation has run out.</summary>
	public class TimeoutException : SystemException
	{
		public TimeoutException() : base("The operation has timed out.") { }
		public TimeoutException(string? message) : base(message) { }
		public TimeoutException(string? message, Exception? innerException) : base(message, innerException) { }
	}
}

namespace System.Threading
{
	/// <summary>A thread used a monitor (Exit, Wait, Pulse) or a lock it does not hold.</summary>
	public class SynchronizationLockException : SystemException
	{
		public SynchronizationLockException() : base("Object synchronization method was called from an unsynchronized block of code.") { }
		public SynchronizationLockException(string? message) : base(message) { }
		public SynchronizationLockException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	/// <summary>A semaphore was released more often than it was entered.</summary>
	public class SemaphoreFullException : SystemException
	{
		public SemaphoreFullException() : base("Adding the specified count to the semaphore would cause it to exceed its maximum count.") { }
		public SemaphoreFullException(string? message) : base(message) { }
		public SemaphoreFullException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	/// <summary>A lock that does not allow it was entered again by the thread that holds it.</summary>
	public class LockRecursionException : Exception
	{
		public LockRecursionException() : base("Recursive lock acquisitions are not supported.") { }
		public LockRecursionException(string? message) : base(message) { }
		public LockRecursionException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	/// <summary>
	/// Thrown by .NET when a thread gets a mutex whose owner ended without releasing it.
	/// Never thrown here: a mutex that is abandoned stays locked. See <see cref="Mutex"/>.
	/// </summary>
	public class AbandonedMutexException : SystemException
	{
		public AbandonedMutexException() : base("The wait completed due to an abandoned mutex.") { }
		public AbandonedMutexException(string? message) : base(message) { }
		public AbandonedMutexException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	/// <summary>A <see cref="Barrier"/> was used after its post-phase action failed.</summary>
	public class BarrierPostPhaseException : Exception
	{
		public BarrierPostPhaseException() : this((string?)null) { }
		public BarrierPostPhaseException(Exception? innerException) : this(null, innerException) { }
		public BarrierPostPhaseException(string? message) : this(message, null) { }
		public BarrierPostPhaseException(string? message, Exception? innerException) : base(message ?? "The postPhaseAction failed with an exception.", innerException) { }
	}
}
