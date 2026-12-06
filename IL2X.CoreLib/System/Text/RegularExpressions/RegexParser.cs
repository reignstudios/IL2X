using System.Collections.Generic;
using System.Globalization;

namespace System.Text.RegularExpressions
{
	/// <summary>The error of a pattern that is not a regular expression.</summary>
	public sealed class RegexParseException : ArgumentException
	{
		internal RegexParseException(string pattern, int offset, string message)
			: base("Invalid pattern '" + pattern + "' at offset " + offset.ToString() + ". " + message)
		{
			Offset = offset;
		}

		/// <summary>Where in the pattern the error was found.</summary>
		public int Offset { get; }
	}

	/// <summary>One element of a parsed pattern.</summary>
	internal sealed class RegexNode
	{
		internal const int Empty = 0;
		internal const int Char = 1;
		internal const int Any = 2;
		internal const int Set = 3;
		internal const int Assert = 4;
		internal const int Group = 5;
		internal const int Concat = 6;
		internal const int Alternate = 7;
		internal const int Loop = 8;
		internal const int Backref = 9;
		internal const int Look = 10;

		internal const int LookAhead = 0;
		internal const int LookAheadNot = 1;
		internal const int LookBehind = 2;
		internal const int LookBehindNot = 3;
		internal const int Atomic = 4;

		internal int Kind;

		/// <summary>
		/// Char: the character; Any: 1 when new lines match too; Set: the index of the class; Assert: the instruction;
		/// Group: its number (-1 without capture); Backref: the number of the group; Look: its kind.
		/// </summary>
		internal int Value;
		internal bool IgnoreCase;
		internal int Min;
		internal int Max;
		internal bool Lazy;
		internal RegexNode? Child;
		internal List<RegexNode>? Children;

		internal RegexNode(int kind, int value = 0)
		{
			Kind = kind;
			Value = value;
		}

		/// <summary>The lowest count of characters this element matches.</summary>
		internal int MinLength()
		{
			switch (Kind)
			{
				case Char:
				case Any:
				case Set:
					return 1;
				case Group:
					return Child!.MinLength();
				case Concat:
				{
					long sum = 0;
					for (int i = 0; i != Children!.Count; ++i) sum += Children[i].MinLength();
					return sum > int.MaxValue ? int.MaxValue : (int)sum;
				}
				case Alternate:
				{
					int min = int.MaxValue;
					for (int i = 0; i != Children!.Count; ++i)
					{
						int length = Children[i].MinLength();
						if (length < min) min = length;
					}
					return min;
				}
				case Loop:
				{
					long all = (long)Min * Child!.MinLength();
					return all > int.MaxValue ? int.MaxValue : (int)all;
				}
				case Look:
					return Value == Atomic ? Child!.MinLength() : 0;
				default:
					return 0;
			}
		}

		/// <summary>The highest count of characters this element matches; -1 without a limit.</summary>
		internal int MaxLength()
		{
			switch (Kind)
			{
				case Char:
				case Any:
				case Set:
					return 1;
				case Group:
					return Child!.MaxLength();
				case Concat:
				{
					long sum = 0;
					for (int i = 0; i != Children!.Count; ++i)
					{
						int length = Children[i].MaxLength();
						if (length < 0) return -1;
						sum += length;
					}
					return sum > int.MaxValue ? -1 : (int)sum;
				}
				case Alternate:
				{
					int max = 0;
					for (int i = 0; i != Children!.Count; ++i)
					{
						int length = Children[i].MaxLength();
						if (length < 0) return -1;
						if (length > max) max = length;
					}
					return max;
				}
				case Loop:
				{
					int length = Child!.MaxLength();
					if (length == 0) return 0;
					if (length < 0 || Max < 0) return -1;
					long all = (long)Max * length;
					return all > int.MaxValue ? -1 : (int)all;
				}
				case Look:
					return Value == Atomic ? Child!.MaxLength() : 0;
				case Backref:
					return -1;
				default:
					return 0;
			}
		}
	}

	/// <summary>A set of characters: <c>[a-z]</c>, <c>\d</c>, <c>\p{L}</c>.</summary>
	internal sealed class RegexCharClass
	{
		internal const int Digit = 1;
		internal const int NotDigit = 2;
		internal const int Word = 4;
		internal const int NotWord = 8;
		internal const int Space = 16;
		internal const int NotSpace = 32;

		private const int CategoryNot = 1 << 30;

		internal const int WordCategories =
			(1 << (int)UnicodeCategory.UppercaseLetter) | (1 << (int)UnicodeCategory.LowercaseLetter) | (1 << (int)UnicodeCategory.TitlecaseLetter) |
			(1 << (int)UnicodeCategory.ModifierLetter) | (1 << (int)UnicodeCategory.OtherLetter) | (1 << (int)UnicodeCategory.NonSpacingMark) |
			(1 << (int)UnicodeCategory.SpacingCombiningMark) | (1 << (int)UnicodeCategory.DecimalDigitNumber) | (1 << (int)UnicodeCategory.ConnectorPunctuation);

		private const int SpaceCategories =
			(1 << (int)UnicodeCategory.SpaceSeparator) | (1 << (int)UnicodeCategory.LineSeparator) | (1 << (int)UnicodeCategory.ParagraphSeparator);

		internal bool Negate;
		internal bool Ecma;
		internal bool IgnoreCase;
		internal int Flags;
		internal RegexCharClass? Subtract;

		private readonly List<char> _ranges = new List<char>();
		private List<int>? _categories;
		private bool[]? _ascii;

		internal void AddRange(char first, char last)
		{
			_ranges.Add(first);
			_ranges.Add(last);
		}

		internal void AddCategories(int mask, bool not)
		{
			_categories ??= new List<int>();
			_categories.Add(not ? mask | CategoryNot : mask);
		}

		/// <summary>The table of the first 128 characters; nothing may be added after this.</summary>
		internal void Freeze()
		{
			if (Subtract != null) Subtract.Freeze();
			bool[] ascii = new bool[128];
			for (int i = 0; i != 128; ++i) ascii[i] = Test((char)i);
			_ascii = ascii;
		}

		internal bool Contains(char c)
		{
			bool[]? ascii = _ascii;
			if (ascii != null && c < 128) return ascii[c];
			return Test(c);
		}

		private bool Test(char c)
		{
			bool found = Has(c);
			if (!found && IgnoreCase)
			{
				char lower = char.ToLowerInvariant(c);
				if (lower != c) found = Has(lower);
				if (!found)
				{
					char upper = char.ToUpperInvariant(c);
					if (upper != c) found = Has(upper);
				}
			}
			if (Negate) found = !found;
			if (found && Subtract != null && Subtract.Contains(c)) return false;
			return found;
		}

		private bool Has(char c)
		{
			List<char> ranges = _ranges;
			for (int i = 0; i < ranges.Count; i += 2)
			{
				if (c >= ranges[i] && c <= ranges[i + 1]) return true;
			}

			int flags = Flags;
			if (flags != 0)
			{
				if ((flags & (Digit | NotDigit)) != 0)
				{
					bool digit = IsDigit(c, Ecma);
					if (digit ? (flags & Digit) != 0 : (flags & NotDigit) != 0) return true;
				}
				if ((flags & (Word | NotWord)) != 0)
				{
					bool word = IsWord(c, Ecma);
					if (word ? (flags & Word) != 0 : (flags & NotWord) != 0) return true;
				}
				if ((flags & (Space | NotSpace)) != 0)
				{
					bool space = IsSpace(c, Ecma);
					if (space ? (flags & Space) != 0 : (flags & NotSpace) != 0) return true;
				}
			}

			List<int>? categories = _categories;
			if (categories != null)
			{
				int bit = 1 << (int)char.GetUnicodeCategory(c);
				for (int i = 0; i != categories.Count; ++i)
				{
					int mask = categories[i];
					bool inside = (mask & bit) != 0;
					if ((mask & CategoryNot) != 0 ? !inside : inside) return true;
				}
			}
			return false;
		}

		internal static bool IsDigit(char c, bool ecma)
		{
			if (c < 128 || ecma) return c >= '0' && c <= '9';
			return char.GetUnicodeCategory(c) == UnicodeCategory.DecimalDigitNumber;
		}

		internal static bool IsWord(char c, bool ecma)
		{
			if (c < 128 || ecma) return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_';
			return (WordCategories & (1 << (int)char.GetUnicodeCategory(c))) != 0;
		}

		internal static bool IsSpace(char c, bool ecma)
		{
			if (c == ' ' || (c >= '\t' && c <= '\r')) return true;
			if (c < 128 || ecma) return false;
			return c == '\u0085' || (SpaceCategories & (1 << (int)char.GetUnicodeCategory(c))) != 0;
		}

		/// <summary>The categories of a name of <c>\p{name}</c>; 0 when it is not the name of a category.</summary>
		internal static int CategoryMask(string name)
		{
			switch (name)
			{
				case "L": return Mask(UnicodeCategory.UppercaseLetter, UnicodeCategory.OtherLetter);
				case "Lu": return Mask(UnicodeCategory.UppercaseLetter);
				case "Ll": return Mask(UnicodeCategory.LowercaseLetter);
				case "Lt": return Mask(UnicodeCategory.TitlecaseLetter);
				case "Lm": return Mask(UnicodeCategory.ModifierLetter);
				case "Lo": return Mask(UnicodeCategory.OtherLetter);
				case "M": return Mask(UnicodeCategory.NonSpacingMark, UnicodeCategory.EnclosingMark);
				case "Mn": return Mask(UnicodeCategory.NonSpacingMark);
				case "Mc": return Mask(UnicodeCategory.SpacingCombiningMark);
				case "Me": return Mask(UnicodeCategory.EnclosingMark);
				case "N": return Mask(UnicodeCategory.DecimalDigitNumber, UnicodeCategory.OtherNumber);
				case "Nd": return Mask(UnicodeCategory.DecimalDigitNumber);
				case "Nl": return Mask(UnicodeCategory.LetterNumber);
				case "No": return Mask(UnicodeCategory.OtherNumber);
				case "Z": return Mask(UnicodeCategory.SpaceSeparator, UnicodeCategory.ParagraphSeparator);
				case "Zs": return Mask(UnicodeCategory.SpaceSeparator);
				case "Zl": return Mask(UnicodeCategory.LineSeparator);
				case "Zp": return Mask(UnicodeCategory.ParagraphSeparator);
				case "C": return Mask(UnicodeCategory.Control, UnicodeCategory.PrivateUse) | Mask(UnicodeCategory.OtherNotAssigned);
				case "Cc": return Mask(UnicodeCategory.Control);
				case "Cf": return Mask(UnicodeCategory.Format);
				case "Cs": return Mask(UnicodeCategory.Surrogate);
				case "Co": return Mask(UnicodeCategory.PrivateUse);
				case "Cn": return Mask(UnicodeCategory.OtherNotAssigned);
				case "P": return Mask(UnicodeCategory.ConnectorPunctuation, UnicodeCategory.OtherPunctuation);
				case "Pc": return Mask(UnicodeCategory.ConnectorPunctuation);
				case "Pd": return Mask(UnicodeCategory.DashPunctuation);
				case "Ps": return Mask(UnicodeCategory.OpenPunctuation);
				case "Pe": return Mask(UnicodeCategory.ClosePunctuation);
				case "Pi": return Mask(UnicodeCategory.InitialQuotePunctuation);
				case "Pf": return Mask(UnicodeCategory.FinalQuotePunctuation);
				case "Po": return Mask(UnicodeCategory.OtherPunctuation);
				case "S": return Mask(UnicodeCategory.MathSymbol, UnicodeCategory.OtherSymbol);
				case "Sm": return Mask(UnicodeCategory.MathSymbol);
				case "Sc": return Mask(UnicodeCategory.CurrencySymbol);
				case "Sk": return Mask(UnicodeCategory.ModifierSymbol);
				case "So": return Mask(UnicodeCategory.OtherSymbol);
				default: return 0;
			}
		}

		private static int Mask(UnicodeCategory category) => 1 << (int)category;

		private static int Mask(UnicodeCategory first, UnicodeCategory last)
		{
			int mask = 0;
			for (int i = (int)first; i <= (int)last; ++i) mask |= 1 << i;
			return mask;
		}

		/// <summary>The characters of a named block of <c>\p{IsName}</c>; false when the block is not known.</summary>
		internal static bool Block(string name, out char first, out char last)
		{
			// DEVIATION from .NET: the common blocks only
			switch (name)
			{
				case "IsBasicLatin": first = '\u0000'; last = '\u007F'; return true;
				case "IsLatin-1Supplement": first = '\u0080'; last = '\u00FF'; return true;
				case "IsLatinExtended-A": first = '\u0100'; last = '\u017F'; return true;
				case "IsLatinExtended-B": first = '\u0180'; last = '\u024F'; return true;
				case "IsIPAExtensions": first = '\u0250'; last = '\u02AF'; return true;
				case "IsCombiningDiacriticalMarks": first = '\u0300'; last = '\u036F'; return true;
				case "IsGreek":
				case "IsGreekandCoptic": first = '\u0370'; last = '\u03FF'; return true;
				case "IsCyrillic": first = '\u0400'; last = '\u04FF'; return true;
				case "IsArmenian": first = '\u0530'; last = '\u058F'; return true;
				case "IsHebrew": first = '\u0590'; last = '\u05FF'; return true;
				case "IsArabic": first = '\u0600'; last = '\u06FF'; return true;
				case "IsDevanagari": first = '\u0900'; last = '\u097F'; return true;
				case "IsThai": first = '\u0E00'; last = '\u0E7F'; return true;
				case "IsGeneralPunctuation": first = '\u2000'; last = '\u206F'; return true;
				case "IsCurrencySymbols": first = '\u20A0'; last = '\u20CF'; return true;
				case "IsArrows": first = '\u2190'; last = '\u21FF'; return true;
				case "IsMathematicalOperators": first = '\u2200'; last = '\u22FF'; return true;
				case "IsBoxDrawing": first = '\u2500'; last = '\u257F'; return true;
				case "IsCJKSymbolsandPunctuation": first = '\u3000'; last = '\u303F'; return true;
				case "IsHiragana": first = '\u3040'; last = '\u309F'; return true;
				case "IsKatakana": first = '\u30A0'; last = '\u30FF'; return true;
				case "IsCJKUnifiedIdeographs": first = '\u4E00'; last = '\u9FFF'; return true;
				case "IsHangulSyllables": first = '\uAC00'; last = '\uD7AF'; return true;
				case "IsHighSurrogates": first = '\uD800'; last = '\uDB7F'; return true;
				case "IsLowSurrogates": first = '\uDC00'; last = '\uDFFF'; return true;
				case "IsPrivateUse":
				case "IsPrivateUseArea": first = '\uE000'; last = '\uF8FF'; return true;
				case "IsHalfwidthandFullwidthForms": first = '\uFF00'; last = '\uFFEF'; return true;
				default: first = '\0'; last = '\0'; return false;
			}
		}
	}

	/// <summary>Reads a pattern into its elements.</summary>
	internal sealed class RegexParser
	{
		private readonly string _pattern;
		private readonly RegexParser? _counted;
		private RegexOptions _options;
		private int _pos;
		private int _unnamed;
		private int _highest;
		private readonly List<string> _names = new List<string>();

		internal readonly List<RegexCharClass> Classes = new List<RegexCharClass>();

		private RegexParser(string pattern, RegexOptions options, RegexParser? counted)
		{
			_pattern = pattern;
			_options = options;
			_counted = counted;
		}

		/// <summary>
		/// The elements of a pattern. The groups without a name have the numbers from 1 in the order of their
		/// parentheses, the groups with a name follow.
		/// </summary>
		internal static RegexNode Parse(string pattern, RegexOptions options, out List<RegexCharClass> classes, out string[] groupNames)
		{
			// the first reading finds the groups, which is what the references of the second one need
			var counter = new RegexParser(pattern, options, null);
			counter.ParseAll();

			var parser = new RegexParser(pattern, options, counter);
			RegexNode root = parser.ParseAll();

			classes = parser.Classes;
			for (int i = 0; i != classes.Count; ++i) classes[i].Freeze();

			int count = counter.GroupCount;
			groupNames = new string[count];
			for (int i = 0; i != count; ++i) groupNames[i] = i.ToString();
			for (int i = 0; i != counter._names.Count; ++i) groupNames[counter._unnamed + 1 + i] = counter._names[i];
			return root;
		}

		private int GroupCount
		{
			get
			{
				int count = _unnamed + _names.Count;
				if (_highest > count) count = _highest;
				return count + 1;
			}
		}

		private Exception Error(string message) => new RegexParseException(_pattern, _pos, message);

		private bool Has(RegexOptions option) => (_options & option) != 0;

		private RegexNode ParseAll()
		{
			RegexNode root = ParseAlternation();
			if (_pos < _pattern.Length) throw Error("Too many )'s.");
			return root;
		}

		private RegexNode ParseAlternation()
		{
			RegexNode first = ParseConcat();
			if (_pos == _pattern.Length || _pattern[_pos] != '|') return first;

			var node = new RegexNode(RegexNode.Alternate);
			node.Children = new List<RegexNode>();
			node.Children.Add(first);
			while (_pos < _pattern.Length && _pattern[_pos] == '|')
			{
				++_pos;
				node.Children.Add(ParseConcat());
			}
			return node;
		}

		private RegexNode ParseConcat()
		{
			List<RegexNode>? list = null;
			RegexNode? single = null;
			while (true)
			{
				SkipSpace();
				if (_pos == _pattern.Length) break;
				char c = _pattern[_pos];
				if (c == '|' || c == ')') break;

				RegexNode? atom = ParseAtom();
				if (atom == null) continue;
				atom = ParseQuantifier(atom);

				if (single == null && list == null) single = atom;
				else
				{
					if (list == null)
					{
						list = new List<RegexNode>();
						list.Add(single!);
						single = null;
					}
					list.Add(atom);
				}
			}

			if (list != null)
			{
				var node = new RegexNode(RegexNode.Concat);
				node.Children = list;
				return node;
			}
			return single ?? new RegexNode(RegexNode.Empty);
		}

		/// <summary>Passes the white space and the comments of a pattern written with IgnorePatternWhitespace.</summary>
		private void SkipSpace()
		{
			if (!Has(RegexOptions.IgnorePatternWhitespace)) return;
			while (_pos < _pattern.Length)
			{
				char c = _pattern[_pos];
				if (c == ' ' || (c >= '\t' && c <= '\r')) ++_pos;
				else if (c == '#')
				{
					while (_pos < _pattern.Length && _pattern[_pos] != '\n') ++_pos;
				}
				else break;
			}
		}

		private RegexNode? ParseAtom()
		{
			char c = _pattern[_pos];
			switch (c)
			{
				case '(':
					return ParseGroup();
				case '[':
				{
					++_pos;
					RegexCharClass set = ParseClass();
					return SetNode(set);
				}
				case '.':
					++_pos;
					return new RegexNode(RegexNode.Any, Has(RegexOptions.Singleline) ? 1 : 0);
				case '^':
					++_pos;
					return new RegexNode(RegexNode.Assert, Has(RegexOptions.Multiline) ? RegexProgram.BolM : RegexProgram.Bol);
				case '$':
					++_pos;
					return new RegexNode(RegexNode.Assert, Has(RegexOptions.Multiline) ? RegexProgram.EolM : RegexProgram.Eol);
				case '\\':
					++_pos;
					return ParseEscape();
				case '*':
				case '+':
				case '?':
					throw Error("Quantifier '" + c.ToString() + "' following nothing.");
				case '{':
				{
					int min, max;
					int start = _pos;
					if (TryBraces(out min, out max))
					{
						_pos = start;
						throw Error("Quantifier '{' following nothing.");
					}
					++_pos;
					return CharNode(c);
				}
				default:
					++_pos;
					return CharNode(c);
			}
		}

		private RegexNode CharNode(char c)
		{
			var node = new RegexNode(RegexNode.Char, c);
			if (Has(RegexOptions.IgnoreCase))
			{
				char lower = char.ToLowerInvariant(c);
				if (lower != c || char.ToUpperInvariant(c) != c)
				{
					node.Value = lower;
					node.IgnoreCase = true;
				}
			}
			return node;
		}

		private RegexNode SetNode(RegexCharClass set)
		{
			set.IgnoreCase = Has(RegexOptions.IgnoreCase);
			Classes.Add(set);
			return new RegexNode(RegexNode.Set, Classes.Count - 1);
		}

		private RegexCharClass NewClass()
		{
			var set = new RegexCharClass();
			set.Ecma = Has(RegexOptions.ECMAScript);
			return set;
		}

		// ---- quantifiers ----

		private RegexNode ParseQuantifier(RegexNode atom)
		{
			SkipSpace();
			if (_pos == _pattern.Length) return atom;

			int min, max;
			char c = _pattern[_pos];
			if (c == '*') { min = 0; max = -1; ++_pos; }
			else if (c == '+') { min = 1; max = -1; ++_pos; }
			else if (c == '?') { min = 0; max = 1; ++_pos; }
			else if (c != '{' || !TryBraces(out min, out max)) return atom;

			var loop = new RegexNode(RegexNode.Loop);
			loop.Child = atom;
			loop.Min = min;
			loop.Max = max;
			if (_pos < _pattern.Length && _pattern[_pos] == '?')
			{
				loop.Lazy = true;
				++_pos;
			}

			SkipSpace();
			if (_pos < _pattern.Length)
			{
				c = _pattern[_pos];
				int start = _pos;
				if (c == '*' || c == '+' || c == '?' || (c == '{' && TryBraces(out min, out max)))
				{
					_pos = start;
					throw Error("Nested quantifier '" + c.ToString() + "'.");
				}
			}
			return loop;
		}

		/// <summary>Reads <c>{n}</c>, <c>{n,}</c> or <c>{n,m}</c>; the position stays when it is none of these.</summary>
		private bool TryBraces(out int min, out int max)
		{
			min = 0;
			max = 0;
			int at = _pos + 1;
			int length = _pattern.Length;

			int digits = at;
			long value = 0;
			while (at < length && _pattern[at] >= '0' && _pattern[at] <= '9')
			{
				value = value * 10 + (_pattern[at] - '0');
				if (value > int.MaxValue) throw Error("Capture group numbers must be less than or equal to Int32.MaxValue.");
				++at;
			}
			if (at == digits || at == length) return false;
			min = (int)value;

			if (_pattern[at] == '}') max = min;
			else if (_pattern[at] == ',')
			{
				++at;
				digits = at;
				value = 0;
				while (at < length && _pattern[at] >= '0' && _pattern[at] <= '9')
				{
					value = value * 10 + (_pattern[at] - '0');
					if (value > int.MaxValue) throw Error("Capture group numbers must be less than or equal to Int32.MaxValue.");
					++at;
				}
				if (at == length || _pattern[at] != '}') return false;
				max = at == digits ? -1 : (int)value;
			}
			else return false;

			if (max != -1 && max < min)
			{
				throw Error("Illegal {x,y} with x > y.");
			}
			_pos = at + 1;
			return true;
		}

		// ---- groups ----

		private RegexNode? ParseGroup()
		{
			int open = _pos;
			++_pos;
			RegexOptions saved = _options;

			int number = -1;
			int look = -1;
			bool capture = false;

			if (_pos < _pattern.Length && _pattern[_pos] == '?')
			{
				++_pos;
				if (_pos == _pattern.Length) throw Error("Unrecognized grouping construct.");
				char c = _pattern[_pos];
				if (c == ':') ++_pos;
				else if (c == '=') { ++_pos; look = RegexNode.LookAhead; }
				else if (c == '!') { ++_pos; look = RegexNode.LookAheadNot; }
				else if (c == '>') { ++_pos; look = RegexNode.Atomic; }
				else if (c == '#')
				{
					// a comment
					while (_pos < _pattern.Length && _pattern[_pos] != ')') ++_pos;
					if (_pos == _pattern.Length) throw Error("Unterminated (?#...) comment.");
					++_pos;
					return null;
				}
				else if (c == '<' && _pos + 1 < _pattern.Length && _pattern[_pos + 1] == '=') { _pos += 2; look = RegexNode.LookBehind; }
				else if (c == '<' && _pos + 1 < _pattern.Length && _pattern[_pos + 1] == '!') { _pos += 2; look = RegexNode.LookBehindNot; }
				else if (c == '<' || c == '\'')
				{
					++_pos;
					string name = ReadName(c == '<' ? '>' : '\'');
					number = NamedGroup(name);
					capture = true;
				}
				else if (c == '(')
				{
					// DEVIATION from .NET: no conditional expressions
					throw new NotSupportedException("IL2X: the conditional expressions of regular expressions, (?(test)yes|no), are not supported.");
				}
				else
				{
					// options: (?imnsx-imnsx) for the rest of the group, (?imnsx-imnsx:...) for a group of its own
					bool on = true;
					bool any = false;
					while (true)
					{
						if (_pos == _pattern.Length) throw Error("Unrecognized grouping construct.");
						c = _pattern[_pos];
						RegexOptions option;
						if (c == '-') { on = false; ++_pos; any = true; continue; }
						else if (c == '+') { on = true; ++_pos; any = true; continue; }
						else if (c == 'i' || c == 'I') option = RegexOptions.IgnoreCase;
						else if (c == 'm' || c == 'M') option = RegexOptions.Multiline;
						else if (c == 'n' || c == 'N') option = RegexOptions.ExplicitCapture;
						else if (c == 's' || c == 'S') option = RegexOptions.Singleline;
						else if (c == 'x' || c == 'X') option = RegexOptions.IgnorePatternWhitespace;
						else break;

						if (on) _options |= option;
						else _options &= ~option;
						any = true;
						++_pos;
					}

					if (!any) throw Error("Unrecognized grouping construct.");
					if (c == ')')
					{
						// the options stay until the end of the group around
						++_pos;
						return null;
					}
					if (c != ':') throw Error("Unrecognized grouping construct.");
					++_pos;

					RegexNode scoped = ParseAlternation();
					CloseGroup(open);
					_options = saved;
					return scoped;
				}
			}
			else if (!Has(RegexOptions.ExplicitCapture))
			{
				number = ++_unnamed;
				capture = true;
			}

			RegexNode body = ParseAlternation();
			CloseGroup(open);
			_options = saved;

			if (look >= 0)
			{
				var node = new RegexNode(RegexNode.Look, look);
				node.Child = body;
				return node;
			}
			if (!capture) return Wrap(body);

			var group = new RegexNode(RegexNode.Group, number);
			group.Child = body;
			return group;
		}

		/// <summary>A group without capture; it keeps a quantifier after it on the whole group.</summary>
		private static RegexNode Wrap(RegexNode body)
		{
			if (body.Kind != RegexNode.Concat && body.Kind != RegexNode.Alternate) return body;
			var group = new RegexNode(RegexNode.Group, -1);
			group.Child = body;
			return group;
		}

		private void CloseGroup(int open)
		{
			if (_pos == _pattern.Length || _pattern[_pos] != ')')
			{
				_pos = open;
				throw Error("Not enough )'s.");
			}
			++_pos;
		}

		private string ReadName(char close)
		{
			int start = _pos;
			while (_pos < _pattern.Length && _pattern[_pos] != close)
			{
				char c = _pattern[_pos];
				if (c == '-')
				{
					// DEVIATION from .NET: no balancing groups
					throw new NotSupportedException("IL2X: the balancing groups of regular expressions, (?<name1-name2>...), are not supported.");
				}
				if (!RegexCharClass.IsWord(c, false)) throw Error("Invalid group name: Group names must begin with a word character.");
				++_pos;
			}
			if (_pos == _pattern.Length || _pos == start) throw Error("Invalid group name: Group names must begin with a word character.");
			string name = _pattern.Substring(start, _pos - start);
			++_pos;
			return name;
		}

		private static bool IsNumber(string name, out int number)
		{
			number = 0;
			for (int i = 0; i != name.Length; ++i)
			{
				char c = name[i];
				if (c < '0' || c > '9') return false;
				if (number > (int.MaxValue - 9) / 10) return false;
				number = number * 10 + (c - '0');
			}
			return true;
		}

		/// <summary>The number of a group with a name.</summary>
		private int NamedGroup(string name)
		{
			int number;
			if (IsNumber(name, out number))
			{
				if (number == 0) throw Error("Capture number cannot be zero.");
				if (number > _highest) _highest = number;
				return number;
			}
			if (name[0] >= '0' && name[0] <= '9') throw Error("Invalid group name: Group names must begin with a word character.");

			if (_counted == null)
			{
				int index = _names.IndexOf(name);
				if (index < 0)
				{
					_names.Add(name);
					index = _names.Count - 1;
				}
				return index;
			}
			return _counted._unnamed + 1 + _counted._names.IndexOf(name);
		}

		// ---- escapes ----

		private RegexNode ParseEscape()
		{
			if (_pos == _pattern.Length) throw Error("Illegal \\ at end of pattern.");
			char c = _pattern[_pos];
			switch (c)
			{
				case 'd': ++_pos; return FlagNode(RegexCharClass.Digit);
				case 'D': ++_pos; return FlagNode(RegexCharClass.NotDigit);
				case 'w': ++_pos; return FlagNode(RegexCharClass.Word);
				case 'W': ++_pos; return FlagNode(RegexCharClass.NotWord);
				case 's': ++_pos; return FlagNode(RegexCharClass.Space);
				case 'S': ++_pos; return FlagNode(RegexCharClass.NotSpace);
				case 'p':
				case 'P':
				{
					++_pos;
					RegexCharClass set = NewClass();
					ParseProperty(set, c == 'P');
					return SetNode(set);
				}
				case 'b': ++_pos; return new RegexNode(RegexNode.Assert, Has(RegexOptions.ECMAScript) ? RegexProgram.WordBEcma : RegexProgram.WordB);
				case 'B': ++_pos; return new RegexNode(RegexNode.Assert, Has(RegexOptions.ECMAScript) ? RegexProgram.NotWordBEcma : RegexProgram.NotWordB);
				case 'A': ++_pos; return new RegexNode(RegexNode.Assert, RegexProgram.Bol);
				case 'Z': ++_pos; return new RegexNode(RegexNode.Assert, RegexProgram.Eol);
				case 'z': ++_pos; return new RegexNode(RegexNode.Assert, RegexProgram.End);
				case 'G': ++_pos; return new RegexNode(RegexNode.Assert, RegexProgram.Start);
				case 'k':
				{
					++_pos;
					if (_pos == _pattern.Length || (_pattern[_pos] != '<' && _pattern[_pos] != '\'')) throw Error("Malformed \\k<...> named back reference.");
					char close = _pattern[_pos] == '<' ? '>' : '\'';
					++_pos;
					int start = _pos;
					while (_pos < _pattern.Length && _pattern[_pos] != close) ++_pos;
					if (_pos == _pattern.Length || _pos == start) throw Error("Malformed \\k<...> named back reference.");
					string name = _pattern.Substring(start, _pos - start);
					++_pos;
					if (_counted == null) return new RegexNode(RegexNode.Empty);

					int number;
					if (IsNumber(name, out number))
					{
						if (number >= _counted.GroupCount) throw Error("Reference to undefined group number " + name + ".");
					}
					else
					{
						int index = _counted._names.IndexOf(name);
						if (index < 0) throw Error("Reference to undefined group name '" + name + "'.");
						number = _counted._unnamed + 1 + index;
					}
					return BackrefNode(number);
				}
			}

			if (c >= '1' && c <= '9')
			{
				// a number that is a group is a reference; a number of one digit has to be one
				int start = _pos;
				long value = 0;
				while (_pos < _pattern.Length && _pattern[_pos] >= '0' && _pattern[_pos] <= '9' && value <= int.MaxValue)
				{
					value = value * 10 + (_pattern[_pos] - '0');
					++_pos;
				}
				if (_counted == null) return new RegexNode(RegexNode.Empty);
				if (value < _counted.GroupCount) return BackrefNode((int)value);
				if (value <= 9)
				{
					throw Error("Reference to undefined group number " + value.ToString() + ".");
				}
				_pos = start;
				return CharNode(ScanOctal());
			}

			return CharNode(ScanCharEscape(false));
		}

		private RegexNode BackrefNode(int number)
		{
			var node = new RegexNode(RegexNode.Backref, number);
			node.IgnoreCase = Has(RegexOptions.IgnoreCase);
			return node;
		}

		private RegexNode FlagNode(int flag)
		{
			RegexCharClass set = NewClass();
			set.Flags = flag;
			Classes.Add(set);
			return new RegexNode(RegexNode.Set, Classes.Count - 1);
		}

		/// <summary>Reads the name of <c>\p{name}</c> into a class.</summary>
		private void ParseProperty(RegexCharClass set, bool not)
		{
			if (_pos == _pattern.Length || _pattern[_pos] != '{') throw Error("Malformed \\p{X} character escape.");
			int close = _pattern.IndexOf('}', _pos);
			if (close < 0 || close == _pos + 1) throw Error("Malformed \\p{X} character escape.");
			string name = _pattern.Substring(_pos + 1, close - _pos - 1);

			int mask = RegexCharClass.CategoryMask(name);
			if (mask != 0) set.AddCategories(mask, not);
			else
			{
				char first, last;
				if (!RegexCharClass.Block(name, out first, out last)) throw Error("Unknown property '" + name + "'.");
				if (!not) set.AddRange(first, last);
				else
				{
					if (first != '\0') set.AddRange('\0', (char)(first - 1));
					if (last != '\uFFFF') set.AddRange((char)(last + 1), '\uFFFF');
				}
			}
			_pos = close + 1;
		}

		private char ScanOctal()
		{
			int value = 0;
			int count = 0;
			while (count < 3 && _pos < _pattern.Length && _pattern[_pos] >= '0' && _pattern[_pos] <= '7')
			{
				value = value * 8 + (_pattern[_pos] - '0');
				++_pos;
				++count;
			}
			return (char)(value & 0xFF);
		}

		private char ScanHex(int digits)
		{
			if (_pos + digits > _pattern.Length) throw Error("Insufficient or invalid hexadecimal digits.");
			int value = 0;
			for (int i = 0; i != digits; ++i)
			{
				char c = _pattern[_pos];
				int digit;
				if (c >= '0' && c <= '9') digit = c - '0';
				else if (c >= 'a' && c <= 'f') digit = c - 'a' + 10;
				else if (c >= 'A' && c <= 'F') digit = c - 'A' + 10;
				else throw Error("Insufficient or invalid hexadecimal digits.");
				value = value * 16 + digit;
				++_pos;
			}
			return (char)value;
		}

		/// <summary>The character of an escape; the position is at the character after the backslash.</summary>
		private char ScanCharEscape(bool inClass)
		{
			char c = _pattern[_pos];
			++_pos;
			switch (c)
			{
				case 'a': return '\u0007';
				case 'b': return '\b';
				case 'e': return '\u001B';
				case 'f': return '\f';
				case 'n': return '\n';
				case 'r': return '\r';
				case 't': return '\t';
				case 'v': return '\u000B';
				case 'x': return ScanHex(2);
				case 'u': return ScanHex(4);
				case 'c':
				{
					if (_pos == _pattern.Length) throw Error("Missing control character.");
					char control = _pattern[_pos];
					++_pos;
					if (control >= 'a' && control <= 'z') control = (char)(control - ('a' - 'A'));
					control = (char)(control - '@');
					if (control >= ' ') throw Error("Unrecognized control character.");
					return control;
				}
			}

			if (c >= '0' && c <= '7')
			{
				--_pos;
				return ScanOctal();
			}
			if (c == '_' || (c < 128 ? RegexCharClass.IsWord(c, true) : char.IsLetterOrDigit(c)))
			{
				--_pos;
				throw Error("Unrecognized escape sequence \\" + c.ToString() + ".");
			}
			return c;
		}

		// ---- classes ----

		/// <summary>Reads a class; the position is after its '['.</summary>
		private RegexCharClass ParseClass()
		{
			int open = _pos - 1;
			RegexCharClass set = NewClass();
			if (_pos < _pattern.Length && _pattern[_pos] == '^')
			{
				set.Negate = true;
				++_pos;
			}

			bool first = true;
			while (true)
			{
				if (_pos == _pattern.Length)
				{
					_pos = open;
					throw Error("Unterminated [] set.");
				}

				char c = _pattern[_pos];
				if (c == ']' && !first)
				{
					++_pos;
					return set;
				}
				first = false;
				++_pos;

				bool single = true;
				if (c == '\\')
				{
					if (_pos == _pattern.Length) throw Error("Illegal \\ at end of pattern.");
					char e = _pattern[_pos];
					single = false;
					if (e == 'd') { set.Flags |= RegexCharClass.Digit; ++_pos; }
					else if (e == 'D') { set.Flags |= RegexCharClass.NotDigit; ++_pos; }
					else if (e == 'w') { set.Flags |= RegexCharClass.Word; ++_pos; }
					else if (e == 'W') { set.Flags |= RegexCharClass.NotWord; ++_pos; }
					else if (e == 's') { set.Flags |= RegexCharClass.Space; ++_pos; }
					else if (e == 'S') { set.Flags |= RegexCharClass.NotSpace; ++_pos; }
					else if (e == 'p' || e == 'P')
					{
						++_pos;
						ParseProperty(set, e == 'P');
					}
					else if (e == '-')
					{
						++_pos;
						c = '-';
						single = true;
					}
					else
					{
						c = ScanCharEscape(true);
						single = true;
					}
				}
				else if (c == '-' && _pos < _pattern.Length && _pattern[_pos] == '[')
				{
					// the rest is a class taken away from this one: [a-z-[aeiou]]
					++_pos;
					set.Subtract = ParseClass();
					if (_pos == _pattern.Length || _pattern[_pos] != ']') throw Error("A subtraction must be the last element in a character class.");
					++_pos;
					return set;
				}

				if (!single) continue;

				// a range?
				if (_pos + 1 < _pattern.Length && _pattern[_pos] == '-' && _pattern[_pos + 1] != ']')
				{
					if (_pattern[_pos + 1] == '[')
					{
						// a character followed by a subtraction
						set.AddRange(c, c);
						continue;
					}

					++_pos;
					char last = _pattern[_pos];
					++_pos;
					if (last == '\\')
					{
						if (_pos == _pattern.Length) throw Error("Illegal \\ at end of pattern.");
						char e = _pattern[_pos];
						if (e == 'd' || e == 'D' || e == 'w' || e == 'W' || e == 's' || e == 'S' || e == 'p' || e == 'P')
						{
							throw Error("Cannot include class \\" + e.ToString() + " in character range.");
						}
						last = ScanCharEscape(true);
					}
					if (last < c) throw Error("[x-y] range in reverse order.");
					set.AddRange(c, last);
				}
				else set.AddRange(c, c);
			}
		}

		/// <summary>The text of a pattern without its escapes (<see cref="Regex.Unescape"/>).</summary>
		internal static string Unescape(string text)
		{
			if (text.IndexOf('\\') < 0) return text;
			var parser = new RegexParser(text, RegexOptions.None, null);
			var result = new StringBuilder(text.Length);
			while (parser._pos < text.Length)
			{
				char c = text[parser._pos];
				++parser._pos;
				if (c != '\\') result.Append(c);
				else
				{
					if (parser._pos == text.Length) throw parser.Error("Illegal \\ at end of pattern.");
					result.Append(parser.ScanCharEscape(false));
				}
			}
			return result.ToString();
		}
	}
}
