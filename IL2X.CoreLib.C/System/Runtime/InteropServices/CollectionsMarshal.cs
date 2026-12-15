using System.Collections.Generic;

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// Low-level helpers for collections: the storage of a list as a span, references into a dictionary's
	/// storage and similar.
	/// </summary>
	public static class CollectionsMarshal
	{
		/// <summary>
		/// The elements of the list as a span over its storage, empty for null. Adding to or removing from
		/// the list while the span is in use leaves the span on the old storage.
		/// </summary>
		public static Span<T> AsSpan<T>(List<T>? list)
		{
			return list == null ? default : new Span<T>(list._items, 0, list._size);
		}

		/// <summary>
		/// Sets the number of elements of the list. Elements a growing list gains keep whatever its storage
		/// held, so they are meant to be written through <see cref="AsSpan"/>.
		/// </summary>
		public static void SetCount<T>(List<T> list, int count)
		{
			if (list == null) throw new ArgumentNullException("list");
			if (count < 0) throw new ArgumentOutOfRangeException("count");

			++list._version;
			if (count > list.Capacity) list.EnsureCapacity(count);
			else if (count < list._size) Array.Clear(list._items, count, list._size - count);
			list._size = count;
		}
		/// <summary>
		/// A reference to the value of <paramref name="key"/> in the dictionary. When the key was missing,
		/// it is added with the default value and <paramref name="exists"/> is false.
		/// </summary>
		public static ref TValue GetValueRefOrAddDefault<TKey, TValue>(Dictionary<TKey, TValue> dictionary, TKey key, out bool exists)
			where TKey : notnull
		{
			if (dictionary == null) throw new ArgumentNullException("dictionary");
			return ref dictionary.GetValueRefOrAddDefault(key, out exists);
		}

		/// <summary>
		/// A reference to the value of <paramref name="key"/> in the dictionary, or a null reference when
		/// the dictionary does not have the key (see Unsafe.IsNullRef).
		/// </summary>
		public static ref TValue GetValueRefOrNullRef<TKey, TValue>(Dictionary<TKey, TValue> dictionary, TKey key)
			where TKey : notnull
		{
			if (dictionary == null) throw new ArgumentNullException("dictionary");
			return ref dictionary.GetValueRefOrNullRef(key);
		}
	}
}
