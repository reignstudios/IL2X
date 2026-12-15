using System.Collections.Generic;

namespace System.Linq
{
	// Aggregate, Sum, Min, Max and Average.
	//
	// As in .NET: Sum and Average of float accumulate in double, Sum and Average of integers throw an
	// OverflowException when the sum leaves the range of the type (Average of int sums in long), Min returns NaN
	// when there is one, Max only when there is nothing else. The compiler has no checked arithmetic yet, so
	// the overflow is detected here.
	public static partial class Enumerable
	{
		// ---- Aggregate ----

		public static TSource Aggregate<TSource>(this IEnumerable<TSource> source, Func<TSource, TSource, TSource> func)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (func == null) throw new ArgumentNullException("func");

			using (IEnumerator<TSource> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				TSource result = enumerator.Current;
				while (enumerator.MoveNext()) result = func(result, enumerator.Current);
				return result;
			}
		}

		public static TAccumulate Aggregate<TSource, TAccumulate>(this IEnumerable<TSource> source, TAccumulate seed, Func<TAccumulate, TSource, TAccumulate> func)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (func == null) throw new ArgumentNullException("func");

			TAccumulate result = seed;
			foreach (TSource element in source) result = func(result, element);
			return result;
		}

		public static TResult Aggregate<TSource, TAccumulate, TResult>(this IEnumerable<TSource> source, TAccumulate seed, Func<TAccumulate, TSource, TAccumulate> func, Func<TAccumulate, TResult> resultSelector)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (func == null) throw new ArgumentNullException("func");
			if (resultSelector == null) throw new ArgumentNullException("resultSelector");

			TAccumulate result = seed;
			foreach (TSource element in source) result = func(result, element);
			return resultSelector(result);
		}

		// ---- Sum ----

		public static int Sum(this IEnumerable<int> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			int sum = 0;
			foreach (int value in source)
			{
				long next = (long)sum + value;
				if (next != (int)next) throw new OverflowException();
				sum = (int)next;
			}
			return sum;
		}

		public static long Sum(this IEnumerable<long> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			long sum = 0;
			foreach (long value in source) sum = AddChecked(sum, value);
			return sum;
		}

		public static float Sum(this IEnumerable<float> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			double sum = 0;
			foreach (float value in source) sum += value;
			return (float)sum;
		}

		public static double Sum(this IEnumerable<double> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			double sum = 0;
			foreach (double value in source) sum += value;
			return sum;
		}

		public static int Sum<TSource>(this IEnumerable<TSource> source, Func<TSource, int> selector) => Sum(Select(source, selector));

		public static long Sum<TSource>(this IEnumerable<TSource> source, Func<TSource, long> selector) => Sum(Select(source, selector));

		public static float Sum<TSource>(this IEnumerable<TSource> source, Func<TSource, float> selector) => Sum(Select(source, selector));

		public static double Sum<TSource>(this IEnumerable<TSource> source, Func<TSource, double> selector) => Sum(Select(source, selector));

		/// <summary>The sum of two values; throws when it is not a long.</summary>
		private static long AddChecked(long left, long right)
		{
			long sum = (long)((ulong)left + (ulong)right);

			// the sum overflowed when both operands have the sign the sum does not have
			if (((left ^ sum) & (right ^ sum)) < 0) throw new OverflowException();
			return sum;
		}

		// ---- Average ----

		public static double Average(this IEnumerable<int> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<int> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				long sum = enumerator.Current;
				long count = 1;
				while (enumerator.MoveNext())
				{
					sum = AddChecked(sum, enumerator.Current);
					++count;
				}
				return (double)sum / count;
			}
		}

		public static double Average(this IEnumerable<long> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<long> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				long sum = enumerator.Current;
				long count = 1;
				while (enumerator.MoveNext())
				{
					sum = AddChecked(sum, enumerator.Current);
					++count;
				}
				return (double)sum / count;
			}
		}

		public static float Average(this IEnumerable<float> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<float> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				double sum = enumerator.Current;
				long count = 1;
				while (enumerator.MoveNext())
				{
					sum += enumerator.Current;
					++count;
				}
				return (float)(sum / count);
			}
		}

		public static double Average(this IEnumerable<double> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<double> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				double sum = enumerator.Current;
				long count = 1;
				while (enumerator.MoveNext())
				{
					sum += enumerator.Current;
					++count;
				}
				return sum / count;
			}
		}

		public static double Average<TSource>(this IEnumerable<TSource> source, Func<TSource, int> selector) => Average(Select(source, selector));

		public static double Average<TSource>(this IEnumerable<TSource> source, Func<TSource, long> selector) => Average(Select(source, selector));

		public static float Average<TSource>(this IEnumerable<TSource> source, Func<TSource, float> selector) => Average(Select(source, selector));

		public static double Average<TSource>(this IEnumerable<TSource> source, Func<TSource, double> selector) => Average(Select(source, selector));

		// ---- Min ----

		public static int Min(this IEnumerable<int> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<int> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				int value = enumerator.Current;
				while (enumerator.MoveNext())
				{
					int next = enumerator.Current;
					if (next < value) value = next;
				}
				return value;
			}
		}

		public static long Min(this IEnumerable<long> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<long> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				long value = enumerator.Current;
				while (enumerator.MoveNext())
				{
					long next = enumerator.Current;
					if (next < value) value = next;
				}
				return value;
			}
		}

		public static float Min(this IEnumerable<float> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<float> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				// NaN is smaller than everything else
				float value = enumerator.Current;
				if (float.IsNaN(value)) return value;

				while (enumerator.MoveNext())
				{
					float next = enumerator.Current;
					if (next < value) value = next;
					else if (float.IsNaN(next)) return next;
				}
				return value;
			}
		}

		public static double Min(this IEnumerable<double> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<double> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				// NaN is smaller than everything else
				double value = enumerator.Current;
				if (double.IsNaN(value)) return value;

				while (enumerator.MoveNext())
				{
					double next = enumerator.Current;
					if (next < value) value = next;
					else if (double.IsNaN(next)) return next;
				}
				return value;
			}
		}

		public static TSource? Min<TSource>(this IEnumerable<TSource> source) => Min(source, (IComparer<TSource>?)null);

		/// <summary>
		/// The smallest element. Null elements are skipped; an empty sequence gives null when TSource has it and
		/// an InvalidOperationException otherwise.
		/// </summary>
		public static TSource? Min<TSource>(this IEnumerable<TSource> source, IComparer<TSource>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			return Extreme(source, comparer, -1);
		}

		public static int Min<TSource>(this IEnumerable<TSource> source, Func<TSource, int> selector) => Min(Select(source, selector));

		public static long Min<TSource>(this IEnumerable<TSource> source, Func<TSource, long> selector) => Min(Select(source, selector));

		public static float Min<TSource>(this IEnumerable<TSource> source, Func<TSource, float> selector) => Min(Select(source, selector));

		public static double Min<TSource>(this IEnumerable<TSource> source, Func<TSource, double> selector) => Min(Select(source, selector));

		public static TResult? Min<TSource, TResult>(this IEnumerable<TSource> source, Func<TSource, TResult> selector) => Min(Select(source, selector));

		// Values that may be null: null is skipped, and is the result when there is nothing else.

		public static int? Min<TSource>(this IEnumerable<TSource> source, Func<TSource, int?> selector) => Min(Select(source, selector), (IComparer<int?>?)null);

		public static long? Min<TSource>(this IEnumerable<TSource> source, Func<TSource, long?> selector) => Min(Select(source, selector), (IComparer<long?>?)null);

		public static float? Min<TSource>(this IEnumerable<TSource> source, Func<TSource, float?> selector) => Min(Select(source, selector), (IComparer<float?>?)null);

		public static double? Min<TSource>(this IEnumerable<TSource> source, Func<TSource, double?> selector) => Min(Select(source, selector), (IComparer<double?>?)null);

		// ---- Max ----

		public static int Max(this IEnumerable<int> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<int> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				int value = enumerator.Current;
				while (enumerator.MoveNext())
				{
					int next = enumerator.Current;
					if (next > value) value = next;
				}
				return value;
			}
		}

		public static long Max(this IEnumerable<long> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<long> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				long value = enumerator.Current;
				while (enumerator.MoveNext())
				{
					long next = enumerator.Current;
					if (next > value) value = next;
				}
				return value;
			}
		}

		public static float Max(this IEnumerable<float> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<float> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				// NaN is smaller than everything else: it is only the result when there is nothing else
				float value = enumerator.Current;
				while (float.IsNaN(value))
				{
					if (!enumerator.MoveNext()) return value;
					value = enumerator.Current;
				}

				while (enumerator.MoveNext())
				{
					float next = enumerator.Current;
					if (next > value) value = next;
				}
				return value;
			}
		}

		public static double Max(this IEnumerable<double> source)
		{
			if (source == null) throw new ArgumentNullException("source");

			using (IEnumerator<double> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext()) throw NoElements();

				// NaN is smaller than everything else: it is only the result when there is nothing else
				double value = enumerator.Current;
				while (double.IsNaN(value))
				{
					if (!enumerator.MoveNext()) return value;
					value = enumerator.Current;
				}

				while (enumerator.MoveNext())
				{
					double next = enumerator.Current;
					if (next > value) value = next;
				}
				return value;
			}
		}

		public static TSource? Max<TSource>(this IEnumerable<TSource> source) => Max(source, (IComparer<TSource>?)null);

		/// <summary>
		/// The largest element. Null elements are skipped; an empty sequence gives null when TSource has it and
		/// an InvalidOperationException otherwise.
		/// </summary>
		public static TSource? Max<TSource>(this IEnumerable<TSource> source, IComparer<TSource>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			return Extreme(source, comparer, 1);
		}

		public static int Max<TSource>(this IEnumerable<TSource> source, Func<TSource, int> selector) => Max(Select(source, selector));

		public static long Max<TSource>(this IEnumerable<TSource> source, Func<TSource, long> selector) => Max(Select(source, selector));

		public static float Max<TSource>(this IEnumerable<TSource> source, Func<TSource, float> selector) => Max(Select(source, selector));

		public static double Max<TSource>(this IEnumerable<TSource> source, Func<TSource, double> selector) => Max(Select(source, selector));

		public static TResult? Max<TSource, TResult>(this IEnumerable<TSource> source, Func<TSource, TResult> selector) => Max(Select(source, selector));

		// Values that may be null: null is skipped, and is the result when there is nothing else.

		public static int? Max<TSource>(this IEnumerable<TSource> source, Func<TSource, int?> selector) => Max(Select(source, selector), (IComparer<int?>?)null);

		public static long? Max<TSource>(this IEnumerable<TSource> source, Func<TSource, long?> selector) => Max(Select(source, selector), (IComparer<long?>?)null);

		public static float? Max<TSource>(this IEnumerable<TSource> source, Func<TSource, float?> selector) => Max(Select(source, selector), (IComparer<float?>?)null);

		public static double? Max<TSource>(this IEnumerable<TSource> source, Func<TSource, double?> selector) => Max(Select(source, selector), (IComparer<double?>?)null);

		// ---- MinBy and MaxBy ----

		public static TSource? MinBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector) => MinBy(source, keySelector, null);

		/// <summary>
		/// The first element with the smallest key. Elements with a null key are no candidates unless every key
		/// is null, which gives the first element; an empty sequence gives null when TSource has it and an
		/// InvalidOperationException otherwise.
		/// </summary>
		public static TSource? MinBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");
			return ExtremeBy(source, keySelector, comparer, -1);
		}

		public static TSource? MaxBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector) => MaxBy(source, keySelector, null);

		/// <summary>The first element with the largest key; see <see cref="MinBy{TSource, TKey}(IEnumerable{TSource}, Func{TSource, TKey}, IComparer{TKey})"/>.</summary>
		public static TSource? MaxBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer)
		{
			if (source == null) throw new ArgumentNullException("source");
			if (keySelector == null) throw new ArgumentNullException("keySelector");
			return ExtremeBy(source, keySelector, comparer, 1);
		}

		private static TSource? ExtremeBy<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer, int sign)
		{
			using (IEnumerator<TSource> enumerator = source.GetEnumerator())
			{
				if (!enumerator.MoveNext())
				{
					if (default(TSource) == null) return default;
					throw NoElements();
				}

				TSource value = enumerator.Current;
				TKey key = keySelector(value);
				if (default(TKey) == null)
				{
					if (key == null)
					{
						TSource first = value;
						do
						{
							if (!enumerator.MoveNext()) return first;
							value = enumerator.Current;
							key = keySelector(value);
						}
						while (key == null);
					}

					while (enumerator.MoveNext())
					{
						TSource next = enumerator.Current;
						TKey nextKey = keySelector(next);
						if (nextKey != null && CompareForExtreme(nextKey, key, comparer) * sign > 0)
						{
							key = nextKey;
							value = next;
						}
					}
				}
				else
				{
					while (enumerator.MoveNext())
					{
						TSource next = enumerator.Current;
						TKey nextKey = keySelector(next);
						if (CompareForExtreme(nextKey, key, comparer) * sign > 0)
						{
							key = nextKey;
							value = next;
						}
					}
				}
				return value;
			}
		}

		/// <summary>
		/// The first element that compares with the given sign to all elements before it: the minimum for -1,
		/// the maximum for 1.
		/// </summary>
		private static TSource? Extreme<TSource>(IEnumerable<TSource> source, IComparer<TSource>? comparer, int sign)
		{
			TSource? value = default;
			using (IEnumerator<TSource> enumerator = source.GetEnumerator())
			{
				if (value == null)
				{
					// a type with null: nulls are no candidates
					do
					{
						if (!enumerator.MoveNext()) return value;
						value = enumerator.Current;
					}
					while (value == null);

					while (enumerator.MoveNext())
					{
						TSource next = enumerator.Current;
						if (next != null && CompareForExtreme(next, value, comparer) * sign > 0) value = next;
					}
				}
				else
				{
					if (!enumerator.MoveNext()) throw NoElements();

					value = enumerator.Current;
					while (enumerator.MoveNext())
					{
						TSource next = enumerator.Current;
						if (CompareForExtreme(next, value, comparer) * sign > 0) value = next;
					}
				}
			}
			return value;
		}

		/// <summary>-1, 0 or 1 for the order of two values by a comparer, or by the default order when it is null.</summary>
		private static int CompareForExtreme<TSource>(TSource left, TSource right, IComparer<TSource>? comparer)
		{
			int result = comparer == null ? ComparerHelpers.DefaultCompare(left, right) : comparer.Compare(left, right);
			return result < 0 ? -1 : result > 0 ? 1 : 0;
		}
	}
}
