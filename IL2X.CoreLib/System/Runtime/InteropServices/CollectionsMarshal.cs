using System.Collections.Generic;

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// Low-level helpers for collections: references into a dictionary's storage and similar.
	/// </summary>
	public static class CollectionsMarshal
	{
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
	}
}
