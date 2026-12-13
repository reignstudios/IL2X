using System.Collections;
using System.Collections.Generic;

namespace System.Linq
{
	/// <summary>A sequence of elements that have a key in common.</summary>
	public interface IGrouping<out TKey, out TElement> : IEnumerable<TElement>
	{
		TKey Key { get; }
	}

	/// <summary>Maps keys to the sequences of the elements that have them.</summary>
	public interface ILookup<TKey, TElement> : IEnumerable<IGrouping<TKey, TElement>>
	{
		int Count { get; }

		/// <summary>The elements with the key; an empty sequence when there are none.</summary>
		IEnumerable<TElement> this[TKey key] { get; }

		bool Contains(TKey key);
	}

	// GroupBy and ToLookup.
	//
	// As in .NET, groups come in the order in which their keys occur first in the source, the elements of a
	// group in the order of the source, and null is a valid key.
	public static partial class Enumerable
	{
		public static IEnumerable<IGrouping<TKey, TSource>> GroupBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector)
		{
			return GroupBy(source, keySelector, (IEqualityComparer<TKey>?)null);
		}

		public static IEnumerable<IGrouping<TKey, TSource>> GroupBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");
			return GroupByIterator(source, keySelector, comparer);
		}

		private static IEnumerable<IGrouping<TKey, TSource>> GroupByIterator<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer)
		{
			Lookup<TKey, TSource> lookup = Lookup<TKey, TSource>.Create(source, keySelector, comparer);
			Grouping<TKey, TSource>? grouping = lookup._lastGrouping;
			if (grouping != null)
			{
				do
				{
					grouping = grouping._next!;
					yield return grouping;
				}
				while (grouping != lookup._lastGrouping);
			}
		}

		public static IEnumerable<IGrouping<TKey, TElement>> GroupBy<TSource, TKey, TElement>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector)
		{
			return GroupBy(source, keySelector, elementSelector, (IEqualityComparer<TKey>?)null);
		}

		public static IEnumerable<IGrouping<TKey, TElement>> GroupBy<TSource, TKey, TElement>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, IEqualityComparer<TKey>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");
			if (elementSelector == null) throw new ArgumentNullException("elementSelector");
			return GroupByIterator(source, keySelector, elementSelector, comparer);
		}

		private static IEnumerable<IGrouping<TKey, TElement>> GroupByIterator<TSource, TKey, TElement>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, IEqualityComparer<TKey>? comparer)
		{
			Lookup<TKey, TElement> lookup = Lookup<TKey, TElement>.Create(source, keySelector, elementSelector, comparer);
			Grouping<TKey, TElement>? grouping = lookup._lastGrouping;
			if (grouping != null)
			{
				do
				{
					grouping = grouping._next!;
					yield return grouping;
				}
				while (grouping != lookup._lastGrouping);
			}
		}

		public static IEnumerable<TResult> GroupBy<TSource, TKey, TResult>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TKey, IEnumerable<TSource>, TResult> resultSelector)
		{
			return GroupBy(source, keySelector, resultSelector, (IEqualityComparer<TKey>?)null);
		}

		/// <summary>Groups the elements and projects every key with its elements.</summary>
		public static IEnumerable<TResult> GroupBy<TSource, TKey, TResult>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TKey, IEnumerable<TSource>, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");
			if (resultSelector == null) throw new ArgumentNullException("resultSelector");
			return GroupByResultIterator(source, keySelector, resultSelector, comparer);
		}

		private static IEnumerable<TResult> GroupByResultIterator<TSource, TKey, TResult>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TKey, IEnumerable<TSource>, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
		{
			Lookup<TKey, TSource> lookup = Lookup<TKey, TSource>.Create(source, keySelector, comparer);
			Grouping<TKey, TSource>? grouping = lookup._lastGrouping;
			if (grouping != null)
			{
				do
				{
					grouping = grouping._next!;
					yield return resultSelector(grouping._key, grouping);
				}
				while (grouping != lookup._lastGrouping);
			}
		}

		public static IEnumerable<TResult> GroupBy<TSource, TKey, TElement, TResult>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, Func<TKey, IEnumerable<TElement>, TResult> resultSelector)
		{
			return GroupBy(source, keySelector, elementSelector, resultSelector, null);
		}

		public static IEnumerable<TResult> GroupBy<TSource, TKey, TElement, TResult>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, Func<TKey, IEnumerable<TElement>, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");
			if (elementSelector == null) throw new ArgumentNullException("elementSelector");
			if (resultSelector == null) throw new ArgumentNullException("resultSelector");
			return GroupByResultIterator(source, keySelector, elementSelector, resultSelector, comparer);
		}

		private static IEnumerable<TResult> GroupByResultIterator<TSource, TKey, TElement, TResult>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, Func<TKey, IEnumerable<TElement>, TResult> resultSelector, IEqualityComparer<TKey>? comparer)
		{
			Lookup<TKey, TElement> lookup = Lookup<TKey, TElement>.Create(source, keySelector, elementSelector, comparer);
			Grouping<TKey, TElement>? grouping = lookup._lastGrouping;
			if (grouping != null)
			{
				do
				{
					grouping = grouping._next!;
					yield return resultSelector(grouping._key, grouping);
				}
				while (grouping != lookup._lastGrouping);
			}
		}

		public static ILookup<TKey, TSource> ToLookup<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector)
		{
			return ToLookup(source, keySelector, (IEqualityComparer<TKey>?)null);
		}

		public static ILookup<TKey, TSource> ToLookup<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");
			return Lookup<TKey, TSource>.Create(source, keySelector, comparer);
		}

		public static ILookup<TKey, TElement> ToLookup<TSource, TKey, TElement>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector)
		{
			return ToLookup(source, keySelector, elementSelector, null);
		}

		public static ILookup<TKey, TElement> ToLookup<TSource, TKey, TElement>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, IEqualityComparer<TKey>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");
			if (elementSelector == null) throw new ArgumentNullException("elementSelector");
			return Lookup<TKey, TElement>.Create(source, keySelector, elementSelector, comparer);
		}
	}

	/// <summary>
	/// The groups of a sequence by key: a hash table of the groups, which are also linked in the order in which
	/// their keys occurred first.
	/// </summary>
	public sealed class Lookup<TKey, TElement> : ILookup<TKey, TElement>
	{
		private readonly IEqualityComparer<TKey> _comparer;
		private Grouping<TKey, TElement>?[] _groupings;
		internal Grouping<TKey, TElement>? _lastGrouping; // its _next is the first group
		private int _count;

		private Lookup(IEqualityComparer<TKey>? comparer)
		{
			_comparer = comparer ?? EqualityComparer<TKey>.Default;
			_groupings = new Grouping<TKey, TElement>?[7];
		}

		internal static Lookup<TKey, TElement> Create<TSource>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, IEqualityComparer<TKey>? comparer)
		{
			Lookup<TKey, TElement> lookup = new Lookup<TKey, TElement>(comparer);
			foreach (TSource item in source) lookup.GetOrCreateGrouping(keySelector(item)).Add(elementSelector(item));
			return lookup;
		}

		internal static Lookup<TKey, TElement> Create(IEnumerable<TElement> source, Func<TElement, TKey> keySelector, IEqualityComparer<TKey>? comparer)
		{
			Lookup<TKey, TElement> lookup = new Lookup<TKey, TElement>(comparer);
			foreach (TElement item in source) lookup.GetOrCreateGrouping(keySelector(item)).Add(item);
			return lookup;
		}

		public int Count => _count;

		public IEnumerable<TElement> this[TKey key]
		{
			get
			{
				Grouping<TKey, TElement>? grouping = GetGrouping(key);
				if (grouping != null) return grouping;
				return Enumerable.Empty<TElement>();
			}
		}

		public bool Contains(TKey key) => GetGrouping(key) != null;

		public IEnumerator<IGrouping<TKey, TElement>> GetEnumerator()
		{
			Grouping<TKey, TElement>? grouping = _lastGrouping;
			if (grouping != null)
			{
				do
				{
					grouping = grouping._next!;
					yield return grouping;
				}
				while (grouping != _lastGrouping);
			}
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		private int InternalGetHashCode(TKey key)
		{
			// null is a key like any other
			return key == null ? 0 : _comparer.GetHashCode(key) & 0x7FFFFFFF;
		}

		private Grouping<TKey, TElement>? GetGrouping(TKey key)
		{
			int hashCode = InternalGetHashCode(key);
			for (Grouping<TKey, TElement>? grouping = _groupings[(int)((uint)hashCode % (uint)_groupings.Length)]; grouping != null; grouping = grouping._hashNext)
			{
				if (grouping._hashCode == hashCode && _comparer.Equals(grouping._key, key)) return grouping;
			}
			return null;
		}

		private Grouping<TKey, TElement> GetOrCreateGrouping(TKey key)
		{
			int hashCode = InternalGetHashCode(key);
			for (Grouping<TKey, TElement>? existing = _groupings[(int)((uint)hashCode % (uint)_groupings.Length)]; existing != null; existing = existing._hashNext)
			{
				if (existing._hashCode == hashCode && _comparer.Equals(existing._key, key)) return existing;
			}

			if (_count == _groupings.Length) Resize();

			int index = (int)((uint)hashCode % (uint)_groupings.Length);
			Grouping<TKey, TElement> grouping = new Grouping<TKey, TElement>(key, hashCode);
			grouping._hashNext = _groupings[index];
			_groupings[index] = grouping;

			if (_lastGrouping == null)
			{
				grouping._next = grouping;
			}
			else
			{
				grouping._next = _lastGrouping._next;
				_lastGrouping._next = grouping;
			}

			_lastGrouping = grouping;
			++_count;
			return grouping;
		}

		private void Resize()
		{
			int newSize = _count * 2 + 1;
			Grouping<TKey, TElement>?[] newGroupings = new Grouping<TKey, TElement>?[newSize];
			Grouping<TKey, TElement> grouping = _lastGrouping!;
			do
			{
				grouping = grouping._next!;
				int index = (int)((uint)grouping._hashCode % (uint)newSize);
				grouping._hashNext = newGroupings[index];
				newGroupings[index] = grouping;
			}
			while (grouping != _lastGrouping);

			_groupings = newGroupings;
		}
	}

	/// <summary>
	/// A group of a lookup. It is a read-only list as well, so its elements can be counted and indexed without
	/// enumerating them.
	/// </summary>
	internal sealed class Grouping<TKey, TElement> : IGrouping<TKey, TElement>, IList<TElement>
	{
		internal readonly TKey _key;
		internal readonly int _hashCode;
		internal TElement[] _elements;
		internal int _count;
		internal Grouping<TKey, TElement>? _hashNext; // the next group in the same bucket
		internal Grouping<TKey, TElement>? _next; // the group that was created after this one

		internal Grouping(TKey key, int hashCode)
		{
			_key = key;
			_hashCode = hashCode;
			_elements = new TElement[1];
		}

		internal void Add(TElement element)
		{
			if (_elements.Length == _count) Array.Resize(ref _elements, _count * 2);
			_elements[_count] = element;
			++_count;
		}

		public TKey Key => _key;

		public int Count => _count;

		public bool IsReadOnly => true;

		public TElement this[int index]
		{
			get
			{
				if ((uint)index >= (uint)_count) throw new ArgumentOutOfRangeException("index");
				return _elements[index];
			}
			set => throw ReadOnly();
		}

		public IEnumerator<TElement> GetEnumerator()
		{
			for (int i = 0; i < _count; ++i) yield return _elements[i];
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

		public bool Contains(TElement item) => Array.IndexOf(_elements, item, 0, _count) >= 0;

		public void CopyTo(TElement[] array, int arrayIndex) => Array.Copy(_elements, 0, array, arrayIndex, _count);

		public int IndexOf(TElement item) => Array.IndexOf(_elements, item, 0, _count);

		void ICollection<TElement>.Add(TElement item) => throw ReadOnly();

		void ICollection<TElement>.Clear() => throw ReadOnly();

		bool ICollection<TElement>.Remove(TElement item) => throw ReadOnly();

		void IList<TElement>.Insert(int index, TElement item) => throw ReadOnly();

		void IList<TElement>.RemoveAt(int index) => throw ReadOnly();

		private static Exception ReadOnly() => new NotSupportedException("Collection is read-only.");
	}
}
