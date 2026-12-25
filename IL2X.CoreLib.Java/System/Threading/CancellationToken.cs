using System.Collections.Generic;
using System.Threading.Tasks;

namespace System.Threading
{
	/// <summary>
	/// Tells an operation that it should stop; handed out by a <see cref="CancellationTokenSource"/>.
	/// </summary>
	public readonly struct CancellationToken : IEquatable<CancellationToken>
	{
		// null for tokens that can never be cancelled
		private readonly CancellationTokenSource? _source;

		/// <summary>A token that is cancelled from the start, or one that never will be.</summary>
		public CancellationToken(bool canceled)
		{
			_source = canceled ? CancellationTokenSource.Canceled : null;
		}

		internal CancellationToken(CancellationTokenSource source)
		{
			_source = source;
		}

		/// <summary>A token that is never cancelled.</summary>
		public static CancellationToken None => default;

		public bool IsCancellationRequested => _source != null && _source.IsCancellationRequested;

		public bool CanBeCanceled => _source != null;

		internal CancellationTokenSource? Source => _source;

		/// <summary>An event that is set when the token is cancelled, for waiting for the token and other handles at once.</summary>
		public WaitHandle WaitHandle => (_source ?? CancellationTokenSource.Never).WaitHandle;

		/// <summary>Throws an <see cref="OperationCanceledException"/> that carries this token when it is cancelled.</summary>
		public void ThrowIfCancellationRequested()
		{
			if (IsCancellationRequested) throw new OperationCanceledException("The operation was canceled.", this);
		}

		/// <summary>
		/// Has the callback called when the token is cancelled, by the thread that cancels it; right away
		/// when it already is. Disposing the result takes the callback back.
		/// </summary>
		public CancellationTokenRegistration Register(Action callback)
		{
			if (callback == null) throw new ArgumentNullException("callback");
			return _source != null ? _source.Register(callback, null, null) : default;
		}

		public CancellationTokenRegistration Register(Action<object?> callback, object? state)
		{
			if (callback == null) throw new ArgumentNullException("callback");
			return _source != null ? _source.Register(null, callback, state) : default;
		}

		/// <summary>The useSynchronizationContext parameter has no meaning: there are no synchronization contexts.</summary>
		public CancellationTokenRegistration Register(Action callback, bool useSynchronizationContext) => Register(callback);

		/// <summary>The useSynchronizationContext parameter has no meaning: there are no synchronization contexts.</summary>
		public CancellationTokenRegistration Register(Action<object?> callback, object? state, bool useSynchronizationContext) => Register(callback, state);

		/// <summary>The same as Register: there is no execution context that could flow or not.</summary>
		public CancellationTokenRegistration UnsafeRegister(Action<object?> callback, object? state) => Register(callback, state);

		public bool Equals(CancellationToken other) => _source == other._source;

		public override bool Equals(object? other) => other is CancellationToken token && Equals(token);

		public override int GetHashCode() => _source != null ? _source.GetHashCode() : 0;

		public static bool operator ==(CancellationToken left, CancellationToken right) => left._source == right._source;

		public static bool operator !=(CancellationToken left, CancellationToken right) => left._source != right._source;
	}

	/// <summary>A callback registered with a <see cref="CancellationToken"/>.</summary>
	public readonly struct CancellationTokenRegistration : IDisposable, IEquatable<CancellationTokenRegistration>
	{
		private readonly CancellationTokenSource? _source;
		private readonly CancellationTokenSource.Callback? _callback;

		internal CancellationTokenRegistration(CancellationTokenSource source, CancellationTokenSource.Callback callback)
		{
			_source = source;
			_callback = callback;
		}

		/// <summary>The token the callback was registered with.</summary>
		public CancellationToken Token => _source != null ? new CancellationToken(_source) : default;

		/// <summary>
		/// Takes the callback back.
		/// Deviation from .NET: does not wait for the callback when another thread is running it right now.
		/// </summary>
		public void Dispose()
		{
			Unregister();
		}

		/// <summary>Takes the callback back. Returns false when it has been called or taken back before.</summary>
		public bool Unregister()
		{
			return _source != null && _source.Unregister(_callback!);
		}

		public bool Equals(CancellationTokenRegistration other) => _source == other._source && _callback == other._callback;

		public override bool Equals(object? other) => other is CancellationTokenRegistration registration && Equals(registration);

		public override int GetHashCode() => _callback != null ? _callback.GetHashCode() : 0;

		public static bool operator ==(CancellationTokenRegistration left, CancellationTokenRegistration right) => left.Equals(right);

		public static bool operator !=(CancellationTokenRegistration left, CancellationTokenRegistration right) => !left.Equals(right);
	}

	/// <summary>
	/// Cancels the operations that were given its <see cref="Token"/>.
	///
	/// Deviations from .NET:
	/// - No TryReset.
	/// - Dispose only stops the time of CancelAfter: a disposed source can still be used.
	/// </summary>
	public class CancellationTokenSource : IDisposable
	{
		/// <summary>The source of the tokens that are cancelled from the start.</summary>
		internal static readonly CancellationTokenSource Canceled = new CancellationTokenSource(true);

		// 0, or 1 from the moment Cancel is called
		private int _canceled;

		// Raised when the source is cancelled: threads that wait for something else and for this token
		// (il2x_sync_any_wait) are told to look again.
		private int _signal;

		// the callbacks to call, newest first; guarded by the lock of this object
		private Callback? _callbacks;

		// what cancels the source after a time, once CancelAfter was called
		private TimeLimit? _timeLimit;

		// the event of the WaitHandle property, once it was asked for
		private ManualResetEvent? _waitHandle;

		// the source of the tokens that are never cancelled, for their WaitHandle; made when one is asked for
		private static CancellationTokenSource? s_never;

		internal static CancellationTokenSource Never
		{
			get
			{
				CancellationTokenSource? never = Volatile.Read(ref s_never);
				if (never != null) return never;
				never = new CancellationTokenSource();
				return Interlocked.CompareExchange(ref s_never, never, null) ?? never;
			}
		}

		/// <summary>The event that is set when the source is cancelled; made when it is first asked for.</summary>
		internal WaitHandle WaitHandle
		{
			get
			{
				ManualResetEvent? handle = Volatile.Read(ref _waitHandle);
				if (handle == null)
				{
					handle = new ManualResetEvent(false);
					handle = Interlocked.CompareExchange(ref _waitHandle, handle, null) ?? handle;
				}

				// Cancel sets the flag before it looks for the event: one of the two sees the other
				if (IsCancellationRequested) handle.Set();
				return handle;
			}
		}

		public CancellationTokenSource()
		{
		}

		/// <summary>A source that is cancelled after the given number of milliseconds; see <see cref="CancelAfter(int)"/>.</summary>
		public CancellationTokenSource(int millisecondsDelay)
		{
			if (millisecondsDelay < -1) throw new ArgumentOutOfRangeException("millisecondsDelay");
			CancelAfter(millisecondsDelay);
		}

		public CancellationTokenSource(TimeSpan delay)
		{
			CancelAfter(SyncNative.ToMilliseconds(delay, "delay"));
		}

		private CancellationTokenSource(bool canceled)
		{
			_canceled = canceled ? 1 : 0;
			_signal = _canceled;
		}

		public bool IsCancellationRequested => Volatile.Read(ref _canceled) != 0;

		public CancellationToken Token => new CancellationToken(this);

		/// <summary>
		/// Cancels the tokens of the source and calls the callbacks registered with them, newest first, on
		/// the calling thread. Exceptions of callbacks are thrown as one AggregateException after all
		/// callbacks ran.
		/// </summary>
		public void Cancel()
		{
			Cancel(false);
		}

		/// <summary>Like <see cref="Cancel()"/>; with throwOnFirstException the first exception of a callback ends the call.</summary>
		public void Cancel(bool throwOnFirstException)
		{
			if (Interlocked.Exchange(ref _canceled, 1) != 0) return;
			SyncNative.CountSet(ref _signal, 1);
			Volatile.Read(ref _waitHandle)?.Set();

			List<Exception>? exceptions = null;
			while (true)
			{
				Callback? callback;
				lock (this)
				{
					callback = _callbacks;
					if (callback != null) Remove(callback);
				}
				if (callback == null) break;

				try
				{
					callback.Invoke();
				}
				catch (Exception exception)
				{
					if (throwOnFirstException) throw;
					exceptions ??= new List<Exception>();
					exceptions.Add(exception);
				}
			}

			if (exceptions != null) throw new AggregateException(exceptions.ToArray());
		}

		/// <summary>
		/// Cancels the source in the given number of milliseconds, on a thread of the thread pool; -1 takes
		/// a time that was set before back. Calling it again sets the time anew.
		/// </summary>
		public void CancelAfter(int millisecondsDelay)
		{
			if (millisecondsDelay < -1) throw new ArgumentOutOfRangeException("millisecondsDelay");
			if (IsCancellationRequested) return;

			TimeLimit? limit = Volatile.Read(ref _timeLimit);
			if (limit == null)
			{
				if (millisecondsDelay == Timeout.Infinite) return;
				limit = new TimeLimit(this);
				limit = Interlocked.CompareExchange(ref _timeLimit, limit, null) ?? limit;
			}

			if (millisecondsDelay == Timeout.Infinite) TimerQueue.Cancel(limit);
			else TimerQueue.Schedule(limit, millisecondsDelay, 0);
		}

		public void CancelAfter(TimeSpan delay)
		{
			CancelAfter(SyncNative.ToMilliseconds(delay, "delay"));
		}

		/// <summary>Cancels the source on a thread of the thread pool. The task completes when the callbacks have run.</summary>
		public Task CancelAsync()
		{
			if (IsCancellationRequested) return Task.CompletedTask;
			return Task.Run(new Action(Cancel));
		}

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			TimeLimit? limit = Volatile.Read(ref _timeLimit);
			if (limit != null) TimerQueue.Cancel(limit);
		}

		/// <summary>The entry of the timer queue that cancels the source.</summary>
		private sealed class TimeLimit : TimerQueueEntry, IThreadPoolWorkItem
		{
			private readonly CancellationTokenSource _source;

			internal TimeLimit(CancellationTokenSource source)
			{
				_source = source;
			}

			// the callbacks of the tokens are code of the program: not for the thread of the timers
			internal override void Fire()
			{
				ThreadPool.Queue(this);
			}

			public void Execute()
			{
				_source.Cancel();
			}
		}

		/// <summary>A source that is cancelled when the token is (or when it is cancelled itself).</summary>
		public static CancellationTokenSource CreateLinkedTokenSource(CancellationToken token)
		{
			var linked = new CancellationTokenSource();
			linked.LinkTo(token);
			return linked;
		}

		/// <summary>A source that is cancelled when one of the tokens is (or when it is cancelled itself).</summary>
		public static CancellationTokenSource CreateLinkedTokenSource(CancellationToken token1, CancellationToken token2)
		{
			var linked = new CancellationTokenSource();
			linked.LinkTo(token1);
			linked.LinkTo(token2);
			return linked;
		}

		public static CancellationTokenSource CreateLinkedTokenSource(params CancellationToken[] tokens)
		{
			if (tokens == null) throw new ArgumentNullException("tokens");

			var linked = new CancellationTokenSource();
			for (int i = 0; i != tokens.Length; ++i) linked.LinkTo(tokens[i]);
			return linked;
		}

		private void LinkTo(CancellationToken token)
		{
			if (token.CanBeCanceled) token.Register(CancelLinked, this);
		}

		private static void CancelLinked(object? source)
		{
			((CancellationTokenSource)source!).Cancel();
		}

		internal CancellationTokenRegistration Register(Action? action, Action<object?>? actionWithState, object? state)
		{
			var callback = new Callback(action, actionWithState, state);
			bool registered = false;
			if (Volatile.Read(ref _canceled) == 0)
			{
				lock (this)
				{
					// Cancel looks at the list after it has set the flag: a callback added before that is found
					if (Volatile.Read(ref _canceled) == 0)
					{
						callback.Next = _callbacks;
						if (_callbacks != null) _callbacks.Previous = callback;
						_callbacks = callback;
						callback.Registered = true;
						registered = true;
					}
				}
			}

			if (registered) return new CancellationTokenRegistration(this, callback);

			callback.Invoke();
			return default;
		}

		internal bool Unregister(Callback callback)
		{
			lock (this)
			{
				if (!callback.Registered) return false;
				Remove(callback);
				return true;
			}
		}

		/// <summary>Takes a callback out of the list. Called with the lock held.</summary>
		private void Remove(Callback callback)
		{
			if (callback.Previous != null) callback.Previous.Next = callback.Next;
			else _callbacks = callback.Next;
			if (callback.Next != null) callback.Next.Previous = callback.Previous;

			callback.Next = null;
			callback.Previous = null;
			callback.Registered = false;
		}

		/// <summary>
		/// Whether the source was cancelled, for threads that wait for a counter and for a token at the same time
		/// (WaitHandle.WaitCount): asked under the lock of the native runtime under which Cancel looks for such
		/// threads, so a thread that reads false here is told when that changes.
		/// </summary>
		internal bool IsSignaled => SyncNative.CountGet(ref _signal) != 0;

		/// <summary>A callback of a token of this source.</summary>
		internal sealed class Callback
		{
			private readonly Action? _action;
			private readonly Action<object?>? _actionWithState;
			private readonly object? _state;

			// the list of the source, guarded by its lock
			internal Callback? Next;
			internal Callback? Previous;
			internal bool Registered;

			internal Callback(Action? action, Action<object?>? actionWithState, object? state)
			{
				_action = action;
				_actionWithState = actionWithState;
				_state = state;
			}

			internal void Invoke()
			{
				if (_action != null) _action();
				else _actionWithState!(_state);
			}
		}
	}
}
