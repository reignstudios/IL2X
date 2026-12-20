using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace System.Diagnostics
{
	/// <summary>
	/// A short list of tags (a name and a value each) to pass along with a measurement or an activity. The
	/// first eight tags live in the struct itself, so a list of that size costs no memory of its own.
	/// </summary>
	public struct TagList : IList<KeyValuePair<string, object?>>, IReadOnlyList<KeyValuePair<string, object?>>
	{
		private const int InlineCount = 8;
		private const int OverflowAdditionalCapacity = 8;

		private InlineTags _tags;
		private KeyValuePair<string, object?>[]? _overflowTags;
		private int _tagsCount;

		public TagList(params ReadOnlySpan<KeyValuePair<string, object?>> tagList) : this()
		{
			_tagsCount = tagList.Length;
			if (_tagsCount <= InlineCount)
			{
				for (int i = 0; i < tagList.Length; ++i) _tags[i] = tagList[i];
			}
			else
			{
				_overflowTags = new KeyValuePair<string, object?>[_tagsCount + OverflowAdditionalCapacity];
				tagList.CopyTo(_overflowTags);
			}
		}

		public readonly int Count => _tagsCount;

		public readonly bool IsReadOnly => false;

		public KeyValuePair<string, object?> this[int index]
		{
			readonly get
			{
				if ((uint)index >= (uint)_tagsCount) throw new ArgumentOutOfRangeException("index");
				return _overflowTags == null ? _tags[index] : _overflowTags[index];
			}

			set
			{
				if ((uint)index >= (uint)_tagsCount) throw new ArgumentOutOfRangeException("index");

				if (_overflowTags == null) _tags[index] = value;
				else _overflowTags[index] = value;
			}
		}

		public void Add(string key, object? value) => Add(new KeyValuePair<string, object?>(key, value));

		public void Add(KeyValuePair<string, object?> tag)
		{
			if (_overflowTags == null && _tagsCount < InlineCount)
			{
				_tags[_tagsCount] = tag;
				++_tagsCount;
				return;
			}

			EnsureOverflow();
			_overflowTags![_tagsCount++] = tag;
		}

		public readonly void CopyTo(Span<KeyValuePair<string, object?>> tags)
		{
			if (tags.Length < _tagsCount) throw new ArgumentException("Destination is too short.");

			for (int i = 0; i < _tagsCount; ++i) tags[i] = _overflowTags == null ? _tags[i] : _overflowTags[i];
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

			if (_overflowTags == null && _tagsCount < InlineCount)
			{
				for (int i = _tagsCount; i > index; --i) _tags[i] = _tags[i - 1];
				_tags[index] = item;
				++_tagsCount;
				return;
			}

			EnsureOverflow();
			for (int i = _tagsCount; i > index; --i) _overflowTags![i] = _overflowTags[i - 1];
			_overflowTags![index] = item;
			++_tagsCount;
		}

		public void RemoveAt(int index)
		{
			if ((uint)index >= (uint)_tagsCount) throw new ArgumentOutOfRangeException("index");

			--_tagsCount;
			if (_overflowTags == null)
			{
				for (int i = index; i < _tagsCount; ++i) _tags[i] = _tags[i + 1];
			}
			else
			{
				for (int i = index; i < _tagsCount; ++i) _overflowTags[i] = _overflowTags[i + 1];
			}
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
				KeyValuePair<string, object?> tag = _overflowTags == null ? _tags[i] : _overflowTags[i];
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

		/// <summary>The tags where they are, for as long as the list is not changed and stays where it is.</summary>
		[UnscopedRef]
		internal readonly ReadOnlySpan<KeyValuePair<string, object?>> Tags
		{
			get
			{
				if (_overflowTags != null) return new ReadOnlySpan<KeyValuePair<string, object?>>(_overflowTags, 0, _tagsCount);

				ReadOnlySpan<KeyValuePair<string, object?>> tags = _tags;
				return tags.Slice(0, _tagsCount);
			}
		}

		// moves the tags out of the struct, or makes room for more
		private void EnsureOverflow()
		{
			if (_overflowTags == null)
			{
				var overflow = new KeyValuePair<string, object?>[InlineCount + OverflowAdditionalCapacity];
				for (int i = 0; i < _tagsCount; ++i) overflow[i] = _tags[i];
				_overflowTags = overflow;
			}
			else if (_tagsCount == _overflowTags.Length)
			{
				Array.Resize(ref _overflowTags, _tagsCount + OverflowAdditionalCapacity);
			}
		}

		[InlineArray(InlineCount)]
		private struct InlineTags
		{
			private KeyValuePair<string, object?> _first;
		}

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
