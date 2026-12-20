using System.Collections.Generic;

namespace System.Threading.Tasks
{
	/// <summary>Options of the loops of <see cref="Parallel"/>.</summary>
	public class ParallelOptions
	{
		private int _maxDegreeOfParallelism = -1;
		private CancellationToken _cancellationToken;

		/// <summary>The most threads a loop runs on at the same time; -1 (the default) for one per processor.</summary>
		public int MaxDegreeOfParallelism
		{
			get => _maxDegreeOfParallelism;
			set
			{
				if (value == 0 || value < -1) throw new ArgumentOutOfRangeException("MaxDegreeOfParallelism");
				_maxDegreeOfParallelism = value;
			}
		}

		/// <summary>
		/// When the token is cancelled, iterations that have not started are skipped and the loop throws an
		/// OperationCanceledException once the running ones have finished.
		/// </summary>
		public CancellationToken CancellationToken
		{
			get => _cancellationToken;
			set => _cancellationToken = value;
		}
	}

	/// <summary>How a loop of <see cref="Parallel"/> ended.</summary>
	public struct ParallelLoopResult
	{
		private readonly bool _completed;
		private readonly long? _lowestBreakIteration;

		internal ParallelLoopResult(bool completed, long? lowestBreakIteration)
		{
			_completed = completed;
			_lowestBreakIteration = lowestBreakIteration;
		}

		/// <summary>Every iteration ran: the loop was not ended early with Stop or Break.</summary>
		public bool IsCompleted => _completed;

		/// <summary>The lowest iteration that called Break; null when none did.</summary>
		public long? LowestBreakIteration => _lowestBreakIteration;
	}

	/// <summary>
	/// What the body of a loop of <see cref="Parallel"/> ends the loop early with. Each thread of a loop has
	/// its own object; it must not be used outside the body it was passed to.
	///
	/// Because iterations are handed out in ascending order, every iteration below one that runs has been
	/// started. Break therefore has nothing left to start, and Stop and Break differ only in what the result
	/// of the loop says.
	/// </summary>
	public class ParallelLoopState
	{
		private readonly ParallelLoop _loop;

		// the iteration the thread of this object is running
		internal long CurrentIteration;

		internal ParallelLoopState(ParallelLoop loop)
		{
			_loop = loop;
		}

		/// <summary>No more iterations are started. Iterations that are running finish.</summary>
		public void Stop()
		{
			_loop.Stop();
		}

		/// <summary>No iterations after the current one are started. Iterations that are running finish.</summary>
		public void Break()
		{
			_loop.Break(CurrentIteration);
		}

		/// <summary>Some iteration has called <see cref="Stop"/>.</summary>
		public bool IsStopped => _loop.IsStopped;

		/// <summary>Some iteration has thrown an exception.</summary>
		public bool IsExceptional => _loop.HasFailures;

		/// <summary>The lowest iteration that has called <see cref="Break"/>; null when none has.</summary>
		public long? LowestBreakIteration => _loop.LowestBreakIteration;

		/// <summary>The loop is ending early and the current iteration is not one that has to finish.</summary>
		public bool ShouldExitCurrentIteration
		{
			get
			{
				if (_loop.IsStopped || _loop.HasFailures || _loop.IsCanceled) return true;
				long? lowest = _loop.LowestBreakIteration;
				return lowest != null && CurrentIteration > lowest.GetValueOrDefault();
			}
		}
	}

	/// <summary>
	/// Runs the iterations of loops on several threads.
	///
	/// Deviations from .NET:
	/// - The loops do not use the thread pool or tasks. Each loop starts its own threads: as many as the
	///   degree of parallelism allows, but not more than there are iterations, and one less because the calling
	///   thread takes part. The threads are gone when the loop returns.
	/// - Iterations are handed out one by one, in ascending order, to whichever thread is free. Loops with
	///   very small bodies are better off with a few iterations that each do a larger piece of the work.
	/// - ForEach copies the elements of its source into an array before the loop starts (arrays are used as
	///   they are). There are no partitioners, no ForEach with both an index and thread local state (it
	///   needs a delegate with five type parameters, which the core library does not have), and no
	///   asynchronous loops.
	/// - The thread local state of a thread is created when the thread gets its first iteration.
	/// - When an iteration throws, iterations that have not started yet are skipped and the exceptions of
	///   all threads are thrown as one AggregateException, like in .NET. Invoke runs every action first.
	/// </summary>
	public static class Parallel
	{
		// ---- For ----

		public static ParallelLoopResult For(int fromInclusive, int toExclusive, Action<int> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			return Run(new ParallelLoop(fromInclusive, toExclusive, body, null, null, null), null);
		}

		public static ParallelLoopResult For(int fromInclusive, int toExclusive, ParallelOptions parallelOptions, Action<int> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			return Run(new ParallelLoop(fromInclusive, toExclusive, body, null, null, null), parallelOptions);
		}

		public static ParallelLoopResult For(long fromInclusive, long toExclusive, Action<long> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			return Run(new ParallelLoop(fromInclusive, toExclusive, null, body, null, null), null);
		}

		public static ParallelLoopResult For(long fromInclusive, long toExclusive, ParallelOptions parallelOptions, Action<long> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			return Run(new ParallelLoop(fromInclusive, toExclusive, null, body, null, null), parallelOptions);
		}

		// ---- For with a ParallelLoopState ----

		public static ParallelLoopResult For(int fromInclusive, int toExclusive, Action<int, ParallelLoopState> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			return Run(new ParallelLoop(fromInclusive, toExclusive, null, null, null, (index, state) => body((int)index, state)), null);
		}

		public static ParallelLoopResult For(int fromInclusive, int toExclusive, ParallelOptions parallelOptions, Action<int, ParallelLoopState> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			return Run(new ParallelLoop(fromInclusive, toExclusive, null, null, null, (index, state) => body((int)index, state)), parallelOptions);
		}

		public static ParallelLoopResult For(long fromInclusive, long toExclusive, Action<long, ParallelLoopState> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			return Run(new ParallelLoop(fromInclusive, toExclusive, null, null, null, body), null);
		}

		public static ParallelLoopResult For(long fromInclusive, long toExclusive, ParallelOptions parallelOptions, Action<long, ParallelLoopState> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			return Run(new ParallelLoop(fromInclusive, toExclusive, null, null, null, body), parallelOptions);
		}

		// ---- For with thread local state ----

		/// <summary>
		/// Each thread of the loop creates its state with localInit, passes it through its iterations (the body
		/// returns the state for the next one) and hands the last one to localFinally.
		/// </summary>
		public static ParallelLoopResult For<TLocal>(int fromInclusive, int toExclusive, Func<TLocal> localInit, Func<int, ParallelLoopState, TLocal, TLocal> body, Action<TLocal> localFinally)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (localInit == null) throw new ArgumentNullException("localInit");
			if (localFinally == null) throw new ArgumentNullException("localFinally");
			return Run(new ParallelLocalLoop<TLocal>(fromInclusive, toExclusive, localInit, (index, state, local) => body((int)index, state, local), localFinally), null);
		}

		public static ParallelLoopResult For<TLocal>(int fromInclusive, int toExclusive, ParallelOptions parallelOptions, Func<TLocal> localInit, Func<int, ParallelLoopState, TLocal, TLocal> body, Action<TLocal> localFinally)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (localInit == null) throw new ArgumentNullException("localInit");
			if (localFinally == null) throw new ArgumentNullException("localFinally");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			return Run(new ParallelLocalLoop<TLocal>(fromInclusive, toExclusive, localInit, (index, state, local) => body((int)index, state, local), localFinally), parallelOptions);
		}

		public static ParallelLoopResult For<TLocal>(long fromInclusive, long toExclusive, Func<TLocal> localInit, Func<long, ParallelLoopState, TLocal, TLocal> body, Action<TLocal> localFinally)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (localInit == null) throw new ArgumentNullException("localInit");
			if (localFinally == null) throw new ArgumentNullException("localFinally");
			return Run(new ParallelLocalLoop<TLocal>(fromInclusive, toExclusive, localInit, body, localFinally), null);
		}

		public static ParallelLoopResult For<TLocal>(long fromInclusive, long toExclusive, ParallelOptions parallelOptions, Func<TLocal> localInit, Func<long, ParallelLoopState, TLocal, TLocal> body, Action<TLocal> localFinally)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (localInit == null) throw new ArgumentNullException("localInit");
			if (localFinally == null) throw new ArgumentNullException("localFinally");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			return Run(new ParallelLocalLoop<TLocal>(fromInclusive, toExclusive, localInit, body, localFinally), parallelOptions);
		}

		// ---- ForEach ----

		public static ParallelLoopResult ForEach<TSource>(IEnumerable<TSource> source, Action<TSource> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			TSource[] items = Snapshot(source);
			return Run(new ParallelLoop(0, items.Length, null, index => body(items[(int)index]), null, null), null);
		}

		public static ParallelLoopResult ForEach<TSource>(IEnumerable<TSource> source, ParallelOptions parallelOptions, Action<TSource> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			TSource[] items = Snapshot(source);
			return Run(new ParallelLoop(0, items.Length, null, index => body(items[(int)index]), null, null), parallelOptions);
		}

		public static ParallelLoopResult ForEach<TSource>(IEnumerable<TSource> source, Action<TSource, ParallelLoopState> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			TSource[] items = Snapshot(source);
			return Run(new ParallelLoop(0, items.Length, null, null, null, (index, state) => body(items[(int)index], state)), null);
		}

		public static ParallelLoopResult ForEach<TSource>(IEnumerable<TSource> source, ParallelOptions parallelOptions, Action<TSource, ParallelLoopState> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			TSource[] items = Snapshot(source);
			return Run(new ParallelLoop(0, items.Length, null, null, null, (index, state) => body(items[(int)index], state)), parallelOptions);
		}

		/// <summary>The third argument of the body is the position of the element in the source.</summary>
		public static ParallelLoopResult ForEach<TSource>(IEnumerable<TSource> source, Action<TSource, ParallelLoopState, long> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			TSource[] items = Snapshot(source);
			return Run(new ParallelLoop(0, items.Length, null, null, null, (index, state) => body(items[(int)index], state, index)), null);
		}

		public static ParallelLoopResult ForEach<TSource>(IEnumerable<TSource> source, ParallelOptions parallelOptions, Action<TSource, ParallelLoopState, long> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			TSource[] items = Snapshot(source);
			return Run(new ParallelLoop(0, items.Length, null, null, null, (index, state) => body(items[(int)index], state, index)), parallelOptions);
		}

		/// <summary>ForEach with thread local state; see <see cref="For{TLocal}(int, int, Func{TLocal}, Func{int, ParallelLoopState, TLocal, TLocal}, Action{TLocal})"/>.</summary>
		public static ParallelLoopResult ForEach<TSource, TLocal>(IEnumerable<TSource> source, Func<TLocal> localInit, Func<TSource, ParallelLoopState, TLocal, TLocal> body, Action<TLocal> localFinally)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (localInit == null) throw new ArgumentNullException("localInit");
			if (localFinally == null) throw new ArgumentNullException("localFinally");
			TSource[] items = Snapshot(source);
			return Run(new ParallelLocalLoop<TLocal>(0, items.Length, localInit, (index, state, local) => body(items[(int)index], state, local), localFinally), null);
		}

		public static ParallelLoopResult ForEach<TSource, TLocal>(IEnumerable<TSource> source, ParallelOptions parallelOptions, Func<TLocal> localInit, Func<TSource, ParallelLoopState, TLocal, TLocal> body, Action<TLocal> localFinally)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (localInit == null) throw new ArgumentNullException("localInit");
			if (localFinally == null) throw new ArgumentNullException("localFinally");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			TSource[] items = Snapshot(source);
			return Run(new ParallelLocalLoop<TLocal>(0, items.Length, localInit, (index, state, local) => body(items[(int)index], state, local), localFinally), parallelOptions);
		}

		/// <summary>The elements of the source as an array: the loop hands out positions.</summary>
		private static TSource[] Snapshot<TSource>(IEnumerable<TSource> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			if (source is TSource[] array) return array;
			if (source is List<TSource> list) return list.ToArray();

			var items = new List<TSource>();
			foreach (TSource item in source) items.Add(item);
			return items.ToArray();
		}

		// ---- Invoke ----

		/// <summary>Runs the actions, possibly at the same time, and returns when all of them have finished.</summary>
		public static void Invoke(params Action[] actions)
		{
			InvokeCore(null, actions);
		}

		public static void Invoke(ParallelOptions parallelOptions, params Action[] actions)
		{
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			InvokeCore(parallelOptions, actions);
		}

		private static void InvokeCore(ParallelOptions? parallelOptions, Action[] actions)
		{
			if (actions == null) throw new ArgumentNullException("actions");

			var copied = new Action[actions.Length];
			for (int i = 0; i != copied.Length; ++i)
			{
				copied[i] = actions[i] ?? throw new ArgumentException("One of the actions was null.", "actions");
			}
			Run(new ParallelLoop(0, copied.Length, null, null, copied, null), parallelOptions);
		}

		private static ParallelLoopResult Run(ParallelLoop loop, ParallelOptions? options)
		{
			int maxDegreeOfParallelism = -1;
			if (options != null)
			{
				maxDegreeOfParallelism = options.MaxDegreeOfParallelism;
				loop.Token = options.CancellationToken;
				loop.Token.ThrowIfCancellationRequested();
			}

			long count = loop.Count;
			if (count <= 0) return new ParallelLoopResult(true, null);

			int workerCount = maxDegreeOfParallelism == -1 ? Environment.ProcessorCount : maxDegreeOfParallelism;
			if (workerCount > count) workerCount = (int)count;

			// the calling thread is one of the workers
			Thread[]? threads = null;
			int started = 0;
			if (workerCount > 1)
			{
				threads = new Thread[workerCount - 1];
				ThreadStart work = loop.Work;
				for (; started != threads.Length; ++started)
				{
					var thread = new Thread(work);
					thread.IsBackground = true;
					try
					{
						thread.Start();
					}
					catch (OutOfMemoryException)
					{
						// the system has no more threads to give: the loop runs on the ones it got
						break;
					}
					threads[started] = thread;
				}
			}

			loop.Work();
			for (int i = 0; i != started; ++i) threads![i].Join();

			loop.ThrowFailures();
			if (loop.IsCanceled) throw new OperationCanceledException("The operation was canceled.", loop.Token);
			return new ParallelLoopResult(!loop.EndedEarly, loop.LowestBreakIteration);
		}
	}

	/// <summary>One running loop of <see cref="Parallel"/>, shared by its threads.</summary>
	internal class ParallelLoop
	{
		private const int Stopped = 1;
		private const int Broken = 2;

		private readonly long _toExclusive;
		private readonly long _fromInclusive;
		private readonly Action<int>? _intBody;
		private readonly Action<long>? _longBody;
		private readonly Action[]? _actions;
		private readonly Action<long, ParallelLoopState>? _stateBody;

		// the next iteration to hand out; goes past the end when threads look for more work than there is
		private long _next;

		// exceptions of iterations, newest first; iterations of For stop being handed out once there is one
		private ParallelLoopFailure? _failures;

		// 0, Stopped or Broken: no more iterations are handed out
		private int _ended;

		// the lowest iteration that called Break
		private long _lowestBreak = long.MaxValue;

		// 1 once a thread found the token cancelled
		private int _canceled;

		internal CancellationToken Token;

		internal ParallelLoop(long fromInclusive, long toExclusive, Action<int>? intBody, Action<long>? longBody, Action[]? actions, Action<long, ParallelLoopState>? stateBody)
		{
			_fromInclusive = fromInclusive;
			_toExclusive = toExclusive;
			_intBody = intBody;
			_longBody = longBody;
			_actions = actions;
			_stateBody = stateBody;
			_next = fromInclusive;
		}

		internal long Count => _toExclusive > _fromInclusive ? _toExclusive - _fromInclusive : 0;

		internal bool IsStopped => Volatile.Read(ref _ended) == Stopped;

		internal bool EndedEarly => Volatile.Read(ref _ended) != 0;

		internal bool IsCanceled => Volatile.Read(ref _canceled) != 0;

		internal bool HasFailures => Interlocked.CompareExchange(ref _failures, null, null) != null;

		internal long? LowestBreakIteration
		{
			get
			{
				if (Volatile.Read(ref _ended) != Broken) return null;
				return Interlocked.Read(ref _lowestBreak);
			}
		}

		internal void Stop()
		{
			if (Interlocked.CompareExchange(ref _ended, Stopped, 0) == Broken)
			{
				throw new InvalidOperationException("Stop was called after Break was called.");
			}
		}

		internal void Break(long iteration)
		{
			if (Interlocked.CompareExchange(ref _ended, Broken, 0) == Stopped)
			{
				throw new InvalidOperationException("Break was called after Stop was called.");
			}

			long lowest = Interlocked.Read(ref _lowestBreak);
			while (iteration < lowest)
			{
				long previous = Interlocked.CompareExchange(ref _lowestBreak, iteration, lowest);
				if (previous == lowest) break;
				lowest = previous;
			}
		}

		/// <summary>The next iteration for the calling thread; false when the loop has no more for it.</summary>
		protected bool TryTake(out long index)
		{
			index = 0;

			// the actions of Invoke all run, also after one of them failed
			if (_actions == null && Interlocked.CompareExchange(ref _failures, null, null) != null) return false;
			if (Volatile.Read(ref _ended) != 0) return false;
			if (Token.IsCancellationRequested)
			{
				Volatile.Write(ref _canceled, 1);
				return false;
			}

			index = Interlocked.Increment(ref _next) - 1;
			return index < _toExclusive;
		}

		/// <summary>What every thread of the loop runs: takes iterations until none are left.</summary>
		internal void Work()
		{
			bool more = true;
			while (more)
			{
				more = false;
				try
				{
					RunIterations();
				}
				catch (Exception exception)
				{
					var failure = new ParallelLoopFailure(exception);
					ParallelLoopFailure? next;
					do
					{
						next = Interlocked.CompareExchange(ref _failures, null, null);
						failure.Next = next;
					}
					while (Interlocked.CompareExchange(ref _failures, failure, next) != next);

					more = _actions != null;
				}
			}
		}

		protected virtual void RunIterations()
		{
			long index;
			if (_stateBody != null)
			{
				var state = new ParallelLoopState(this);
				while (TryTake(out index))
				{
					state.CurrentIteration = index;
					_stateBody(index, state);
				}
			}
			else
			{
				while (TryTake(out index))
				{
					if (_intBody != null) _intBody((int)index);
					else if (_longBody != null) _longBody(index);
					else _actions![(int)index]();
				}
			}
		}

		internal void ThrowFailures()
		{
			ParallelLoopFailure? failure = _failures;
			if (failure == null) return;

			int count = 0;
			for (ParallelLoopFailure? current = failure; current != null; current = current.Next) ++count;

			// oldest first
			var exceptions = new Exception[count];
			for (ParallelLoopFailure? current = failure; current != null; current = current.Next) exceptions[--count] = current.Exception;
			throw new AggregateException(exceptions);
		}
	}

	/// <summary>A loop whose threads each carry a state from iteration to iteration.</summary>
	internal sealed class ParallelLocalLoop<TLocal> : ParallelLoop
	{
		private readonly Func<TLocal> _localInit;
		private readonly Func<long, ParallelLoopState, TLocal, TLocal> _body;
		private readonly Action<TLocal> _localFinally;

		internal ParallelLocalLoop(long fromInclusive, long toExclusive, Func<TLocal> localInit, Func<long, ParallelLoopState, TLocal, TLocal> body, Action<TLocal> localFinally)
			: base(fromInclusive, toExclusive, null, null, null, null)
		{
			_localInit = localInit;
			_body = body;
			_localFinally = localFinally;
		}

		protected override void RunIterations()
		{
			// a thread that comes too late for an iteration needs no state
			if (!TryTake(out long index)) return;

			var state = new ParallelLoopState(this);
			TLocal local = _localInit();
			try
			{
				do
				{
					state.CurrentIteration = index;
					local = _body(index, state, local);
				}
				while (TryTake(out index));
			}
			finally
			{
				_localFinally(local);
			}
		}
	}

	internal sealed class ParallelLoopFailure
	{
		internal readonly Exception Exception;
		internal ParallelLoopFailure? Next;

		internal ParallelLoopFailure(Exception exception)
		{
			Exception = exception;
		}
	}
}
