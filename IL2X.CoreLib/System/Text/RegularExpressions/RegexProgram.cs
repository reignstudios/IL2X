using System.Collections.Generic;

namespace System.Text.RegularExpressions
{
	/// <summary>
	/// A pattern as instructions for <see cref="RegexRunner"/>. Each instruction has three numbers: what to do and
	/// two values.
	/// </summary>
	internal sealed class RegexProgram
	{
		internal const int Char = 0;
		internal const int CharIgnoreCase = 1;
		internal const int Any = 2;
		internal const int AnyAll = 3;
		internal const int Set = 4;
		internal const int Bol = 5;
		internal const int BolM = 6;
		internal const int Eol = 7;
		internal const int EolM = 8;
		internal const int End = 9;
		internal const int Start = 10;
		internal const int WordB = 11;
		internal const int NotWordB = 12;
		internal const int WordBEcma = 13;
		internal const int NotWordBEcma = 14;
		internal const int Save = 15;
		internal const int Split = 16;
		internal const int Jump = 17;
		internal const int Backref = 18;
		internal const int BackrefIgnoreCase = 19;
		internal const int Mark = 20;
		internal const int Progress = 21;
		internal const int Look = 22;
		internal const int Greedy = 23;
		internal const int Match = 24;

		internal const int Size = 3;

		// what the instructions may take in memory; a pattern like (a{1000}){1000} would need more
		private const int Limit = 6000000;

		internal int[] Code = new int[96];
		internal int Length;
		internal RegexCharClass[] Classes;
		internal string[] GroupNames;
		internal int MarkCount;
		internal bool Ecma;

		/// <summary>The character every match starts with; -1 when there is no such character.</summary>
		internal int FirstChar = -1;

		/// <summary>The instruction a match can only start with at one place (<see cref="Bol"/>, <see cref="Start"/>); -1 otherwise.</summary>
		internal int Anchor = -1;

		internal RegexProgram(string pattern, RegexOptions options)
		{
			List<RegexCharClass> classes;
			RegexNode root = RegexParser.Parse(pattern, options, out classes, out GroupNames);
			Classes = classes.ToArray();
			Ecma = (options & RegexOptions.ECMAScript) != 0;

			Emit(Save, 0, 0);
			EmitNode(root);
			Emit(Save, 1, 0);
			Emit(Match, 0, 0);

			// what a match starts with
			RegexNode first = root;
			while (true)
			{
				if (first.Kind == RegexNode.Concat) first = first.Children![0];
				else if (first.Kind == RegexNode.Group) first = first.Child!;
				else if (first.Kind == RegexNode.Loop && first.Min > 0) first = first.Child!;
				else break;
			}
			if (first.Kind == RegexNode.Char && !first.IgnoreCase) FirstChar = first.Value;
			else if (first.Kind == RegexNode.Assert && (first.Value == Bol || first.Value == Start)) Anchor = first.Value;
		}

		private int Emit(int instruction, int a, int b)
		{
			int at = Length;
			if (at + Size > Code.Length)
			{
				if (at >= Limit) throw new NotSupportedException("IL2X: the regular expression is too large.");
				Array.Resize(ref Code, Code.Length * 2);
			}
			Code[at] = instruction;
			Code[at + 1] = a;
			Code[at + 2] = b;
			Length = at + Size;
			return at;
		}

		private static bool IsSingle(RegexNode node) => node.Kind == RegexNode.Char || node.Kind == RegexNode.Any || node.Kind == RegexNode.Set;

		private void EmitNode(RegexNode node)
		{
			switch (node.Kind)
			{
				case RegexNode.Empty:
					break;

				case RegexNode.Char:
					Emit(node.IgnoreCase ? CharIgnoreCase : Char, node.Value, 0);
					break;

				case RegexNode.Any:
					Emit(node.Value != 0 ? AnyAll : Any, 0, 0);
					break;

				case RegexNode.Set:
					Emit(Set, node.Value, 0);
					break;

				case RegexNode.Assert:
					Emit(node.Value, 0, 0);
					break;

				case RegexNode.Backref:
					Emit(node.IgnoreCase ? BackrefIgnoreCase : Backref, node.Value, 0);
					break;

				case RegexNode.Group:
					if (node.Value < 0) EmitNode(node.Child!);
					else
					{
						Emit(Save, node.Value * 2, 0);
						EmitNode(node.Child!);
						Emit(Save, node.Value * 2 + 1, 0);
					}
					break;

				case RegexNode.Concat:
					for (int i = 0; i != node.Children!.Count; ++i) EmitNode(node.Children[i]);
					break;

				case RegexNode.Alternate:
				{
					List<RegexNode> branches = node.Children!;
					var ends = new List<int>();
					for (int i = 0; i != branches.Count; ++i)
					{
						if (i == branches.Count - 1) EmitNode(branches[i]);
						else
						{
							int split = Emit(Split, 0, 0);
							EmitNode(branches[i]);
							ends.Add(Emit(Jump, 0, 0));
							Code[split + 1] = split + Size;
							Code[split + 2] = Length;
						}
					}
					for (int i = 0; i != ends.Count; ++i) Code[ends[i] + 1] = Length;
					break;
				}

				case RegexNode.Look:
				{
					// the second instruction has how long what is looked at can be
					int look = Emit(Look, node.Value, 0);
					Emit(Look, node.Child!.MinLength(), node.Child.MaxLength());
					EmitNode(node.Child!);
					Emit(Match, 0, 0);
					Code[look + 2] = Length;
					break;
				}

				case RegexNode.Loop:
					EmitLoop(node);
					break;
			}
		}

		private void EmitLoop(RegexNode node)
		{
			RegexNode child = node.Child!;
			int min = node.Min;
			int max = node.Max;

			// one character again and again: one instruction that counts
			if (!node.Lazy && IsSingle(child))
			{
				Emit(Greedy, min, max);
				EmitNode(child);
				return;
			}

			for (int i = 0; i != min; ++i) EmitNode(child);

			if (max < 0)
			{
				// a body that can match nothing must not go around for ever
				bool nullable = child.MinLength() == 0;
				int split = Emit(Split, 0, 0);
				int body = Length;
				int mark = 0;
				if (nullable)
				{
					mark = MarkCount++;
					Emit(Mark, mark, 0);
				}
				EmitNode(child);
				int progress = nullable ? Emit(Progress, mark, 0) : -1;
				Emit(Jump, split, 0);

				Code[split + 1] = node.Lazy ? Length : body;
				Code[split + 2] = node.Lazy ? body : Length;
				if (nullable) Code[progress + 2] = Length;
			}
			else if (max > min)
			{
				var splits = new List<int>();
				for (int i = min; i != max; ++i)
				{
					splits.Add(Emit(Split, 0, 0));
					EmitNode(child);
				}
				for (int i = 0; i != splits.Count; ++i)
				{
					int split = splits[i];
					Code[split + 1] = node.Lazy ? Length : split + Size;
					Code[split + 2] = node.Lazy ? split + Size : Length;
				}
			}
		}
	}

	/// <summary>
	/// Runs a <see cref="RegexProgram"/> on a text. It tries the ways of a pattern one after the other and goes back
	/// to the last choice when one fails; the choices are on a stack of its own, not on the one of the thread, so
	/// long texts do not overflow it.
	/// </summary>
	internal sealed class RegexRunner
	{
		private readonly RegexProgram _program;
		private readonly int[] _code;
		private readonly RegexCharClass[] _classes;
		private readonly int[] _marks;

		private string _text = "";
		private int _begin;
		private int _end;
		private int _startat;

		// three numbers for each entry: an instruction and a position to continue with (a choice), or a value to put back
		private int[] _stack = new int[96];
		private int _top;

		private const int RestoreCapture = -1;
		private const int RestoreMark = -2;
		private const int Backoff = -10;

		/// <summary>The start and the end of each group of the last match; -1 for a group that did not take part.</summary>
		internal readonly int[] Captures;

		internal RegexRunner(RegexProgram program)
		{
			_program = program;
			_code = program.Code;
			_classes = program.Classes;
			_marks = new int[program.MarkCount];
			Captures = new int[program.GroupNames.Length * 2];
		}

		/// <summary>Finds the first match that starts at <paramref name="startat"/> or later in the text from begin to end.</summary>
		internal bool Scan(string text, int begin, int end, int startat)
		{
			_text = text;
			_begin = begin;
			_end = end;
			_startat = startat;

			int[] captures = Captures;
			int first = _program.FirstChar;
			int anchor = _program.Anchor;

			for (int start = startat; start <= end; ++start)
			{
				if (first >= 0)
				{
					start = text.IndexOf((char)first, start, end - start);
					if (start < 0) return false;
				}

				for (int i = 0; i != captures.Length; ++i) captures[i] = -1;
				_top = 0;
				if (Run(0, start, -1) >= 0) return true;

				// a pattern that starts with \A or \G has one place only
				if (anchor >= 0) return false;
			}
			return false;
		}

		private void Push(int a, int b, int c)
		{
			int top = _top;
			if (top + 3 > _stack.Length) Array.Resize(ref _stack, _stack.Length * 2);
			_stack[top] = a;
			_stack[top + 1] = b;
			_stack[top + 2] = c;
			_top = top + 3;
		}

		/// <summary>Takes the entries above a height off and puts the values they kept back.</summary>
		private void Unwind(int height)
		{
			int[] stack = _stack;
			while (_top > height)
			{
				_top -= 3;
				int kind = stack[_top];
				if (kind == RestoreCapture) Captures[stack[_top + 1]] = stack[_top + 2];
				else if (kind == RestoreMark) _marks[stack[_top + 1]] = stack[_top + 2];
			}
		}

		/// <summary>Takes the choices above a height off: what was matched there is final, the values to put back stay.</summary>
		private void Commit(int height)
		{
			int[] stack = _stack;
			int to = height;
			for (int from = height; from < _top; from += 3)
			{
				int kind = stack[from];
				if (kind != RestoreCapture && kind != RestoreMark) continue;
				stack[to] = kind;
				stack[to + 1] = stack[from + 1];
				stack[to + 2] = stack[from + 2];
				to += 3;
			}
			_top = to;
		}

		private bool IsWordAt(int position, bool ecma)
		{
			return position >= _begin && position < _end && RegexCharClass.IsWord(_text[position], ecma);
		}

		private bool MatchOne(int pc, char c)
		{
			int[] code = _code;
			switch (code[pc])
			{
				case RegexProgram.Char: return c == code[pc + 1];
				case RegexProgram.CharIgnoreCase: return c == code[pc + 1] || char.ToLowerInvariant(c) == code[pc + 1];
				case RegexProgram.Any: return c != '\n';
				case RegexProgram.AnyAll: return true;
				default: return _classes[code[pc + 1]].Contains(c);
			}
		}

		/// <summary>
		/// Runs the instructions from one of them at a position of the text. The result is the position after the
		/// match, or -1 with everything as it was before.
		/// </summary>
		/// <param name="requiredEnd">Where the match has to end; -1 for anywhere.</param>
		private int Run(int pc, int pos, int requiredEnd)
		{
			int[] code = _code;
			string text = _text;
			int end = _end;
			int floor = _top;

			while (true)
			{
				// an instruction that matches continues the loop; one that does not leaves the switch
				switch (code[pc])
				{
					case RegexProgram.Char:
						if (pos < end && text[pos] == code[pc + 1])
						{
							++pos;
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.CharIgnoreCase:
						if (pos < end && (text[pos] == code[pc + 1] || char.ToLowerInvariant(text[pos]) == code[pc + 1]))
						{
							++pos;
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.Any:
						if (pos < end && text[pos] != '\n')
						{
							++pos;
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.AnyAll:
						if (pos < end)
						{
							++pos;
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.Set:
						if (pos < end && _classes[code[pc + 1]].Contains(text[pos]))
						{
							++pos;
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.Bol:
						if (pos == _begin)
						{
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.BolM:
						if (pos == _begin || text[pos - 1] == '\n')
						{
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.Eol:
						if (pos == end || (pos == end - 1 && text[pos] == '\n'))
						{
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.EolM:
						if (pos == end || text[pos] == '\n')
						{
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.End:
						if (pos == end)
						{
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.Start:
						if (pos == _startat)
						{
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.WordB:
						if (IsWordAt(pos - 1, false) != IsWordAt(pos, false))
						{
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.NotWordB:
						if (IsWordAt(pos - 1, false) == IsWordAt(pos, false))
						{
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.WordBEcma:
						if (IsWordAt(pos - 1, true) != IsWordAt(pos, true))
						{
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.NotWordBEcma:
						if (IsWordAt(pos - 1, true) == IsWordAt(pos, true))
						{
							pc += RegexProgram.Size;
							continue;
						}
						break;

					case RegexProgram.Save:
					{
						int slot = code[pc + 1];
						Push(RestoreCapture, slot, Captures[slot]);
						Captures[slot] = pos;
						pc += RegexProgram.Size;
						continue;
					}

					case RegexProgram.Split:
						Push(code[pc + 2], pos, 0);
						pc = code[pc + 1];
						continue;

					case RegexProgram.Jump:
						pc = code[pc + 1];
						continue;

					case RegexProgram.Backref:
					case RegexProgram.BackrefIgnoreCase:
					{
						int group = code[pc + 1];
						int from = Captures[group * 2];
						int to = Captures[group * 2 + 1];
						if (from < 0 || to < from)
						{
							// a group that did not take part: no match (nothing to match for ECMAScript)
							if (_program.Ecma)
							{
								pc += RegexProgram.Size;
								continue;
							}
							break;
						}

						int length = to - from;
						if (length > end - pos) break;
						bool same = true;
						if (code[pc] == RegexProgram.Backref)
						{
							for (int i = 0; i != length; ++i)
							{
								if (text[from + i] != text[pos + i]) { same = false; break; }
							}
						}
						else
						{
							for (int i = 0; i != length; ++i)
							{
								if (char.ToLowerInvariant(text[from + i]) != char.ToLowerInvariant(text[pos + i])) { same = false; break; }
							}
						}
						if (same)
						{
							pos += length;
							pc += RegexProgram.Size;
							continue;
						}
						break;
					}

					case RegexProgram.Mark:
					{
						int mark = code[pc + 1];
						Push(RestoreMark, mark, _marks[mark]);
						_marks[mark] = pos;
						pc += RegexProgram.Size;
						continue;
					}

					case RegexProgram.Progress:
						// a time around that matched nothing is the last one
						if (pos != _marks[code[pc + 1]]) pc += RegexProgram.Size;
						else pc = code[pc + 2];
						continue;

					case RegexProgram.Greedy:
					{
						int min = code[pc + 1];
						int max = code[pc + 2];
						int limit = end - pos;
						if (max >= 0 && max < limit) limit = max;

						int item = pc + RegexProgram.Size;
						int count = 0;
						int kind = code[item];
						if (kind == RegexProgram.AnyAll) count = limit;
						else if (kind == RegexProgram.Set)
						{
							RegexCharClass set = _classes[code[item + 1]];
							while (count < limit && set.Contains(text[pos + count])) ++count;
						}
						else
						{
							while (count < limit && MatchOne(item, text[pos + count])) ++count;
						}
						if (count < min) break;

						// as many as there are; one less each time the rest of the pattern does not match
						pc = item + RegexProgram.Size;
						if (count > min) Push(Backoff - pc, pos + min, pos + count - 1);
						pos += count;
						continue;
					}

					case RegexProgram.Look:
					{
						int kind = code[pc + 1];
						int body = pc + RegexProgram.Size * 2;
						int height = _top;
						int found;
						if (kind == RegexNode.LookBehind || kind == RegexNode.LookBehindNot)
						{
							// DEVIATION from .NET, which matches the pattern of a look behind from right to left: the
							// starts before the position are tried, the nearest first
							int shortest = code[pc + RegexProgram.Size + 1];
							int longest = code[pc + RegexProgram.Size + 2];
							int lowest = longest < 0 || longest > pos - _begin ? _begin : pos - longest;
							found = -1;
							for (int start = pos - shortest; start >= lowest; --start)
							{
								found = Run(body, start, pos);
								if (found >= 0) break;
							}
						}
						else found = Run(body, pos, -1);

						if (kind == RegexNode.LookAheadNot || kind == RegexNode.LookBehindNot)
						{
							if (found >= 0)
							{
								Unwind(height);
								break;
							}
							pc = code[pc + 2];
							continue;
						}
						if (found < 0) break;

						// the groups of what was seen stay, its choices do not
						Commit(height);
						if (kind == RegexNode.Atomic) pos = found;
						pc = code[pc + 2];
						continue;
					}

					case RegexProgram.Match:
						if (requiredEnd < 0 || pos == requiredEnd) return pos;
						break;
				}

				// no match here: back to the last choice
				int[] stack = _stack;
				while (true)
				{
					if (_top == floor) return -1;
					_top -= 3;
					int kind = stack[_top];
					if (kind >= 0)
					{
						pc = kind;
						pos = stack[_top + 1];
						break;
					}
					if (kind == RestoreCapture) Captures[stack[_top + 1]] = stack[_top + 2];
					else if (kind == RestoreMark) _marks[stack[_top + 1]] = stack[_top + 2];
					else
					{
						pc = Backoff - kind;
						pos = stack[_top + 2];
						if (pos > stack[_top + 1])
						{
							stack[_top + 2] = pos - 1;
							_top += 3;
						}
						break;
					}
				}
			}
		}
	}
}
