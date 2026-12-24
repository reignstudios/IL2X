namespace IL2X.Java.Util
{
	// Classes of java.util, as far as the core library uses them (see JavaClassAttribute).

	/// <summary><c>java.util.HashMap</c>: objects by a key, found through <c>hashCode</c> and <c>equals</c> of the key.</summary>
	[JavaClass("java/util/HashMap")]
	internal sealed class HashMap
	{
		internal HashMap() { }

		[NativeExtern(NativeTarget.Java, "put")]
		internal extern object? Put(object key, object? value);

		[NativeExtern(NativeTarget.Java, "get")]
		internal extern object? Get(object key);
	}

	/// <summary><c>java.util.TimeZone</c>: the time zone of the system.</summary>
	[JavaClass("java/util/TimeZone")]
	internal sealed class TimeZone
	{
		private TimeZone() { }

		[NativeExtern(NativeTarget.Java, "java/util/TimeZone.getDefault")]
		internal static extern TimeZone GetDefault();

		/// <summary>The milliseconds local time is ahead of UTC at a time given in milliseconds since 1970.</summary>
		[NativeExtern(NativeTarget.Java, "getOffset(J)I")]
		internal extern int GetOffset(long milliseconds);

		[NativeExtern(NativeTarget.Java, "getID")]
		internal extern string GetId();
	}

	/// <summary><c>java.util.concurrent.locks.ReentrantLock</c>: a lock that is taken and given back by calls, in any method.</summary>
	[JavaClass("java/util/concurrent/locks/ReentrantLock")]
	internal sealed class ReentrantLock
	{
		private ReentrantLock() { }

		[NativeExtern(NativeTarget.Java, "new java/util/concurrent/locks/ReentrantLock")]
		internal static extern ReentrantLock Create();

		[NativeExtern(NativeTarget.Java, "lock")]
		internal extern void Lock();

		[NativeExtern(NativeTarget.Java, "unlock")]
		internal extern void Unlock();

		[NativeExtern(NativeTarget.Java, "tryLock()Z")]
		internal extern bool TryLock();

		[NativeExtern(NativeTarget.Java, "tryLock(JLjava/util/concurrent/TimeUnit;)Z")]
		internal extern bool TryLock(long time, TimeUnit unit);

		[NativeExtern(NativeTarget.Java, "isHeldByCurrentThread")]
		internal extern bool IsHeldByCurrentThread();
	}

	/// <summary><c>java.util.concurrent.TimeUnit</c>.</summary>
	[JavaClass("java/util/concurrent/TimeUnit")]
	internal sealed class TimeUnit
	{
		private TimeUnit() { }

		internal static extern TimeUnit Milliseconds
		{
			[NativeExtern(NativeTarget.Java, "getstatic java/util/concurrent/TimeUnit.MILLISECONDS")]
			get;
		}
	}

	/// <summary><c>java.util.IdentityHashMap</c>: objects by a key that is found by being the same object.</summary>
	[JavaClass("java/util/IdentityHashMap")]
	internal sealed class IdentityHashMap
	{
		private IdentityHashMap() { }

		[NativeExtern(NativeTarget.Java, "new java/util/IdentityHashMap")]
		internal static extern IdentityHashMap Create();

		[NativeExtern(NativeTarget.Java, "put")]
		internal extern object? Put(object key, object? value);

		[NativeExtern(NativeTarget.Java, "get")]
		internal extern object? Get(object key);

		[NativeExtern(NativeTarget.Java, "remove(Ljava/lang/Object;)Ljava/lang/Object;")]
		internal extern object? Remove(object key);
	}

	/// <summary><c>java.util.concurrent.LinkedBlockingQueue</c>: a queue a thread can wait at for the next object.</summary>
	[JavaClass("java/util/concurrent/LinkedBlockingQueue")]
	internal sealed class LinkedBlockingQueue
	{
		private LinkedBlockingQueue() { }

		/// <summary>Waits for the next object of the queue and takes it out.</summary>
		[NativeExtern(NativeTarget.Java, "take()Ljava/lang/Object;")]
		internal extern object Take();
	}

	/// <summary><c>java.util.concurrent.atomic.AtomicInteger</c>.</summary>
	[JavaClass("java/util/concurrent/atomic/AtomicInteger")]
	internal sealed class AtomicInteger
	{
		private AtomicInteger() { }

		[NativeExtern(NativeTarget.Java, "get")]
		internal extern int Get();

		[NativeExtern(NativeTarget.Java, "decrementAndGet")]
		internal extern int DecrementAndGet();
	}

	/// <summary><c>java.security.SecureRandom</c>: random numbers nobody can guess.</summary>
	[JavaClass("java/security/SecureRandom")]
	internal sealed class SecureRandom
	{
		private SecureRandom() { }

		[NativeExtern(NativeTarget.Java, "new java/security/SecureRandom")]
		internal static extern SecureRandom Create();

		[NativeExtern(NativeTarget.Java, "nextBytes")]
		internal extern void NextBytes(byte[] bytes);
	}
}
