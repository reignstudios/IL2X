using System.Collections;
using System.Collections.Generic;

namespace System.Linq
{
	/// <summary>
	/// The LINQ operators on sequences (this file: creation, projection, filtering, partitioning, set operations,
	/// element access, quantifiers and conversions; the other parts of the class are in the files next to it).
	///
	/// The operators behave like those of .NET: arguments are checked when the operator is called, the source is
	/// only enumerated when the result is, elements come in the same order and the same exceptions are thrown.
	///
	/// Deviations from .NET:
	///  - Arrays are not sequences in IL2X yet (see System.Array), so they cannot be passed to the operators.
	///  - The operators are plain iterators. .NET has special cases for arrays and lists that are faster and
	///    sometimes skip calls of selectors whose result is not needed (Count after Select, for example).
	///  - The overloads for Nullable&lt;T&gt; and decimal of Sum, Min, Max and Average do not exist, nor do the newer
	///    operators that are not listed here (Chunk, DistinctBy, MinBy, Index, ...).
	///  - Sum throws OverflowException like in .NET, but checks for the overflow itself.
	/// </summary>
	public static partial class Enumerable
	{
		// ---- creation ----

		public static IEnumerable<TResult> Empty<TResult>() => EmptyEnumerable<TResult>.Instance;

		public static IEnumerable<int> Range(int start, int count)
		{
			long max = (long)start + count - 1;
			if (count < 0 || max > int.MaxValue) throw new ArgumentOutOfRangeException("count");
			if (count == 0) return Empty<int>();
			return RangeIterator(start, count);
		}

		private static IEnumerable<int> RangeIterator(int start, int count)
		{
			for (int i = 0; i < count; ++i) yield return start + i;
		}

		public static IEnumerable<TResult> Repeat<TResult>(TResult element, int count)
		{
			if (count < 0) throw new ArgumentOutOfRangeException("count");
			if (count == 0) return Empty<TResult>();
			return RepeatIterator(element, count);
		}

		private static IEnumerable<TResult> RepeatIterator<TResult>(TResult element, int count)
		{
			for (int i = 0; i < count; ++i) yield return element;
		}

		public static IEnumerable<TSource> AsEnumerable<TSource>(this IEnumerable<TSource> source) => source;

		// ---- projection ----

		public static IEnumerable<TResult> Select<TSource, TResult>(this IEnumerable<TSource> source, Func<TSource, TResult> selector)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (selector == null) throw new ArgumentNullException("selector");
			return SelectIterator(source, selector);
		}

		private static IEnumerable<TResult> SelectIterator<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, TResult> selector)
		{
			foreach (TSource element in source) yield return selector(element);
		}

		/// <summary>Projects every element together with its index.</summary>
		public static IEnumerable<TResult> Select<TSource, TResult>(this IEnumerable<TSource> source, Func<TSource, int, TResult> selector)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (selector == null) throw new ArgumentNullException("selector");
			return SelectIterator(source, selector);
		}

		private static IEnumerable<TResult> SelectIterator<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, int, TResult> selector)
		{
			int index = -1;
			foreach (TSource element in source)
			{
				++index;
				yield return selector(element, index);
			}
		}

		public static IEnumerable<TResult> SelectMany<TSource, TResult>(this IEnumerable<TSource> source, Func<TSource, IEnumerable<TResult>> selector)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (selector == null) throw new ArgumentNullException("selector");
			return SelectManyIterator(source, selector);
		}

		private static IEnumerable<TResult> SelectManyIterator<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, IEnumerable<TResult>> selector)
		{
			foreach (TSource element in source)
			{
				foreach (TResult subElement in selector(element)) yield return subElement;
			}
		}

		public static IEnumerable<TResult> SelectMany<TSource, TResult>(this IEnumerable<TSource> source, Func<TSource, int, IEnumerable<TResult>> selector)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (selector == null) throw new ArgumentNullException("selector");
			return SelectManyIterator(source, selector);
		}

		private static IEnumerable<TResult> SelectManyIterator<TSource, TResult>(IEnumerable<TSource> source, Func<TSource, int, IEnumerable<TResult>> selector)
		{
			int index = -1;
			foreach (TSource element in source)
			{
				++index;
				foreach (TResult subElement in selector(element, index)) yield return subElement;
			}
		}

		public static IEnumerable<TResult> SelectMany<TSource, TCollection, TResult>(this IEnumerable<TSource> source, Func<TSource, IEnumerable<TCollection>> collectionSelector, Func<TSource, TCollection, TResult> resultSelector)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (collectionSelector == null) throw new ArgumentNullException("collectionSelector");
			if (resultSelector == null) throw new ArgumentNullException("resultSelector");
			return SelectManyIterator(source, collectionSelector, resultSelector);
		}

		private static IEnumerable<TResult> SelectManyIterator<TSource, TCollection, TResult>(IEnumerable<TSource> source, Func<TSource, IEnumerable<TCollection>> collectionSelector, Func<TSource, TCollection, TResult> resultSelector)
		{
			foreach (TSource element in source)
			{
				foreach (TCollection subElement in collectionSelector(element)) yield return resultSelector(element, subElement);
			}
		}

		public static IEnumerable<TResult> SelectMany<TSource, TCollection, TResult>(this IEnumerable<TSource> source, Func<TSource, int, IEnumerable<TCollection>> collectionSelector, Func<TSource, TCollection, TResult> resultSelector)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (collectionSelector == null) throw new ArgumentNullException("collectionSelector");
			if (resultSelector == null) throw new ArgumentNullException("resultSelector");
			return SelectManyIterator(source, collectionSelector, resultSelector);
		}

		private static IEnumerable<TResult> SelectManyIterator<TSource, TCollection, TResult>(IEnumerable<TSource> source, Func<TSource, int, IEnumerable<TCollection>> collectionSelector, Func<TSource, TCollection, TResult> resultSelector)
		{
			int index = -1;
			foreach (TSource element in source)
			{
				++index;
				foreach (TCollection subElement in collectionSelector(element, index)) yield return resultSelector(element, subElement);
			}
		}

		/// <summary>Pairs the elements of two sequences up to the end of the shorter one.</summary>
		public static IEnumerable<TResult> Zip<TFirst, TSecond, TResult>(this IEnumerable<TFirst> first, IEnumerable<TSecond> second, Func<TFirst, TSecond, TResult> resultSelector)
		{
			if (first == null) throw new ArgumentNullException("first");
			if (second == null) throw new ArgumentNullException("second");
			if (resultSelector == null) throw new ArgumentNullException("resultSelector");
			return ZipIterator(first, second, resultSelector);
		}

		private static IEnumerable<TResult> ZipIterator<TFirst, TSecond, TResult>(IEnumerable<TFirst> first, IEnumerable<TSecond> second, Func<TFirst, TSecond, TResult> resultSelector)
		{
			using (IEnumerator<TFirst> e1 = first.GetEnumerator())
			using (IEnumerator<TSecond> e2 = second.GetEnumerator())
			{
				while (e1.MoveNext() && e2.MoveNext()) yield return resultSelector(e1.Current, e2.Current);
			}
		}

		public static IEnumerable<(TFirst First, TSecond Second)> Zip<TFirst, TSecond>(this IEnumerable<TFirst> first, IEnumerable<TSecond> second)
		{
			if (first == null) throw new ArgumentNullException("first");
			if (second == null) throw new ArgumentNullException("second");
			return ZipIterator(first, second);
		}

		private static IEnumerable<(TFirst First, TSecond Second)> ZipIterator<TFirst, TSecond>(IEnumerable<TFirst> first, IEnumerable<TSecond> second)
		{
			using (IEnumerator<TFirst> e1 = first.GetEnumerator())
			using (IEnumerator<TSecond> e2 = second.GetEnumerator())
			{
				while (e1.MoveNext() && e2.MoveNext()) yield return (e1.Current, e2.Current);
			}
		}

		/// <summary>The elements as TResult. Deviation from .NET: a value type element must be exactly a TResult (no variance).</summary>
		public static IEnumerable<TResult> Cast<TResult>(this IEnumerable source)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (source is IEnumerable<TResult> typedSource) return typedSource;
			return CastIterator<TResult>(source);
		}

		private static IEnumerable<TResult> CastIterator<TResult>(IEnumerable source)
		{
			foreach (object? element in source) yield return (TResult)element!;
		}

		/// <summary>The elements that are a TResult.</summary>
		public static IEnumerable<TResult> OfType<TResult>(this IEnumerable source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return OfTypeIterator<TResult>(source);
		}

		private static IEnumerable<TResult> OfTypeIterator<TResult>(IEnumerable source)
		{
			foreach (object? element in source)
			{
				if (element is TResult result) yield return result;
			}
		}

		// ---- filtering and partitioning ----

		public static IEnumerable<TSource> Where<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");
			return WhereIterator(source, predicate);
		}

		private static IEnumerable<TSource> WhereIterator<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			foreach (TSource element in source)
			{
				if (predicate(element)) yield return element;
			}
		}

		/// <summary>Filters with a predicate that also gets the index of the element.</summary>
		public static IEnumerable<TSource> Where<TSource>(this IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");
			return WhereIterator(source, predicate);
		}

		private static IEnumerable<TSource> WhereIterator<TSource>(IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
		{
			int index = -1;
			foreach (TSource element in source)
			{
				++index;
				if (predicate(element, index)) yield return element;
			}
		}

		public static IEnumerable<TSource> Take<TSource>(this IEnumerable<TSource> source, int count)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (count <= 0) return Empty<TSource>();
			return TakeIterator(source, count);
		}

		private static IEnumerable<TSource> TakeIterator<TSource>(IEnumerable<TSource> source, int count)
		{
			foreach (TSource element in source)
			{
				yield return element;
				if (--count == 0) break;
			}
		}

		public static IEnumerable<TSource> Skip<TSource>(this IEnumerable<TSource> source, int count)
		{
			if (source == null) throw new ArgumentNullException("source");
			return SkipIterator(source, count);
		}

		private static IEnumerable<TSource> SkipIterator<TSource>(IEnumerable<TSource> source, int count)
		{
			using (IEnumerator<TSource> enumerator = source.GetEnumerator())
			{
				while (count > 0 && enumerator.MoveNext()) --count;

				if (count <= 0)
				{
					while (enumerator.MoveNext()) yield return enumerator.Current;
				}
			}
		}

		/// <summary>The last count elements.</summary>
		public static IEnumerable<TSource> TakeLast<TSource>(this IEnumerable<TSource> source, int count)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (count <= 0) return Empty<TSource>();
			return TakeLastIterator(source, count);
		}

		private static IEnumerable<TSource> TakeLastIterator<TSource>(IEnumerable<TSource> source, int count)
		{
			Queue<TSource> queue = new Queue<TSource>();
			foreach (TSource element in source)
			{
				if (queue.Count == count) queue.Dequeue();
				queue.Enqueue(element);
			}

			while (queue.Count > 0) yield return queue.Dequeue();
		}

		/// <summary>All but the last count elements.</summary>
		public static IEnumerable<TSource> SkipLast<TSource>(this IEnumerable<TSource> source, int count)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (count <= 0) return SkipIterator(source, 0);
			return SkipLastIterator(source, count);
		}

		private static IEnumerable<TSource> SkipLastIterator<TSource>(IEnumerable<TSource> source, int count)
		{
			Queue<TSource> queue = new Queue<TSource>();
			foreach (TSource element in source)
			{
				if (queue.Count == count) yield return queue.Dequeue();
				queue.Enqueue(element);
			}
		}

		public static IEnumerable<TSource> TakeWhile<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");
			return TakeWhileIterator(source, predicate);
		}

		private static IEnumerable<TSource> TakeWhileIterator<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			foreach (TSource element in source)
			{
				if (!predicate(element)) break;
				yield return element;
			}
		}

		public static IEnumerable<TSource> TakeWhile<TSource>(this IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");
			return TakeWhileIterator(source, predicate);
		}

		private static IEnumerable<TSource> TakeWhileIterator<TSource>(IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
		{
			int index = -1;
			foreach (TSource element in source)
			{
				++index;
				if (!predicate(element, index)) break;
				yield return element;
			}
		}

		public static IEnumerable<TSource> SkipWhile<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");
			return SkipWhileIterator(source, predicate);
		}

		private static IEnumerable<TSource> SkipWhileIterator<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			using (IEnumerator<TSource> enumerator = source.GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					TSource element = enumerator.Current;
					if (!predicate(element))
					{
						yield return element;
						while (enumerator.MoveNext()) yield return enumerator.Current;
						yield break;
					}
				}
			}
		}

		public static IEnumerable<TSource> SkipWhile<TSource>(this IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");
			return SkipWhileIterator(source, predicate);
		}

		private static IEnumerable<TSource> SkipWhileIterator<TSource>(IEnumerable<TSource> source, Func<TSource, int, bool> predicate)
		{
			using (IEnumerator<TSource> enumerator = source.GetEnumerator())
			{
				int index = -1;
				while (enumerator.MoveNext())
				{
					++index;
					TSource element = enumerator.Current;
					if (!predicate(element, index))
					{
						yield return element;
						while (enumerator.MoveNext()) yield return enumerator.Current;
						yield break;
					}
				}
			}
		}

		/// <summary>The sequence, or a sequence with one default value when it is empty.</summary>
		public static IEnumerable<TSource?> DefaultIfEmpty<TSource>(this IEnumerable<TSource> source)
		{
			return DefaultIfEmpty(source, default!)!;
		}

		public static IEnumerable<TSource> DefaultIfEmpty<TSource>(this IEnumerable<TSource> source, TSource defaultValue)
		{
			if (source == null) throw new ArgumentNullException("source");
			return DefaultIfEmptyIterator(source, defaultValue);
		}

		private static IEnumerable<TSource> DefaultIfEmptyIterator<TSource>(IEnumerable<TSource> source, TSource defaultValue)
		{
			using (IEnumerator<TSource> enumerator = source.GetEnumerator())
			{
				if (enumerator.MoveNext())
				{
					do
					{
						yield return enumerator.Current;
					}
					while (enumerator.MoveNext());
				}
				else
				{
					yield return defaultValue;
				}
			}
		}

		// ---- concatenation and set operations ----

		public static IEnumerable<TSource> Concat<TSource>(this IEnumerable<TSource> first, IEnumerable<TSource> second)
		{
			if (first == null) throw new ArgumentNullException("first");
			if (second == null) throw new ArgumentNullException("second");
			return ConcatIterator(first, second);
		}

		private static IEnumerable<TSource> ConcatIterator<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second)
		{
			foreach (TSource element in first) yield return element;
			foreach (TSource element in second) yield return element;
		}

		public static IEnumerable<TSource> Append<TSource>(this IEnumerable<TSource> source, TSource element)
		{
			if (source == null) throw new ArgumentNullException("source");
			return AppendIterator(source, element);
		}

		private static IEnumerable<TSource> AppendIterator<TSource>(IEnumerable<TSource> source, TSource element)
		{
			foreach (TSource item in source) yield return item;
			yield return element;
		}

		public static IEnumerable<TSource> Prepend<TSource>(this IEnumerable<TSource> source, TSource element)
		{
			if (source == null) throw new ArgumentNullException("source");
			return PrependIterator(source, element);
		}

		private static IEnumerable<TSource> PrependIterator<TSource>(IEnumerable<TSource> source, TSource element)
		{
			yield return element;
			foreach (TSource item in source) yield return item;
		}

		/// <summary>The elements without duplicates, in the order of their first occurrence.</summary>
		public static IEnumerable<TSource> Distinct<TSource>(this IEnumerable<TSource> source) => Distinct(source, null);

		public static IEnumerable<TSource> Distinct<TSource>(this IEnumerable<TSource> source, IEqualityComparer<TSource>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			return DistinctIterator(source, comparer);
		}

		private static IEnumerable<TSource> DistinctIterator<TSource>(IEnumerable<TSource> source, IEqualityComparer<TSource>? comparer)
		{
			HashSet<TSource> set = new HashSet<TSource>(comparer);
			foreach (TSource element in source)
			{
				if (set.Add(element)) yield return element;
			}
		}

		/// <summary>The distinct elements of both sequences, those of the first one first.</summary>
		public static IEnumerable<TSource> Union<TSource>(this IEnumerable<TSource> first, IEnumerable<TSource> second) => Union(first, second, null);

		public static IEnumerable<TSource> Union<TSource>(this IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
		{
			if (first == null) throw new ArgumentNullException("first");
			if (second == null) throw new ArgumentNullException("second");
			return UnionIterator(first, second, comparer);
		}

		private static IEnumerable<TSource> UnionIterator<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
		{
			HashSet<TSource> set = new HashSet<TSource>(comparer);
			foreach (TSource element in first)
			{
				if (set.Add(element)) yield return element;
			}
			foreach (TSource element in second)
			{
				if (set.Add(element)) yield return element;
			}
		}

		/// <summary>The distinct elements of the first sequence that are in the second one as well, in the order of the first.</summary>
		public static IEnumerable<TSource> Intersect<TSource>(this IEnumerable<TSource> first, IEnumerable<TSource> second) => Intersect(first, second, null);

		public static IEnumerable<TSource> Intersect<TSource>(this IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
		{
			if (first == null) throw new ArgumentNullException("first");
			if (second == null) throw new ArgumentNullException("second");
			return IntersectIterator(first, second, comparer);
		}

		private static IEnumerable<TSource> IntersectIterator<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
		{
			HashSet<TSource> set = new HashSet<TSource>(second, comparer);
			foreach (TSource element in first)
			{
				if (set.Remove(element)) yield return element;
			}
		}

		/// <summary>The distinct elements of the first sequence that are not in the second one, in the order of the first.</summary>
		public static IEnumerable<TSource> Except<TSource>(this IEnumerable<TSource> first, IEnumerable<TSource> second) => Except(first, second, null);

		public static IEnumerable<TSource> Except<TSource>(this IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
		{
			if (first == null) throw new ArgumentNullException("first");
			if (second == null) throw new ArgumentNullException("second");
			return ExceptIterator(first, second, comparer);
		}

		private static IEnumerable<TSource> ExceptIterator<TSource>(IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
		{
			HashSet<TSource> set = new HashSet<TSource>(second, comparer);
			foreach (TSource element in first)
			{
				if (set.Add(element)) yield return element;
			}
		}

		/// <summary>The elements in reverse order. The source is read completely when the first element is asked for.</summary>
		public static IEnumerable<TSource> Reverse<TSource>(this IEnumerable<TSource> source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return ReverseIterator(source);
		}

		private static IEnumerable<TSource> ReverseIterator<TSource>(IEnumerable<TSource> source)
		{
			TSource[] buffer = EnumerableHelpers.ToArray(source, out int count);
			for (int i = count - 1; i >= 0; --i) yield return buffer[i];
		}

		// ---- element access ----

		public static TSource First<TSource>(this IEnumerable<TSource> source)
		{
			if (!TryGetFirst(source, out TSource? first)) throw NoElements();
			return first!;
		}

		public static TSource First<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			if (!TryGetFirst(source, predicate, out TSource? first)) throw NoMatch();
			return first!;
		}

		public static TSource? FirstOrDefault<TSource>(this IEnumerable<TSource> source)
		{
			TryGetFirst(source, out TSource? first);
			return first;
		}

		public static TSource FirstOrDefault<TSource>(this IEnumerable<TSource> source, TSource defaultValue)
		{
			return TryGetFirst(source, out TSource? first) ? first! : defaultValue;
		}

		public static TSource? FirstOrDefault<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			TryGetFirst(source, predicate, out TSource? first);
			return first;
		}

		public static TSource FirstOrDefault<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate, TSource defaultValue)
		{
			return TryGetFirst(source, predicate, out TSource? first) ? first! : defaultValue;
		}

		private static bool TryGetFirst<TSource>(IEnumerable<TSource> source, out TSource? first)
		{
			if (source == null) throw new ArgumentNullException("source");

			if (source is IList<TSource> list)
			{
				if (list.Count > 0)
				{
					first = list[0];
					return true;
				}
			}
			else
			{
				using (IEnumerator<TSource> enumerator = source.GetEnumerator())
				{
					if (enumerator.MoveNext())
					{
						first = enumerator.Current;
						return true;
					}
				}
			}

			first = default;
			return false;
		}

		private static bool TryGetFirst<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate, out TSource? first)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");

			foreach (TSource element in source)
			{
				if (predicate(element))
				{
					first = element;
					return true;
				}
			}

			first = default;
			return false;
		}

		public static TSource Last<TSource>(this IEnumerable<TSource> source)
		{
			if (!TryGetLast(source, out TSource? last)) throw NoElements();
			return last!;
		}

		public static TSource Last<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			if (!TryGetLast(source, predicate, out TSource? last)) throw NoMatch();
			return last!;
		}

		public static TSource? LastOrDefault<TSource>(this IEnumerable<TSource> source)
		{
			TryGetLast(source, out TSource? last);
			return last;
		}

		public static TSource LastOrDefault<TSource>(this IEnumerable<TSource> source, TSource defaultValue)
		{
			return TryGetLast(source, out TSource? last) ? last! : defaultValue;
		}

		public static TSource? LastOrDefault<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			TryGetLast(source, predicate, out TSource? last);
			return last;
		}

		public static TSource LastOrDefault<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate, TSource defaultValue)
		{
			return TryGetLast(source, predicate, out TSource? last) ? last! : defaultValue;
		}

		private static bool TryGetLast<TSource>(IEnumerable<TSource> source, out TSource? last)
		{
			if (source == null) throw new ArgumentNullException("source");

			if (source is IList<TSource> list)
			{
				int count = list.Count;
				if (count > 0)
				{
					last = list[count - 1];
					return true;
				}
			}
			else
			{
				using (IEnumerator<TSource> enumerator = source.GetEnumerator())
				{
					if (enumerator.MoveNext())
					{
						TSource result;
						do
						{
							result = enumerator.Current;
						}
						while (enumerator.MoveNext());

						last = result;
						return true;
					}
				}
			}

			last = default;
			return false;
		}

		private static bool TryGetLast<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate, out TSource? last)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");

			if (source is IList<TSource> list)
			{
				// as in .NET, a list is searched from its end
				for (int i = list.Count - 1; i >= 0; --i)
				{
					TSource result = list[i];
					if (predicate(result))
					{
						last = result;
						return true;
					}
				}
			}
			else
			{
				bool found = false;
				TSource? result = default;
				foreach (TSource element in source)
				{
					if (predicate(element))
					{
						result = element;
						found = true;
					}
				}

				if (found)
				{
					last = result;
					return true;
				}
			}

			last = default;
			return false;
		}

		/// <summary>The only element; throws when there is none or more than one.</summary>
		public static TSource Single<TSource>(this IEnumerable<TSource> source)
		{
			if (!TryGetSingle(source, out TSource? single)) throw NoElements();
			return single!;
		}

		public static TSource Single<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			if (!TryGetSingle(source, predicate, out TSource? single)) throw NoMatch();
			return single!;
		}

		/// <summary>The only element, or the default value when there is none; throws when there is more than one.</summary>
		public static TSource? SingleOrDefault<TSource>(this IEnumerable<TSource> source)
		{
			TryGetSingle(source, out TSource? single);
			return single;
		}

		public static TSource SingleOrDefault<TSource>(this IEnumerable<TSource> source, TSource defaultValue)
		{
			return TryGetSingle(source, out TSource? single) ? single! : defaultValue;
		}

		public static TSource? SingleOrDefault<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			TryGetSingle(source, predicate, out TSource? single);
			return single;
		}

		public static TSource SingleOrDefault<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate, TSource defaultValue)
		{
			return TryGetSingle(source, predicate, out TSource? single) ? single! : defaultValue;
		}

		private static bool TryGetSingle<TSource>(IEnumerable<TSource> source, out TSource? single)
		{
			if (source == null) throw new ArgumentNullException("source");

			if (source is IList<TSource> list)
			{
				switch (list.Count)
				{
					case 0:
						single = default;
						return false;
					case 1:
						single = list[0];
						return true;
				}
			}
			else
			{
				using (IEnumerator<TSource> enumerator = source.GetEnumerator())
				{
					if (!enumerator.MoveNext())
					{
						single = default;
						return false;
					}

					TSource result = enumerator.Current;
					if (!enumerator.MoveNext())
					{
						single = result;
						return true;
					}
				}
			}

			throw new InvalidOperationException("Sequence contains more than one element");
		}

		private static bool TryGetSingle<TSource>(IEnumerable<TSource> source, Func<TSource, bool> predicate, out TSource? single)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");

			using (IEnumerator<TSource> enumerator = source.GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					TSource result = enumerator.Current;
					if (predicate(result))
					{
						while (enumerator.MoveNext())
						{
							if (predicate(enumerator.Current)) throw new InvalidOperationException("Sequence contains more than one matching element");
						}

						single = result;
						return true;
					}
				}
			}

			single = default;
			return false;
		}

		public static TSource ElementAt<TSource>(this IEnumerable<TSource> source, int index)
		{
			if (source == null) throw new ArgumentNullException("source");

			if (source is IList<TSource> list) return list[index];
			if (!TryGetElementAt(source, index, out TSource? element)) throw new ArgumentOutOfRangeException("index");
			return element!;
		}

		public static TSource? ElementAtOrDefault<TSource>(this IEnumerable<TSource> source, int index)
		{
			if (source == null) throw new ArgumentNullException("source");

			if (source is IList<TSource> list) return (uint)index < (uint)list.Count ? list[index] : default;
			TryGetElementAt(source, index, out TSource? element);
			return element;
		}

		private static bool TryGetElementAt<TSource>(IEnumerable<TSource> source, int index, out TSource? element)
		{
			if (index >= 0)
			{
				using (IEnumerator<TSource> enumerator = source.GetEnumerator())
				{
					while (enumerator.MoveNext())
					{
						if (index == 0)
						{
							element = enumerator.Current;
							return true;
						}
						--index;
					}
				}
			}

			element = default;
			return false;
		}

		// ---- quantifiers and counting ----

		public static bool Any<TSource>(this IEnumerable<TSource> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			if (source is ICollection<TSource> collection) return collection.Count != 0;
			using (IEnumerator<TSource> enumerator = source.GetEnumerator())
			{
				return enumerator.MoveNext();
			}
		}

		public static bool Any<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");

			foreach (TSource element in source)
			{
				if (predicate(element)) return true;
			}
			return false;
		}

		public static bool All<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");

			foreach (TSource element in source)
			{
				if (!predicate(element)) return false;
			}
			return true;
		}

		public static int Count<TSource>(this IEnumerable<TSource> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			if (source is ICollection<TSource> collection) return collection.Count;
			if (source is ICollection nonGenericCollection) return nonGenericCollection.Count;

			int count = 0;
			using (IEnumerator<TSource> enumerator = source.GetEnumerator())
			{
				while (enumerator.MoveNext())
				{
					if (count == int.MaxValue) throw new OverflowException();
					++count;
				}
			}
			return count;
		}

		public static int Count<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");

			int count = 0;
			foreach (TSource element in source)
			{
				if (predicate(element))
				{
					if (count == int.MaxValue) throw new OverflowException();
					++count;
				}
			}
			return count;
		}

		public static long LongCount<TSource>(this IEnumerable<TSource> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			long count = 0;
			using (IEnumerator<TSource> enumerator = source.GetEnumerator())
			{
				while (enumerator.MoveNext()) ++count;
			}
			return count;
		}

		public static long LongCount<TSource>(this IEnumerable<TSource> source, Func<TSource, bool> predicate)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (predicate == null) throw new ArgumentNullException("predicate");

			long count = 0;
			foreach (TSource element in source)
			{
				if (predicate(element)) ++count;
			}
			return count;
		}

		/// <summary>The number of elements when the source knows it without being enumerated.</summary>
		public static bool TryGetNonEnumeratedCount<TSource>(this IEnumerable<TSource> source, out int count)
		{
			if (source == null) throw new ArgumentNullException("source");

			if (source is ICollection<TSource> collection)
			{
				count = collection.Count;
				return true;
			}
			if (source is ICollection nonGenericCollection)
			{
				count = nonGenericCollection.Count;
				return true;
			}

			count = 0;
			return false;
		}

		public static bool Contains<TSource>(this IEnumerable<TSource> source, TSource value)
		{
			if (source is ICollection<TSource> collection) return collection.Contains(value);
			return Contains(source, value, null);
		}

		public static bool Contains<TSource>(this IEnumerable<TSource> source, TSource value, IEqualityComparer<TSource>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");

			if (comparer == null)
			{
				foreach (TSource element in source)
				{
					if (ComparerHelpers.DefaultEquals(element, value)) return true;
				}
			}
			else
			{
				foreach (TSource element in source)
				{
					if (comparer.Equals(element, value)) return true;
				}
			}
			return false;
		}

		public static bool SequenceEqual<TSource>(this IEnumerable<TSource> first, IEnumerable<TSource> second) => SequenceEqual(first, second, null);

		/// <summary>Both sequences have the same number of elements and equal elements at every position.</summary>
		public static bool SequenceEqual<TSource>(this IEnumerable<TSource> first, IEnumerable<TSource> second, IEqualityComparer<TSource>? comparer)
		{
			if (first == null) throw new ArgumentNullException("first");
			if (second == null) throw new ArgumentNullException("second");

			if (first is ICollection<TSource> firstCollection && second is ICollection<TSource> secondCollection && firstCollection.Count != secondCollection.Count) return false;

			comparer ??= EqualityComparer<TSource>.Default;
			using (IEnumerator<TSource> e1 = first.GetEnumerator())
			using (IEnumerator<TSource> e2 = second.GetEnumerator())
			{
				while (e1.MoveNext())
				{
					if (!(e2.MoveNext() && comparer.Equals(e1.Current, e2.Current))) return false;
				}
				return !e2.MoveNext();
			}
		}

		// ---- conversions ----

		public static TSource[] ToArray<TSource>(this IEnumerable<TSource> source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return EnumerableHelpers.ToArray(source);
		}

		public static List<TSource> ToList<TSource>(this IEnumerable<TSource> source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return new List<TSource>(source);
		}

		public static HashSet<TSource> ToHashSet<TSource>(this IEnumerable<TSource> source) => ToHashSet(source, null);

		public static HashSet<TSource> ToHashSet<TSource>(this IEnumerable<TSource> source, IEqualityComparer<TSource>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			return new HashSet<TSource>(source, comparer);
		}

		public static Dictionary<TKey, TSource> ToDictionary<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector) where TKey : notnull
		{
			return ToDictionary(source, keySelector, (IEqualityComparer<TKey>?)null);
		}

		/// <summary>A dictionary of the elements by their keys; throws an ArgumentException when two elements have the same key.</summary>
		public static Dictionary<TKey, TSource> ToDictionary<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer) where TKey : notnull
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");

			Dictionary<TKey, TSource> dictionary = new Dictionary<TKey, TSource>(KnownCount(source), comparer);
			foreach (TSource element in source) dictionary.Add(keySelector(element), element);
			return dictionary;
		}

		public static Dictionary<TKey, TElement> ToDictionary<TSource, TKey, TElement>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector) where TKey : notnull
		{
			return ToDictionary(source, keySelector, elementSelector, null);
		}

		public static Dictionary<TKey, TElement> ToDictionary<TSource, TKey, TElement>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, Func<TSource, TElement> elementSelector, IEqualityComparer<TKey>? comparer) where TKey : notnull
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");
			if (elementSelector == null) throw new ArgumentNullException("elementSelector");

			Dictionary<TKey, TElement> dictionary = new Dictionary<TKey, TElement>(KnownCount(source), comparer);
			foreach (TSource element in source) dictionary.Add(keySelector(element), elementSelector(element));
			return dictionary;
		}

		public static Dictionary<TKey, TValue> ToDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source) where TKey : notnull
		{
			return ToDictionary(source, null);
		}

		public static Dictionary<TKey, TValue> ToDictionary<TKey, TValue>(this IEnumerable<KeyValuePair<TKey, TValue>> source, IEqualityComparer<TKey>? comparer) where TKey : notnull
		{
			if (source == null) throw new ArgumentNullException("source");
			return new Dictionary<TKey, TValue>(source, comparer);
		}

		/// <summary>The number of elements when the source knows it, otherwise 0: the capacity to start a collection with.</summary>
		private static int KnownCount<TSource>(IEnumerable<TSource> source)
		{
			return source is ICollection<TSource> collection ? collection.Count : 0;
		}

		// ---- exceptions ----

		private static Exception NoElements() => new InvalidOperationException("Sequence contains no elements");

		private static Exception NoMatch() => new InvalidOperationException("Sequence contains no matching element");
	}

	/// <summary>The one empty sequence of a type.</summary>
	internal static class EmptyEnumerable<T>
	{
		// a read-only list, so the operators that ask for the count or index into the source take their short cuts
		internal static readonly IEnumerable<T> Instance = System.Collections.ObjectModel.ReadOnlyCollection<T>.Empty;
	}
}
