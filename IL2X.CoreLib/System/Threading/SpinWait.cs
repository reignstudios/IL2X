namespace System.Threading
{
	/// <summary>
	/// Waits for something another thread is about to do without blocking in the operating system: the first
	/// calls of <see cref="SpinOnce()"/> keep the processor busy for a moment that doubles each time, later
	/// ones give the processor to other threads, and after a while to any thread for a millisecond.
	///
	/// The steps are the ones of .NET; how long a busy step takes depends on the processor.
	/// </summary>
	public struct SpinWait
	{
		// calls before the first one that gives up the processor
		internal const int YieldThreshold = 10;
		private const int Sleep0EveryHowManyYields = 5;
		internal const int DefaultSleep1Threshold = 20;

		// the most pauses of one busy step
		private const int MaxSpinsPerIteration = 64;

		private static int s_processorCount;

		private int _count;

		/// <summary>How often <see cref="SpinOnce()"/> has been called.</summary>
		public int Count
		{
			get => _count;
			internal set => _count = value;
		}

		/// <summary>The next call of <see cref="SpinOnce()"/> gives up the processor instead of keeping it busy.</summary>
		public bool NextSpinWillYield => _count >= YieldThreshold || IsSingleProcessor;

		internal static bool IsSingleProcessor
		{
			get
			{
				// asked once: the answer does not change, and two threads that ask at the same time store the same
				int count = s_processorCount;
				if (count == 0)
				{
					count = Environment.ProcessorCount;
					s_processorCount = count;
				}
				return count == 1;
			}
		}

		public void SpinOnce()
		{
			SpinOnceCore(DefaultSleep1Threshold);
		}

		/// <summary>
		/// Like <see cref="SpinOnce()"/>; the thread sleeps for a millisecond from the given number of calls on
		/// (not before the tenth), or never when the threshold is -1.
		/// </summary>
		public void SpinOnce(int sleep1Threshold)
		{
			if (sleep1Threshold < -1) throw new ArgumentOutOfRangeException("sleep1Threshold");
			if (sleep1Threshold >= 0 && sleep1Threshold < YieldThreshold) sleep1Threshold = YieldThreshold;
			SpinOnceCore(sleep1Threshold);
		}

		private void SpinOnceCore(int sleep1Threshold)
		{
			if ((_count >= YieldThreshold && ((_count >= sleep1Threshold && sleep1Threshold >= 0) || (_count - YieldThreshold) % 2 == 0)) || IsSingleProcessor)
			{
				if (_count >= sleep1Threshold && sleep1Threshold >= 0)
				{
					Thread.Sleep(1);
				}
				else
				{
					int yieldsSoFar = _count >= YieldThreshold ? (_count - YieldThreshold) / 2 : _count;
					if (yieldsSoFar % Sleep0EveryHowManyYields == Sleep0EveryHowManyYields - 1) Thread.Sleep(0);
					else Thread.Yield();
				}
			}
			else
			{
				int spins = MaxSpinsPerIteration;
				if (_count <= 30 && (1 << _count) < spins) spins = 1 << _count;
				Thread.SpinWait(spins);
			}

			// the count stays in the range in which the thread yields
			_count = _count == int.MaxValue ? YieldThreshold : _count + 1;
		}

		public void Reset()
		{
			_count = 0;
		}

		/// <summary>Spins until the condition holds.</summary>
		public static void SpinUntil(Func<bool> condition)
		{
			SpinUntil(condition, Timeout.Infinite);
		}

		public static bool SpinUntil(Func<bool> condition, TimeSpan timeout)
		{
			return SpinUntil(condition, SyncNative.ToMilliseconds(timeout, "timeout"));
		}

		/// <summary>Spins until the condition holds or the time is over. Returns whether the condition held.</summary>
		public static bool SpinUntil(Func<bool> condition, int millisecondsTimeout)
		{
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");
			if (condition == null) throw new ArgumentNullException("condition");

			var clock = new TimeoutClock(millisecondsTimeout);
			var spinner = new SpinWait();
			while (!condition())
			{
				if (millisecondsTimeout == 0) return false;

				spinner.SpinOnce();
				if (millisecondsTimeout != Timeout.Infinite && spinner.NextSpinWillYield && clock.Remaining == 0) return false;
			}
			return true;
		}
	}

	/// <summary>
	/// A lock for very short critical sections: threads that find it taken keep trying instead of blocking in
	/// the operating system. A struct, so it must not be copied (and not stored in a readonly field).
	///
	/// With owner tracking, the default, the lock knows which thread holds it and throws when that thread takes
	/// it again or another thread releases it. Without, it is one bit, and misuse goes unnoticed.
	///
	/// Deviation from .NET: threads that wait are not counted, they only take turns through <see cref="SpinWait"/>.
	/// </summary>
	public struct SpinLock
	{
		// Owner tracking enabled:  the number of the thread that holds the lock, 0 when it is free.
		// Owner tracking disabled: the bit below and, while the lock is held, bit 0.
		// (A lock that was never initialized is all zero: free, with owner tracking, like in .NET.)
		private int _owner;

		private const int TrackingDisabled = unchecked((int)0x80000000);
		private const int AnonymousOwned = 1;

		public SpinLock(bool enableThreadOwnerTracking)
		{
			_owner = enableThreadOwnerTracking ? 0 : TrackingDisabled;
		}

		public bool IsThreadOwnerTrackingEnabled => (Volatile.Read(ref _owner) & TrackingDisabled) == 0;

		/// <summary>Some thread holds the lock.</summary>
		public bool IsHeld
		{
			get
			{
				int owner = Volatile.Read(ref _owner);
				return (owner & TrackingDisabled) == 0 ? owner != 0 : (owner & AnonymousOwned) != 0;
			}
		}

		/// <summary>The calling thread holds the lock. Only known with owner tracking.</summary>
		public bool IsHeldByCurrentThread
		{
			get
			{
				int owner = Volatile.Read(ref _owner);
				if ((owner & TrackingDisabled) != 0) throw new InvalidOperationException("Thread tracking is disabled.");
				return owner == Environment.CurrentManagedThreadId;
			}
		}

		/// <summary>Takes the lock and sets lockTaken, which has to be false, once the thread holds it.</summary>
		public void Enter(ref bool lockTaken)
		{
			TryEnter(Timeout.Infinite, ref lockTaken);
		}

		public void TryEnter(ref bool lockTaken)
		{
			TryEnter(0, ref lockTaken);
		}

		public void TryEnter(TimeSpan timeout, ref bool lockTaken)
		{
			TryEnter(SyncNative.ToMilliseconds(timeout, "timeout"), ref lockTaken);
		}

		/// <summary>Tries to take the lock for the given time at most; lockTaken tells whether the thread holds it.</summary>
		public void TryEnter(int millisecondsTimeout, ref bool lockTaken)
		{
			if (lockTaken)
			{
				lockTaken = false;
				throw new ArgumentException("The tookLock argument must be set to false before calling this method.");
			}
			if (millisecondsTimeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("millisecondsTimeout");

			int free;
			int taken;
			if ((Volatile.Read(ref _owner) & TrackingDisabled) == 0)
			{
				free = 0;
				taken = Environment.CurrentManagedThreadId;
				if (Volatile.Read(ref _owner) == taken) throw new LockRecursionException("The calling thread already holds the lock.");
			}
			else
			{
				free = TrackingDisabled;
				taken = TrackingDisabled | AnonymousOwned;
			}

			if (Interlocked.CompareExchange(ref _owner, taken, free) == free)
			{
				lockTaken = true;
				return;
			}
			if (millisecondsTimeout == 0) return;

			var clock = new TimeoutClock(millisecondsTimeout);
			var spinner = new SpinWait();
			while (true)
			{
				spinner.SpinOnce();

				// the write of the exchange is only attempted when it can succeed: the cache line stays shared
				if (Volatile.Read(ref _owner) == free && Interlocked.CompareExchange(ref _owner, taken, free) == free)
				{
					lockTaken = true;
					return;
				}
				if (millisecondsTimeout != Timeout.Infinite && spinner.NextSpinWillYield && clock.Remaining == 0) return;
			}
		}

		/// <summary>Gives the lock up.</summary>
		public void Exit()
		{
			Exit(true);
		}

		/// <summary>
		/// Gives the lock up. Without the memory barrier other processors may see the lock taken for a moment
		/// longer, which only costs them time.
		/// </summary>
		public void Exit(bool useMemoryBarrier)
		{
			int owner = Volatile.Read(ref _owner);
			int free;
			if ((owner & TrackingDisabled) == 0)
			{
				if (owner != Environment.CurrentManagedThreadId) throw new SynchronizationLockException("The calling thread does not hold the lock.");
				free = 0;
			}
			else
			{
				free = TrackingDisabled;
			}

			if (useMemoryBarrier) Interlocked.Exchange(ref _owner, free);
			else Volatile.Write(ref _owner, free);
		}
	}
}
