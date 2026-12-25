using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Diagnostics
{
	/// <summary>
	/// A short list of tags (a name and a value each) to pass along with a measurement or an activity.
	///
	/// In .NET the first eight tags live in the struct itself, so a copy of such a list is a list of its own,
	/// and longer lists share their array. This library has no memory inside a struct to index, so the tags
	/// are always in an array; a list of up to eight tags gets a new array with every change, which keeps a
	/// copy what it is in .NET.
	/// </summary>
	public struct TagList : IList<KeyValuePair<string, object?>>, IReadOnlyList<KeyValuePair<string, object?>>
	{
		private const int InlineCount = 8;
		private const int OverflowAdditionalCapacity = 8;

		// up to InlineCount tags: an array of exactly that many, never changed once it is here
		private KeyValuePair<string, object?>[]? _tags;
		private int _tagsCount;

		public TagList(params ReadOnlySpan<KeyValuePair<string, object?>> tagList) : this()
		{
			_tagsCount = tagList.Length;
			if (_tagsCount == 0) return;
			_tags = new KeyValuePair<string, object?>[_tagsCount <= InlineCount ? InlineCount : _tagsCount + OverflowAdditionalCapacity];
			tagList.CopyTo(_tags);
		}

		public readonly int Count => _tagsCount;

		public readonly bool IsReadOnly => false;

		public KeyValuePair<string, object?> this[int index]
		{
			readonly get
			{
				if ((uint)index >= (uint)_tagsCount) throw new ArgumentOutOfRangeException("index");
				return _tags![index];
			}

			set
			{
				if ((uint)index >= (uint)_tagsCount) throw new ArgumentOutOfRangeException("index");
				Change(_tagsCount)[index] = value;
			}
		}

		public void Add(string key, object? value) => Add(new KeyValuePair<string, object?>(key, value));

		public void Add(KeyValuePair<string, object?> tag)
		{
			Change(_tagsCount + 1)[_tagsCount] = tag;
			++_tagsCount;
		}

		public readonly void CopyTo(Span<KeyValuePair<string, object?>> tags)
		{
			if (tags.Length < _tagsCount) throw new ArgumentException("Destination is too short.");

			for (int i = 0; i < _tagsCount; ++i) tags[i] = _tags![i];
		}

		public readonly void CopyTo(KeyValuePair<string, object?>[] array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException("array");
			if ((uint)arrayIndex >= (uint)array.Length) throw new ArgumentOutOfRangeException("arrayIndex");

			CopyTo(array.AsSpan(arrayIndex));
		}

		public void Insert(int index, KeyValuePair<string, object?> item)
		{
			if ((uint)index > (uint)_tagsCount) throw new ArgumentOutOfRangeException("index");

			KeyValuePair<string, object?>[] tags = Change(_tagsCount + 1);
			for (int i = _tagsCount; i > index; --i) tags[i] = tags[i - 1];
			tags[index] = item;
			++_tagsCount;
		}

		public void RemoveAt(int index)
		{
			if ((uint)index >= (uint)_tagsCount) throw new ArgumentOutOfRangeException("index");

			KeyValuePair<string, object?>[] tags = Change(_tagsCount);
			--_tagsCount;
			for (int i = index; i < _tagsCount; ++i) tags[i] = tags[i + 1];
		}

		// The array to change, with room for the given number of tags: a new one while the tags would be in
		// the struct in .NET, the shared one, grown where it is full, beyond that.
		private KeyValuePair<string, object?>[] Change(int count)
		{
			KeyValuePair<string, object?>[]? tags = _tags;
			if (tags == null || tags.Length == InlineCount)
			{
				var changed = new KeyValuePair<string, object?>[count <= InlineCount ? InlineCount : InlineCount + OverflowAdditionalCapacity];
				if (tags != null) Array.Copy(tags, changed, _tagsCount);
				tags = changed;
			}
			else if (count > tags.Length)
			{
				Array.Resize(ref tags, _tagsCount + OverflowAdditionalCapacity);
			}
			_tags = tags;
			return tags;
		}

		public void Clear() => _tagsCount = 0;

		public readonly bool Contains(KeyValuePair<string, object?> item) => IndexOf(item) >= 0;

		public bool Remove(KeyValuePair<string, object?> item)
		{
			int index = IndexOf(item);
			if (index < 0) return false;

			RemoveAt(index);
			return true;
		}

		public readonly int IndexOf(KeyValuePair<string, object?> item)
		{
			for (int i = 0; i < _tagsCount; ++i)
			{
				KeyValuePair<string, object?> tag = _tags![i];
				if (tag.Key != item.Key) continue;

				if (item.Value == null ? tag.Value == null : item.Value.Equals(tag.Value)) return i;
			}

			return -1;
		}

		public readonly IEnumerator<KeyValuePair<string, object?>> GetEnumerator() => new Enumerator(in this);

		readonly IEnumerator IEnumerable.GetEnumerator() => new Enumerator(in this);

		/// <summary>The tags as an array of their own, or an empty one.</summary>
		internal readonly KeyValuePair<string, object?>[] ToArray()
		{
			if (_tagsCount == 0) return Array.Empty<KeyValuePair<string, object?>>();

			var array = new KeyValuePair<string, object?>[_tagsCount];
			CopyTo(array.AsSpan());
			return array;
		}

		/// <summary>The tags where they are, for as long as the list is not changed.</summary>
		internal readonly ReadOnlySpan<KeyValuePair<string, object?>> Tags => _tags == null ? default : new ReadOnlySpan<KeyValuePair<string, object?>>(_tags, 0, _tagsCount);

		public struct Enumerator : IEnumerator<KeyValuePair<string, object?>>, IEnumerator
		{
			private TagList _tagList;
			private int _index;

			internal Enumerator(in TagList tagList)
			{
				_index = -1;
				_tagList = tagList;
			}

			public KeyValuePair<string, object?> Current => _tagList[_index];

			object IEnumerator.Current => _tagList[_index];

			public void Dispose()
			{
				_index = _tagList.Count;
			}

			public bool MoveNext()
			{
				++_index;
				return _index < _tagList.Count;
			}

			public void Reset() => _index = -1;
		}
	}
}
