using IL2X;
using IL2X.Runtime;

namespace System.Threading
{
	/// <summary>
	/// The functions of il2x_sync.h and what il2x_atomic.h has for this namespace.
	///
	/// None of them makes a program one with threads: in a program that never starts a thread they are the
	/// variants without locking of the native runtime.
	/// </summary>
	internal static class SyncNative
	{
		// ---- results (the IL2X_SYNC constants of il2x_sync.h) ----

		internal const int Timeout = 0;
		internal const int Ok = 1;
		internal const int NotOwner = 2;

		/// <summary>The program has no other thread that could end the wait.</summary>
		internal const int Alone = 3;
		internal const int OutOfMemory = 4;

		// ---- monitors ----

		[NativeExtern(NativeTarget.C, "il2x_monitor_enter", Header = "il2x_sync.h")]
		internal static extern int MonitorEnter(object obj, int timeoutMilliseconds);

		[NativeExtern(NativeTarget.C, "il2x_monitor_exit", Header = "il2x_sync.h")]
		internal static extern int MonitorExit(object obj);

		[NativeExtern(NativeTarget.C, "il2x_monitor_is_entered", Header = "il2x_sync.h")]
		internal static extern bool MonitorIsEntered(object obj);

		/// <summary>The calling thread holds the monitor of some object. Only in a program with finalizers.</summary>
		[NativeExtern(NativeTarget.C, "il2x_monitor_any_entered", Header = "il2x_sync.h")]
		internal static extern bool MonitorAnyEntered();

		[NativeExtern(NativeTarget.C, "il2x_monitor_wait", Header = "il2x_sync.h")]
		internal static extern int MonitorWait(object obj, int timeoutMilliseconds);

		[NativeExtern(NativeTarget.C, "il2x_monitor_pulse", Header = "il2x_sync.h")]
		internal static extern int MonitorPulse(object obj, bool all);

		// ---- counters: the state of events, semaphores and mutexes, a field of their object ----

		/// <summary>Waits until the counter is positive and takes <paramref name="take"/> from it.</summary>
		[NativeExtern(NativeTarget.C, "il2x_sync_count_wait", Header = "il2x_sync.h")]
		internal static extern int CountWait(ref int count, int take, int timeoutMilliseconds);

		/// <summary>The previous value, or -1 when the counter would exceed the maximum (and was not changed).</summary>
		[NativeExtern(NativeTarget.C, "il2x_sync_count_add", Header = "il2x_sync.h")]
		internal static extern int CountAdd(ref int count, int value, int maximum);

		[NativeExtern(NativeTarget.C, "il2x_sync_count_set", Header = "il2x_sync.h")]
		internal static extern void CountSet(ref int count, int value);

		[NativeExtern(NativeTarget.C, "il2x_sync_count_get", Header = "il2x_sync.h")]
		internal static extern int CountGet(ref int count);

		// ---- waiting for one of several counters, see il2x_sync.h ----

		[NativeExtern(NativeTarget.C, "il2x_sync_any_begin", Header = "il2x_sync.h")]
		internal static extern int AnyBegin();

		[NativeExtern(NativeTarget.C, "il2x_sync_any_wait", Header = "il2x_sync.h")]
		internal static extern int AnyWait(int ticket, int timeoutMilliseconds);

		[NativeExtern(NativeTarget.C, "il2x_sync_any_end", Header = "il2x_sync.h")]
		internal static extern void AnyEnd();

		// ---- il2x_atomic.h ----

		/// <summary>Keeps the processor busy without touching memory (the pause instruction of x86, yield of ARM).</summary>
		[NativeExtern(NativeTarget.C, "il2x_atomic_spin", Header = "il2x_atomic.h")]
		internal static extern void Spin(int iterations);

		// ---- helpers shared by the types of this namespace ----

		/// <summary>The timeout in milliseconds; throws when it is neither infinite nor between 0 and int.MaxValue.</summary>
		internal static int ToMilliseconds(TimeSpan timeout, string parameterName)
		{
			long milliseconds = (long)timeout.TotalMilliseconds;
			if (milliseconds < -1 || milliseconds > int.MaxValue) throw new ArgumentOutOfRangeException(parameterName);
			return (int)milliseconds;
		}

		/// <summary>
		/// What a wait does in a program without threads when nothing can end it: a wait with a timeout takes
		/// its time, and one without would never return, which .NET would do too.
		/// </summary>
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
		internal static long Now
		{
			get
			{
				long frequency = RuntimeNative.TimeTicksPerSecond();
				long ticks = RuntimeNative.TimeTicks();
				return ticks / frequency * 1000 + ticks % frequency * 1000 / frequency;
			}
		}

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
