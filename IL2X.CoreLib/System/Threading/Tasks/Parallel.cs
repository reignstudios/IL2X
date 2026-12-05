namespace System.Threading.Tasks
{
	/// <summary>Options of the loops of <see cref="Parallel"/>.</summary>
	public class ParallelOptions
	{
		private int _maxDegreeOfParallelism = -1;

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
	}

	/// <summary>How a loop of <see cref="Parallel"/> ended.</summary>
	public struct ParallelLoopResult
	{
		private readonly bool _completed;

		internal ParallelLoopResult(bool completed)
		{
			_completed = completed;
		}

		/// <summary>Every iteration ran.</summary>
		public bool IsCompleted => _completed;

		/// <summary>Always null: loops cannot be ended early with Break.</summary>
		public long? LowestBreakIteration => null;
	}

	/// <summary>
	/// Runs the iterations of loops on several threads.
	///
	/// Deviations from .NET:
	/// - There is no thread pool and there are no tasks. Each loop starts its own threads: as many as the
	///   degree of parallelism allows, but not more than there are iterations, and one less because the calling
	///   thread takes part. The threads are gone when the loop returns.
	/// - Iterations are handed out one by one, in ascending order, to whichever thread is free. Loops with
	///   very small bodies are better off with a few iterations that each do a larger piece of the work.
	/// - Only For with int and long indexes and Invoke exist; there is no ForEach, no ParallelLoopState
	///   (Break, Stop), no thread local state and no cancellation.
	/// - When an iteration throws, iterations that have not started yet are skipped and the exceptions of
	///   all threads are thrown as one AggregateException, like in .NET. Invoke runs every action first.
	/// </summary>
	public static class Parallel
	{
		public static ParallelLoopResult For(int fromInclusive, int toExclusive, Action<int> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			return Run(new Loop(fromInclusive, toExclusive, body, null, null), -1);
		}

		public static ParallelLoopResult For(int fromInclusive, int toExclusive, ParallelOptions parallelOptions, Action<int> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			return Run(new Loop(fromInclusive, toExclusive, body, null, null), parallelOptions.MaxDegreeOfParallelism);
		}

		public static ParallelLoopResult For(long fromInclusive, long toExclusive, Action<long> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			return Run(new Loop(fromInclusive, toExclusive, null, body, null), -1);
		}

		public static ParallelLoopResult For(long fromInclusive, long toExclusive, ParallelOptions parallelOptions, Action<long> body)
		{
			if (body == null) throw new ArgumentNullException("body");
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			return Run(new Loop(fromInclusive, toExclusive, null, body, null), parallelOptions.MaxDegreeOfParallelism);
		}

		/// <summary>Runs the actions, possibly at the same time, and returns when all of them have finished.</summary>
		public static void Invoke(params Action[] actions)
		{
			Invoke(-1, actions);
		}

		public static void Invoke(ParallelOptions parallelOptions, params Action[] actions)
		{
			if (parallelOptions == null) throw new ArgumentNullException("parallelOptions");
			Invoke(parallelOptions.MaxDegreeOfParallelism, actions);
		}

		private static void Invoke(int maxDegreeOfParallelism, Action[] actions)
		{
			if (actions == null) throw new ArgumentNullException("actions");

			var copy = new Action[actions.Length];
			for (int i = 0; i != copy.Length; ++i)
			{
				copy[i] = actions[i] ?? throw new ArgumentException("One of the actions was null.", "actions");
			}
			Run(new Loop(0, copy.Length, null, null, copy), maxDegreeOfParallelism);
		}

		private static ParallelLoopResult Run(Loop loop, int maxDegreeOfParallelism)
		{
			long count = loop.Count;
			if (count <= 0) return new ParallelLoopResult(true);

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
			return new ParallelLoopResult(true);
		}

		/// <summary>One running loop, shared by its threads.</summary>
		private sealed class Loop
		{
			private readonly long _toExclusive;
			private readonly long _fromInclusive;
			private readonly Action<int>? _intBody;
			private readonly Action<long>? _longBody;
			private readonly Action[]? _actions;

			// the next iteration to hand out; goes past the end when threads look for more work than there is
			private long _next;

			// exceptions of iterations, newest first; iterations of For stop being handed out once there is one
			private Failure? _failures;

			internal Loop(long fromInclusive, long toExclusive, Action<int>? intBody, Action<long>? longBody, Action[]? actions)
			{
				_fromInclusive = fromInclusive;
				_toExclusive = toExclusive;
				_intBody = intBody;
				_longBody = longBody;
				_actions = actions;
				_next = fromInclusive;
			}

			internal long Count => _toExclusive > _fromInclusive ? _toExclusive - _fromInclusive : 0;

			/// <summary>What every thread of the loop runs: takes iterations until none are left.</summary>
			internal void Work()
			{
				bool more = true;
				while (more)
				{
					more = false;
					try
					{
						while (_actions != null || Interlocked.CompareExchange(ref _failures, null, null) == null)
						{
							long index = Interlocked.Increment(ref _next) - 1;
							if (index >= _toExclusive) break;

							if (_intBody != null) _intBody((int)index);
							else if (_longBody != null) _longBody(index);
							else _actions![(int)index]();
						}
					}
					catch (Exception exception)
					{
						var failure = new Failure(exception);
						Failure? next;
						do
						{
							next = Interlocked.CompareExchange(ref _failures, null, null);
							failure.Next = next;
						}
						while (Interlocked.CompareExchange(ref _failures, failure, next) != next);

						// the actions of Invoke all run, also after one of them failed
						more = _actions != null;
					}
				}
			}

			internal void ThrowFailures()
			{
				Failure? failure = _failures;
				if (failure == null) return;

				int count = 0;
				for (Failure? current = failure; current != null; current = current.Next) ++count;

				// oldest first
				var exceptions = new Exception[count];
				for (Failure? current = failure; current != null; current = current.Next) exceptions[--count] = current.Exception;
				throw new AggregateException(exceptions);
			}
		}

		private sealed class Failure
		{
			internal readonly Exception Exception;
			internal Failure? Next;

			internal Failure(Exception exception)
			{
				Exception = exception;
			}
		}
	}
}
