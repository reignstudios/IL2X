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
