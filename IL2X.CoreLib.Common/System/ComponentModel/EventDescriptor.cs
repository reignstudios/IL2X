using System.Collections;
using System.Collections.Generic;

namespace System.ComponentModel
{
	/// <summary>An event to code that does not know the type it belongs to: its name, the type of its handlers, its attributes and how handlers are added and removed.</summary>
	public abstract class EventDescriptor : MemberDescriptor
	{
		protected EventDescriptor(string name, Attribute[]? attrs) : base(name, attrs)
		{
		}

		protected EventDescriptor(MemberDescriptor descr) : base(descr)
		{
		}

		protected EventDescriptor(MemberDescriptor descr, Attribute[]? attrs) : base(descr, attrs)
		{
		}

		/// <summary>The type of the objects the event belongs to.</summary>
		public abstract Type ComponentType { get; }

		/// <summary>The delegate type of the handlers.</summary>
		public abstract Type EventType { get; }

		public abstract bool IsMulticast { get; }

		public abstract void AddEventHandler(object component, Delegate value);

		public abstract void RemoveEventHandler(object component, Delegate value);
	}

	/// <summary>
	/// A list of events that can also be asked by name. Sorting gives a new list and leaves the one it is
	/// asked of as it is.
	/// </summary>
	public class EventDescriptorCollection : ICollection, IList
	{
		public static readonly EventDescriptorCollection Empty = new EventDescriptorCollection(null, true);

		private EventDescriptor?[] _events;
		private readonly string[]? _namedSort;
		private readonly IComparer? _comparer;
		private bool _eventsOwned;
		private bool _needSort;
		private readonly bool _readOnly;
		private int _count;

		public EventDescriptorCollection(EventDescriptor[]? events)
		{
			if (events == null)
			{
				_events = new EventDescriptor[0];
			}
			else
			{
				_events = events;
				_count = events.Length;
			}
			_eventsOwned = true;
		}

		public EventDescriptorCollection(EventDescriptor[]? events, bool readOnly) : this(events)
		{
			_readOnly = readOnly;
		}

		private EventDescriptorCollection(EventDescriptor?[] events, int eventCount, string[]? namedSort, IComparer? comparer)
		{
			_eventsOwned = false;
			if (namedSort != null) _namedSort = (string[])namedSort.Clone();
			_comparer = comparer;
			_events = events;
			_count = eventCount;
			_needSort = true;
		}

		public int Count => _count;

		public virtual EventDescriptor? this[int index]
		{
			get
			{
				if (index >= _count) throw new IndexOutOfRangeException();
				EnsureEventsOwned();
				return _events[index];
			}
		}

		public virtual EventDescriptor? this[string name] => Find(name, false);

		public int Add(EventDescriptor? value)
		{
			if (_readOnly) throw new NotSupportedException();

			EnsureSize(_count + 1);
			_events[_count++] = value;
			return _count - 1;
		}

		public void Clear()
		{
			if (_readOnly) throw new NotSupportedException();
			_count = 0;
		}

		public bool Contains(EventDescriptor? value) => IndexOf(value) >= 0;

		void ICollection.CopyTo(Array array, int index)
		{
			EnsureEventsOwned();
			Array.Copy(_events, 0, array, index, _count);
		}

		private void EnsureEventsOwned()
		{
			if (!_eventsOwned)
			{
				_eventsOwned = true;
				var copy = new EventDescriptor?[_count];
				Array.Copy(_events, copy, _count);
				_events = copy;
			}

			if (_needSort)
			{
				_needSort = false;
				InternalSort(_namedSort);
			}
		}

		private void EnsureSize(int sizeNeeded)
		{
			if (sizeNeeded <= _events.Length) return;

			if (_events.Length == 0)
			{
				_count = 0;
				_events = new EventDescriptor?[sizeNeeded];
				return;
			}

			EnsureEventsOwned();
			var grown = new EventDescriptor?[Math.Max(sizeNeeded, _events.Length * 2)];
			Array.Copy(_events, grown, _count);
			_events = grown;
		}

		/// <summary>The event with the name, or null.</summary>
		public virtual EventDescriptor? Find(string name, bool ignoreCase)
		{
			StringComparison comparison = ignoreCase ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
			for (int i = 0; i != _count; ++i)
			{
				if (string.Equals(_events[i]!.Name, name, comparison)) return _events[i];
			}
			return null;
		}

		public int IndexOf(EventDescriptor? value) => Array.IndexOf(_events, value, 0, _count);

		public void Insert(int index, EventDescriptor? value)
		{
			if (_readOnly) throw new NotSupportedException();

			EnsureSize(_count + 1);
			if (index < _count) Array.Copy(_events, index, _events, index + 1, _count - index);
			_events[index] = value;
			++_count;
		}

		public void Remove(EventDescriptor? value)
		{
			if (_readOnly) throw new NotSupportedException();

			int index = IndexOf(value);
			if (index != -1) RemoveAt(index);
		}

		public void RemoveAt(int index)
		{
			if (_readOnly) throw new NotSupportedException();

			if (index < _count - 1) Array.Copy(_events, index + 1, _events, index, _count - index - 1);
			_events[_count - 1] = null;
			--_count;
		}

		/// <summary>Lists the events; as in .NET, a list that was made by sorting is not in its order before an event is read by index.</summary>
		public IEnumerator GetEnumerator()
		{
			if (_events.Length != _count)
			{
				var listed = new EventDescriptor?[_count];
				Array.Copy(_events, listed, _count);
				return listed.GetEnumerator();
			}
			return _events.GetEnumerator();
		}

		/// <summary>The events in the order of their names.</summary>
		public virtual EventDescriptorCollection Sort() => new EventDescriptorCollection(_events, _count, _namedSort, _comparer);

		/// <summary>The events with the given names first, in that order, and the others in the order of their names.</summary>
		public virtual EventDescriptorCollection Sort(string[] names) => new EventDescriptorCollection(_events, _count, names, _comparer);

		public virtual EventDescriptorCollection Sort(string[] names, IComparer comparer) => new EventDescriptorCollection(_events, _count, names, comparer);

		public virtual EventDescriptorCollection Sort(IComparer comparer) => new EventDescriptorCollection(_events, _count, _namedSort, comparer);

		protected void InternalSort(string[]? names)
		{
			if (_events.Length == 0) return;

			InternalSort(_comparer);

			if (names != null && names.Length > 0)
			{
				var remaining = new List<EventDescriptor?>(_events);
				int foundCount = 0;
				int eventCount = _events.Length;

				for (int i = 0; i != names.Length; ++i)
				{
					for (int j = 0; j != eventCount; ++j)
					{
						EventDescriptor? current = remaining[j];
						if (current != null && current.Name.Equals(names[i]))
						{
							_events[foundCount++] = current;
							remaining[j] = null;
							break;
						}
					}
				}

				for (int i = 0; i != eventCount; ++i)
				{
					if (remaining[i] != null) _events[foundCount++] = remaining[i];
				}
			}
		}

		protected void InternalSort(IComparer? sorter)
		{
			TypeDescriptor.Sort(_events!, sorter);
		}

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => null!;

		int ICollection.Count => Count;

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		object? IList.this[int index]
		{
			get => this[index];
			set
			{
				if (_readOnly) throw new NotSupportedException();
				if (index >= _count) throw new IndexOutOfRangeException();

				EnsureEventsOwned();
				_events[index] = (EventDescriptor?)value;
			}
		}

		int IList.Add(object? value) => Add((EventDescriptor?)value);

		bool IList.Contains(object? value) => Contains((EventDescriptor?)value);

		void IList.Clear() => Clear();

		int IList.IndexOf(object? value) => IndexOf((EventDescriptor?)value);

		void IList.Insert(int index, object? value) => Insert(index, (EventDescriptor?)value);

		void IList.Remove(object? value) => Remove((EventDescriptor?)value);

		void IList.RemoveAt(int index) => RemoveAt(index);

		bool IList.IsReadOnly => _readOnly;

		bool IList.IsFixedSize => _readOnly;
	}
}
