using System.Collections.Generic;

namespace System.Runtime.InteropServices
{
	/// <summary>The storage of collections, for code that knows what it does.</summary>
	public static class CollectionsMarshal
	{
		/// <summary>The elements of the list as a span over its array. Adding to the list can give it another array.</summary>
		public static Span<T> AsSpan<T>(List<T>? list)
		{
			return list == null ? default : new Span<T>(list._items, 0, list._size);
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
		/// In .NET, a reference to the value of the key, or a null reference when the dictionary does not
		/// have the key. A reference of this target is never null, so a program that calls this has unsafe code.
		/// </summary>
		[IL2X.NativeExtern(IL2X.NativeTarget.Java, "unsafe")]
		public static extern ref TValue GetValueRefOrNullRef<TKey, TValue>(Dictionary<TKey, TValue> dictionary, TKey key)
			where TKey : notnull;

		public static void SetCount<T>(List<T> list, int count)
		{
			if (list == null) throw new ArgumentNullException("list");
			if (count < 0) throw new ArgumentOutOfRangeException("count");

			++list._version;
			if (count > list.Capacity) list.EnsureCapacity(count);
			else if (count < list._size) Array.Clear(list._items, count, list._size - count);
			list._size = count;
		}
	}
}
