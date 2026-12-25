using IL2X.Java.Lang;

namespace System.Threading
{
	/// <summary>
	/// What the wait handles and the slim events and semaphores wait with: counters that are fields of their
	/// objects. One monitor guards all counters, and every thread that waits for a counter waits on it; a
	/// counter that is raised wakes all of them, and each looks at its own counter again.
	///
	/// (The class has the name and the members of the one the C and LLVM targets have over il2x_sync.h, so
	/// that the types above it are the same text. Here it is managed code.)
	/// </summary>
	internal static class SyncNative
	{
		internal const int Timeout = 0;
		internal const int Ok = 1;
		internal const int NotOwner = 2;

		/// <summary>The program has no other thread that could end the wait. Never the result on this target: a thread could always be started.</summary>
		internal const int Alone = 3;
		internal const int OutOfMemory = 4;

		private static readonly object s_gate = new object();

		// raised whenever a counter is raised; guarded by s_gate
		private static int s_ticket;

		// ---- counters: the state of events, semaphores and mutexes, a field of their object ----

		/// <summary>Waits until the counter is positive and takes <paramref name="take"/> from it.</summary>
		internal static int CountWait(ref int count, int take, int timeoutMilliseconds)
		{
			lock (s_gate)
			{
				if (count > 0)
				{
					count -= take;
					return Ok;
				}
				if (timeoutMilliseconds == 0) return Timeout;

				var clock = new TimeoutClock(timeoutMilliseconds);
				while (true)
				{
					int remaining = clock.Remaining;
					if (remaining == 0) return Timeout;
					JavaMonitor.Wait(s_gate, remaining < 0 ? 0 : remaining);
					if (count > 0)
					{
						count -= take;
						return Ok;
					}
				}
			}
		}

		/// <summary>The previous value, or -1 when the counter would exceed the maximum (and was not changed).</summary>
		internal static int CountAdd(ref int count, int value, int maximum)
		{
			lock (s_gate)
			{
				int before = count;
				if (value > maximum - before) return -1;
				count = before + value;
				++s_ticket;
				JavaMonitor.NotifyAll(s_gate);
				return before;
			}
		}

		internal static void CountSet(ref int count, int value)
		{
			lock (s_gate)
			{
				count = value;
				if (value > 0)
				{
					++s_ticket;
					JavaMonitor.NotifyAll(s_gate);
				}
			}
		}

		internal static int CountGet(ref int count)
		{
			lock (s_gate) return count;
		}

		// ---- waiting for one of several counters ----
		//
		//     ticket = AnyBegin();
		//     while (none of the counters has what the thread wants) ticket = AnyWait(ticket, timeout);
		//     AnyEnd();

		internal static int AnyBegin()
		{
			lock (s_gate) return s_ticket;
		}

		/// <summary>
		/// Returns when a counter was raised since the ticket was handed out, with the new ticket, or when the
		/// time is over, with the ticket it was called with.
		/// </summary>
		internal static int AnyWait(int ticket, int timeoutMilliseconds)
		{
			lock (s_gate)
			{
				if (s_ticket != ticket) return s_ticket;
				if (timeoutMilliseconds == 0) return ticket;

				var clock = new TimeoutClock(timeoutMilliseconds);
				while (s_ticket == ticket)
				{
					int remaining = clock.Remaining;
					if (remaining == 0) return ticket;
					JavaMonitor.Wait(s_gate, remaining < 0 ? 0 : remaining);
				}
				return s_ticket;
			}
		}

		internal static void AnyEnd()
		{
		}

		/// <summary>Keeps the processor busy for a moment.</summary>
		internal static void Spin(int iterations)
		{
			for (int i = 0; i < iterations; ++i) Interlocked.MemoryBarrier();
		}

		// ---- helpers shared by the types of this namespace ----

		/// <summary>The timeout in milliseconds; throws when it is neither infinite nor between 0 and int.MaxValue.</summary>
		internal static int ToMilliseconds(TimeSpan timeout, string parameterName)
		{
			long milliseconds = (long)timeout.TotalMilliseconds;
			if (milliseconds < -1 || milliseconds > int.MaxValue) throw new ArgumentOutOfRangeException(parameterName);
			return (int)milliseconds;
		}

		/// <summary>What a wait does when nothing can end it. Never called on this target (see <see cref="Alone"/>).</summary>
		internal static void WaitAlone(int millisecondsTimeout)
		{
			Thread.Sleep(millisecondsTimeout);
		}
	}

	/// <summary>
	/// Measures what is left of a timeout for operations that wait several times.
	/// </summary>
	internal struct TimeoutClock
	{
		private readonly int _timeout;
		private readonly long _start;

		internal TimeoutClock(int millisecondsTimeout)
		{
			_timeout = millisecondsTimeout;
			_start = millisecondsTimeout > 0 ? Now : 0;
		}

		/// <summary>Milliseconds on a clock that never goes backwards.</summary>
		internal static long Now => JavaSystem.NanoTime() / 1000000;

		/// <summary>Milliseconds left: -1 without a limit, 0 when the time is over.</summary>
		internal int Remaining
		{
			get
			{
				if (_timeout <= 0) return _timeout;
				long elapsed = Now - _start;
				return elapsed >= _timeout ? 0 : _timeout - (int)elapsed;
			}
		}
	}
}
