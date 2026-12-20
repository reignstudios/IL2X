namespace System.Collections.Specialized
{
	/// <summary>What changed a collection.</summary>
	public enum NotifyCollectionChangedAction
	{
		Add = 0,
		Remove = 1,
		Replace = 2,
		Move = 3,
		Reset = 4
	}

	public delegate void NotifyCollectionChangedEventHandler(object? sender, NotifyCollectionChangedEventArgs e);

	/// <summary>A collection that tells when items are added to it, removed from it, replaced or moved, or when all of it changed.</summary>
	public interface INotifyCollectionChanged
	{
		event NotifyCollectionChangedEventHandler? CollectionChanged;
	}

	/// <summary>
	/// Data of the event a collection raises after it changed. Like in .NET each constructor is for certain
	/// actions and throws ArgumentException for any other, and the lists of items cannot be changed.
	/// </summary>
	public class NotifyCollectionChangedEventArgs : EventArgs
	{
		private readonly NotifyCollectionChangedAction _action;
		private readonly IList? _newItems;
		private readonly IList? _oldItems;
		private readonly int _newStartingIndex = -1;
		private readonly int _oldStartingIndex = -1;

		/// <summary>A reset: the collection changed as a whole.</summary>
		public NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction action)
		{
			if (action != NotifyCollectionChangedAction.Reset) throw WrongAction(NotifyCollectionChangedAction.Reset);
			_action = action;
		}

		/// <summary>One item was added or removed, or a reset (with null).</summary>
		public NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction action, object? changedItem) : this(action, changedItem, -1) { }

		/// <summary>One item was added or removed at an index, or a reset (with null and -1).</summary>
		public NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction action, object? changedItem, int index)
		{
			switch (action)
			{
				case NotifyCollectionChangedAction.Reset:
					if (changedItem != null) throw new ArgumentException("Reset action must be initialized with no changed items.", "action");
					if (index != -1) throw new ArgumentException("Reset action must be initialized with index -1.", "action");
					break;
				case NotifyCollectionChangedAction.Add:
					_newItems = new ReadOnlyItems(changedItem);
					_newStartingIndex = index;
					break;
				case NotifyCollectionChangedAction.Remove:
					_oldItems = new ReadOnlyItems(changedItem);
					_oldStartingIndex = index;
					break;
				default:
					throw new ArgumentException("Constructor supports only the 'Reset', 'Add', or 'Remove' actions.", "action");
			}
			_action = action;
		}

		/// <summary>Several items were added or removed, or a reset (with null).</summary>
		public NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction action, IList? changedItems) : this(action, changedItems, -1) { }

		/// <summary>Several items were added or removed at an index, or a reset (with null and -1).</summary>
		public NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction action, IList? changedItems, int startingIndex)
		{
			switch (action)
			{
				case NotifyCollectionChangedAction.Reset:
					if (changedItems != null) throw new ArgumentException("Reset action must be initialized with no changed items.", "action");
					if (startingIndex != -1) throw new ArgumentException("Reset action must be initialized with index -1.", "action");
					break;
				case NotifyCollectionChangedAction.Add:
				case NotifyCollectionChangedAction.Remove:
					if (changedItems == null) throw new ArgumentNullException("changedItems");
					if (startingIndex < -1) throw new ArgumentOutOfRangeException("startingIndex");
					if (action == NotifyCollectionChangedAction.Add)
					{
						_newItems = new ReadOnlyItems(changedItems);
						_newStartingIndex = startingIndex;
					}
					else
					{
						_oldItems = new ReadOnlyItems(changedItems);
						_oldStartingIndex = startingIndex;
					}
					break;
				default:
					throw new ArgumentException("Constructor supports only the 'Reset', 'Add', or 'Remove' actions.", "action");
			}
			_action = action;
		}

		/// <summary>One item was replaced by another.</summary>
		public NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction action, object? newItem, object? oldItem) : this(action, newItem, oldItem, -1) { }

		/// <summary>One item was replaced by another at an index.</summary>
		public NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction action, object? newItem, object? oldItem, int index)
		{
			if (action != NotifyCollectionChangedAction.Replace) throw WrongAction(NotifyCollectionChangedAction.Replace);
			_action = action;
			_newItems = new ReadOnlyItems(newItem);
			_oldItems = new ReadOnlyItems(oldItem);
			_newStartingIndex = _oldStartingIndex = index;
		}

		/// <summary>Several items were replaced by others.</summary>
		public NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction action, IList newItems, IList oldItems) : this(action, newItems, oldItems, -1) { }

		/// <summary>Several items were replaced by others at an index.</summary>
		public NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction action, IList newItems, IList oldItems, int startingIndex)
		{
			if (action != NotifyCollectionChangedAction.Replace) throw WrongAction(NotifyCollectionChangedAction.Replace);
			if (newItems == null) throw new ArgumentNullException("newItems");
			if (oldItems == null) throw new ArgumentNullException("oldItems");
			_action = action;
			_newItems = new ReadOnlyItems(newItems);
			_oldItems = new ReadOnlyItems(oldItems);
			_newStartingIndex = _oldStartingIndex = startingIndex;
		}

		/// <summary>One item moved from an index to another.</summary>
		public NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction action, object? changedItem, int index, int oldIndex)
		{
			if (action != NotifyCollectionChangedAction.Move) throw WrongAction(NotifyCollectionChangedAction.Move);
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			_action = action;
			_newItems = _oldItems = new ReadOnlyItems(changedItem);
			_newStartingIndex = index;
			_oldStartingIndex = oldIndex;
		}

		/// <summary>Several items moved from an index to another.</summary>
		public NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction action, IList? changedItems, int index, int oldIndex)
		{
			if (action != NotifyCollectionChangedAction.Move) throw WrongAction(NotifyCollectionChangedAction.Move);
			if (index < 0) throw new ArgumentOutOfRangeException("index");
			_action = action;
			_newItems = _oldItems = changedItems != null ? new ReadOnlyItems(changedItems) : null;
			_newStartingIndex = index;
			_oldStartingIndex = oldIndex;
		}

		private static ArgumentException WrongAction(NotifyCollectionChangedAction expected)
		{
			return new ArgumentException("Constructor only supports the '" + expected.ToString() + "' action.", "action");
		}

		public NotifyCollectionChangedAction Action => _action;

		/// <summary>The items that were added, that replace others or that moved; null for every other change.</summary>
		public IList? NewItems => _newItems;

		/// <summary>The items that were removed, replaced or moved; null for every other change.</summary>
		public IList? OldItems => _oldItems;

		/// <summary>Where the new items are; -1 when that is not known.</summary>
		public int NewStartingIndex => _newStartingIndex;

		/// <summary>Where the old items were; -1 when that is not known.</summary>
		public int OldStartingIndex => _oldStartingIndex;

		/// <summary>The items of an event: one item, or the items of a list of the code that raised the event, which nobody can change through this.</summary>
		private sealed class ReadOnlyItems : IList
		{
			private readonly IList? _list;
			private readonly object? _item;

			public ReadOnlyItems(object? item)
			{
				_item = item;
			}

			public ReadOnlyItems(IList list)
			{
				_list = list;
			}

			public int Count => _list != null ? _list.Count : 1;
			public bool IsReadOnly => true;
			public bool IsFixedSize => true;
			public bool IsSynchronized => false;
			public object SyncRoot => _list != null ? _list.SyncRoot : this;

			public object? this[int index]
			{
				get
				{
					if (_list != null) return _list[index];
					if (index != 0) throw new ArgumentOutOfRangeException("index");
					return _item;
				}
				set => throw ReadOnly();
			}

			public bool Contains(object? value) => IndexOf(value) >= 0;

			public int IndexOf(object? value)
			{
				if (_list != null) return _list.IndexOf(value);
				return Equals(_item, value) ? 0 : -1;
			}

			public void CopyTo(Array array, int index)
			{
				if (_list != null) _list.CopyTo(array, index);
				else array.SetValue(_item, index);
			}

			public IEnumerator GetEnumerator()
			{
				if (_list != null) return _list.GetEnumerator();
				return new object?[] { _item }.GetEnumerator();
			}

			public int Add(object? value) => throw ReadOnly();
			public void Clear() => throw ReadOnly();
			public void Insert(int index, object? value) => throw ReadOnly();
			public void Remove(object? value) => throw ReadOnly();
			public void RemoveAt(int index) => throw ReadOnly();

			private static NotSupportedException ReadOnly() => new NotSupportedException("Collection is read-only.");
		}
	}
}
