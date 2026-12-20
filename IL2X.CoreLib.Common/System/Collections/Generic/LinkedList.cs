namespace System.Collections.Generic
{
	/// <summary>
	/// A doubly linked list. The nodes form a ring: the previous node of the first one is the last one.
	/// </summary>
	public class LinkedList<T> : ICollection<T>, ICollection, IReadOnlyCollection<T>
	{
		internal LinkedListNode<T>? head;
		internal int count;
		internal int version;

		public LinkedList()
		{
		}

		public LinkedList(IEnumerable<T> collection)
		{
			if (collection == null) throw new ArgumentNullException("collection");
			foreach (T item in collection) AddLast(item);
		}

		public int Count => count;

		public LinkedListNode<T>? First => head;

		public LinkedListNode<T>? Last => head?.prev;

		bool ICollection<T>.IsReadOnly => false;

		bool ICollection.IsSynchronized => false;

		object ICollection.SyncRoot => this;

		void ICollection<T>.Add(T value) => AddLast(value);

		public LinkedListNode<T> AddAfter(LinkedListNode<T> node, T value)
		{
			ValidateNode(node);
			LinkedListNode<T> result = new LinkedListNode<T>(node.list!, value);
			InternalInsertNodeBefore(node.next!, result);
			return result;
		}

		public void AddAfter(LinkedListNode<T> node, LinkedListNode<T> newNode)
		{
			ValidateNode(node);
			ValidateNewNode(newNode);
			InternalInsertNodeBefore(node.next!, newNode);
			newNode.list = this;
		}

		public LinkedListNode<T> AddBefore(LinkedListNode<T> node, T value)
		{
			ValidateNode(node);
			LinkedListNode<T> result = new LinkedListNode<T>(node.list!, value);
			InternalInsertNodeBefore(node, result);
			if (node == head) head = result;
			return result;
		}

		public void AddBefore(LinkedListNode<T> node, LinkedListNode<T> newNode)
		{
			ValidateNode(node);
			ValidateNewNode(newNode);
			InternalInsertNodeBefore(node, newNode);
			newNode.list = this;
			if (node == head) head = newNode;
		}

		public LinkedListNode<T> AddFirst(T value)
		{
			LinkedListNode<T> result = new LinkedListNode<T>(this, value);
			if (head == null)
			{
				InternalInsertNodeToEmptyList(result);
			}
			else
			{
				InternalInsertNodeBefore(head, result);
				head = result;
			}
			return result;
		}

		public void AddFirst(LinkedListNode<T> node)
		{
			ValidateNewNode(node);
			if (head == null)
			{
				InternalInsertNodeToEmptyList(node);
			}
			else
			{
				InternalInsertNodeBefore(head, node);
				head = node;
			}
			node.list = this;
		}

		public LinkedListNode<T> AddLast(T value)
		{
			LinkedListNode<T> result = new LinkedListNode<T>(this, value);
			if (head == null) InternalInsertNodeToEmptyList(result);
			else InternalInsertNodeBefore(head, result);
			return result;
		}

		public void AddLast(LinkedListNode<T> node)
		{
			ValidateNewNode(node);
			if (head == null) InternalInsertNodeToEmptyList(node);
			else InternalInsertNodeBefore(head, node);
			node.list = this;
		}

		public void Clear()
		{
			LinkedListNode<T>? current = head;
			while (current != null)
			{
				LinkedListNode<T> removed = current;
				current = current.Next;
				removed.Invalidate();
			}

			head = null;
			count = 0;
			++version;
		}

		public bool Contains(T value) => Find(value) != null;

		public void CopyTo(T[] array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (index < 0 || index > array.Length) throw new ArgumentOutOfRangeException("index");
			if (array.Length - index < count) throw new ArgumentException("Destination array is not long enough to copy all the items in the collection. Check array index and length.");

			LinkedListNode<T>? node = head;
			if (node != null)
			{
				do
				{
					array[index++] = node!.item;
					node = node.next;
				}
				while (node != head);
			}
		}

		void ICollection.CopyTo(Array array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (array is T[] items)
			{
				CopyTo(items, index);
				return;
			}

			// Deviation from .NET: only arrays with exactly the element type of the list are accepted (see Array.Copy)
			throw new ArgumentException("Target array type is not compatible with the type of items in the collection.");
		}

		/// <summary>The first node with the value, or null.</summary>
		public LinkedListNode<T>? Find(T value)
		{
			LinkedListNode<T>? node = head;
			if (node != null)
			{
				do
				{
					if (ComparerHelpers.DefaultEquals(node!.item, value)) return node;
					node = node.next;
				}
				while (node != head);
			}
			return null;
		}

		/// <summary>The last node with the value, or null.</summary>
		public LinkedListNode<T>? FindLast(T value)
		{
			if (head == null) return null;

			LinkedListNode<T>? last = head.prev;
			LinkedListNode<T>? node = last;
			if (node != null)
			{
				do
				{
					if (ComparerHelpers.DefaultEquals(node!.item, value)) return node;
					node = node.prev;
				}
				while (node != last);
			}
			return null;
		}

		public bool Remove(T value)
		{
			LinkedListNode<T>? node = Find(value);
			if (node != null)
			{
				InternalRemoveNode(node);
				return true;
			}
			return false;
		}

		public void Remove(LinkedListNode<T> node)
		{
			ValidateNode(node);
			InternalRemoveNode(node);
		}

		public void RemoveFirst()
		{
			if (head == null) throw new InvalidOperationException("The LinkedList is empty.");
			InternalRemoveNode(head);
		}

		public void RemoveLast()
		{
			if (head == null) throw new InvalidOperationException("The LinkedList is empty.");
			InternalRemoveNode(head.prev!);
		}

		private void InternalInsertNodeBefore(LinkedListNode<T> node, LinkedListNode<T> newNode)
		{
			newNode.next = node;
			newNode.prev = node.prev;
			node.prev!.next = newNode;
			node.prev = newNode;
			++version;
			++count;
		}

		private void InternalInsertNodeToEmptyList(LinkedListNode<T> newNode)
		{
			newNode.next = newNode;
			newNode.prev = newNode;
			head = newNode;
			++version;
			++count;
		}

		private void InternalRemoveNode(LinkedListNode<T> node)
		{
			if (node.next == node)
			{
				// the only node
				head = null;
			}
			else
			{
				node.next!.prev = node.prev;
				node.prev!.next = node.next;
				if (head == node) head = node.next;
			}

			node.Invalidate();
			--count;
			++version;
		}

		private static void ValidateNewNode(LinkedListNode<T> node)
		{
			if (node == null) throw new ArgumentNullException("node");
			if (node.list != null) throw new InvalidOperationException("The LinkedList node already belongs to a LinkedList.");
		}

		private void ValidateNode(LinkedListNode<T> node)
		{
			if (node == null) throw new ArgumentNullException("node");
			if (node.list != this) throw new InvalidOperationException("The LinkedList node does not belong to current LinkedList.");
		}

		public Enumerator GetEnumerator() => new Enumerator(this);

		IEnumerator<T> IEnumerable<T>.GetEnumerator() => new Enumerator(this);

		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(this);

		public struct Enumerator : IEnumerator<T>
		{
			private readonly LinkedList<T> _list;
			private LinkedListNode<T>? _node;
			private readonly int _version;
			private T? _current;
			private int _index;

			internal Enumerator(LinkedList<T> list)
			{
				_list = list;
				_version = list.version;
				_node = list.head;
				_current = default;
				_index = 0;
			}

			public T Current => _current!;

			object? IEnumerator.Current
			{
				get
				{
					if (_index == 0 || _index == _list.Count + 1) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
					return Current;
				}
			}

			public bool MoveNext()
			{
				if (_version != _list.version) throw new InvalidOperationException("Collection was modified after the enumerator was instantiated.");

				if (_node == null)
				{
					_index = _list.Count + 1;
					return false;
				}

				++_index;
				_current = _node.item;
				_node = _node.next;
				if (_node == _list.head) _node = null;
				return true;
			}

			void IEnumerator.Reset()
			{
				if (_version != _list.version) throw new InvalidOperationException("Collection was modified after the enumerator was instantiated.");

				_current = default;
				_node = _list.head;
				_index = 0;
			}

			public void Dispose()
			{
			}
		}
	}

	/// <summary>A node of a linked list. It stays valid until it is removed and can then be added to a list again.</summary>
	public sealed class LinkedListNode<T>
	{
		internal LinkedList<T>? list;
		internal LinkedListNode<T>? next;
		internal LinkedListNode<T>? prev;
		internal T item;

		public LinkedListNode(T value)
		{
			item = value;
		}

		internal LinkedListNode(LinkedList<T> list, T value)
		{
			this.list = list;
			item = value;
		}

		/// <summary>The list the node is in, or null.</summary>
		public LinkedList<T>? List => list;

		public LinkedListNode<T>? Next => next == null || next == list!.head ? null : next;

		public LinkedListNode<T>? Previous => prev == null || this == list!.head ? null : prev;

		public T Value
		{
			get => item;
			set => item = value;
		}

		/// <summary>A reference to the value in the node.</summary>
		public ref T ValueRef => ref item;

		internal void Invalidate()
		{
			list = null;
			next = null;
			prev = null;
		}
	}
}
