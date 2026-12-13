namespace System.Collections
{
	/// <summary>A key and its value in a non generic dictionary.</summary>
	public struct DictionaryEntry
	{
		private object _key;
		private object? _value;

		public DictionaryEntry(object key, object? value)
		{
			_key = key;
			_value = value;
		}

		public object Key
		{
			get => _key;
			set => _key = value;
		}

		public object? Value
		{
			get => _value;
			set => _value = value;
		}

		public void Deconstruct(out object key, out object? value)
		{
			key = _key;
			value = _value;
		}

		public override string ToString() => "[" + _key?.ToString() + ", " + _value?.ToString() + "]";
	}

	/// <summary>An enumerator of a non generic dictionary: every element is a <see cref="DictionaryEntry"/>.</summary>
	public interface IDictionaryEnumerator : IEnumerator
	{
		object Key { get; }
		object? Value { get; }
		DictionaryEntry Entry { get; }
	}

	/// <summary>A dictionary whose keys and values are passed as objects, so value types are boxed.</summary>
	public interface IDictionary : ICollection
	{
		object? this[object key] { get; set; }

		ICollection Keys { get; }
		ICollection Values { get; }

		bool IsReadOnly { get; }
		bool IsFixedSize { get; }

		bool Contains(object key);
		void Add(object key, object? value);
		void Clear();
		void Remove(object key);
		new IDictionaryEnumerator GetEnumerator();
	}
}
