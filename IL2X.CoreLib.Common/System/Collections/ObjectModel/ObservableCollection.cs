using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;

namespace System.Collections.ObjectModel
{
	/// <summary>
	/// A collection that tells when items are added to it, removed from it, replaced or moved, and when its
	/// Count and its items ("Item[]") changed, like the one of .NET.
	/// </summary>
	public class ObservableCollection<T> : Collection<T>, INotifyCollectionChanged, INotifyPropertyChanged
	{
		private ReentrancyBlock? _block;
		private int _blockReentrancyCount;

		public ObservableCollection() { }

		/// <summary>A collection with copies of the items of another one.</summary>
		public ObservableCollection(IEnumerable<T> collection) : base(new List<T>(collection ?? throw new ArgumentNullException("collection"))) { }

		/// <summary>A collection with copies of the items of a list.</summary>
		public ObservableCollection(List<T> list) : base(new List<T>(list ?? throw new ArgumentNullException("list"))) { }

		/// <summary>Moves the item at an index to another index.</summary>
		public void Move(int oldIndex, int newIndex) => MoveItem(oldIndex, newIndex);

		event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
		{
			add => PropertyChanged += value;
			remove => PropertyChanged -= value;
		}

		public virtual event NotifyCollectionChangedEventHandler? CollectionChanged;

		protected virtual event PropertyChangedEventHandler? PropertyChanged;

		protected override void ClearItems()
		{
			CheckReentrancy();
			base.ClearItems();
			OnCountChanged();
			OnItemsChanged();
			OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
		}

		protected override void RemoveItem(int index)
		{
			CheckReentrancy();
			T removed = this[index];
			base.RemoveItem(index);
			OnCountChanged();
			OnItemsChanged();
			OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Remove, removed, index));
		}

		protected override void InsertItem(int index, T item)
		{
			CheckReentrancy();
			base.InsertItem(index, item);
			OnCountChanged();
			OnItemsChanged();
			OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, item, index));
		}

		protected override void SetItem(int index, T item)
		{
			CheckReentrancy();
			T original = this[index];
			base.SetItem(index, item);
			OnItemsChanged();
			OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Replace, item, original, index));
		}

		/// <summary>Moves the item at an index to another index; what <see cref="Move"/> calls.</summary>
		protected virtual void MoveItem(int oldIndex, int newIndex)
		{
			CheckReentrancy();
			T moved = this[oldIndex];
			base.RemoveItem(oldIndex);
			base.InsertItem(newIndex, moved);
			OnItemsChanged();
			OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Move, moved, newIndex, oldIndex));
		}

		protected virtual void OnPropertyChanged(PropertyChangedEventArgs e)
		{
			PropertyChanged?.Invoke(this, e);
		}

		/// <summary>Raises CollectionChanged. While its handlers run, the collection refuses changes when more than one handler listens.</summary>
		protected virtual void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
		{
			NotifyCollectionChangedEventHandler? handler = CollectionChanged;
			if (handler == null) return;

			++_blockReentrancyCount;
			try
			{
				handler(this, e);
			}
			finally
			{
				--_blockReentrancyCount;
			}
		}

		/// <summary>Refuses changes of the collection until the returned object is disposed: for code that raises the events itself.</summary>
		protected IDisposable BlockReentrancy()
		{
			++_blockReentrancyCount;
			return _block ??= new ReentrancyBlock(this);
		}

		/// <summary>Throws when the collection is changed by a handler of its CollectionChanged event while other handlers listen too.</summary>
		protected void CheckReentrancy()
		{
			if (_blockReentrancyCount > 0 && CollectionChanged is { } handler && handler.GetInvocationList().Length > 1)
			{
				throw new InvalidOperationException("Cannot change ObservableCollection during a CollectionChanged event.");
			}
		}

		private void OnCountChanged() => OnPropertyChanged(new PropertyChangedEventArgs("Count"));

		private void OnItemsChanged() => OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));

		private sealed class ReentrancyBlock : IDisposable
		{
			private readonly ObservableCollection<T> _collection;

			public ReentrancyBlock(ObservableCollection<T> collection)
			{
				_collection = collection;
			}

			public void Dispose() => --_collection._blockReentrancyCount;
		}
	}

	/// <summary>A view of an <see cref="ObservableCollection{T}"/> that cannot be changed and passes on the events of the collection.</summary>
	public class ReadOnlyObservableCollection<T> : ReadOnlyCollection<T>, INotifyCollectionChanged, INotifyPropertyChanged
	{
		public ReadOnlyObservableCollection(ObservableCollection<T> list) : base(list)
		{
			((INotifyCollectionChanged)Items).CollectionChanged += HandleCollectionChanged;
			((INotifyPropertyChanged)Items).PropertyChanged += HandlePropertyChanged;
		}

		event NotifyCollectionChangedEventHandler? INotifyCollectionChanged.CollectionChanged
		{
			add => CollectionChanged += value;
			remove => CollectionChanged -= value;
		}

		event PropertyChangedEventHandler? INotifyPropertyChanged.PropertyChanged
		{
			add => PropertyChanged += value;
			remove => PropertyChanged -= value;
		}

		protected virtual event NotifyCollectionChangedEventHandler? CollectionChanged;

		protected virtual event PropertyChangedEventHandler? PropertyChanged;

		protected virtual void OnCollectionChanged(NotifyCollectionChangedEventArgs args)
		{
			CollectionChanged?.Invoke(this, args);
		}

		protected virtual void OnPropertyChanged(PropertyChangedEventArgs args)
		{
			PropertyChanged?.Invoke(this, args);
		}

		private void HandleCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => OnCollectionChanged(e);

		private void HandlePropertyChanged(object? sender, PropertyChangedEventArgs e) => OnPropertyChanged(e);
	}
}
