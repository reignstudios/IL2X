using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

// What the C# compiler builds async methods from. An async method becomes a state machine: a struct (a class
// in debug builds) whose MoveNext runs the method up to the next await that has to wait. A builder creates
// the task the method returns and, when the method waits for the first time, moves the state machine to the
// heap: into an object that is that task (AsyncStateMachineBox). The awaiter of what is awaited gets the
// MoveNext of that object as the continuation to call when the wait is over.
namespace System.Runtime.CompilerServices
{
	public interface INotifyCompletion
	{
		/// <summary>Has the continuation called when the operation completes.</summary>
		void OnCompleted(Action continuation);
	}

	public interface ICriticalNotifyCompletion : INotifyCompletion
	{
		/// <summary>Like OnCompleted, without the ExecutionContext of .NET; here there is no difference.</summary>
		void UnsafeOnCompleted(Action continuation);
	}

	public interface IAsyncStateMachine
	{
		void MoveNext();
		void SetStateMachine(IAsyncStateMachine stateMachine);
	}

	[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
	public class StateMachineAttribute : Attribute
	{
		public StateMachineAttribute(Type stateMachineType)
		{
			StateMachineType = stateMachineType;
		}

		public Type StateMachineType { get; }
	}

	[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
	public sealed class AsyncStateMachineAttribute : StateMachineAttribute
	{
		public AsyncStateMachineAttribute(Type stateMachineType) : base(stateMachineType)
		{
		}
	}

	[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
	public sealed class IteratorStateMachineAttribute : StateMachineAttribute
	{
		public IteratorStateMachineAttribute(Type stateMachineType) : base(stateMachineType)
		{
		}
	}

	[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
	public sealed class AsyncIteratorStateMachineAttribute : StateMachineAttribute
	{
		public AsyncIteratorStateMachineAttribute(Type stateMachineType) : base(stateMachineType)
		{
		}
	}

	/// <summary>Names the builder the compiler uses for async methods that return the type (or for the method) the attribute is on.</summary>
	[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Interface | AttributeTargets.Delegate | AttributeTargets.Enum | AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
	public sealed class AsyncMethodBuilderAttribute : Attribute
	{
		public AsyncMethodBuilderAttribute(Type builderType)
		{
			BuilderType = builderType;
		}

		public Type BuilderType { get; }
	}

	/// <summary>Marks the CancellationToken parameter of an async iterator that gets the token of GetAsyncEnumerator.</summary>
	[AttributeUsage(AttributeTargets.Parameter, Inherited = false)]
	public sealed class EnumeratorCancellationAttribute : Attribute
	{
	}

	// ---- the heap object of an async method ----

	/// <summary>
	/// The state machine of an async method that had to wait, and the task of that method in one object.
	/// </summary>
	internal sealed class AsyncStateMachineBox<TResult, TStateMachine> : Task<TResult> where TStateMachine : IAsyncStateMachine
	{
		internal TStateMachine? StateMachine;
		private Action? _moveNextAction;

		internal AsyncStateMachineBox() : base(TaskCreationOptions.None, null)
		{
		}

		/// <summary>What awaiters get as the continuation: created once per method call that waits.</summary>
		internal Action MoveNextAction
		{
			get
			{
				Action? action = _moveNextAction;
				if (action == null)
				{
					action = MoveNext;
					_moveNextAction = action;
				}
				return action;
			}
		}

		private void MoveNext()
		{
			StateMachine!.MoveNext();

			// the method has ended: what it held can be collected, also while the task is kept
			if (IsCompleted) StateMachine = default;
		}
	}

	internal static class AsyncMethodBuilderCore
	{
		/// <summary>
		/// The continuation of the state machine. With the first wait of the method the state machine moves
		/// to the heap: the builder, which is a field of the state machine, gets the task before the copy is
		/// made, so the copy knows it.
		/// </summary>
		internal static Action GetMoveNextAction<TResult, TStateMachine>(ref Task<TResult>? taskField, ref TStateMachine stateMachine)
			where TStateMachine : IAsyncStateMachine
		{
			Task<TResult>? task = taskField;
			if (task != null) return ((AsyncStateMachineBox<TResult, TStateMachine>)task).MoveNextAction;

			var box = new AsyncStateMachineBox<TResult, TStateMachine>();
			taskField = box;
			box.StateMachine = stateMachine;
			return box.MoveNextAction;
		}

		internal static void SetResult<TResult>(ref Task<TResult>? taskField, TResult result)
		{
			Task<TResult>? task = taskField;
			if (task == null) taskField = Task.FromResult(result);
			else if (!task.TrySetResult(result)) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}

		internal static void SetException<TResult>(ref Task<TResult>? taskField, Exception exception)
		{
			if (exception == null) throw new ArgumentNullException("exception");

			// a method that throws before it waited has no task yet
			Task<TResult>? task = taskField;
			if (task == null)
			{
				task = new Task<TResult>(TaskCreationOptions.None, null);
				taskField = task;
			}
			if (!task.TrySetFromException(exception)) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}

		internal static Task<TResult> GetTask<TResult>(ref Task<TResult>? taskField)
		{
			// the compiler asks after the method has waited or ended, so there is a task
			Task<TResult>? task = taskField;
			if (task == null)
			{
				task = new Task<TResult>(TaskCreationOptions.None, null);
				taskField = task;
			}
			return task;
		}
	}

	// ---- builders ----

	/// <summary>
	/// Builds async methods that return Task&lt;TResult&gt;.
	///
	/// Deviations from .NET (for all builders): Start does not put back a SynchronizationContext the method
	/// changed, there is no ExecutionContext to flow, and tasks for results that are frequent (true, false,
	/// small numbers) are not shared.
	/// </summary>
	public struct AsyncTaskMethodBuilder<TResult>
	{
		private Task<TResult>? _task;

		public static AsyncTaskMethodBuilder<TResult> Create() => default;

		/// <summary>Runs the method up to its first wait, on the thread of the caller.</summary>
		public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine
		{
			stateMachine.MoveNext();
		}

		/// <summary>Nothing to do: the state machine is known to the object it moves to.</summary>
		public void SetStateMachine(IAsyncStateMachine stateMachine)
		{
		}

		public Task<TResult> Task => AsyncMethodBuilderCore.GetTask(ref _task);

		public void SetResult(TResult result) => AsyncMethodBuilderCore.SetResult(ref _task, result);

		public void SetException(Exception exception) => AsyncMethodBuilderCore.SetException(ref _task, exception);

		public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : INotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.OnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}

		public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : ICriticalNotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.UnsafeOnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}
	}

	/// <summary>Builds async methods that return Task.</summary>
	public struct AsyncTaskMethodBuilder
	{
		private Task<VoidTaskResult>? _task;

		public static AsyncTaskMethodBuilder Create() => default;

		public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine
		{
			stateMachine.MoveNext();
		}

		public void SetStateMachine(IAsyncStateMachine stateMachine)
		{
		}

		public Task Task => AsyncMethodBuilderCore.GetTask(ref _task);

		public void SetResult()
		{
			// a method that never waited returns Task.CompletedTask
			Task<VoidTaskResult>? task = _task;
			if (task == null) _task = System.Threading.Tasks.Task.s_completedTask;
			else if (!task.TrySetResult(default)) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}

		public void SetException(Exception exception) => AsyncMethodBuilderCore.SetException(ref _task, exception);

		public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : INotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.OnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}

		public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : ICriticalNotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.UnsafeOnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}
	}

	/// <summary>
	/// Builds async methods that return void. Nobody can wait for such a method or see what it throws: an
	/// exception is thrown again in the SynchronizationContext the method was called in, or on a thread of
	/// the pool, where it ends the program.
	/// </summary>
	public struct AsyncVoidMethodBuilder
	{
		private static readonly SendOrPostCallback s_rethrow = Rethrow;

		private Task<VoidTaskResult>? _task;
		private SynchronizationContext? _context;

		public static AsyncVoidMethodBuilder Create()
		{
			SynchronizationContext? context = SynchronizationContext.Current;
			if (context != null) context.OperationStarted();

			AsyncVoidMethodBuilder builder = default;
			builder._context = context;
			return builder;
		}

		public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine
		{
			stateMachine.MoveNext();
		}

		public void SetStateMachine(IAsyncStateMachine stateMachine)
		{
		}

		public void SetResult()
		{
			Task<VoidTaskResult>? task = _task;
			if (task != null) task.TrySetResult(default);

			SynchronizationContext? context = _context;
			if (context != null) context.OperationCompleted();
		}

		public void SetException(Exception exception)
		{
			if (exception == null) throw new ArgumentNullException("exception");

			SynchronizationContext? context = _context;
			if (context != null)
			{
				try
				{
					context.Post(s_rethrow, exception);
				}
				finally
				{
					context.OperationCompleted();
				}
			}
			else
			{
				AwaitContinuation.ThrowAsync(exception);
			}

			Task<VoidTaskResult>? task = _task;
			if (task != null) task.TrySetResult(default);
		}

		private static void Rethrow(object? state)
		{
			throw (Exception)state!;
		}

		public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : INotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.OnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}

		public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : ICriticalNotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.UnsafeOnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}
	}

	/// <summary>Builds async methods that return ValueTask&lt;TResult&gt;: one that never waits needs no task.</summary>
	public struct AsyncValueTaskMethodBuilder<TResult>
	{
		private Task<TResult>? _task;
		private TResult? _result;
		private bool _hasResult;

		public static AsyncValueTaskMethodBuilder<TResult> Create() => default;

		public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine
		{
			stateMachine.MoveNext();
		}

		public void SetStateMachine(IAsyncStateMachine stateMachine)
		{
		}

		public ValueTask<TResult> Task
		{
			get
			{
				if (_hasResult) return new ValueTask<TResult>(_result!);
				return new ValueTask<TResult>(AsyncMethodBuilderCore.GetTask(ref _task));
			}
		}

		public void SetResult(TResult result)
		{
			Task<TResult>? task = _task;
			if (task == null)
			{
				_result = result;
				_hasResult = true;
			}
			else if (!task.TrySetResult(result))
			{
				throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
			}
		}

		public void SetException(Exception exception) => AsyncMethodBuilderCore.SetException(ref _task, exception);

		public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : INotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.OnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}

		public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : ICriticalNotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.UnsafeOnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}
	}

	/// <summary>Builds async methods that return ValueTask.</summary>
	public struct AsyncValueTaskMethodBuilder
	{
		private Task<VoidTaskResult>? _task;
		private bool _completed;

		public static AsyncValueTaskMethodBuilder Create() => default;

		public void Start<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine
		{
			stateMachine.MoveNext();
		}

		public void SetStateMachine(IAsyncStateMachine stateMachine)
		{
		}

		public ValueTask Task
		{
			get
			{
				if (_completed) return default;
				return new ValueTask(AsyncMethodBuilderCore.GetTask(ref _task));
			}
		}

		public void SetResult()
		{
			Task<VoidTaskResult>? task = _task;
			if (task == null) _completed = true;
			else if (!task.TrySetResult(default)) throw new InvalidOperationException("An attempt was made to transition a task to a final state when it had already completed.");
		}

		public void SetException(Exception exception) => AsyncMethodBuilderCore.SetException(ref _task, exception);

		public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : INotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.OnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}

		public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : ICriticalNotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.UnsafeOnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}
	}

	/// <summary>
	/// Builds async iterators (methods with await and yield that return IAsyncEnumerable). Their state
	/// machine is the enumerator, an object from the start; the builder only provides the continuation.
	/// </summary>
	public struct AsyncIteratorMethodBuilder
	{
		private Task<VoidTaskResult>? _task;

		public static AsyncIteratorMethodBuilder Create() => default;

		public void MoveNext<TStateMachine>(ref TStateMachine stateMachine) where TStateMachine : IAsyncStateMachine
		{
			stateMachine.MoveNext();
		}

		public void AwaitOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : INotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.OnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}

		public void AwaitUnsafeOnCompleted<TAwaiter, TStateMachine>(ref TAwaiter awaiter, ref TStateMachine stateMachine)
			where TAwaiter : ICriticalNotifyCompletion
			where TStateMachine : IAsyncStateMachine
		{
			awaiter.UnsafeOnCompleted(AsyncMethodBuilderCore.GetMoveNextAction(ref _task, ref stateMachine));
		}

		/// <summary>The iterator has reached its end.</summary>
		public void Complete()
		{
			Task<VoidTaskResult>? task = _task;
			if (task != null) task.TrySetResult(default);
		}
	}

	// ---- awaiters ----

	/// <summary>What <c>await task</c> works with.</summary>
	public readonly struct TaskAwaiter : ICriticalNotifyCompletion
	{
		private readonly Task _task;

		internal TaskAwaiter(Task task)
		{
			_task = task;
		}

		public bool IsCompleted => _task.IsCompleted;

		public void OnCompleted(Action continuation) => _task.OnAwaitCompleted(continuation, true);

		public void UnsafeOnCompleted(Action continuation) => _task.OnAwaitCompleted(continuation, true);

		/// <summary>Ends the await: throws what the task threw. Waits when the task has not completed.</summary>
		public void GetResult() => _task.GetResultForAwait();
	}

	public readonly struct TaskAwaiter<TResult> : ICriticalNotifyCompletion
	{
		private readonly Task<TResult> _task;

		internal TaskAwaiter(Task<TResult> task)
		{
			_task = task;
		}

		public bool IsCompleted => _task.IsCompleted;

		public void OnCompleted(Action continuation) => _task.OnAwaitCompleted(continuation, true);

		public void UnsafeOnCompleted(Action continuation) => _task.OnAwaitCompleted(continuation, true);

		public TResult GetResult()
		{
			_task.GetResultForAwait();
			return _task.ResultOnSuccess;
		}
	}

	/// <summary>What Task.ConfigureAwait returns.</summary>
	public readonly struct ConfiguredTaskAwaitable
	{
		private readonly ConfiguredTaskAwaiter _awaiter;

		internal ConfiguredTaskAwaitable(Task task, bool continueOnCapturedContext)
		{
			_awaiter = new ConfiguredTaskAwaiter(task, continueOnCapturedContext);
		}

		public ConfiguredTaskAwaiter GetAwaiter() => _awaiter;

		public readonly struct ConfiguredTaskAwaiter : ICriticalNotifyCompletion
		{
			private readonly Task _task;
			private readonly bool _continueOnCapturedContext;

			internal ConfiguredTaskAwaiter(Task task, bool continueOnCapturedContext)
			{
				_task = task;
				_continueOnCapturedContext = continueOnCapturedContext;
			}

			public bool IsCompleted => _task.IsCompleted;

			public void OnCompleted(Action continuation) => _task.OnAwaitCompleted(continuation, _continueOnCapturedContext);

			public void UnsafeOnCompleted(Action continuation) => _task.OnAwaitCompleted(continuation, _continueOnCapturedContext);

			public void GetResult() => _task.GetResultForAwait();
		}
	}

	public readonly struct ConfiguredTaskAwaitable<TResult>
	{
		private readonly ConfiguredTaskAwaiter _awaiter;

		internal ConfiguredTaskAwaitable(Task<TResult> task, bool continueOnCapturedContext)
		{
			_awaiter = new ConfiguredTaskAwaiter(task, continueOnCapturedContext);
		}

		public ConfiguredTaskAwaiter GetAwaiter() => _awaiter;

		public readonly struct ConfiguredTaskAwaiter : ICriticalNotifyCompletion
		{
			private readonly Task<TResult> _task;
			private readonly bool _continueOnCapturedContext;

			internal ConfiguredTaskAwaiter(Task<TResult> task, bool continueOnCapturedContext)
			{
				_task = task;
				_continueOnCapturedContext = continueOnCapturedContext;
			}

			public bool IsCompleted => _task.IsCompleted;

			public void OnCompleted(Action continuation) => _task.OnAwaitCompleted(continuation, _continueOnCapturedContext);

			public void UnsafeOnCompleted(Action continuation) => _task.OnAwaitCompleted(continuation, _continueOnCapturedContext);

			public TResult GetResult()
			{
				_task.GetResultForAwait();
				return _task.ResultOnSuccess;
			}
		}
	}

	/// <summary>What <c>await valueTask</c> works with.</summary>
	public readonly struct ValueTaskAwaiter : ICriticalNotifyCompletion
	{
		private readonly ValueTask _value;

		internal ValueTaskAwaiter(in ValueTask value)
		{
			_value = value;
		}

		public bool IsCompleted => _value.IsCompleted;

		public void OnCompleted(Action continuation) => _value.OnCompleted(continuation, true);

		public void UnsafeOnCompleted(Action continuation) => _value.OnCompleted(continuation, true);

		public void GetResult() => _value.GetResult();
	}

	public readonly struct ValueTaskAwaiter<TResult> : ICriticalNotifyCompletion
	{
		private readonly ValueTask<TResult> _value;

		internal ValueTaskAwaiter(in ValueTask<TResult> value)
		{
			_value = value;
		}

		public bool IsCompleted => _value.IsCompleted;

		public void OnCompleted(Action continuation) => _value.OnCompleted(continuation, true);

		public void UnsafeOnCompleted(Action continuation) => _value.OnCompleted(continuation, true);

		public TResult GetResult() => _value.Result;
	}

	/// <summary>What ValueTask.ConfigureAwait returns.</summary>
	public readonly struct ConfiguredValueTaskAwaitable
	{
		private readonly ValueTask _value;
		private readonly bool _continueOnCapturedContext;

		internal ConfiguredValueTaskAwaitable(in ValueTask value, bool continueOnCapturedContext)
		{
			_value = value;
			_continueOnCapturedContext = continueOnCapturedContext;
		}

		public ConfiguredValueTaskAwaiter GetAwaiter() => new ConfiguredValueTaskAwaiter(in _value, _continueOnCapturedContext);

		public readonly struct ConfiguredValueTaskAwaiter : ICriticalNotifyCompletion
		{
			private readonly ValueTask _value;
			private readonly bool _continueOnCapturedContext;

			internal ConfiguredValueTaskAwaiter(in ValueTask value, bool continueOnCapturedContext)
			{
				_value = value;
				_continueOnCapturedContext = continueOnCapturedContext;
			}

			public bool IsCompleted => _value.IsCompleted;

			public void OnCompleted(Action continuation) => _value.OnCompleted(continuation, _continueOnCapturedContext);

			public void UnsafeOnCompleted(Action continuation) => _value.OnCompleted(continuation, _continueOnCapturedContext);

			public void GetResult() => _value.GetResult();
		}
	}

	public readonly struct ConfiguredValueTaskAwaitable<TResult>
	{
		private readonly ValueTask<TResult> _value;
		private readonly bool _continueOnCapturedContext;

		internal ConfiguredValueTaskAwaitable(in ValueTask<TResult> value, bool continueOnCapturedContext)
		{
			_value = value;
			_continueOnCapturedContext = continueOnCapturedContext;
		}

		public ConfiguredValueTaskAwaiter GetAwaiter() => new ConfiguredValueTaskAwaiter(in _value, _continueOnCapturedContext);

		public readonly struct ConfiguredValueTaskAwaiter : ICriticalNotifyCompletion
		{
			private readonly ValueTask<TResult> _value;
			private readonly bool _continueOnCapturedContext;

			internal ConfiguredValueTaskAwaiter(in ValueTask<TResult> value, bool continueOnCapturedContext)
			{
				_value = value;
				_continueOnCapturedContext = continueOnCapturedContext;
			}

			public bool IsCompleted => _value.IsCompleted;

			public void OnCompleted(Action continuation) => _value.OnCompleted(continuation, _continueOnCapturedContext);

			public void UnsafeOnCompleted(Action continuation) => _value.OnCompleted(continuation, _continueOnCapturedContext);

			public TResult GetResult() => _value.Result;
		}
	}

	/// <summary>What Task.Yield returns: awaiting it always waits, until the thread pool (or the SynchronizationContext) gets to the rest of the method.</summary>
	public readonly struct YieldAwaitable
	{
		public YieldAwaiter GetAwaiter() => default;

		public readonly struct YieldAwaiter : ICriticalNotifyCompletion
		{
			public bool IsCompleted => false;

			public void OnCompleted(Action continuation)
			{
				if (continuation == null) throw new ArgumentNullException("continuation");

				SynchronizationContext? context = SynchronizationContext.Current;
				if (context != null) context.Post(AwaitContinuation.InvokeAction, continuation);
				else ThreadPool.Queue(continuation);
			}

			public void UnsafeOnCompleted(Action continuation) => OnCompleted(continuation);

			public void GetResult()
			{
			}
		}
	}

	// ---- await foreach and await using with settings ----

	/// <summary>What ConfigureAwait of an IAsyncDisposable returns, for <c>await using</c>.</summary>
	public readonly struct ConfiguredAsyncDisposable
	{
		private readonly IAsyncDisposable _source;
		private readonly bool _continueOnCapturedContext;

		internal ConfiguredAsyncDisposable(IAsyncDisposable source, bool continueOnCapturedContext)
		{
			_source = source;
			_continueOnCapturedContext = continueOnCapturedContext;
		}

		public ConfiguredValueTaskAwaitable DisposeAsync() => _source.DisposeAsync().ConfigureAwait(_continueOnCapturedContext);
	}

	/// <summary>What WithCancellation and ConfigureAwait of an IAsyncEnumerable return, for <c>await foreach</c>.</summary>
	public readonly struct ConfiguredCancelableAsyncEnumerable<T>
	{
		private readonly IAsyncEnumerable<T> _enumerable;
		private readonly CancellationToken _cancellationToken;
		private readonly bool _continueOnCapturedContext;

		internal ConfiguredCancelableAsyncEnumerable(IAsyncEnumerable<T> enumerable, bool continueOnCapturedContext, CancellationToken cancellationToken)
		{
			_enumerable = enumerable;
			_continueOnCapturedContext = continueOnCapturedContext;
			_cancellationToken = cancellationToken;
		}

		public ConfiguredCancelableAsyncEnumerable<T> ConfigureAwait(bool continueOnCapturedContext) =>
			new ConfiguredCancelableAsyncEnumerable<T>(_enumerable, continueOnCapturedContext, _cancellationToken);

		public ConfiguredCancelableAsyncEnumerable<T> WithCancellation(CancellationToken cancellationToken) =>
			new ConfiguredCancelableAsyncEnumerable<T>(_enumerable, _continueOnCapturedContext, cancellationToken);

		public Enumerator GetAsyncEnumerator() => new Enumerator(_enumerable.GetAsyncEnumerator(_cancellationToken), _continueOnCapturedContext);

		public readonly struct Enumerator
		{
			private readonly IAsyncEnumerator<T> _enumerator;
			private readonly bool _continueOnCapturedContext;

			internal Enumerator(IAsyncEnumerator<T> enumerator, bool continueOnCapturedContext)
			{
				_enumerator = enumerator;
				_continueOnCapturedContext = continueOnCapturedContext;
			}

			public ConfiguredValueTaskAwaitable<bool> MoveNextAsync() => _enumerator.MoveNextAsync().ConfigureAwait(_continueOnCapturedContext);

			public T Current => _enumerator.Current;

			public ConfiguredValueTaskAwaitable DisposeAsync() => _enumerator.DisposeAsync().ConfigureAwait(_continueOnCapturedContext);
		}
	}
}

namespace System.Threading.Tasks
{
	using System.Runtime.CompilerServices;

	public static class TaskAsyncEnumerableExtensions
	{
		public static ConfiguredAsyncDisposable ConfigureAwait(this IAsyncDisposable source, bool continueOnCapturedContext) =>
			new ConfiguredAsyncDisposable(source, continueOnCapturedContext);

		public static ConfiguredCancelableAsyncEnumerable<T> ConfigureAwait<T>(this IAsyncEnumerable<T> source, bool continueOnCapturedContext) =>
			new ConfiguredCancelableAsyncEnumerable<T>(source, continueOnCapturedContext, default);

		/// <summary>The token <c>await foreach</c> passes to GetAsyncEnumerator.</summary>
		public static ConfiguredCancelableAsyncEnumerable<T> WithCancellation<T>(this IAsyncEnumerable<T> source, CancellationToken cancellationToken) =>
			new ConfiguredCancelableAsyncEnumerable<T>(source, true, cancellationToken);
	}
}
