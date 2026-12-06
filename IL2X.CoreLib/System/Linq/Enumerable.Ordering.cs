using System.Collections;
using System.Collections.Generic;

namespace System.Linq
{
	/// <summary>A sequence that is sorted by one or more keys and can get further ones (ThenBy).</summary>
	public interface IOrderedEnumerable<out TElement> : IEnumerable<TElement>
	{
		/// <summary>
		/// A sequence sorted like this one, and by a further key where this order sees no difference.
		///
		/// Deviation from .NET: the compiler cannot dispatch generic interface methods yet, so this method cannot
		/// be called through the interface. ThenBy and ThenByDescending do not need it for the sequences that
		/// OrderBy and its relatives return; for other implementations they throw NotSupportedException.
		/// </summary>
		IOrderedEnumerable<TElement> CreateOrderedEnumerable<TKey>(Func<TElement, TKey> keySelector, IComparer<TKey>? comparer, bool descending);
	}

	// OrderBy, OrderByDescending, ThenBy and ThenByDescending.
	//
	// The sort is stable, as in .NET: the keys of all elements are computed once, then an array of indexes is
	// sorted by a comparison that falls back to the index when all keys are equal.
	public static partial class Enumerable
	{
		public static IOrderedEnumerable<TSource> OrderBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector)
		{
			return new OrderedEnumerable<TSource, TKey>(source, keySelector, null, false, null);
		}

		public static IOrderedEnumerable<TSource> OrderBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer)
		{
			return new OrderedEnumerable<TSource, TKey>(source, keySelector, comparer, false, null);
		}

		public static IOrderedEnumerable<TSource> OrderByDescending<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector)
		{
			return new OrderedEnumerable<TSource, TKey>(source, keySelector, null, true, null);
		}

		public static IOrderedEnumerable<TSource> OrderByDescending<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer)
		{
			return new OrderedEnumerable<TSource, TKey>(source, keySelector, comparer, true, null);
		}

		/// <summary>The elements in their default order.</summary>
		public static IOrderedEnumerable<T> Order<T>(this IEnumerable<T> source) => OrderBy(source, IdentityFunction<T>.Instance);

		public static IOrderedEnumerable<T> Order<T>(this IEnumerable<T> source, IComparer<T>? comparer) => OrderBy(source, IdentityFunction<T>.Instance, comparer);

		public static IOrderedEnumerable<T> OrderDescending<T>(this IEnumerable<T> source) => OrderByDescending(source, IdentityFunction<T>.Instance);

		public static IOrderedEnumerable<T> OrderDescending<T>(this IEnumerable<T> source, IComparer<T>? comparer) => OrderByDescending(source, IdentityFunction<T>.Instance, comparer);

		public static IOrderedEnumerable<TSource> ThenBy<TSource, TKey>(this IOrderedEnumerable<TSource> source, Func<TSource, TKey> keySelector)
		{
			return Ordered(source).CreateOrdered(keySelector, null, false);
		}

		public static IOrderedEnumerable<TSource> ThenBy<TSource, TKey>(this IOrderedEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer)
		{
			return Ordered(source).CreateOrdered(keySelector, comparer, false);
		}

		public static IOrderedEnumerable<TSource> ThenByDescending<TSource, TKey>(this IOrderedEnumerable<TSource> source, Func<TSource, TKey> keySelector)
		{
			return Ordered(source).CreateOrdered(keySelector, null, true);
		}

		public static IOrderedEnumerable<TSource> ThenByDescending<TSource, TKey>(this IOrderedEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer)
		{
			return Ordered(source).CreateOrdered(keySelector, comparer, true);
		}

		private static OrderedEnumerable<TSource> Ordered<TSource>(IOrderedEnumerable<TSource> source)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (source is OrderedEnumerable<TSource> ordered) return ordered;

			// see IOrderedEnumerable.CreateOrderedEnumerable
			throw new NotSupportedException("Only sequences returned by OrderBy, OrderByDescending, ThenBy and ThenByDescending can be ordered further.");
		}
	}

	/// <summary>The function that returns its argument, one delegate per type.</summary>
	internal static class IdentityFunction<T>
	{
		internal static readonly Func<T, T> Instance = Identity;

		private static T Identity(T value) => value;
	}

	/// <summary>A sorted sequence: the part that does not depend on the type of the key.</summary>
	internal abstract class OrderedEnumerable<TElement> : IOrderedEnumerable<TElement>
	{
		internal readonly IEnumerable<TElement> _source;

		protected OrderedEnumerable(IEnumerable<TElement> source)
		{
			_source = source;
		}

		/// <summary>The sorter of this order and all orders before it, followed by the given one.</summary>
		internal abstract EnumerableSorter<TElement> GetEnumerableSorter(EnumerableSorter<TElement>? next);

		internal OrderedEnumerable<TElement> CreateOrdered<TKey>(Func<TElement, TKey> keySelector, IComparer<TKey>? comparer, bool descending)
		{
			return new OrderedEnumerable<TElement, TKey>(_source, keySelector, comparer, descending, this);
		}

		IOrderedEnumerable<TElement> IOrderedEnumerable<TElement>.CreateOrderedEnumerable<TKey>(Func<TElement, TKey> keySelector, IComparer<TKey>? comparer, bool descending)
		{
			return CreateOrdered(keySelector, comparer, descending);
		}

		public IEnumerator<TElement> GetEnumerator()
		{
			TElement[] buffer = EnumerableHelpers.ToArray(_source, out int count);
			if (count > 0)
			{
				int[] map = GetEnumerableSorter(null).Sort(buffer, count);
				for (int i = 0; i < count; ++i) yield return buffer[map[i]];
			}
		}

		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	/// <summary>A sequence sorted by a key, after the orders of its parent.</summary>
	internal sealed class OrderedEnumerable<TElement, TKey> : OrderedEnumerable<TElement>
	{
		private readonly OrderedEnumerable<TElement>? _parent;
		private readonly Func<TElement, TKey> _keySelector;
		private readonly IComparer<TKey>? _comparer;
		private readonly bool _descending;

		internal OrderedEnumerable(IEnumerable<TElement> source, Func<TElement, TKey> keySelector, IComparer<TKey>? comparer, bool descending, OrderedEnumerable<TElement>? parent) : base(source)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");

			_parent = parent;
			_keySelector = keySelector;
			_comparer = comparer;
			_descending = descending;
		}

		internal override EnumerableSorter<TElement> GetEnumerableSorter(EnumerableSorter<TElement>? next)
		{
			EnumerableSorter<TElement> sorter = new EnumerableSorter<TElement, TKey>(_keySelector, _comparer, _descending, next);
			return _parent == null ? sorter : _parent.GetEnumerableSorter(sorter);
		}
	}

	/// <summary>Sorts the indexes of elements by their keys.</summary>
	internal abstract class EnumerableSorter<TElement>
	{
		/// <summary>Computes the keys of the elements, for this sorter and the ones after it.</summary>
		internal abstract void ComputeKeys(TElement[] elements, int count);

		/// <summary>The order of two elements by their indexes; never 0 for different indexes.</summary>
		internal abstract int CompareAnyKeys(int index1, int index2);

		/// <summary>The indexes of the elements in sorted order.</summary>
		internal int[] Sort(TElement[] elements, int count)
		{
			ComputeKeys(elements, count);

			int[] map = new int[count];
			for (int i = 0; i < count; ++i) map[i] = i;

			ArraySortHelper<int>.Sort(new Span<int>(map, 0, count), new Comparison<int>(CompareAnyKeys));
			return map;
		}
	}

	internal sealed class EnumerableSorter<TElement, TKey> : EnumerableSorter<TElement>
	{
		private readonly Func<TElement, TKey> _keySelector;
		private readonly IComparer<TKey>? _comparer; // null: the default order
		private readonly bool _descending;
		private readonly EnumerableSorter<TElement>? _next;
		private TKey[]? _keys;

		internal EnumerableSorter(Func<TElement, TKey> keySelector, IComparer<TKey>? comparer, bool descending, EnumerableSorter<TElement>? next)
		{
			_keySelector = keySelector;
			_comparer = comparer;
			_descending = descending;
			_next = next;
		}

		internal override void ComputeKeys(TElement[] elements, int count)
		{
			TKey[] keys = new TKey[count];
			for (int i = 0; i < count; ++i) keys[i] = _keySelector(elements[i]);
			_keys = keys;

			_next?.ComputeKeys(elements, count);
		}

		internal override int CompareAnyKeys(int index1, int index2)
		{
			TKey[] keys = _keys!;
			int c = _comparer == null ? ComparerHelpers.DefaultCompare(keys[index1], keys[index2]) : _comparer.Compare(keys[index1], keys[index2]);
			if (c == 0)
			{
				// equal keys: the next key decides, and after the last one the position in the source (stable)
				if (_next == null) return index1 - index2;
				return _next.CompareAnyKeys(index1, index2);
			}

			// not -c: that would be wrong for int.MinValue
			return (_descending != (c > 0)) ? 1 : -1;
		}
	}
}
