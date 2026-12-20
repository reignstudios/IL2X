namespace System.Threading
{
	/// <summary>
	/// Makes a value the first time it is asked for, in a field of the caller instead of a Lazy object.
	/// Deviation from .NET: the overloads without a factory need one, because a type that is only known as a
	/// type parameter cannot be created (no Activator.CreateInstance&lt;T&gt;); they are left out.
	/// </summary>
	public static class LazyInitializer
	{
		/// <summary>
		/// The object in the field; made by the factory when there is none. Threads that get here at the same
		/// time may each make one: the first one stored wins and is what all of them get.
		/// </summary>
		public static T EnsureInitialized<T>(ref T? target, Func<T> valueFactory) where T : class
		{
			T? value = Volatile.Read(ref target);
			if (value != null) return value;

			value = valueFactory();
			if (value == null) throw new InvalidOperationException("ValueFactory returned null.");
			return Interlocked.CompareExchange(ref target, value, null) ?? value;
		}

		/// <summary>The value in the field; made by the factory, under the lock, when the flag says there is none.</summary>
		public static T EnsureInitialized<T>(ref T target, ref bool initialized, ref object? syncLock, Func<T> valueFactory)
		{
			if (Volatile.Read(ref initialized)) return target;

			lock (EnsureLock(ref syncLock))
			{
				if (!Volatile.Read(ref initialized))
				{
					target = valueFactory();
					Volatile.Write(ref initialized, true);
				}
			}
			return target;
		}

		/// <summary>The object in the field; made by the factory, under the lock, when there is none.</summary>
		public static T EnsureInitialized<T>(ref T? target, ref object? syncLock, Func<T> valueFactory) where T : class
		{
			T? value = Volatile.Read(ref target);
			if (value != null) return value;

			lock (EnsureLock(ref syncLock))
			{
				value = Volatile.Read(ref target);
				if (value == null)
				{
					value = valueFactory();
					if (value == null) throw new InvalidOperationException("ValueFactory returned null.");
					Volatile.Write(ref target, value);
				}
			}
			return value;
		}

		private static object EnsureLock(ref object? syncLock)
		{
			object? existing = Volatile.Read(ref syncLock);
			if (existing != null) return existing;

			object created = new object();
			return Interlocked.CompareExchange(ref syncLock, created, null) ?? created;
		}
	}
}
