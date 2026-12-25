using System.Runtime.CompilerServices;
using System.Threading.Tasks.Sources;

namespace System.Threading.Tasks.Sources
{
	[Flags]
	public enum ValueTaskSourceOnCompletedFlags
	{
		None = 0,

		/// <summary>The continuation goes back to the SynchronizationContext of the thread that registers it.</summary>
		UseSchedulingContext = 1,

		/// <summary>No meaning: there is no ExecutionContext.</summary>
		FlowExecutionContext = 2
	}

	public enum ValueTaskSourceStatus
	{
		Pending = 0,
		Succeeded = 1,
		Faulted = 2,
		Canceled = 3
	}

	/// <summary>
	/// An object that can stand behind a <see cref="ValueTask"/>, so that an operation that has to wait
	/// needs no Task. The token tells apart the operations the object is used for one after the other.
	/// </summary>
	public interface IValueTaskSource
	{
		ValueTaskSourceStatus GetStatus(short token);
		void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags);
		void GetResult(short token);
	}

	public interface IValueTaskSource<out TResult>
	{
		ValueTaskSourceStatus GetStatus(short token);
		void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags);
		TResult GetResult(short token);
	}

	internal static class ManualResetValueTaskSourceCoreShared
	{
		/// <summary>What the continuation of a source is once the operation has completed without one.</summary>
		internal static readonly Action<object?> Completed = CompletedMark;

		private static void CompletedMark(object? state)
		{
			throw new InvalidOperationException();
		}
	}

	/// <summary>
	/// What an <see cref="IValueTaskSource{TResult}"/> needs, as a field of the object that implements it: one
	/// operation at a time, started over with <see cref="Reset"/>. The C# compiler uses it for the
	/// <c>MoveNextAsync</c> of async iterators.
	/// </summary>
	public struct ManualResetValueTaskSourceCore<TResult>
	{
		// the continuation of the current operation; ManualResetValueTaskSourceCoreShared.Completed once the
		// operation has completed without one
		private Action<object?>? _continuation;
		private object? _continuationState;
		private SynchronizationContext? _context;
		private Exception? _error;
		private TResult? _result;
		private short _version;
		private bool _completed;
		private bool _runContinuationsAsynchronously;

		/// <summary>Whether the continuation is queued to the thread pool instead of being called by the thread that completes the operation.</summary>
		public bool RunContinuationsAsynchronously
		{
			get => _runContinuationsAsynchronously;
			set => _runContinuationsAsynchronously = value;
		}

		/// <summary>Starts the next operation.</summary>
		public void Reset()
		{
			++_version;
			_continuation = null;
			_continuationState = null;
			_context = null;
			_error = null;
			_result = default;
			_completed = false;
		}

		public void SetResult(TResult result)
		{
			_result = result;
			SignalCompletion();
		}

		public void SetException(Exception error)
		{
			_error = error;
			SignalCompletion();
		}

		/// <summary>The token of the current operation.</summary>
		public short Version => _version;

		public ValueTaskSourceStatus GetStatus(short token)
		{
			ValidateToken(token);
			if (Volatile.Read(ref _continuation) == null || !_completed) return ValueTaskSourceStatus.Pending;
			if (_error == null) return ValueTaskSourceStatus.Succeeded;
			return _error is OperationCanceledException ? ValueTaskSourceStatus.Canceled : ValueTaskSourceStatus.Faulted;
		}

		public TResult GetResult(short token)
		{
			if (token != _version || !_completed) throw new InvalidOperationException("Operation is not valid due to the current state of the object.");

			Exception? error = _error;
			if (error != null) throw error;
			return _result!;
		}

		public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
		{
			if (continuation == null) throw new ArgumentNullException("continuation");
			ValidateToken(token);

			if ((flags & ValueTaskSourceOnCompletedFlags.UseSchedulingContext) != 0) _context = SynchronizationContext.Current;

			Action<object?>? stored = Volatile.Read(ref _continuation);
			if (stored == null)
			{
				_continuationState = state;
				stored = Interlocked.CompareExchange(ref _continuation, continuation, null);
				if (stored == null) return;
			}

			// The operation has completed. The continuation is not called from here: the method that awaits has not returned yet.
			if (!ReferenceEquals(stored, ManualResetValueTaskSourceCoreShared.Completed)) throw new InvalidOperationException("Operation is not valid due to the current state of the object.");

			SynchronizationContext? context = _context;
			if (context != null) context.Post(new SendOrPostCallback(continuation), state);
			else ThreadPool.UnsafeQueueUserWorkItem(continuation, state, false);
		}

		private void ValidateToken(short token)
		{
			if (token != _version) throw new InvalidOperationException("Operation is not valid due to the current state of the object.");
		}

		private void SignalCompletion()
		{
			if (_completed) throw new InvalidOperationException("Operation is not valid due to the current state of the object.");
			_completed = true;

			// without a continuation, the mark tells the one that comes later that it is late
			Action<object?>? continuation = Volatile.Read(ref _continuation);
			if (continuation == null)
			{
				continuation = Interlocked.CompareExchange(ref _continuation, ManualResetValueTaskSourceCoreShared.Completed, null);
				if (continuation == null) return;
			}

			object? state = _continuationState;
			SynchronizationContext? context = _context;
			if (context != null) context.Post(new SendOrPostCallback(continuation), state);
			else if (_runContinuationsAsynchronously) ThreadPool.UnsafeQueueUserWorkItem(continuation, state, false);
			else continuation(state);
		}
	}
}

namespace System.Threading.Tasks
{
	/// <summary>A ValueTask of a result of any type in a box, as a task (see <see cref="Task.ResultAsObject"/>).</summary>
	internal interface IValueTaskObject
	{
		Task AsTaskObject();
	}

	/// <summary>
	/// The result of an operation that often completes without waiting: unlike a Task it needs no object
	/// then. It is to be awaited (or looked at) once.
	///
	/// Deviation from .NET: there is no pooling of the objects behind async methods that return ValueTask
	/// (PoolingAsyncValueTaskMethodBuilder).
	/// </summary>
	[AsyncMethodBuilder(typeof(AsyncValueTaskMethodBuilder))]
	public readonly struct ValueTask : IEquatable<ValueTask>
	{
		// null for an operation that has completed, a Task, or an IValueTaskSource
		internal readonly object? _obj;
		internal readonly short _token;

		public ValueTask(Task task)
		{
			if (task == null) throw new ArgumentNullException("task");
			_obj = task;
			_token = 0;
		}

		public ValueTask(IValueTaskSource source, short token)
		{
			if (source == null) throw new ArgumentNullException("source");
			_obj = source;
			_token = token;
		}

		public static ValueTask CompletedTask => default;

		public static ValueTask<TResult> FromResult<TResult>(TResult result) => new ValueTask<TResult>(result);

		public static ValueTask FromCanceled(CancellationToken cancellationToken) => new ValueTask(Task.FromCanceled(cancellationToken));

		public static ValueTask<TResult> FromCanceled<TResult>(CancellationToken cancellationToken) => new ValueTask<TResult>(Task.FromCanceled<TResult>(cancellationToken));

		public static ValueTask FromException(Exception exception) => new ValueTask(Task.FromException(exception));

		public static ValueTask<TResult> FromException<TResult>(Exception exception) => new ValueTask<TResult>(Task.FromException<TResult>(exception));

		/// <summary>A task for the operation, for what a ValueTask cannot do: waiting for it, awaiting it twice, WhenAll.</summary>
		public Task AsTask()
		{
			object? obj = _obj;
			if (obj == null) return Task.CompletedTask;
			if (obj is Task task) return task;

			var source = (IValueTaskSource)obj;
			var promise = new ValueTaskSourceTask(source, _token);
			if (source.GetStatus(_token) != ValueTaskSourceStatus.Pending) promise.Complete();
			else source.OnCompleted(ValueTaskSourceTask.Completed, promise, _token, ValueTaskSourceOnCompletedFlags.None);
			return promise;
		}

		/// <summary>A ValueTask that can be awaited more than once.</summary>
		public ValueTask Preserve() => _obj == null ? this : new ValueTask(AsTask());

		public bool IsCompleted
		{
			get
			{
				object? obj = _obj;
				if (obj == null) return true;
				if (obj is Task task) return task.IsCompleted;
				return ((IValueTaskSource)obj).GetStatus(_token) != ValueTaskSourceStatus.Pending;
			}
		}

		public bool IsCompletedSuccessfully
		{
			get
			{
				object? obj = _obj;
				if (obj == null) return true;
				if (obj is Task task) return task.IsCompletedSuccessfully;
				return ((IValueTaskSource)obj).GetStatus(_token) == ValueTaskSourceStatus.Succeeded;
			}
		}

		public bool IsFaulted
		{
			get
			{
				object? obj = _obj;
				if (obj == null) return false;
				if (obj is Task task) return task.IsFaulted;
				return ((IValueTaskSource)obj).GetStatus(_token) == ValueTaskSourceStatus.Faulted;
			}
		}

		public bool IsCanceled
		{
			get
			{
				object? obj = _obj;
				if (obj == null) return false;
				if (obj is Task task) return task.IsCanceled;
				return ((IValueTaskSource)obj).GetStatus(_token) == ValueTaskSourceStatus.Canceled;
			}
		}

		/// <summary>What the C# compiler calls for <c>await valueTask</c>.</summary>
		public ValueTaskAwaiter GetAwaiter() => new ValueTaskAwaiter(in this);

		public ConfiguredValueTaskAwaitable ConfigureAwait(bool continueOnCapturedContext) => new ConfiguredValueTaskAwaitable(in this, continueOnCapturedContext);

		/// <summary>The end of the await: throws what the operation threw.</summary>
		internal void GetResult()
		{
			object? obj = _obj;
			if (obj == null) return;
			if (obj is Task task) task.GetResultForAwait();
			else ((IValueTaskSource)obj).GetResult(_token);
		}

		internal void OnCompleted(Action continuation, bool continueOnCapturedContext)
		{
			object? obj = _obj;
			if (obj is Task task)
			{
				task.OnAwaitCompleted(continuation, continueOnCapturedContext);
			}
			else if (obj != null)
			{
				((IValueTaskSource)obj).OnCompleted(AwaitContinuation.InvokeActionObject, continuation, _token,
					continueOnCapturedContext ? ValueTaskSourceOnCompletedFlags.UseSchedulingContext : ValueTaskSourceOnCompletedFlags.None);
			}
			else
			{
				// completed: the compiler does not get here
				if (continuation == null) throw new ArgumentNullException("continuation");
				ThreadPool.Queue(continuation);
			}
		}

		public bool Equals(ValueTask other) => _obj == other._obj && _token == other._token;

		public override bool Equals(object? obj) => obj is ValueTask other && Equals(other);

		public override int GetHashCode() => _obj != null ? _obj.GetHashCode() : 0;

		public static bool operator ==(ValueTask left, ValueTask right) => left.Equals(right);

		public static bool operator !=(ValueTask left, ValueTask right) => !left.Equals(right);

		/// <summary>The task of AsTask for an operation of an IValueTaskSource.</summary>
		private sealed class ValueTaskSourceTask : Task<VoidTaskResult>
		{
			internal static readonly Action<object?> Completed = OnCompleted;

			private IValueTaskSource? _source;
			private readonly short _token;

			internal ValueTaskSourceTask(IValueTaskSource source, short token) : base(TaskCreationOptions.None, null)
			{
				_source = source;
				_token = token;
			}

			private static void OnCompleted(object? state)
			{
				((ValueTaskSourceTask)state!).Complete();
			}

			internal void Complete()
			{
				IValueTaskSource source = _source!;
				_source = null;
				try
				{
					source.GetResult(_token);
				}
				catch (Exception exception)
				{
					TrySetFromException(exception);
					return;
				}
				TrySetResult(default);
			}
		}
	}

	/// <summary>A <see cref="ValueTask"/> with a result.</summary>
	[AsyncMethodBuilder(typeof(AsyncValueTaskMethodBuilder<>))]
	public readonly struct ValueTask<TResult> : IEquatable<ValueTask<TResult>>, IValueTaskObject
	{
		Task IValueTaskObject.AsTaskObject() => AsTask();

		// null for an operation that has completed with _result, a Task<TResult>, or an IValueTaskSource<TResult>
		internal readonly object? _obj;
		internal readonly TResult? _result;
		internal readonly short _token;

		public ValueTask(TResult result)
		{
			_obj = null;
			_result = result;
			_token = 0;
		}

		public ValueTask(Task<TResult> task)
		{
			if (task == null) throw new ArgumentNullException("task");
			_obj = task;
			_result = default;
			_token = 0;
		}

		public ValueTask(IValueTaskSource<TResult> source, short token)
		{
			if (source == null) throw new ArgumentNullException("source");
			_obj = source;
			_result = default;
			_token = token;
		}

		/// <summary>A task for the operation, for what a ValueTask cannot do: waiting for it, awaiting it twice, WhenAll.</summary>
		public Task<TResult> AsTask()
		{
			object? obj = _obj;
			if (obj == null) return Task.FromResult(_result!);
			if (obj is Task<TResult> task) return task;

			var source = (IValueTaskSource<TResult>)obj;
			var promise = new ValueTaskSourceTask(source, _token);
			if (source.GetStatus(_token) != ValueTaskSourceStatus.Pending) promise.Complete();
			else source.OnCompleted(ValueTaskSourceTask.Completed, promise, _token, ValueTaskSourceOnCompletedFlags.None);
			return promise;
		}

		/// <summary>A ValueTask that can be awaited more than once.</summary>
		public ValueTask<TResult> Preserve() => _obj == null ? this : new ValueTask<TResult>(AsTask());

		public bool IsCompleted
		{
			get
			{
				object? obj = _obj;
				if (obj == null) return true;
				if (obj is Task<TResult> task) return task.IsCompleted;
				return ((IValueTaskSource<TResult>)obj).GetStatus(_token) != ValueTaskSourceStatus.Pending;
			}
		}

		public bool IsCompletedSuccessfully
		{
			get
			{
				object? obj = _obj;
				if (obj == null) return true;
				if (obj is Task<TResult> task) return task.IsCompletedSuccessfully;
				return ((IValueTaskSource<TResult>)obj).GetStatus(_token) == ValueTaskSourceStatus.Succeeded;
			}
		}

		public bool IsFaulted
		{
			get
			{
				object? obj = _obj;
				if (obj == null) return false;
				if (obj is Task<TResult> task) return task.IsFaulted;
				return ((IValueTaskSource<TResult>)obj).GetStatus(_token) == ValueTaskSourceStatus.Faulted;
			}
		}

		public bool IsCanceled
		{
			get
			{
				object? obj = _obj;
				if (obj == null) return false;
				if (obj is Task<TResult> task) return task.IsCanceled;
				return ((IValueTaskSource<TResult>)obj).GetStatus(_token) == ValueTaskSourceStatus.Canceled;
			}
		}

		/// <summary>The result of an operation that has completed; like awaiting it, it may only be asked for once.</summary>
		public TResult Result
		{
			get
			{
				object? obj = _obj;
				if (obj == null) return _result!;
				if (obj is Task<TResult> task)
				{
					task.GetResultForAwait();
					return task.ResultOnSuccess;
				}
				return ((IValueTaskSource<TResult>)obj).GetResult(_token);
			}
		}

		/// <summary>What the C# compiler calls for <c>await valueTask</c>.</summary>
		public ValueTaskAwaiter<TResult> GetAwaiter() => new ValueTaskAwaiter<TResult>(in this);

		public ConfiguredValueTaskAwaitable<TResult> ConfigureAwait(bool continueOnCapturedContext) => new ConfiguredValueTaskAwaitable<TResult>(in this, continueOnCapturedContext);

		internal void OnCompleted(Action continuation, bool continueOnCapturedContext)
		{
			object? obj = _obj;
			if (obj is Task<TResult> task)
			{
				task.OnAwaitCompleted(continuation, continueOnCapturedContext);
			}
			else if (obj != null)
			{
				((IValueTaskSource<TResult>)obj).OnCompleted(AwaitContinuation.InvokeActionObject, continuation, _token,
					continueOnCapturedContext ? ValueTaskSourceOnCompletedFlags.UseSchedulingContext : ValueTaskSourceOnCompletedFlags.None);
			}
			else
			{
				// completed: the compiler does not get here
				if (continuation == null) throw new ArgumentNullException("continuation");
				ThreadPool.Queue(continuation);
			}
		}

		public bool Equals(ValueTask<TResult> other) => _obj == other._obj && _token == other._token;

		public override bool Equals(object? obj) => obj is ValueTask<TResult> other && Equals(other);

		public override int GetHashCode() => _obj != null ? _obj.GetHashCode() : 0;

		public static bool operator ==(ValueTask<TResult> left, ValueTask<TResult> right) => left.Equals(right);

		public static bool operator !=(ValueTask<TResult> left, ValueTask<TResult> right) => !left.Equals(right);

		public override string ToString()
		{
			if (IsCompletedSuccessfully)
			{
				TResult result = Result;
				if (result != null) return result.ToString() ?? string.Empty;
			}
			return string.Empty;
		}

		/// <summary>The task of AsTask for an operation of an IValueTaskSource.</summary>
		private sealed class ValueTaskSourceTask : Task<TResult>
		{
			internal static readonly Action<object?> Completed = OnCompleted;

			private IValueTaskSource<TResult>? _source;
			private readonly short _token;

			internal ValueTaskSourceTask(IValueTaskSource<TResult> source, short token) : base(TaskCreationOptions.None, null)
			{
				_source = source;
				_token = token;
			}

			private static void OnCompleted(object? state)
			{
				((ValueTaskSourceTask)state!).Complete();
			}

			internal void Complete()
			{
				IValueTaskSource<TResult> source = _source!;
				_source = null;
				TResult result;
				try
				{
					result = source.GetResult(_token);
				}
				catch (Exception exception)
				{
					TrySetFromException(exception);
					return;
				}
				TrySetResult(result);
			}
		}
	}
}
