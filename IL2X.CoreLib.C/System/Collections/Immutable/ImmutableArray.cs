using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace System.Collections.Immutable
{
	/// <summary>
	/// An array that cannot be changed: what looks like a change makes a new array.
	///
	/// The value is one reference to an array; the default value has none (<see cref="IsDefault"/>), and
	/// reading from it fails with a NullReferenceException like in .NET.
	///
	/// Deviations from .NET:
	/// - Of the immutable collections only this one and <see cref="ImmutableDictionary{TKey, TValue}"/> exist.
	/// - The members that work on a part of the type hierarchy (As, CastUp, CastArray, OfType) and the
	///   structural comparisons (IStructuralEquatable, IStructuralComparable) are left out, and so are the
	///   non-generic interfaces (IList, ICollection).
	/// </summary>
	public readonly struct ImmutableArray<T> : IReadOnlyList<T>, IList<T>, IEquatable<ImmutableArray<T>>
	{
		/// <summary>An array without elements; all empty arrays of a type share one.</summary>
		public static readonly ImmutableArray<T> Empty = new ImmutableArray<T>(new T[0]);

		internal readonly T[]? array;

		internal ImmutableArray(T[]? items)
		{
			array = items;
		}

		public T this[int index] => array![index];

		/// <summary>A reference to the element, for reading large values without copying them.</summary>
		public ref readonly T ItemRef(int index) => ref array![index];

		public int Length => array!.Length;

		public bool IsEmpty => array!.Length == 0;

		/// <summary>The value was never given an array (the default of the type).</summary>
		public bool IsDefault => array == null;

		public bool IsDefaultOrEmpty => array == null || array.Length == 0;

		public ReadOnlySpan<T> AsSpan() => new ReadOnlySpan<T>(array);

		public ReadOnlySpan<T> AsSpan(int start, int length) => new ReadOnlySpan<T>(array, start, length);

		public ReadOnlyMemory<T> AsMemory() => new ReadOnlyMemory<T>(array);

		public static implicit operator ReadOnlySpan<T>(ImmutableArray<T> array) => array.AsSpan();

		// ---- searching ----

		public int IndexOf(T item) => IndexOf(item, 0, Length, null);

		public int IndexOf(T item, int startIndex) => IndexOf(item, startIndex, Length - startIndex, null);

		public int IndexOf(T item, int startIndex, int count) => IndexOf(item, startIndex, count, null);

		public int IndexOf(T item, int startIndex, int count, IEqualityComparer<T>? equalityComparer)
		{
			T[] items = array!;
			if (startIndex < 0 || startIndex > items.Length) throw new ArgumentOutOfRangeException("startIndex");
			if (count < 0 || startIndex + count > items.Length) throw new ArgumentOutOfRangeException("count");

			equalityComparer ??= EqualityComparer<T>.Default;
			for (int i = startIndex; i != startIndex + count; ++i)
			{
				if (equalityComparer.Equals(items[i], item)) return i;
			}
			return -1;
		}

		public int LastIndexOf(T item)
		{
			T[] items = array!;
			EqualityComparer<T> comparer = EqualityComparer<T>.Default;
			for (int i = items.Length - 1; i >= 0; --i)
			{
				if (comparer.Equals(items[i], item)) return i;
			}
			return -1;
		}

		public bool Contains(T item) => IndexOf(item) >= 0;

		public bool Contains(T item, IEqualityComparer<T>? equalityComparer) => IndexOf(item, 0, Length, equalityComparer) >= 0;

		// ---- copies with a change ----

		public ImmutableArray<T> Add(T item) => Insert(Length, item);

		public ImmutableArray<T> AddRange(IEnumerable<T> items)
		{
			if (items == null) throw new ArgumentNullException("items");
			T[] own = array!;
			var list = new List<T>(items);
			if (list.Count == 0) return this;

			var result = new T[own.Length + list.Count];
			Array.Copy(own, result, own.Length);
			list.CopyTo(result, own.Length);
			return new ImmutableArray<T>(result);
		}

		public ImmutableArray<T> AddRange(ImmutableArray<T> items) => AddRange(items.array!);

		public ImmutableArray<T> AddRange(params T[] items)
		{
			if (items == null) throw new ArgumentNullException("items");
			T[] own = array!;
			if (items.Length == 0) return this;
			if (own.Length == 0) return new ImmutableArray<T>((T[])items.Clone());

			var result = new T[own.Length + items.Length];
			Array.Copy(own, result, own.Length);
			Array.Copy(items, 0, result, own.Length, items.Length);
			return new ImmutableArray<T>(result);
		}

		public ImmutableArray<T> Insert(int index, T item)
		{
			T[] own = array!;
			if (index < 0 || index > own.Length) throw new ArgumentOutOfRangeException("index");

			var result = new T[own.Length + 1];
			Array.Copy(own, 0, result, 0, index);
			result[index] = item;
			Array.Copy(own, index, result, index + 1, own.Length - index);
			return new ImmutableArray<T>(result);
		}

		public ImmutableArray<T> SetItem(int index, T item)
		{
			T[] own = array!;
			if (index < 0 || index >= own.Length) throw new ArgumentOutOfRangeException("index");

			var result = (T[])own.Clone();
			result[index] = item;
			return new ImmutableArray<T>(result);
		}

		/// <summary>The array without the first element that equals the item; the array itself when there is none.</summary>
		public ImmutableArray<T> Remove(T item)
		{
			int index = IndexOf(item);
			return index < 0 ? this : RemoveAt(index);
		}

		public ImmutableArray<T> RemoveAt(int index) => RemoveRange(index, 1);

		public ImmutableArray<T> RemoveRange(int index, int length)
		{
			T[] own = array!;
			if (index < 0 || index > own.Length) throw new ArgumentOutOfRangeException("index");
			if (length < 0 || index + length > own.Length) throw new ArgumentOutOfRangeException("length");
			if (length == 0) return this;
			if (length == own.Length) return Empty;

			var result = new T[own.Length - length];
			Array.Copy(own, 0, result, 0, index);
			Array.Copy(own, index + length, result, index, own.Length - index - length);
			return new ImmutableArray<T>(result);
		}

		public ImmutableArray<T> RemoveAll(Predicate<T> match)
		{
			if (match == null) throw new ArgumentNullException("match");
			T[] own = array!;
			var kept = new List<T>(own.Length);
			for (int i = 0; i != own.Length; ++i)
			{
				if (!match(own[i])) kept.Add(own[i]);
			}
			if (kept.Count == own.Length) return this;
			return kept.Count == 0 ? Empty : new ImmutableArray<T>(kept.ToArray());
		}

		public ImmutableArray<T> Clear() => Empty;

		/// <summary>The elements from the index on, as an array of their own.</summary>
		public ImmutableArray<T> Slice(int start, int length)
		{
			T[] own = array!;
			if (start < 0 || start > own.Length) throw new ArgumentOutOfRangeException("start");
			if (length < 0 || start + length > own.Length) throw new ArgumentOutOfRangeException("length");
			if (length == own.Length) return this;
			if (length == 0) return Empty;

			var result = new T[length];
			Array.Copy(own, start, result, 0, length);
			return new ImmutableArray<T>(result);
		}

		public ImmutableArray<T> Sort() => Sort(Comparer<T>.Default);

		public ImmutableArray<T> Sort(IComparer<T>? comparer)
		{
			T[] own = array!;
			if (own.Length < 2) return this;

			var result = (T[])own.Clone();
			Array.Sort(result, comparer);
			return new ImmutableArray<T>(result);
		}

		public ImmutableArray<T> Sort(Comparison<T> comparison)
		{
			if (comparison == null) throw new ArgumentNullException("comparison");
			T[] own = array!;
			if (own.Length < 2) return this;

			var result = (T[])own.Clone();
			Array.Sort(result, comparison);
			return new ImmutableArray<T>(result);
		}

		/// <summary>A builder that starts with the elements of the array.</summary>
		public Builder ToBuilder()
		{
			T[] own = array!;
			var builder = new Builder(own.Length);
			builder.AddRange(own);
			return builder;
		}

		public void CopyTo(T[] destination) => Array.Copy(array!, destination, array!.Length);

		public void CopyTo(T[] destination, int destinationIndex) => Array.Copy(array!, 0, destination, destinationIndex, array!.Length);

		public void CopyTo(int sourceIndex, T[] destination, int destinationIndex, int length) => Array.Copy(array!, sourceIndex, destination, destinationIndex, length);

		public void CopyTo(Span<T> destination) => AsSpan().CopyTo(destination);

		// ---- comparing: two values are equal when they are the same array ----

		public bool Equals(ImmutableArray<T> other) => array == other.array;

		public override bool Equals([NotNullWhen(true)] object? obj) => obj is ImmutableArray<T> other && array == other.array;

		public override int GetHashCode() => array == null ? 0 : array.GetHashCode();

		public static bool operator ==(ImmutableArray<T> left, ImmutableArray<T> right) => left.array == right.array;

		public static bool operator !=(ImmutableArray<T> left, ImmutableArray<T> right) => left.array != right.array;

		public static bool operator ==(ImmutableArray<T>? left, ImmutableArray<T>? right) => left.GetValueOrDefault().array == right.GetValueOrDefault().array;

		public static bool operator !=(ImmutableArray<T>? left, ImmutableArray<T>? right) => left.GetValueOrDefault().array != right.GetValueOrDefault().array;

		// ---- enumeration ----

		public Enumerator GetEnumerator() => new Enumerator(array!);

		IEnumerator<T> IEnumerable<T>.GetEnumerator() => ((IEnumerable<T>)Checked()).GetEnumerator();

		IEnumerator IEnumerable.GetEnumerator() => Checked().GetEnumerator();

		/// <summary>The array, for the interfaces: they report a value without one in words.</summary>
		private T[] Checked()
		{
			return array ?? throw new InvalidOperationException("This operation cannot be performed on a default instance of ImmutableArray<T>.  Consider initializing the array, or checking the ImmutableArray<T>.IsDefault property.");
		}

		/// <summary>Goes over the elements of an array without checks beyond the bounds of the array.</summary>
		public struct Enumerator
		{
			private readonly T[] _array;
			private int _index;

			internal Enumerator(T[] array)
			{
				_array = array;
				_index = -1;
			}

			public T Current => _array[_index];

			public bool MoveNext() => ++_index < _array.Length;
		}

		// ---- the interfaces of collections that can change: the changes are not supported ----

		int IReadOnlyCollection<T>.Count => Checked().Length;

		int ICollection<T>.Count => Checked().Length;

		bool ICollection<T>.IsReadOnly => true;

		T IReadOnlyList<T>.this[int index] => Checked()[index];

		T IList<T>.this[int index]
		{
			get => Checked()[index];
			set => throw new NotSupportedException();
		}

		void ICollection<T>.Add(T item) => throw new NotSupportedException();

		void ICollection<T>.Clear() => throw new NotSupportedException();

		bool ICollection<T>.Remove(T item) => throw new NotSupportedException();

		void IList<T>.Insert(int index, T item) => throw new NotSupportedException();

		void IList<T>.RemoveAt(int index) => throw new NotSupportedException();

		/// <summary>
		/// Collects elements for an immutable array in an array that can grow, without a copy for every
		/// element.
		/// </summary>
		public sealed class Builder : IList<T>, IReadOnlyList<T>
		{
			private T[] _elements;
			private int _count;

			internal Builder(int capacity)
			{
				if (capacity < 0) throw new ArgumentOutOfRangeException("capacity");
				_elements = new T[capacity];
			}

			internal Builder() : this(8)
			{
			}

			/// <summary>How many elements the builder has room for.</summary>
			public int Capacity
			{
				get => _elements.Length;
				set
				{
					if (value < _count) throw new ArgumentException("Capacity was less than the current Count of elements.", "value");
					if (value != _elements.Length) Array.Resize(ref _elements, value);
				}
			}

			/// <summary>How many elements the builder has; setting it removes elements from the end, or adds default ones.</summary>
			public int Count
			{
				get => _count;
				set
				{
					if (value < 0) throw new ArgumentOutOfRangeException("value");
					if (value < _count) Array.Clear(_elements, value, _count - value);
					else if (value > _count) EnsureCapacity(value);
					_count = value;
				}
			}

			bool ICollection<T>.IsReadOnly => false;

			public T this[int index]
			{
				get
				{
					if ((uint)index >= (uint)_count) throw new IndexOutOfRangeException();
					return _elements[index];
				}
				set
				{
					if ((uint)index >= (uint)_count) throw new IndexOutOfRangeException();
					_elements[index] = value;
				}
			}

			public ref readonly T ItemRef(int index)
			{
				if ((uint)index >= (uint)_count) throw new IndexOutOfRangeException();
				return ref _elements[index];
			}

			private void EnsureCapacity(int capacity)
			{
				if (_elements.Length >= capacity) return;
				int larger = Math.Max(_elements.Length * 2, capacity);
				Array.Resize(ref _elements, larger);
			}

			public void Add(T item)
			{
				EnsureCapacity(_count + 1);
				_elements[_count++] = item;
			}

			public void AddRange(IEnumerable<T> items)
			{
				if (items == null) throw new ArgumentNullException("items");
				foreach (T item in items) Add(item);
			}

			public void AddRange(params T[] items)
			{
				if (items == null) throw new ArgumentNullException("items");
				AddRange(items, items.Length);
			}

			/// <summary>Adds the first elements of the array.</summary>
			public void AddRange(T[] items, int length)
			{
				if (items == null) throw new ArgumentNullException("items");
				if (length < 0 || length > items.Length) throw new ArgumentOutOfRangeException("length");
				EnsureCapacity(_count + length);
				Array.Copy(items, 0, _elements, _count, length);
				_count += length;
			}

			public void AddRange(ImmutableArray<T> items) => AddRange(items.array!, items.Length);

			public void AddRange(ImmutableArray<T> items, int length) => AddRange(items.array!, length);

			public void AddRange(ReadOnlySpan<T> items)
			{
				EnsureCapacity(_count + items.Length);
				items.CopyTo(new Span<T>(_elements, _count, items.Length));
				_count += items.Length;
			}

			public void AddRange(Builder items)
			{
				if (items == null) throw new ArgumentNullException("items");
				AddRange(items._elements, items._count);
			}

			public void Insert(int index, T item)
			{
				if (index < 0 || index > _count) throw new ArgumentOutOfRangeException("index");
				EnsureCapacity(_count + 1);
				if (index < _count) Array.Copy(_elements, index, _elements, index + 1, _count - index);
				_elements[index] = item;
				++_count;
			}

			public void RemoveAt(int index)
			{
				if (index < 0 || index >= _count) throw new ArgumentOutOfRangeException("index");
				--_count;
				if (index < _count) Array.Copy(_elements, index + 1, _elements, index, _count - index);
				_elements[_count] = default!;
			}

			public bool Remove(T element)
			{
				int index = IndexOf(element);
				if (index >= 0) RemoveAt(index);
				return index >= 0;
			}

			public void Clear()
			{
				Count = 0;
			}

			public int IndexOf(T item)
			{
				EqualityComparer<T> comparer = EqualityComparer<T>.Default;
				for (int i = 0; i != _count; ++i)
				{
					if (comparer.Equals(_elements[i], item)) return i;
				}
				return -1;
			}

			public bool Contains(T item) => IndexOf(item) >= 0;

			public T[] ToArray()
			{
				var result = new T[_count];
				Array.Copy(_elements, result, _count);
				return result;
			}

			public void CopyTo(T[] array, int index)
			{
				Array.Copy(_elements, 0, array, index, _count);
			}

			public void Reverse()
			{
				Array.Reverse(_elements, 0, _count);
			}

			public void Sort()
			{
				if (_count > 1) Array.Sort(_elements, 0, _count, Comparer<T>.Default);
			}

			public void Sort(IComparer<T>? comparer)
			{
				if (_count > 1) Array.Sort(_elements, 0, _count, comparer);
			}

			public void Sort(Comparison<T> comparison)
			{
				if (comparison == null) throw new ArgumentNullException("comparison");
				if (_count > 1) Array.Sort(_elements, 0, _count, Comparer<T>.Create(comparison));
			}

			public void Sort(int index, int count, IComparer<T>? comparer)
			{
				if (index < 0) throw new ArgumentOutOfRangeException("index");
				if (count < 0 || index + count > _count) throw new ArgumentOutOfRangeException("count");
				if (count > 1) Array.Sort(_elements, index, count, comparer);
			}

			/// <summary>An immutable array of the elements; the builder keeps its own.</summary>
			public ImmutableArray<T> ToImmutable()
			{
				return _count == 0 ? Empty : new ImmutableArray<T>(ToArray());
			}

			/// <summary>
			/// Hands the array of the builder over as it is, which needs it to be full (Count equal to
			/// Capacity); the builder is empty afterwards.
			/// </summary>
			public ImmutableArray<T> MoveToImmutable()
			{
				if (_elements.Length != _count) throw new InvalidOperationException("MoveToImmutable can only be performed when Count equals Capacity.");
				return DrainToImmutable();
			}

			/// <summary>An immutable array of the elements, without a copy when the builder is full; the builder is empty afterwards.</summary>
			public ImmutableArray<T> DrainToImmutable()
			{
				T[] result = _elements;
				if (result.Length != _count) result = ToArray();
				_elements = new T[0];
				_count = 0;
				return result.Length == 0 ? Empty : new ImmutableArray<T>(result);
			}

			public IEnumerator<T> GetEnumerator()
			{
				for (int i = 0; i < _count; ++i) yield return _elements[i];
			}

			IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
		}
	}

	/// <summary>Makes immutable arrays.</summary>
	public static class ImmutableArray
	{
		public static ImmutableArray<T> Create<T>() => ImmutableArray<T>.Empty;

		public static ImmutableArray<T> Create<T>(T item) => new ImmutableArray<T>(new[] { item });

		public static ImmutableArray<T> Create<T>(T item1, T item2) => new ImmutableArray<T>(new[] { item1, item2 });

		public static ImmutableArray<T> Create<T>(T item1, T item2, T item3) => new ImmutableArray<T>(new[] { item1, item2, item3 });

		public static ImmutableArray<T> Create<T>(T item1, T item2, T item3, T item4) => new ImmutableArray<T>(new[] { item1, item2, item3, item4 });

		/// <summary>An immutable array with a copy of the elements; an empty one for null.</summary>
		public static ImmutableArray<T> Create<T>(params T[]? items)
		{
			return items == null || items.Length == 0 ? ImmutableArray<T>.Empty : new ImmutableArray<T>((T[])items.Clone());
		}

		public static ImmutableArray<T> Create<T>(ReadOnlySpan<T> items)
		{
			return items.Length == 0 ? ImmutableArray<T>.Empty : new ImmutableArray<T>(items.ToArray());
		}

		public static ImmutableArray<T> Create<T>(Span<T> items) => Create((ReadOnlySpan<T>)items);

		public static ImmutableArray<T> Create<T>(T[] items, int start, int length)
		{
			if (items == null) throw new ArgumentNullException("items");
			if (start < 0 || start > items.Length) throw new ArgumentOutOfRangeException("start");
			if (length < 0 || start + length > items.Length) throw new ArgumentOutOfRangeException("length");
			if (length == 0) return ImmutableArray<T>.Empty;

			var result = new T[length];
			Array.Copy(items, start, result, 0, length);
			return new ImmutableArray<T>(result);
		}

		public static ImmutableArray<T> Create<T>(ImmutableArray<T> items, int start, int length) => items.Slice(start, length);

		public static ImmutableArray<T> CreateRange<T>(IEnumerable<T> items)
		{
			if (items == null) throw new ArgumentNullException("items");
			if (items is ImmutableArray<T> immutable) return immutable;

			var list = new List<T>(items);
			return list.Count == 0 ? ImmutableArray<T>.Empty : new ImmutableArray<T>(list.ToArray());
		}

		public static ImmutableArray<T>.Builder CreateBuilder<T>() => new ImmutableArray<T>.Builder();

		public static ImmutableArray<T>.Builder CreateBuilder<T>(int initialCapacity) => new ImmutableArray<T>.Builder(initialCapacity);

		public static ImmutableArray<TSource> ToImmutableArray<TSource>(this IEnumerable<TSource> items) => CreateRange(items);

		public static ImmutableArray<TSource> ToImmutableArray<TSource>(this ImmutableArray<TSource>.Builder builder)
		{
			if (builder == null) throw new ArgumentNullException("builder");
			return builder.ToImmutable();
		}

		public static ImmutableArray<T> ToImmutableArray<T>(this ReadOnlySpan<T> items) => Create(items);

		public static ImmutableArray<T> ToImmutableArray<T>(this Span<T> items) => Create((ReadOnlySpan<T>)items);

		/// <summary>Where the value is in an array that is sorted; the complement of where it would go when it is not there.</summary>
		public static int BinarySearch<T>(this ImmutableArray<T> array, T value) => Array.BinarySearch(array.array!, value);

		public static int BinarySearch<T>(this ImmutableArray<T> array, T value, IComparer<T>? comparer) => Array.BinarySearch(array.array!, value, comparer);
	}
}

namespace System.Runtime.InteropServices
{
	/// <summary>Turns arrays into immutable arrays and back without a copy; the caller promises not to change the array.</summary>
	public static class ImmutableCollectionsMarshal
	{
		public static System.Collections.Immutable.ImmutableArray<T> AsImmutableArray<T>(T[]? array) => new System.Collections.Immutable.ImmutableArray<T>(array);

		public static T[]? AsArray<T>(System.Collections.Immutable.ImmutableArray<T> array) => array.array;
	}
}
