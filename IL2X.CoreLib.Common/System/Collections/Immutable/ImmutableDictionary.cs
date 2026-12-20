using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace System.Collections.Immutable
{
	/// <summary>A dictionary that cannot be changed: what looks like a change returns another dictionary.</summary>
	public interface IImmutableDictionary<TKey, TValue> : IReadOnlyDictionary<TKey, TValue>
	{
		IImmutableDictionary<TKey, TValue> Clear();
		IImmutableDictionary<TKey, TValue> Add(TKey key, TValue value);
		IImmutableDictionary<TKey, TValue> AddRange(IEnumerable<KeyValuePair<TKey, TValue>> pairs);
		IImmutableDictionary<TKey, TValue> SetItem(TKey key, TValue value);
		IImmutableDictionary<TKey, TValue> SetItems(IEnumerable<KeyValuePair<TKey, TValue>> items);
		IImmutableDictionary<TKey, TValue> RemoveRange(IEnumerable<TKey> keys);
		IImmutableDictionary<TKey, TValue> Remove(TKey key);
		bool Contains(KeyValuePair<TKey, TValue> pair);
		bool TryGetKey(TKey equalKey, out TKey actualKey);
	}

	/// <summary>
	/// A dictionary that cannot be changed: what looks like a change returns another dictionary, which shares
	/// all but a few of its parts with the one it was made from.
	///
	/// Like in .NET the keys are kept in a balanced tree that is ordered by their hash codes: a change makes
	/// new nodes for the way from the root to the key and keeps the rest, so it costs the logarithm of the
	/// count, and the pairs are enumerated in the order of the hash codes of their keys.
	///
	/// Deviations from .NET:
	/// - Keys with the same hash code are enumerated in the order they were added in, which .NET does not
	///   promise either.
	/// - The builder makes the same new nodes as the dictionary for every change, where .NET changes nodes
	///   that no dictionary has seen yet in place.
	/// - The non-generic interfaces (IDictionary, ICollection) are left out.
	/// </summary>
	public sealed class ImmutableDictionary<TKey, TValue> : IImmutableDictionary<TKey, TValue>, IDictionary<TKey, TValue> where TKey : notnull
	{
		/// <summary>A dictionary without pairs and with the default comparers; all of them of a type share this one.</summary>
		public static readonly ImmutableDictionary<TKey, TValue> Empty =
			new ImmutableDictionary<TKey, TValue>(null, 0, EqualityComparer<TKey>.Default, EqualityComparer<TValue>.Default);

		private readonly Node? _root;
		private readonly int _count;
		private readonly IEqualityComparer<TKey> _keyComparer;
		private readonly IEqualityComparer<TValue> _valueComparer;

		private ImmutableDictionary(Node? root, int count, IEqualityComparer<TKey> keyComparer, IEqualityComparer<TValue> valueComparer)
		{
			_root = root;
			_count = count;
			_keyComparer = keyComparer;
			_valueComparer = valueComparer;
		}

		public int Count => _count;

		public bool IsEmpty => _count == 0;

		public IEqualityComparer<TKey> KeyComparer => _keyComparer;

		public IEqualityComparer<TValue> ValueComparer => _valueComparer;

		public TValue this[TKey key]
		{
			get
			{
				if (TryGetValue(key, out TValue value)) return value;
				throw new KeyNotFoundException("The given key '" + key.ToString() + "' was not present in the dictionary.");
			}
		}

		public IEnumerable<TKey> Keys
		{
			get
			{
				var enumerator = new Enumerator(_root);
				while (enumerator.MoveNext()) yield return enumerator.Current.Key;
			}
		}

		public IEnumerable<TValue> Values
		{
			get
			{
				var enumerator = new Enumerator(_root);
				while (enumerator.MoveNext()) yield return enumerator.Current.Value;
			}
		}

		public bool ContainsKey(TKey key) => Tree.Find(_root, _keyComparer, key, out _);

		public bool ContainsValue(TValue value)
		{
			var enumerator = new Enumerator(_root);
			while (enumerator.MoveNext())
			{
				if (_valueComparer.Equals(enumerator.Current.Value, value)) return true;
			}
			return false;
		}

		public bool Contains(KeyValuePair<TKey, TValue> pair) =>
			Tree.Find(_root, _keyComparer, pair.Key, out KeyValuePair<TKey, TValue> found) && _valueComparer.Equals(found.Value, pair.Value);

		public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
		{
			if (Tree.Find(_root, _keyComparer, key, out KeyValuePair<TKey, TValue> found))
			{
				value = found.Value;
				return true;
			}
			value = default;
			return false;
		}

		/// <summary>The key of the dictionary that equals a key, which may be another object than the one that is asked for.</summary>
		public bool TryGetKey(TKey equalKey, out TKey actualKey)
		{
			if (Tree.Find(_root, _keyComparer, equalKey, out KeyValuePair<TKey, TValue> found))
			{
				actualKey = found.Key;
				return true;
			}
			actualKey = equalKey;
			return false;
		}

		/// <summary>
		/// A dictionary with the pair as well. The same dictionary when it has the key with an equal value
		/// already, and an ArgumentException when it has the key with another value.
		/// </summary>
		public ImmutableDictionary<TKey, TValue> Add(TKey key, TValue value)
		{
			int count = _count;
			return Wrap(Tree.Insert(_root, _keyComparer, _valueComparer, key, value, false, ref count), count);
		}

		public ImmutableDictionary<TKey, TValue> AddRange(IEnumerable<KeyValuePair<TKey, TValue>> pairs)
		{
			if (pairs == null) throw new ArgumentNullException("pairs");

			// all of another dictionary into an empty one is that dictionary
			if (_count == 0 && pairs is ImmutableDictionary<TKey, TValue> other) return other.WithComparers(_keyComparer, _valueComparer);

			Node? root = _root;
			int count = _count;
			foreach (KeyValuePair<TKey, TValue> pair in pairs)
			{
				root = Tree.Insert(root, _keyComparer, _valueComparer, pair.Key, pair.Value, false, ref count);
			}
			return Wrap(root, count);
		}

		/// <summary>A dictionary in which the key has the value, whether this one has the key or not.</summary>
		public ImmutableDictionary<TKey, TValue> SetItem(TKey key, TValue value)
		{
			int count = _count;
			return Wrap(Tree.Insert(_root, _keyComparer, _valueComparer, key, value, true, ref count), count);
		}

		public ImmutableDictionary<TKey, TValue> SetItems(IEnumerable<KeyValuePair<TKey, TValue>> items)
		{
			if (items == null) throw new ArgumentNullException("items");

			Node? root = _root;
			int count = _count;
			foreach (KeyValuePair<TKey, TValue> pair in items)
			{
				root = Tree.Insert(root, _keyComparer, _valueComparer, pair.Key, pair.Value, true, ref count);
			}
			return Wrap(root, count);
		}

		/// <summary>A dictionary without the key; the same dictionary when it does not have the key.</summary>
		public ImmutableDictionary<TKey, TValue> Remove(TKey key)
		{
			int count = _count;
			return Wrap(Tree.Remove(_root, _keyComparer, key, ref count), count);
		}

		public ImmutableDictionary<TKey, TValue> RemoveRange(IEnumerable<TKey> keys)
		{
			if (keys == null) throw new ArgumentNullException("keys");

			Node? root = _root;
			int count = _count;
			foreach (TKey key in keys)
			{
				root = Tree.Remove(root, _keyComparer, key, ref count);
			}
			return Wrap(root, count);
		}

		/// <summary>The empty dictionary with the comparers of this one.</summary>
		public ImmutableDictionary<TKey, TValue> Clear() => _count == 0 ? this : EmptyWith(_keyComparer, _valueComparer);

		/// <summary>
		/// A dictionary with the same pairs and other comparers; null is the default comparer. Another key
		/// comparer may find keys equal that were not: that is an ArgumentException unless their values are equal.
		/// </summary>
		public ImmutableDictionary<TKey, TValue> WithComparers(IEqualityComparer<TKey>? keyComparer, IEqualityComparer<TValue>? valueComparer)
		{
			keyComparer ??= EqualityComparer<TKey>.Default;
			valueComparer ??= EqualityComparer<TValue>.Default;

			if (ReferenceEquals(_keyComparer, keyComparer))
			{
				if (ReferenceEquals(_valueComparer, valueComparer)) return this;

				// the tree does not depend on the comparer of the values
				return new ImmutableDictionary<TKey, TValue>(_root, _count, keyComparer, valueComparer);
			}

			Node? root = null;
			int count = 0;
			var enumerator = new Enumerator(_root);
			while (enumerator.MoveNext())
			{
				KeyValuePair<TKey, TValue> pair = enumerator.Current;
				root = Tree.Insert(root, keyComparer, valueComparer, pair.Key, pair.Value, false, ref count);
			}
			return count == 0 ? EmptyWith(keyComparer, valueComparer) : new ImmutableDictionary<TKey, TValue>(root, count, keyComparer, valueComparer);
		}

		public ImmutableDictionary<TKey, TValue> WithComparers(IEqualityComparer<TKey>? keyComparer) => WithComparers(keyComparer, _valueComparer);

		/// <summary>Something that can be changed and starts with the pairs of this dictionary, for many changes in a row.</summary>
		public Builder ToBuilder() => new Builder(this);

		public Enumerator GetEnumerator() => new Enumerator(_root);

		private ImmutableDictionary<TKey, TValue> Wrap(Node? root, int count)
		{
			if (ReferenceEquals(root, _root)) return this;
			return root == null ? EmptyWith(_keyComparer, _valueComparer) : new ImmutableDictionary<TKey, TValue>(root, count, _keyComparer, _valueComparer);
		}

		private static ImmutableDictionary<TKey, TValue> EmptyWith(IEqualityComparer<TKey> keyComparer, IEqualityComparer<TValue> valueComparer)
		{
			ImmutableDictionary<TKey, TValue> empty = Empty;
			if (ReferenceEquals(empty._keyComparer, keyComparer) && ReferenceEquals(empty._valueComparer, valueComparer)) return empty;
			return new ImmutableDictionary<TKey, TValue>(null, 0, keyComparer, valueComparer);
		}

		private static NotSupportedException Immutable() => new NotSupportedException("Specified method is not supported.");

		IImmutableDictionary<TKey, TValue> IImmutableDictionary<TKey, TValue>.Add(TKey key, TValue value) => Add(key, value);
		IImmutableDictionary<TKey, TValue> IImmutableDictionary<TKey, TValue>.AddRange(IEnumerable<KeyValuePair<TKey, TValue>> pairs) => AddRange(pairs);
		IImmutableDictionary<TKey, TValue> IImmutableDictionary<TKey, TValue>.SetItem(TKey key, TValue value) => SetItem(key, value);
		IImmutableDictionary<TKey, TValue> IImmutableDictionary<TKey, TValue>.SetItems(IEnumerable<KeyValuePair<TKey, TValue>> items) => SetItems(items);
		IImmutableDictionary<TKey, TValue> IImmutableDictionary<TKey, TValue>.Remove(TKey key) => Remove(key);
		IImmutableDictionary<TKey, TValue> IImmutableDictionary<TKey, TValue>.RemoveRange(IEnumerable<TKey> keys) => RemoveRange(keys);
		IImmutableDictionary<TKey, TValue> IImmutableDictionary<TKey, TValue>.Clear() => Clear();

		// as a dictionary that can be changed it refuses every change
		TValue IDictionary<TKey, TValue>.this[TKey key]
		{
			get => this[key];
			set => throw Immutable();
		}

		ICollection<TKey> IDictionary<TKey, TValue>.Keys => KeyArray();
		ICollection<TValue> IDictionary<TKey, TValue>.Values => ValueArray();
		void IDictionary<TKey, TValue>.Add(TKey key, TValue value) => throw Immutable();
		bool IDictionary<TKey, TValue>.Remove(TKey key) => throw Immutable();
		bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => true;
		void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item) => throw Immutable();
		void ICollection<KeyValuePair<TKey, TValue>>.Clear() => throw Immutable();
		bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item) => throw Immutable();

		void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (arrayIndex < 0) throw new ArgumentOutOfRangeException("arrayIndex");
			if (array.Length - arrayIndex < _count) throw new ArgumentOutOfRangeException("arrayIndex");

			var enumerator = new Enumerator(_root);
			while (enumerator.MoveNext()) array[arrayIndex++] = enumerator.Current;
		}

		IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() => new Enumerator(_root);
		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(_root);

		private TKey[] KeyArray()
		{
			var keys = new TKey[_count];
			int index = 0;
			var enumerator = new Enumerator(_root);
			while (enumerator.MoveNext()) keys[index++] = enumerator.Current.Key;
			return keys;
		}

		private TValue[] ValueArray()
		{
			var values = new TValue[_count];
			int index = 0;
			var enumerator = new Enumerator(_root);
			while (enumerator.MoveNext()) values[index++] = enumerator.Current.Value;
			return values;
		}

		/// <summary>
		/// A node of the tree: the pairs of all keys with one hash code, the nodes with smaller hash codes on
		/// the left and those with greater ones on the right. A node never changes.
		/// </summary>
		internal sealed class Node
		{
			internal readonly int Hash;
			internal readonly KeyValuePair<TKey, TValue>[] Pairs;
			internal readonly Node? Left;
			internal readonly Node? Right;
			internal readonly int Height;

			internal Node(int hash, KeyValuePair<TKey, TValue>[] pairs, Node? left, Node? right)
			{
				Hash = hash;
				Pairs = pairs;
				Left = left;
				Right = right;

				int leftHeight = left != null ? left.Height : 0;
				int rightHeight = right != null ? right.Height : 0;
				Height = 1 + (leftHeight > rightHeight ? leftHeight : rightHeight);
			}
		}

		/// <summary>The operations on the tree, shared by the dictionary and its builder.</summary>
		internal static class Tree
		{
			internal static bool Find(Node? node, IEqualityComparer<TKey> keys, TKey key, out KeyValuePair<TKey, TValue> pair)
			{
				if (key == null) throw new ArgumentNullException("key");

				int hash = keys.GetHashCode(key);
				while (node != null)
				{
					if (hash < node.Hash) node = node.Left;
					else if (hash > node.Hash) node = node.Right;
					else
					{
						KeyValuePair<TKey, TValue>[] pairs = node.Pairs;
						for (int i = 0; i != pairs.Length; ++i)
						{
							if (keys.Equals(pairs[i].Key, key))
							{
								pair = pairs[i];
								return true;
							}
						}
						break;
					}
				}

				pair = default;
				return false;
			}

			private static Node? FindNode(Node? node, int hash)
			{
				while (node != null)
				{
					if (hash < node.Hash) node = node.Left;
					else if (hash > node.Hash) node = node.Right;
					else return node;
				}
				return null;
			}

			/// <summary>
			/// The tree with the pair in it; the same tree when nothing has to change. Without
			/// <paramref name="replace"/> a key that is there with another value is an ArgumentException.
			/// </summary>
			internal static Node? Insert(Node? root, IEqualityComparer<TKey> keys, IEqualityComparer<TValue> values, TKey key, TValue value, bool replace, ref int count)
			{
				if (key == null) throw new ArgumentNullException("key");

				int hash = keys.GetHashCode(key);
				Node? node = FindNode(root, hash);
				KeyValuePair<TKey, TValue>[] pairs;

				if (node == null)
				{
					pairs = new KeyValuePair<TKey, TValue>[] { new KeyValuePair<TKey, TValue>(key, value) };
					count++;
				}
				else
				{
					KeyValuePair<TKey, TValue>[] old = node.Pairs;
					int index = -1;
					for (int i = 0; i != old.Length; ++i)
					{
						if (keys.Equals(old[i].Key, key))
						{
							index = i;
							break;
						}
					}

					if (index >= 0)
					{
						if (values.Equals(old[index].Value, value)) return root;
						if (!replace) throw new ArgumentException("An element with the same key but a different value already exists. Key: '" + key.ToString() + "'");

						pairs = new KeyValuePair<TKey, TValue>[old.Length];
						Array.Copy(old, 0, pairs, 0, old.Length);
						pairs[index] = new KeyValuePair<TKey, TValue>(key, value);
					}
					else
					{
						pairs = new KeyValuePair<TKey, TValue>[old.Length + 1];
						Array.Copy(old, 0, pairs, 0, old.Length);
						pairs[old.Length] = new KeyValuePair<TKey, TValue>(key, value);
						count++;
					}
				}

				return SetPairs(root, hash, pairs);
			}

			/// <summary>The tree without the key; the same tree when it does not have the key.</summary>
			internal static Node? Remove(Node? root, IEqualityComparer<TKey> keys, TKey key, ref int count)
			{
				if (key == null) throw new ArgumentNullException("key");

				int hash = keys.GetHashCode(key);
				Node? node = FindNode(root, hash);
				if (node == null) return root;

				KeyValuePair<TKey, TValue>[] old = node.Pairs;
				int index = -1;
				for (int i = 0; i != old.Length; ++i)
				{
					if (keys.Equals(old[i].Key, key))
					{
						index = i;
						break;
					}
				}
				if (index < 0) return root;

				count--;
				if (old.Length == 1) return RemoveNode(root, hash);

				var pairs = new KeyValuePair<TKey, TValue>[old.Length - 1];
				Array.Copy(old, 0, pairs, 0, index);
				Array.Copy(old, index + 1, pairs, index, old.Length - index - 1);
				return SetPairs(root, hash, pairs);
			}

			// new nodes from the root to the node of the hash code, which is added when it is not there
			private static Node SetPairs(Node? node, int hash, KeyValuePair<TKey, TValue>[] pairs)
			{
				if (node == null) return new Node(hash, pairs, null, null);
				if (hash < node.Hash) return Balance(node.Hash, node.Pairs, SetPairs(node.Left, hash, pairs), node.Right);
				if (hash > node.Hash) return Balance(node.Hash, node.Pairs, node.Left, SetPairs(node.Right, hash, pairs));
				return new Node(hash, pairs, node.Left, node.Right);
			}

			private static Node? RemoveNode(Node? node, int hash)
			{
				if (node == null) return null;
				if (hash < node.Hash) return Balance(node.Hash, node.Pairs, RemoveNode(node.Left, hash), node.Right);
				if (hash > node.Hash) return Balance(node.Hash, node.Pairs, node.Left, RemoveNode(node.Right, hash));

				if (node.Left == null) return node.Right;
				if (node.Right == null) return node.Left;

				// the node with the next hash code takes the place of the one that goes
				Node next = node.Right;
				while (next.Left != null) next = next.Left;
				return Balance(next.Hash, next.Pairs, node.Left, RemoveNode(node.Right, next.Hash));
			}

			private static int HeightOf(Node? node) => node != null ? node.Height : 0;

			// A node of the two subtrees, which differ in height by at most two: turned so that they differ by at most one.
			private static Node Balance(int hash, KeyValuePair<TKey, TValue>[] pairs, Node? left, Node? right)
			{
				int leftHeight = HeightOf(left);
				int rightHeight = HeightOf(right);

				if (leftHeight > rightHeight + 1)
				{
					Node l = left!;
					if (HeightOf(l.Left) >= HeightOf(l.Right))
					{
						return new Node(l.Hash, l.Pairs, l.Left, new Node(hash, pairs, l.Right, right));
					}

					Node lr = l.Right!;
					return new Node(lr.Hash, lr.Pairs, new Node(l.Hash, l.Pairs, l.Left, lr.Left), new Node(hash, pairs, lr.Right, right));
				}

				if (rightHeight > leftHeight + 1)
				{
					Node r = right!;
					if (HeightOf(r.Right) >= HeightOf(r.Left))
					{
						return new Node(r.Hash, r.Pairs, new Node(hash, pairs, left, r.Left), r.Right);
					}

					Node rl = r.Left!;
					return new Node(rl.Hash, rl.Pairs, new Node(hash, pairs, left, rl.Left), new Node(r.Hash, r.Pairs, rl.Right, r.Right));
				}

				return new Node(hash, pairs, left, right);
			}
		}

		/// <summary>Enumerates the pairs in the order of the hash codes of their keys.</summary>
		public struct Enumerator : IEnumerator<KeyValuePair<TKey, TValue>>
		{
			private readonly Node? _root;

			// the nodes whose pairs and right subtrees are still to come, the next one last
			private Node[]? _stack;
			private int _depth;
			private Node? _node;
			private int _index;
			private bool _started;

			internal Enumerator(Node? root)
			{
				_root = root;
				_stack = null;
				_depth = 0;
				_node = null;
				_index = 0;
				_started = false;
			}

			public KeyValuePair<TKey, TValue> Current
			{
				get
				{
					if (_node == null) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
					return _node.Pairs[_index];
				}
			}

			object? IEnumerator.Current => Current;

			public bool MoveNext()
			{
				if (!_started)
				{
					_started = true;
					if (_root == null) return false;
					_stack = new Node[_root.Height];
					Push(_root);
				}
				else if (_node == null)
				{
					return false;
				}
				else if (_index + 1 < _node.Pairs.Length)
				{
					_index++;
					return true;
				}
				else
				{
					Push(_node.Right);
				}

				if (_depth == 0)
				{
					_node = null;
					return false;
				}

				_node = _stack![--_depth];
				_index = 0;
				return true;
			}

			private void Push(Node? node)
			{
				while (node != null)
				{
					_stack![_depth++] = node;
					node = node.Left;
				}
			}

			public void Reset()
			{
				_depth = 0;
				_node = null;
				_index = 0;
				_started = false;
			}

			public void Dispose()
			{
			}
		}

		/// <summary>
		/// A dictionary that can be changed and becomes an immutable one without copying
		/// (<see cref="ToImmutable"/>): for making an immutable dictionary in many steps.
		/// </summary>
		public sealed class Builder : IDictionary<TKey, TValue>, IReadOnlyDictionary<TKey, TValue>
		{
			private Node? _root;
			private int _count;
			private IEqualityComparer<TKey> _keyComparer;
			private IEqualityComparer<TValue> _valueComparer;

			// the dictionary of the tree as it is, until the next change
			private ImmutableDictionary<TKey, TValue>? _immutable;

			internal Builder(ImmutableDictionary<TKey, TValue> dictionary)
			{
				_root = dictionary._root;
				_count = dictionary._count;
				_keyComparer = dictionary._keyComparer;
				_valueComparer = dictionary._valueComparer;
				_immutable = dictionary;
			}

			public int Count => _count;

			public IEqualityComparer<TKey> KeyComparer
			{
				get => _keyComparer;
				set
				{
					if (value == null) throw new ArgumentNullException("value");
					if (ReferenceEquals(value, _keyComparer)) return;

					ImmutableDictionary<TKey, TValue> changed = ToImmutable().WithComparers(value, _valueComparer);
					_root = changed._root;
					_count = changed._count;
					_keyComparer = value;
					_immutable = changed;
				}
			}

			public IEqualityComparer<TValue> ValueComparer
			{
				get => _valueComparer;
				set
				{
					if (value == null) throw new ArgumentNullException("value");
					if (ReferenceEquals(value, _valueComparer)) return;

					_valueComparer = value;
					_immutable = null;
				}
			}

			public TValue this[TKey key]
			{
				get
				{
					if (TryGetValue(key, out TValue value)) return value;
					throw new KeyNotFoundException("The given key '" + key.ToString() + "' was not present in the dictionary.");
				}
				set => Set(Tree.Insert(_root, _keyComparer, _valueComparer, key, value, true, ref _count));
			}

			public IEnumerable<TKey> Keys
			{
				get
				{
					var enumerator = new Enumerator(_root);
					while (enumerator.MoveNext()) yield return enumerator.Current.Key;
				}
			}

			public IEnumerable<TValue> Values
			{
				get
				{
					var enumerator = new Enumerator(_root);
					while (enumerator.MoveNext()) yield return enumerator.Current.Value;
				}
			}

			/// <summary>Adds the pair. An ArgumentException when the key is there with another value; nothing happens when it is there with an equal one.</summary>
			public void Add(TKey key, TValue value) => Set(Tree.Insert(_root, _keyComparer, _valueComparer, key, value, false, ref _count));

			public void Add(KeyValuePair<TKey, TValue> item) => Add(item.Key, item.Value);

			public void AddRange(IEnumerable<KeyValuePair<TKey, TValue>> items)
			{
				if (items == null) throw new ArgumentNullException("items");
				foreach (KeyValuePair<TKey, TValue> pair in items) Add(pair.Key, pair.Value);
			}

			public bool Remove(TKey key)
			{
				Node? root = Tree.Remove(_root, _keyComparer, key, ref _count);
				if (ReferenceEquals(root, _root)) return false;
				Set(root);
				return true;
			}

			public bool Remove(KeyValuePair<TKey, TValue> item) => Contains(item) && Remove(item.Key);

			public void RemoveRange(IEnumerable<TKey> keys)
			{
				if (keys == null) throw new ArgumentNullException("keys");
				foreach (TKey key in keys) Remove(key);
			}

			public void Clear()
			{
				_count = 0;
				Set(null);
			}

			public bool ContainsKey(TKey key) => Tree.Find(_root, _keyComparer, key, out _);

			public bool ContainsValue(TValue value)
			{
				var enumerator = new Enumerator(_root);
				while (enumerator.MoveNext())
				{
					if (_valueComparer.Equals(enumerator.Current.Value, value)) return true;
				}
				return false;
			}

			public bool Contains(KeyValuePair<TKey, TValue> item) =>
				Tree.Find(_root, _keyComparer, item.Key, out KeyValuePair<TKey, TValue> found) && _valueComparer.Equals(found.Value, item.Value);

			public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
			{
				if (Tree.Find(_root, _keyComparer, key, out KeyValuePair<TKey, TValue> found))
				{
					value = found.Value;
					return true;
				}
				value = default;
				return false;
			}

			public bool TryGetKey(TKey equalKey, out TKey actualKey)
			{
				if (Tree.Find(_root, _keyComparer, equalKey, out KeyValuePair<TKey, TValue> found))
				{
					actualKey = found.Key;
					return true;
				}
				actualKey = equalKey;
				return false;
			}

			public TValue? GetValueOrDefault(TKey key) => TryGetValue(key, out TValue value) ? value : default;

			public TValue GetValueOrDefault(TKey key, TValue defaultValue) => TryGetValue(key, out TValue value) ? value : defaultValue;

			public Enumerator GetEnumerator() => new Enumerator(_root);

			/// <summary>
			/// The immutable dictionary of what the builder holds now. The builder can go on changing.
			/// Like in .NET a builder that was emptied does not return the shared empty dictionary.
			/// </summary>
			public ImmutableDictionary<TKey, TValue> ToImmutable() => _immutable ??= new ImmutableDictionary<TKey, TValue>(_root, _count, _keyComparer, _valueComparer);

			private void Set(Node? root)
			{
				if (ReferenceEquals(root, _root)) return;
				_root = root;
				_immutable = null;
			}

			ICollection<TKey> IDictionary<TKey, TValue>.Keys => ToImmutable().KeyArray();
			ICollection<TValue> IDictionary<TKey, TValue>.Values => ToImmutable().ValueArray();
			bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

			void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex) =>
				((ICollection<KeyValuePair<TKey, TValue>>)ToImmutable()).CopyTo(array, arrayIndex);

			IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator() => new Enumerator(_root);
			IEnumerator IEnumerable.GetEnumerator() => new Enumerator(_root);
		}
	}

	/// <summary>Makes immutable dictionaries. See <see cref="ImmutableDictionary{TKey, TValue}"/>.</summary>
	public static class ImmutableDictionary
	{
		public static ImmutableDictionary<TKey, TValue> Create<TKey, TValue>() where TKey : notnull => ImmutableDictionary<TKey, TValue>.Empty;

		public static ImmutableDictionary<TKey, TValue> Create<TKey, TValue>(IEqualityComparer<TKey>? keyComparer) where TKey : notnull =>
			ImmutableDictionary<TKey, TValue>.Empty.WithComparers(keyComparer);

		public static ImmutableDictionary<TKey, TValue> Create<TKey, TValue>(IEqualityComparer<TKey>? keyComparer, IEqualityComparer<TValue>? valueComparer) where TKey : notnull =>
			ImmutableDictionary<TKey, TValue>.Empty.WithComparers(keyComparer, valueComparer);

		public static ImmutableDictionary<TKey, TValue> CreateRange<TKey, TValue>(IEnumerable<KeyValuePair<TKey, TValue>> items) where TKey : notnull =>
			ImmutableDictionary<TKey, TValue>.Empty.AddRange(items);

		public static ImmutableDictionary<TKey, TValue> CreateRange<TKey, TValue>(IEqualityComparer<TKey>? keyComparer, IEnumerable<KeyValuePair<TKey, TValue>> items) where TKey : notnull =>
			ImmutableDictionary<TKey, TValue>.Empty.WithComparers(keyComparer).AddRange(items);

		public static ImmutableDictionary<TKey, TValue> CreateRange<TKey, TValue>(IEqualityComparer<TKey>? keyComparer, IEqualityComparer<TValue>? valueComparer, IEnumerable<KeyValuePair<TKey, TValue>> items) where TKey : notnull =>
			ImmutableDictionary<TKey, TValue>.Empty.WithComparers(keyComparer, valueComparer).AddRange(items);

		public static ImmutableDictionary<TKey, TValue>.Builder CreateBuilder<TKey, TValue>() where TKey : notnull => Create<TKey, TValue>().ToBuilder();

		public static ImmutableDictionary<TKey, TValue>.Builder CreateBuilder<TKey, TValue>(IEqualityComparer<TKey>? keyComparer) where TKey : notnull =>
			Create<TKey, TValue>(keyComparer).ToBuilder();

		public static ImmutableDictionary<TKey, TValue>.Builder CreateBuilder<TKey, TValue>(IEqualityComparer<TKey>? keyComparer, IEqualityComparer<TValue>? valueComparer) where TKey : notnull =>
			Create<TKey, TValue>(keyComparer, valueComparer).ToBuilder();

		public static ImmutableDictionary<TKey, TValue> ToImmutableDictionary<TSource, TKey, TValue>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector, IEqualityComparer<TKey>? keyComparer, IEqualityComparer<TValue>? valueComparer) where TKey : notnull
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");
			if (elementSelector == null) throw new ArgumentNullException("elementSelector");

			ImmutableDictionary<TKey, TValue>.Builder builder = CreateBuilder<TKey, TValue>(keyComparer, valueComparer);
			foreach (TSource element in source) builder.Add(keySelector(element), elementSelector(element));
			return builder.ToImmutable();
		}

		public static ImmutableDictionary<TKey, TValue> ToImmutableDictionary<TSource, TKey, TValue>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector, IEqualityComparer<TKey>? keyComparer) where TKey : notnull =>
			ToImmutableDictionary(source, keySelector, elementSelector, keyComparer, null);

		public static ImmutableDictionary<TKey, TValue> ToImmutableDictionary<TSource, TKey, TValue>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull =>
			ToImmutableDictionary(source, keySelector, elementSelector, null, null);

		public static ImmutableDictionary<TKey, TSource> ToImmutableDictionary<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? keyComparer) where TKey : notnull
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");

			ImmutableDictionary<TKey, TSource>.Builder builder = CreateBuilder<TKey, TSource>(keyComparer);
			foreach (TSource element in source) builder.Add(keySelector(element), element);
			return builder.ToImmutable();
		}

		public static ImmutableDictionary<TKey, TSource> ToImmutableDictionary<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector) where TKey : notnull =>
			ToImmutableDictionary(source, keySelector, (IEqualityComparer<TKey>?)null);

		public static ImmutableDictionary<TKey, TValue> ToImmutableDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source, IEqualityComparer<TKey>? keyComparer, IEqualityComparer<TValue>? valueComparer) where TKey : notnull
		{
			if (source == null) throw new ArgumentNullException("source");

			// an immutable dictionary is not copied
			if (source is ImmutableDictionary<TKey, TValue> dictionary) return dictionary.WithComparers(keyComparer, valueComparer);
			return ImmutableDictionary<TKey, TValue>.Empty.WithComparers(keyComparer, valueComparer).AddRange(source);
		}

		public static ImmutableDictionary<TKey, TValue> ToImmutableDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source, IEqualityComparer<TKey>? keyComparer) where TKey : notnull =>
			ToImmutableDictionary(source, keyComparer, null);

		public static ImmutableDictionary<TKey, TValue> ToImmutableDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source) where TKey : notnull =>
			ToImmutableDictionary(source, null, null);

		public static ImmutableDictionary<TKey, TValue> ToImmutableDictionary<TKey, TValue>(this ImmutableDictionary<TKey, TValue>.Builder builder) where TKey : notnull
		{
			if (builder == null) throw new ArgumentNullException("builder");
			return builder.ToImmutable();
		}

		public static bool Contains<TKey, TValue>(this IImmutableDictionary<TKey, TValue> map, TKey key, TValue value) where TKey : notnull
		{
			if (map == null) throw new ArgumentNullException("map");
			if (key == null) throw new ArgumentNullException("key");
			return map.Contains(new KeyValuePair<TKey, TValue>(key, value));
		}

		public static TValue? GetValueOrDefault<TKey, TValue>(this IImmutableDictionary<TKey, TValue> dictionary, TKey key) where TKey : notnull =>
			GetValueOrDefault(dictionary, key, default(TValue)!);

		public static TValue GetValueOrDefault<TKey, TValue>(this IImmutableDictionary<TKey, TValue> dictionary, TKey key, TValue defaultValue) where TKey : notnull
		{
			if (dictionary == null) throw new ArgumentNullException("dictionary");
			if (key == null) throw new ArgumentNullException("key");
			return dictionary.TryGetValue(key, out TValue? value) ? value : defaultValue;
		}
	}
}
