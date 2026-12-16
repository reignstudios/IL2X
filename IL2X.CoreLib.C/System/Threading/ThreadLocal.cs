using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace System.Threading
{
	/// <summary>
	/// A value every thread has of its own. Built like in .NET: every ThreadLocal has a number, and every
	/// thread has a table (a thread static field) with one slot per number. The slots of one ThreadLocal are
	/// also in a list, which is what <see cref="Values"/> reads and what <see cref="Dispose()"/> clears.
	///
	/// When a thread ends, its slots leave the lists, unless the ThreadLocal tracks all values: then the
	/// value stays in <see cref="Values"/>, like in .NET.
	///
	/// A ThreadLocal that is dropped without <see cref="Dispose()"/> is disposed by its finalizer: the slots
	/// do not refer to their ThreadLocal, so it can be collected while threads still have values in it.
	/// </summary>
	public class ThreadLocal<T> : IDisposable
	{
		private const string DisposedMessage = "The ThreadLocal object has been disposed.";

		private readonly Func<T>? _valueFactory;
		private readonly bool _trackAllValues;

		// the number of this ThreadLocal, -1 once it is disposed and before it has one (the finalizer also
		// runs for an object whose constructor threw)
		private volatile int _id = -1;

		// before the first slot of the list of slots; guarded by ThreadLocalTable.Lock
		private readonly ThreadLocalSlot _head = new ThreadLocalSlot();

		public ThreadLocal() : this(false)
		{
		}

		public ThreadLocal(bool trackAllValues)
		{
			_trackAllValues = trackAllValues;
			_id = ThreadLocalTable.AllocateId();
		}

		public ThreadLocal(Func<T> valueFactory) : this(valueFactory, false)
		{
		}

		public ThreadLocal(Func<T> valueFactory, bool trackAllValues)
		{
			if (valueFactory == null) throw new ArgumentNullException("valueFactory");
			_valueFactory = valueFactory;
			_trackAllValues = trackAllValues;
			_id = ThreadLocalTable.AllocateId();
		}

		~ThreadLocal()
		{
			Dispose(false);
		}

		/// <summary>The value of the running thread. The first read on a thread calls the value factory, or yields the default value when there is none.</summary>
		public T Value
		{
			get
			{
				ThreadLocalSlot?[]? slots = ThreadLocalTable.t_slots;
				int id = _id;
				if (slots != null && (uint)id < (uint)slots.Length)
				{
					ThreadLocalSlot? slot = slots[id];
					if (slot != null) return Unsafe.As<ThreadLocalSlot<T>>(slot).Value;
				}
				return CreateValue();
			}
			set
			{
				ThreadLocalSlot?[]? slots = ThreadLocalTable.t_slots;
				int id = _id;
				if (slots != null && (uint)id < (uint)slots.Length)
				{
					ThreadLocalSlot? slot = slots[id];
					if (slot != null)
					{
						Unsafe.As<ThreadLocalSlot<T>>(slot).Value = value;
						return;
					}
				}
				CreateSlot(value);
			}
		}

		/// <summary>The running thread has a value: it has read or written <see cref="Value"/>.</summary>
		public bool IsValueCreated
		{
			get
			{
				int id = _id;
				if (id < 0) throw new ObjectDisposedException(DisposedMessage);
				ThreadLocalSlot?[]? slots = ThreadLocalTable.t_slots;
				return slots != null && id < slots.Length && slots[id] != null;
			}
		}

		/// <summary>
		/// The values of all threads that have one, the threads that have ended included. Only when the
		/// ThreadLocal was created to track all values.
		/// </summary>
		public IList<T> Values
		{
			get
			{
				if (!_trackAllValues) throw new InvalidOperationException("The ThreadLocal object is not tracking values. To use the Values property, use a ThreadLocal constructor that accepts the trackAllValues parameter and set the parameter to true.");

				var values = new List<T>();
				lock (ThreadLocalTable.Lock)
				{
					if (_id < 0) throw new ObjectDisposedException(DisposedMessage);
					for (ThreadLocalSlot? slot = _head.Next; slot != null; slot = slot.Next)
						values.Add(Unsafe.As<ThreadLocalSlot<T>>(slot).Value);
				}
				return values;
			}
		}

		public override string? ToString() => Value!.ToString();

		private T CreateValue()
		{
			if (_id < 0) throw new ObjectDisposedException(DisposedMessage);

			T value = default!;
			if (_valueFactory != null)
			{
				value = _valueFactory();
				if (IsValueCreated) throw new InvalidOperationException("ValueFactory attempted to access the Value property of this instance.");
			}
			CreateSlot(value);
			return value;
		}

		private void CreateSlot(T value)
		{
			var slot = new ThreadLocalSlot<T>();
			slot.Value = value;
			slot.Tracked = _trackAllValues;

			lock (ThreadLocalTable.Lock)
			{
				// under the lock: Dispose cannot miss the new slot, and the number cannot go to another ThreadLocal meanwhile
				int id = _id;
				if (id < 0) throw new ObjectDisposedException(DisposedMessage);

				ThreadLocalSlot?[] slots = ThreadLocalTable.SlotsFor(id);
				slot.Table = slots;
				slot.Previous = _head;
				slot.Next = _head.Next;
				if (_head.Next != null) _head.Next.Previous = slot;
				_head.Next = slot;
				slots[id] = slot;
			}
		}

		/// <summary>Lets go of the values of all threads. Using the ThreadLocal afterwards throws ObjectDisposedException.</summary>
		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			lock (ThreadLocalTable.Lock)
			{
				int id = _id;
				if (id < 0) return;
				_id = -1;

				ThreadLocalSlot? slot = _head.Next;
				_head.Next = null;
				while (slot != null)
				{
					ThreadLocalSlot? next = slot.Next;
					// the table is null when the thread of the slot has ended
					ThreadLocalSlot?[]? table = slot.Table;
					if (table != null) table[id] = null;
					slot.Table = null;
					slot.Next = null;
					slot.Previous = null;
					Unsafe.As<ThreadLocalSlot<T>>(slot).Value = default!;
					slot = next;
				}

				ThreadLocalTable.ReleaseId(id);
			}
		}
	}

	/// <summary>The value one thread has in one ThreadLocal, without the value: what the tables and lists are made of.</summary>
	internal class ThreadLocalSlot
	{
		// the list of the slots of one ThreadLocal
		internal ThreadLocalSlot? Next;
		internal ThreadLocalSlot? Previous;

		// the table of the thread that owns the slot; null once that thread has ended or the ThreadLocal is disposed
		internal ThreadLocalSlot?[]? Table;

		// the ThreadLocal tracks all values: the slot stays in its list when the thread ends
		internal bool Tracked;
	}

	internal sealed class ThreadLocalSlot<T> : ThreadLocalSlot
	{
		internal T Value = default!;
	}

	/// <summary>The tables of slots of the threads, and the numbers of the ThreadLocal objects. One for all types of values.</summary>
	internal static class ThreadLocalTable
	{
		/// <summary>The slots of the running thread, by the number of the ThreadLocal. Only its own thread and Dispose (under the lock) write it.</summary>
		[ThreadStatic]
		internal static ThreadLocalSlot?[]? t_slots;

		/// <summary>Guards the lists of slots, the tables when they change hands, and the numbers.</summary>
		internal static readonly object Lock = new object();

		// which numbers are taken
		private static bool[] s_used = new bool[8];
		private static int s_lowestFree;

		internal static int AllocateId()
		{
			lock (Lock)
			{
				int id = s_lowestFree;
				while (id < s_used.Length && s_used[id]) ++id;
				if (id == s_used.Length) Array.Resize(ref s_used, id * 2);
				s_used[id] = true;
				s_lowestFree = id + 1;
				return id;
			}
		}

		/// <summary>The caller holds the lock.</summary>
		internal static void ReleaseId(int id)
		{
			s_used[id] = false;
			if (id < s_lowestFree) s_lowestFree = id;
		}

		/// <summary>The table of the running thread, with room for the number. The caller holds the lock.</summary>
		internal static ThreadLocalSlot?[] SlotsFor(int id)
		{
			ThreadLocalSlot?[]? slots = t_slots;
			if (slots != null && id < slots.Length) return slots;

			int length = slots == null ? 8 : slots.Length;
			while (length <= id) length *= 2;
			var larger = new ThreadLocalSlot?[length];
			if (slots == null)
			{
				// from now on a thread that ends has something to tidy up
				Thread.ThreadExiting ??= ThreadExit;
			}
			else
			{
				for (int i = 0; i < slots.Length; ++i)
				{
					ThreadLocalSlot? slot = slots[i];
					if (slot == null) continue;
					larger[i] = slot;
					slot.Table = larger;
				}
			}
			t_slots = larger;
			return larger;
		}

		/// <summary>The running thread ends: its slots leave the lists of their ThreadLocal objects, unless those track all values.</summary>
		private static void ThreadExit()
		{
			ThreadLocalSlot?[]? slots = t_slots;
			if (slots == null) return;

			lock (Lock)
			{
				t_slots = null;
				for (int i = 0; i < slots.Length; ++i)
				{
					ThreadLocalSlot? slot = slots[i];
					if (slot == null) continue;
					slot.Table = null;
					if (slot.Tracked) continue;

					slot.Previous!.Next = slot.Next;
					if (slot.Next != null) slot.Next.Previous = slot.Previous;
					slot.Next = null;
					slot.Previous = null;
				}
			}
		}
	}
}
