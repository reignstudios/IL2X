using System.Collections;
using System.Collections.Generic;

namespace System.Text.RegularExpressions
{
	/// <summary>A part of the text a pattern matched.</summary>
	public class Capture
	{
		internal readonly string Text;

		internal Capture(string text, int index, int length)
		{
			Text = text;
			Index = index;
			Length = length;
		}

		/// <summary>Where the part starts in the text.</summary>
		public int Index { get; }

		public int Length { get; }

		public string Value => Text.Substring(Index, Length);

		public ReadOnlySpan<char> ValueSpan => Text.AsSpan(Index, Length);

		public override string ToString() => Value;
	}

	/// <summary>
	/// What a group of a pattern matched.
	/// DEVIATION from .NET: <see cref="Captures"/> has the last capture of the group only, not the one of every
	/// time the group matched inside a repetition.
	/// </summary>
	public class Group : Capture
	{
		internal static readonly Group s_none = new Group("", 0, 0, false, "0");

		private CaptureCollection? _captures;

		internal Group(string text, int index, int length, bool success, string name) : base(text, index, length)
		{
			Success = success;
			Name = name;
		}

		/// <summary>Whether the group took part in the match.</summary>
		public bool Success { get; }

		public string Name { get; }

		public CaptureCollection Captures => _captures ??= new CaptureCollection(this);

		public static Group Synchronized(Group inner)
		{
			if (inner == null) throw new ArgumentNullException(nameof(inner));
			return inner;
		}
	}

	/// <summary>The result of one search of a pattern in a text.</summary>
	public class Match : Group
	{
		private static readonly Match s_empty = new Match(null, "", 0, 0, null, 0, 0);

		private readonly Regex? _regex;
		private readonly int[]? _captures;
		private readonly int _begin;
		private readonly int _end;
		private GroupCollection? _groups;

		internal Match(Regex? regex, string text, int index, int length, int[]? captures, int begin, int end)
			: base(text, index, length, captures != null, "0")
		{
			_regex = regex;
			_captures = captures;
			_begin = begin;
			_end = end;
		}

		/// <summary>The result of a search that found nothing.</summary>
		public static Match Empty => s_empty;

		internal Regex? Regex => _regex;

		public virtual GroupCollection Groups => _groups ??= new GroupCollection(this);

		internal int GroupCount => _captures == null ? 1 : _captures.Length / 2;

		internal Group GroupAt(int number)
		{
			if (number == 0) return this;
			int[] captures = _captures!;
			int from = captures[number * 2];
			int to = captures[number * 2 + 1];
			string name = _regex!.GroupNameFromNumber(number);
			if (from < 0 || to < from) return new Group(Text, 0, 0, false, name);
			return new Group(Text, from, to - from, true, name);
		}

		/// <summary>The text of a group, or of the whole match for 0, to a builder; nothing for a group that did not take part.</summary>
		internal void AppendGroup(StringBuilder builder, int number)
		{
			if (_captures == null) return;
			int from = _captures[number * 2];
			int to = _captures[number * 2 + 1];
			if (from >= 0 && to >= from) builder.Append(Text, from, to - from);
		}

		/// <summary>The match after this one.</summary>
		public Match NextMatch()
		{
			if (_regex == null || _captures == null) return this;

			// a match of nothing is followed by a search from the next character
			int start = Length == 0 ? Index + 1 : Index + Length;
			if (start > _end) return s_empty;
			return _regex.Run(Text, _begin, _end, start, null);
		}

		/// <summary>The text of a replacement pattern (<c>$1</c>, <c>${name}</c>, ...) for this match.</summary>
		public virtual string Result(string replacement)
		{
			if (replacement == null) throw new ArgumentNullException(nameof(replacement));
			if (_regex == null) throw new NotSupportedException("Result cannot be called on a failed Match.");
			var builder = new StringBuilder();
			new RegexReplacement(replacement, _regex).Append(builder, this);
			return builder.ToString();
		}

		public static Match Synchronized(Match inner)
		{
			if (inner == null) throw new ArgumentNullException(nameof(inner));
			return inner;
		}
	}

	/// <summary>The captures of a group.</summary>
	public class CaptureCollection : IReadOnlyList<Capture>, ICollection
	{
		private readonly Group _group;

		internal CaptureCollection(Group group)
		{
			_group = group;
		}

		public int Count => _group.Success ? 1 : 0;

		public bool IsReadOnly => true;

		public bool IsSynchronized => false;

		public object SyncRoot => _group;

		public Capture this[int i]
		{
			get
			{
				if (i != 0 || !_group.Success) throw new ArgumentOutOfRangeException(nameof(i));
				return _group;
			}
		}

		public IEnumerator GetEnumerator() => Items().GetEnumerator();

		IEnumerator<Capture> IEnumerable<Capture>.GetEnumerator() => Items().GetEnumerator();

		private List<Capture> Items()
		{
			var list = new List<Capture>();
			if (_group.Success) list.Add(_group);
			return list;
		}

		public void CopyTo(Array array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			Capture[] items = Items().ToArray();
			Array.Copy(items, 0, array, arrayIndex, items.Length);
		}

		public void CopyTo(Capture[] array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			Items().CopyTo(array, arrayIndex);
		}
	}

	/// <summary>The groups of a match: the whole match first, then the groups of the pattern by their number.</summary>
	public class GroupCollection : IReadOnlyList<Group>, ICollection
	{
		private readonly Match _match;
		private Group[]? _groups;

		internal GroupCollection(Match match)
		{
			_match = match;
		}

		public int Count => _match.GroupCount;

		public bool IsReadOnly => true;

		public bool IsSynchronized => false;

		public object SyncRoot => _match;

		private Group[] All()
		{
			Group[]? groups = _groups;
			if (groups == null)
			{
				groups = new Group[_match.GroupCount];
				for (int i = 0; i != groups.Length; ++i) groups[i] = _match.GroupAt(i);
				_groups = groups;
			}
			return groups;
		}

		/// <summary>The group of a number; a group that did not match for a number the pattern does not have.</summary>
		public Group this[int groupnum]
		{
			get
			{
				if (groupnum < 0 || groupnum >= _match.GroupCount) return Group.s_none;
				return All()[groupnum];
			}
		}

		/// <summary>The group of a name (or of a number as text); a group that did not match for an unknown name.</summary>
		public Group this[string groupname]
		{
			get
			{
				Group? group;
				return TryGetValue(groupname, out group) ? group! : Group.s_none;
			}
		}

		public bool ContainsKey(string key)
		{
			Group? group;
			return TryGetValue(key, out group);
		}

		public bool TryGetValue(string key, out Group? value)
		{
			Regex? regex = _match.Regex;
			int number = regex == null ? (key == "0" ? 0 : -1) : regex.GroupNumberFromName(key);
			if (number < 0 || number >= _match.GroupCount)
			{
				value = null;
				return false;
			}
			value = All()[number];
			return true;
		}

		public IEnumerable<string> Keys
		{
			get
			{
				var keys = new List<string>();
				Group[] groups = All();
				for (int i = 0; i != groups.Length; ++i) keys.Add(groups[i].Name);
				return keys;
			}
		}

		public IEnumerable<Group> Values => new List<Group>(All());

		public IEnumerator GetEnumerator() => new List<Group>(All()).GetEnumerator();

		IEnumerator<Group> IEnumerable<Group>.GetEnumerator() => new List<Group>(All()).GetEnumerator();

		public void CopyTo(Array array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			Group[] groups = All();
			Array.Copy(groups, 0, array, arrayIndex, groups.Length);
		}

		public void CopyTo(Group[] array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			Group[] groups = All();
			Array.Copy(groups, 0, array, arrayIndex, groups.Length);
		}
	}

	/// <summary>
	/// All the matches of a pattern in a text.
	/// DEVIATION from .NET: the matches are searched when the collection is made, not one after the other as they
	/// are asked for.
	/// </summary>
	public class MatchCollection : IReadOnlyList<Match>, ICollection
	{
		private readonly List<Match> _matches;

		internal MatchCollection(List<Match> matches)
		{
			_matches = matches;
		}

		public int Count => _matches.Count;

		public bool IsReadOnly => true;

		public bool IsSynchronized => false;

		public object SyncRoot => this;

		public virtual Match this[int i]
		{
			get
			{
				if (i < 0 || i >= _matches.Count) throw new ArgumentOutOfRangeException(nameof(i));
				return _matches[i];
			}
		}

		public IEnumerator GetEnumerator() => _matches.GetEnumerator();

		IEnumerator<Match> IEnumerable<Match>.GetEnumerator() => _matches.GetEnumerator();

		public void CopyTo(Array array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			Match[] items = _matches.ToArray();
			Array.Copy(items, 0, array, arrayIndex, items.Length);
		}

		public void CopyTo(Match[] array, int arrayIndex)
		{
			if (array == null) throw new ArgumentNullException(nameof(array));
			_matches.CopyTo(array, arrayIndex);
		}
	}

	/// <summary>The text of a replacement with its <c>$</c> references read.</summary>
	internal sealed class RegexReplacement
	{
		private const int Before = -1;
		private const int After = -2;
		private const int Input = -3;

		// a text, or null with what to take from the match at the same index of _codes
		private readonly List<string?> _texts = new List<string?>();
		private readonly List<int> _codes = new List<int>();

		/// <summary>Whether the replacement is a text without references.</summary>
		internal readonly bool IsLiteral;
		internal readonly string Text;

		internal RegexReplacement(string text, Regex regex)
		{
			Text = text;
			if (text.IndexOf('$') < 0)
			{
				IsLiteral = true;
				return;
			}

			int count = regex.GroupCount;
			var literal = new StringBuilder();
			int i = 0;
			while (i < text.Length)
			{
				char c = text[i];
				if (c != '$' || i + 1 == text.Length)
				{
					literal.Append(c);
					++i;
					continue;
				}

				char next = text[i + 1];
				int code = int.MinValue;
				int after = i + 2;
				if (next == '$')
				{
					literal.Append('$');
					i += 2;
					continue;
				}
				else if (next == '&') code = 0;
				else if (next == '`') code = Before;
				else if (next == '\'') code = After;
				else if (next == '+') code = count - 1;
				else if (next == '_') code = Input;
				else if (next == '{')
				{
					int close = text.IndexOf('}', i + 2);
					if (close > i + 2)
					{
						int number = regex.GroupNumberFromName(text.Substring(i + 2, close - i - 2));
						if (number >= 0)
						{
							code = number;
							after = close + 1;
						}
					}
				}
				else if (next >= '0' && next <= '9')
				{
					// all the digits have to be the number of a group; for ECMAScript the longest number that is one
					bool ecma = (regex.Options & RegexOptions.ECMAScript) != 0;
					long number = 0;
					int at = i + 1;
					for (; at < text.Length && text[at] >= '0' && text[at] <= '9'; ++at)
					{
						number = number * 10 + (text[at] - '0');
						if (number >= count)
						{
							number = -1;
							break;
						}
						if (ecma)
						{
							code = (int)number;
							after = at + 1;
						}
					}
					if (!ecma && number >= 0)
					{
						code = (int)number;
						after = at;
					}
				}

				if (code == int.MinValue)
				{
					literal.Append('$');
					++i;
					continue;
				}

				if (literal.Length != 0)
				{
					_texts.Add(literal.ToString());
					_codes.Add(0);
					literal.Clear();
				}
				_texts.Add(null);
				_codes.Add(code);
				i = after;
			}

			if (literal.Length != 0)
			{
				_texts.Add(literal.ToString());
				_codes.Add(0);
			}
		}

		internal void Append(StringBuilder builder, Match match)
		{
			if (IsLiteral)
			{
				builder.Append(Text);
				return;
			}

			for (int i = 0; i != _texts.Count; ++i)
			{
				string? text = _texts[i];
				if (text != null)
				{
					builder.Append(text);
					continue;
				}

				int code = _codes[i];
				if (code >= 0) match.AppendGroup(builder, code);
				else if (code == Before) builder.Append(match.Text, 0, match.Index);
				else if (code == After) builder.Append(match.Text, match.Index + match.Length, match.Text.Length - match.Index - match.Length);
				else builder.Append(match.Text);
			}
		}
	}
}
