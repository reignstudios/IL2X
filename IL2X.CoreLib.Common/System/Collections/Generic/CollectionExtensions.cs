using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;

namespace System.Collections.Generic
{
	/// <summary>
	/// Extension methods for dictionaries and lists.
	/// Deviation from .NET: the methods that make read-only views of dictionaries and sets, and the ones
	/// that work on a list through spans (AddRange, InsertRange, CopyTo), are left out.
	/// </summary>
	public static class CollectionExtensions
	{
		/// <summary>The value of the key; the default of the type when the dictionary does not have it.</summary>
		public static TValue? GetValueOrDefault<TKey, TValue>(this IReadOnlyDictionary<TKey, TValue> dictionary, TKey key)
		{
			return dictionary.GetValueOrDefault(key, default!);
		}

		public static TValue GetValueOrDefault<TKey, TValue>(this IReadOnlyDictionary<TKey, TValue> dictionary, TKey key, TValue defaultValue)
		{
			if (dictionary == null) throw new ArgumentNullException("dictionary");
			return dictionary.TryGetValue(key, out TValue? value) ? value : defaultValue;
		}

		/// <summary>Adds the pair when the key is new. Returns whether it was.</summary>
		public static bool TryAdd<TKey, TValue>(this IDictionary<TKey, TValue> dictionary, TKey key, TValue value)
		{
			if (dictionary == null) throw new ArgumentNullException("dictionary");
			if (dictionary.ContainsKey(key)) return false;
			dictionary.Add(key, value);
			return true;
		}

		/// <summary>Removes the key and hands out the value it had. Returns false when the dictionary did not have it.</summary>
		public static bool Remove<TKey, TValue>(this IDictionary<TKey, TValue> dictionary, TKey key, [MaybeNullWhen(false)] out TValue value)
		{
			if (dictionary == null) throw new ArgumentNullException("dictionary");
			if (dictionary.TryGetValue(key, out value))
			{
				dictionary.Remove(key);
				return true;
			}
			value = default;
			return false;
		}

		/// <summary>A view of the list that cannot be changed through it.</summary>
		public static ReadOnlyCollection<T> AsReadOnly<T>(this IList<T> list) => new ReadOnlyCollection<T>(list);
	}
}
