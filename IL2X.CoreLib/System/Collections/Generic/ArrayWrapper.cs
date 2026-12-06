namespace System.Collections.Generic
{
	/// <summary>
	/// Presents an array as a list of fixed size. In .NET arrays implement IList&lt;T&gt; themselves; here they do
	/// not yet, so the core library wraps them where it needs one (Array.AsReadOnly, ReadOnlyCollection&lt;T&gt;).
	/// </summary>
	internal sealed class ArrayWrapper<T> : IList<T>, IReadOnlyList<T>
	{
		private readonly T[] _array;

		internal ArrayWrapper(T[] array)
		{
			_array = array;
		}

		public int Count => _array.Length;

		public bool IsReadOnly => false;

		public T this[int index]
		{
			get
			{
				if ((uint)index >= (uint)_array.Length) throw new ArgumentOutOfRangeException("index");
				return _array[index];
			}
			set
			{
				if ((uint)index >= (uint)_array.Length) throw new ArgumentOutOfRangeException("index");
				_array[index] = value;
			}
		}

		public bool Contains(T item) => Array.IndexOf(_array, item) >= 0;

		public int IndexOf(T item) => Array.IndexOf(_array, item);

		public void CopyTo(T[] array, int arrayIndex) => Array.Copy(_array, 0, array, arrayIndex, _array.Length);

		public void Add(T item) => throw new NotSupportedException("Collection was of a fixed size.");

		public void Clear() => throw new NotSupportedException("Collection was of a fixed size.");

		public void Insert(int index, T item) => throw new NotSupportedException("Collection was of a fixed size.");

		public bool Remove(T item) => throw new NotSupportedException("Collection was of a fixed size.");

		public void RemoveAt(int index) => throw new NotSupportedException("Collection was of a fixed size.");

		public IEnumerator<T> GetEnumerator() => new Enumerator(_array);

		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(_array);

		private sealed class Enumerator : IEnumerator<T>
		{
			private readonly T[] _array;
			private int _index = -1;

			internal Enumerator(T[] array)
			{
				_array = array;
			}

			public bool MoveNext()
			{
				if (_index + 1 >= _array.Length)
				{
					_index = _array.Length;
					return false;
				}
				++_index;
				return true;
			}

			public T Current => (uint)_index < (uint)_array.Length ? _array[_index] : default!;

			object? IEnumerator.Current => Current;

			public void Reset() => _index = -1;

			public void Dispose()
			{
			}
		}
	}
}
