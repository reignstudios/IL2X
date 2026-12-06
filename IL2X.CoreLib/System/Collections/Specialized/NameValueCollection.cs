using System.Collections.Generic;

namespace System.Collections.Specialized
{
	/// <summary>
	/// The base of collections of named values that keep the order in which the names were added.
	/// Deviation from .NET: only what <see cref="NameValueCollection"/> needs is here (no Base... methods for
	/// derived classes, no serialization).
	/// </summary>
	public abstract class NameObjectCollectionBase : ICollection
	{
		private protected readonly List<string?> _names = new List<string?>();
		private protected readonly List<List<string>?> _values = new List<List<string>?>();
		private protected readonly IEqualityComparer<string> _comparer;
		private bool _readOnly;

		protected NameObjectCollectionBase() : this(StringComparer.OrdinalIgnoreCase)
		{
		}

		private protected NameObjectCollectionBase(IEqualityComparer<string>? comparer)
		{
			_comparer = comparer ?? StringComparer.OrdinalIgnoreCase;
		}

		public virtual int Count => _names.Count;

		protected bool IsReadOnly
		{
			get => _readOnly;
			set => _readOnly = value;
		}

		private protected void CheckWritable()
		{
			if (_readOnly) throw new NotSupportedException("Collection is read-only.");
		}

		/// <summary>The position of a name, or -1. Names are compared without regard to case unless another comparer was given.</summary>
		private protected int IndexOf(string? name)
		{
			for (int i = 0; i != _names.Count; ++i)
			{
				string? candidate = _names[i];
				if (name == null || candidate == null)
				{
					if ((object?)name == (object?)candidate) return i;
				}
				else if (_comparer.Equals(candidate, name))
				{
					return i;
				}
			}
			return -1;
		}

		/// <summary>The names, in the order they were added.</summary>
		public virtual KeysCollection Keys => new KeysCollection(this);

		/// <summary>Enumerates the names.</summary>
		public virtual IEnumerator GetEnumerator() => new KeysEnumerator(this);

		bool ICollection.IsSynchronized => false;
		object ICollection.SyncRoot => this;

		void ICollection.CopyTo(Array array, int index)
		{
			if (array == null) throw new ArgumentNullException("array");
			// Deviation from .NET: the array must be an array of strings (see Array.Copy)
			Array.Copy(_names.ToArray(), 0, array, index, _names.Count);
		}

		private sealed class KeysEnumerator : IEnumerator
		{
			private readonly NameObjectCollectionBase _collection;
			private int _index = -1;

			internal KeysEnumerator(NameObjectCollectionBase collection)
			{
				_collection = collection;
			}

			public object? Current
			{
				get
				{
					if (_index < 0 || _index >= _collection._names.Count) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
					return _collection._names[_index];
				}
			}

			public bool MoveNext()
			{
				if (_index < _collection._names.Count) ++_index;
				return _index < _collection._names.Count;
			}

			public void Reset() => _index = -1;
		}

		/// <summary>The names of a collection.</summary>
		public class KeysCollection : ICollection
		{
			private readonly NameObjectCollectionBase _collection;

			internal KeysCollection(NameObjectCollectionBase collection)
			{
				_collection = collection;
			}

			public int Count => _collection._names.Count;
			public string? this[int index] => Get(index);

			public virtual string? Get(int index)
			{
				if ((uint)index >= (uint)_collection._names.Count) throw new ArgumentOutOfRangeException("index");
				return _collection._names[index];
			}

			public IEnumerator GetEnumerator() => new KeysEnumerator(_collection);

			bool ICollection.IsSynchronized => false;
			object ICollection.SyncRoot => _collection;

			void ICollection.CopyTo(Array array, int index)
			{
				if (array == null) throw new ArgumentNullException("array");
				// Deviation from .NET: the array must be an array of strings (see Array.Copy)
				Array.Copy(_collection._names.ToArray(), 0, array, index, _collection._names.Count);
			}
		}
	}

	/// <summary>
	/// Names with one or more text values each, in the order the names were added: the headers of a request,
	/// the values of a query. Names are found without regard to case (ordinal). Several values of a name read
	/// as one text with commas between them.
	///
	/// Deviation from .NET: names are looked up by going through the list, not through a hash table; the
	/// collections this class is used for are small.
	/// </summary>
	public class NameValueCollection : NameObjectCollectionBase
	{
		public NameValueCollection()
		{
		}

		public NameValueCollection(int capacity)
		{
		}

		public NameValueCollection(IEqualityComparer<string>? equalityComparer) : base(equalityComparer)
		{
		}

		public NameValueCollection(int capacity, IEqualityComparer<string>? equalityComparer) : base(equalityComparer)
		{
		}

		public NameValueCollection(NameValueCollection col)
		{
			if (col == null) throw new ArgumentNullException("col");
			Add(col);
		}

		/// <summary>Adds a value to the ones a name has; a null value only makes sure the name is there.</summary>
		public virtual void Add(string? name, string? value)
		{
			CheckWritable();
			int index = IndexOf(name);
			if (index < 0)
			{
				_names.Add(name);
				_values.Add(null);
				index = _names.Count - 1;
			}
			if (value != null) (_values[index] ??= new List<string>()).Add(value);
		}

		/// <summary>Adds everything another collection holds.</summary>
		public void Add(NameValueCollection c)
		{
			if (c == null) throw new ArgumentNullException("c");
			for (int i = 0; i != c._names.Count; ++i)
			{
				List<string>? values = c._values[i];
				if (values == null)
				{
					Add(c._names[i], null);
					continue;
				}
				for (int n = 0; n != values.Count; ++n) Add(c._names[i], values[n]);
			}
		}

		/// <summary>Gives a name one value in place of the ones it has.</summary>
		public virtual void Set(string? name, string? value)
		{
			CheckWritable();
			int index = IndexOf(name);
			if (index < 0)
			{
				_names.Add(name);
				_values.Add(null);
				index = _names.Count - 1;
			}

			List<string>? values = null;
			if (value != null)
			{
				values = new List<string>();
				values.Add(value);
			}
			_values[index] = values;
		}

		/// <summary>The values of a name with commas between them, or null.</summary>
		public virtual string? Get(string? name)
		{
			int index = IndexOf(name);
			return index < 0 ? null : Join(_values[index]);
		}

		public virtual string? Get(int index)
		{
			if ((uint)index >= (uint)_names.Count) throw new ArgumentOutOfRangeException("index");
			return Join(_values[index]);
		}

		public virtual string[]? GetValues(string? name)
		{
			int index = IndexOf(name);
			return index < 0 ? null : ToArray(_values[index]);
		}

		public virtual string[]? GetValues(int index)
		{
			if ((uint)index >= (uint)_names.Count) throw new ArgumentOutOfRangeException("index");
			return ToArray(_values[index]);
		}

		public virtual string? GetKey(int index)
		{
			if ((uint)index >= (uint)_names.Count) throw new ArgumentOutOfRangeException("index");
			return _names[index];
		}

		private static string? Join(List<string>? values)
		{
			if (values == null || values.Count == 0) return null;
			if (values.Count == 1) return values[0];
			return string.Join(",", values.ToArray());
		}

		private static string[]? ToArray(List<string>? values)
		{
			return values == null || values.Count == 0 ? null : values.ToArray();
		}

		public virtual void Remove(string? name)
		{
			CheckWritable();
			int index = IndexOf(name);
			if (index < 0) return;
			_names.RemoveAt(index);
			_values.RemoveAt(index);
		}

		public virtual void Clear()
		{
			CheckWritable();
			_names.Clear();
			_values.Clear();
		}

		/// <summary>Whether there is a name that is not null.</summary>
		public bool HasKeys()
		{
			for (int i = 0; i != _names.Count; ++i)
			{
				if (_names[i] != null) return true;
			}
			return false;
		}

		public string? this[string? name]
		{
			get => Get(name);
			set => Set(name, value);
		}

		public string? this[int index] => Get(index);

		/// <summary>The names, in the order they were added.</summary>
		public virtual string?[] AllKeys => _names.ToArray();

		public void CopyTo(Array dest, int index)
		{
			if (dest == null) throw new ArgumentNullException("dest");
			string?[] values = new string?[_names.Count];
			for (int i = 0; i != values.Length; ++i) values[i] = Get(i);
			// Deviation from .NET: the array must be an array of strings (see Array.Copy)
			Array.Copy(values, 0, dest, index, values.Length);
		}
	}
}
