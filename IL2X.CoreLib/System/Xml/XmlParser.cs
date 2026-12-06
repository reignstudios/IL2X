using System.Collections.Generic;
using System.Text;

namespace System.Xml
{
	/// <summary>
	/// Reads the text of an XML document into the nodes of an <see cref="XmlDocument"/>. See XmlNode.cs for
	/// what it does not understand.
	///
	/// Like XmlDocument.LoadXml of .NET it leaves the text as it is written: line ends are not made the same
	/// and the values of attributes keep their tabs and line ends. What .NET refuses is refused here with
	/// the same message at the same place, with these exceptions:
	/// - A character reference above U+10FFFF is an XmlException (.NET: an ArgumentException).
	/// - Names follow the fifth edition of XML 1.0, which allows more letters than the tables of .NET.
	/// </summary>
	internal sealed class XmlParser
	{
		private readonly string _text;
		private readonly XmlDocument _document;
		private readonly bool _preserveWhitespace;
		private int _pos;

		// what is read into, and the element that is open
		private XmlNode _root;
		private XmlNode _current;

		// the namespace declarations that are in scope, the ones of the innermost element last
		private readonly List<string> _prefixes = new List<string>();
		private readonly List<string> _uris = new List<string>();
		private readonly List<int> _scopes = new List<int>();

		// whether the open elements keep their white space (xml:space), the innermost last
		private readonly List<bool> _spaces = new List<bool>();

		// where the start tags of the open elements are, the innermost last
		private readonly List<int> _starts = new List<int>();

		private XmlParser(XmlDocument document, XmlNode root, string text)
		{
			_document = document;
			_root = root;
			_current = root;
			_text = text;
			_preserveWhitespace = document.PreserveWhitespace;
			_spaces.Add(false);
		}

		/// <summary>Reads a whole document into a document that is empty.</summary>
		internal static void ParseDocument(XmlDocument document, string text)
		{
			XmlParser parser = new XmlParser(document, document, text);

			// a declaration is one only at the very start
			if (text.Length >= 5 && string.CompareOrdinal(text, 0, "<?xml", 0, 5) == 0 && (text.Length == 5 || !(IsNameChar(text[5]) || text[5] == ':')))
			{
				parser.ParseXmlDeclaration();
			}
			parser.Parse(false);
		}

		/// <summary>Reads what can be inside an element into the element, with the namespaces that are known there.</summary>
		internal static void ParseInto(XmlElement element, string text)
		{
			XmlParser parser = new XmlParser(element.OwnerDocument!, element, text);

			// the declarations of the outermost element first
			List<XmlElement> chain = new List<XmlElement>();
			for (XmlNode? node = element; node is XmlElement ancestor; node = node.ParentNode) chain.Add(ancestor);
			for (int i = chain.Count - 1; i >= 0; i--)
			{
				if (!chain[i].HasAttributes) continue;
				XmlAttributeCollection attributes = chain[i].Attributes;
				for (int j = 0; j < attributes.Count; j++)
				{
					XmlAttribute attribute = attributes[j];
					if (attribute.Prefix == "xmlns") parser.Declare(attribute.LocalName, attribute.Value);
					else if (attribute.Name == "xmlns") parser.Declare("", attribute.Value);
					else if (attribute.Name == "xml:space") parser._spaces[0] = attribute.Value == "preserve";
				}
			}
			parser.Parse(true);
		}

		// ---- errors ----

		private XmlException Error(string message, int position)
		{
			// lines end with a line feed, a carriage return or both
			int line = 1;
			int lineStart = 0;
			if (position > _text.Length) position = _text.Length;
			for (int i = 0; i < position; i++)
			{
				char c = _text[i];
				if (c == '\n' || (c == '\r' && (i + 1 >= _text.Length || _text[i + 1] != '\n')))
				{
					line++;
					lineStart = i + 1;
				}
			}
			return new XmlException(message, null, line, position - lineStart + 1);
		}

		private XmlException UnexpectedEnd() => Error("Unexpected end of file has occurred.", _text.Length);

		private XmlException UnexpectedEnd(string what) => Error("Unexpected end of file while parsing " + what + " has occurred.", _text.Length);

		/// <summary>The text ends inside the elements that are open; the innermost is named first.</summary>
		private XmlException Unclosed()
		{
			StringBuilder names = new StringBuilder();
			for (XmlNode? open = _current; open != null && open != _root; open = open.ParentNode)
			{
				names.Append(open.Name);
				names.Append(open.ParentNode == _root ? "." : ", ");
			}
			return Error("Unexpected end of file has occurred. The following elements are not closed: " + names.ToString(), _text.Length);
		}

		private static string Hex(char c)
		{
			const string digits = "0123456789ABCDEF";
			int value = c;
			string text = "";
			do
			{
				text = digits[value & 15].ToString() + text;
				value >>= 4;
			}
			while (value != 0);
			return text.Length < 2 ? "0" + text : text;
		}

		/// <summary>What stands at a place where it should not: a run of name characters, or one other character.</summary>
		private string Token(int position)
		{
			int end = position;
			if (IsNameChar(_text[position]))
			{
				while (end < _text.Length && IsNameChar(_text[end])) end++;
			}
			else
			{
				end++;
			}
			return _text.Substring(position, end - position);
		}

		private XmlException Unexpected(int position, string expected)
		{
			if (position >= _text.Length) return UnexpectedEnd();
			return Error("'" + Token(position) + "' is an unexpected token. The expected token is '" + expected + "'.", position);
		}

		private XmlException Unexpected(int position, string expected, string or)
		{
			if (position >= _text.Length) return UnexpectedEnd();
			return Error("'" + Token(position) + "' is an unexpected token. The expected token is '" + expected + "' or '" + or + "'.", position);
		}

		private XmlException ExpectingWhitespace(int position)
		{
			if (position >= _text.Length) return UnexpectedEnd();
			return Error("'" + Token(position) + "' is an unexpected token. Expecting whitespace.", position);
		}

		private XmlException BadNameStart(int position)
		{
			return Error("Name cannot begin with the '" + _text[position].ToString() + "' character, hexadecimal value 0x" + Hex(_text[position]) + ".", position);
		}

		private XmlException BadNameChar(int position)
		{
			return Error("The '" + _text[position].ToString() + "' character, hexadecimal value 0x" + Hex(_text[position]) + ", cannot be included in a name.", position);
		}

		private XmlException InvalidChar(int position)
		{
			char c = _text[position];
			return Error("'" + (c == '\0' ? "." : c.ToString()) + "', hexadecimal value 0x" + Hex(c) + ", is an invalid character.", position);
		}

		private const string InvalidDeclaration = "Syntax for an XML declaration is invalid.";

		// ---- characters ----

		private static bool IsSpace(char c) => c == ' ' || c == '\t' || c == '\n' || c == '\r';

		/// <summary>Whether a name can start with the character. The colon is not one of them: it stands between a prefix and a name.</summary>
		private static bool IsNameStart(char c)
		{
			if (c < 0x80) return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
			if (c < 0xC0 || c == 0xD7 || c == 0xF7) return false;
			if (c <= 0x2FF) return true;
			if (c < 0x370 || c == 0x37E) return false;
			if (c <= 0x1FFF) return true;
			return c == 0x200C || c == 0x200D || (c >= 0x2070 && c <= 0x218F) || (c >= 0x2C00 && c <= 0x2FEF) || (c >= 0x3001 && c <= 0xD7FF)
				|| (c >= 0xF900 && c <= 0xFDCF) || (c >= 0xFDF0 && c <= 0xFFFD);
		}

		private static bool IsNameChar(char c)
		{
			if (c < 0x80) return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_' || (c >= '0' && c <= '9') || c == '-' || c == '.';
			return IsNameStart(c) || c == 0xB7 || (c >= 0x300 && c <= 0x36F) || c == 0x203F || c == 0x2040;
		}

		/// <summary>
		/// The number of UTF-16 units of the character at a place, which has to be one that text can have:
		/// no control characters but tab and the ends of lines, no half surrogate pairs, not U+FFFE or U+FFFF.
		/// </summary>
		private int CheckChar(int position)
		{
			char c = _text[position];
			if (c >= 0x20)
			{
				if (c < 0xD800) return 1;
				if (c <= 0xDBFF)
				{
					if (position + 1 >= _text.Length) throw InvalidChar(position);
					char low = _text[position + 1];
					if (low < 0xDC00 || low > 0xDFFF) throw InvalidChar(position + 1);
					return 2;
				}
				if (c <= 0xDFFF || c >= 0xFFFE) throw InvalidChar(position);
				return 1;
			}
			if (c == '\t' || c == '\n' || c == '\r') return 1;
			throw InvalidChar(position);
		}

		private bool StartsWith(string value)
		{
			return _text.Length - _pos >= value.Length && string.CompareOrdinal(_text, _pos, value, 0, value.Length) == 0;
		}

		private bool SkipSpace()
		{
			int start = _pos;
			while (_pos < _text.Length && IsSpace(_text[_pos])) _pos++;
			return _pos != start;
		}

		/// <summary>Reads a name, which can have a prefix. The text does not end with it.</summary>
		private string ReadName()
		{
			int start = _pos;
			if (start >= _text.Length) throw UnexpectedEnd("Name");
			if (!IsNameStart(_text[start])) throw BadNameStart(start);
			_pos++;

			bool colon = false;
			while (_pos < _text.Length)
			{
				char c = _text[_pos];
				if (IsNameChar(c))
				{
					_pos++;
					continue;
				}
				if (c != ':') break;

				if (colon) throw BadNameChar(_pos);
				colon = true;
				_pos++;
				if (_pos >= _text.Length) throw UnexpectedEnd("Name");
				if (!IsNameStart(_text[_pos])) throw BadNameStart(_pos);
				_pos++;
			}
			if (_pos >= _text.Length) throw UnexpectedEnd("Name");
			return _document.NameTable.Add(_text.Substring(start, _pos - start));
		}

		/// <summary>
		/// Reads a reference (<![CDATA[&name; &#10; &#x0A;]]>) and adds the character it stands for. Like in .NET a
		/// character reference can name every character, also the ones text cannot have otherwise.
		/// </summary>
		private void ReadReference(StringBuilder text, bool attribute)
		{
			int ampersand = _pos;
			int start = _pos + 1;
			if (start >= _text.Length) throw Error("Unexpected end of file has occurred.", ampersand);

			if (_text[start] == '#')
			{
				bool hex = start + 1 < _text.Length && _text[start + 1] == 'x';
				int radix = hex ? 16 : 10;
				int digit = start + (hex ? 2 : 1);
				int value = 0;
				int count = 0;
				while (true)
				{
					// (the name of what is parsed is missing in the message of .NET as well)
					if (digit >= _text.Length) throw Error("Unexpected end of file while parsing  has occurred.", ampersand);

					char c = _text[digit];
					int number;
					if (c >= '0' && c <= '9') number = c - '0';
					else if (hex && c >= 'a' && c <= 'f') number = c - 'a' + 10;
					else if (hex && c >= 'A' && c <= 'F') number = c - 'A' + 10;
					else break;

					if (value > (int.MaxValue - number) / radix) throw Error("Invalid value of a character entity reference.", digit);
					value = value * radix + number;
					digit++;
					count++;
				}

				if (count == 0 || _text[digit] != ';')
				{
					throw Error(hex ? "Invalid syntax for a hexadecimal numeric entity reference." : "Invalid syntax for a decimal numeric entity reference.", digit);
				}
				if (value > 0x10FFFF) throw Error("Invalid value of a character entity reference.", digit);

				if (value >= 0x10000)
				{
					value -= 0x10000;
					text.Append((char)(0xD800 + (value >> 10)));
					text.Append((char)(0xDC00 + (value & 0x3FF)));
				}
				else
				{
					text.Append((char)value);
				}
				_pos = digit + 1;
				return;
			}

			if (!IsNameStart(_text[start])) throw Error("An error occurred while parsing EntityName.", start);
			int end = start + 1;
			while (end < _text.Length && IsNameChar(_text[end])) end++;
			if (end >= _text.Length) throw Error("An error occurred while parsing EntityName.", _text.Length);
			if (_text[end] != ';')
			{
				if (attribute) throw Unexpected(end, ";");
				throw Error("An error occurred while parsing EntityName.", start);
			}

			string name = _text.Substring(start, end - start);
			_pos = end + 1;
			switch (name)
			{
				case "lt": text.Append('<'); break;
				case "gt": text.Append('>'); break;
				case "amp": text.Append('&'); break;
				case "quot": text.Append('"'); break;
				case "apos": text.Append('\''); break;
				default: throw Error("Reference to undeclared entity '" + name + "'.", start);
			}
		}

		// ---- namespaces ----

		private void Declare(string prefix, string uri)
		{
			_prefixes.Add(prefix);
			_uris.Add(uri);
		}

		private string? Lookup(string prefix)
		{
			if (prefix == "xml") return XmlNamespaceManager.XmlNamespace;
			if (prefix == "xmlns") return XmlNamespaceManager.XmlnsNamespace;
			for (int i = _prefixes.Count - 1; i >= 0; i--)
			{
				if (_prefixes[i] == prefix) return _uris[i];
			}
			return prefix.Length == 0 ? "" : null;
		}

		private void CloseScope()
		{
			int start = _scopes[_scopes.Count - 1];
			_scopes.RemoveAt(_scopes.Count - 1);
			_prefixes.RemoveRange(start, _prefixes.Count - start);
			_uris.RemoveRange(start, _uris.Count - start);
			_spaces.RemoveAt(_spaces.Count - 1);
			_starts.RemoveAt(_starts.Count - 1);
		}

		// ---- the document ----

		private void Parse(bool fragment)
		{
			int depth = 0;
			bool hasRoot = false;
			bool hasDocumentType = false;
			string text = _text;

			while (_pos < text.Length)
			{
				bool documentLevel = !fragment && depth == 0;
				if (text[_pos] != '<')
				{
					ParseText(documentLevel);
					continue;
				}

				if (documentLevel)
				{
					// (.NET does not look at less than the shortest element there is: "<a/>")
					if (text.Length - _pos < 4) throw Error("Data at the root level is invalid.", _pos);
				}
				else if (_pos + 1 >= text.Length)
				{
					throw Unclosed();
				}

				char next = text[_pos + 1];
				if (next == '!')
				{
					char third = _pos + 2 < text.Length ? text[_pos + 2] : '\0';
					if (third == '-')
					{
						if (!StartsWith("<!--")) throw Unexpected(_pos + 3, "-");
						ParseComment();
					}
					else if (third == '[')
					{
						if (documentLevel) throw Error("Data at the root level is invalid.", _pos);
						if (!StartsWith("<![CDATA[")) throw Unexpected(_pos + 3, "CDATA[");
						ParseCData();
					}
					else if (documentLevel)
					{
						_pos += 2;
						if (!StartsWith("DOCTYPE")) throw Unexpected(_pos, !hasRoot && !hasDocumentType ? "DOCTYPE" : "<!--");
						if (_pos + 7 >= text.Length) throw UnexpectedEnd("DOCTYPE");
						if (!IsSpace(text[_pos + 7])) throw ExpectingWhitespace(_pos + 7);
						if (hasDocumentType) throw Error("Cannot have multiple DTDs.", _pos - 2);
						if (hasRoot) throw Error("DTD must be defined before the document root element.", _pos - 2);
						ParseDocumentType();
						hasDocumentType = true;
					}
					else
					{
						if (_pos + 2 < text.Length && Token(_pos + 2) == "DOCTYPE") throw Error("Unexpected DTD declaration.", _pos + 2);
						throw Unexpected(_pos + 2, "<!--", "<[CDATA[");
					}
				}
				else if (next == '?')
				{
					ParseInstruction();
				}
				else if (next == '/')
				{
					int nameStart = _pos + 2;
					if (depth == 0) throw Error("Unexpected end tag.", nameStart);

					// the name of the element that is open, and nothing more of a name behind it
					string expected = _current.Name;
					int nameEnd = nameStart + expected.Length;
					if (text.Length - nameStart >= expected.Length && string.CompareOrdinal(text, nameStart, expected, 0, expected.Length) == 0
						&& (nameEnd >= text.Length || !(IsNameChar(text[nameEnd]) || text[nameEnd] == ':')))
					{
						_pos = nameEnd;
					}
					else
					{
						_pos = nameStart;
						string name = ReadName();
						XmlException startPlace = Error("", _starts[_starts.Count - 1]);
						throw Error("The '" + expected + "' start tag on line " + startPlace.LineNumber.ToString() + " position " + startPlace.LinePosition.ToString()
							+ " does not match the end tag of '" + name + "'.", nameStart);
					}

					SkipSpace();
					if (_pos >= text.Length) throw Unclosed();
					if (text[_pos] != '>') throw Unexpected(_pos, ">");
					_pos++;

					CloseScope();
					_current = _current.ParentNode!;
					depth--;
				}
				else
				{
					if (documentLevel && hasRoot) throw Error("There are multiple root elements.", _pos + 1);
					XmlElement element = ParseStartTag(out bool empty);
					if (documentLevel) hasRoot = true;
					if (empty)
					{
						CloseScope();
					}
					else
					{
						element.IsEmpty = false;
						_current = element;
						depth++;
					}
				}
			}

			if (depth != 0) throw Unclosed();
			if (!fragment && !hasRoot) throw new XmlException("Root element is missing.");
		}

		/// <summary>Reads text up to the next tag and adds the node it becomes, if it becomes one.</summary>
		private void ParseText(bool documentLevel)
		{
			string text = _text;
			int start = _pos;
			int run = _pos;
			bool onlySpace = true;
			StringBuilder? built = null;

			while (_pos < text.Length)
			{
				char c = text[_pos];
				if (c == '<') break;

				if (onlySpace && !IsSpace(c))
				{
					if (documentLevel) throw Error("Data at the root level is invalid.", _pos);
					onlySpace = false;
				}

				if (c == '&')
				{
					built ??= new StringBuilder();
					built.Append(text, run, _pos - run);
					ReadReference(built, false);
					run = _pos;
					continue;
				}
				if (c == ']' && _pos + 2 < text.Length && text[_pos + 1] == ']' && text[_pos + 2] == '>') throw Error("']]>' is not allowed in character data.", _pos);

				if (c >= 0x20 && c < 0xD800) _pos++;
				else _pos += CheckChar(_pos);
			}

			string value;
			if (built == null)
			{
				value = text.Substring(start, _pos - start);
			}
			else
			{
				built.Append(text, run, _pos - run);
				value = built.ToString();
			}

			if (onlySpace)
			{
				// nothing but white space: only a node where that is asked for
				if (!documentLevel && _spaces[_spaces.Count - 1]) _current.AppendChild(_document.CreateSignificantWhitespace(value));
				else if (_preserveWhitespace) _current.AppendChild(_document.CreateWhitespace(value));
				return;
			}
			_current.AppendChild(_document.CreateTextNode(value));
		}

		/// <summary>Reads a comment. Two hyphens end it and nothing else.</summary>
		private void ParseComment()
		{
			string text = _text;
			int start = _pos + 4;
			int i = start;
			while (true)
			{
				if (i >= text.Length) throw UnexpectedEnd("Comment");
				if (text[i] == '-' && i + 1 < text.Length && text[i + 1] == '-')
				{
					if (i + 2 >= text.Length) throw UnexpectedEnd("Comment");
					if (text[i + 2] == '>') break;
					throw Error("An XML comment cannot contain '--', and '-' cannot be the last character.", i);
				}
				i += CheckChar(i);
			}

			_current.AppendChild(_document.CreateComment(text.Substring(start, i - start)));
			_pos = i + 3;
		}

		private void ParseCData()
		{
			string text = _text;
			int start = _pos + 9;
			int i = start;
			while (true)
			{
				if (i >= text.Length) throw UnexpectedEnd("CDATA");
				if (text[i] == ']' && i + 2 < text.Length && text[i + 1] == ']' && text[i + 2] == '>') break;
				i += CheckChar(i);
			}

			_current.AppendChild(_document.CreateCDataSection(text.Substring(start, i - start)));
			_pos = i + 3;
		}

		/// <summary>Reads a start tag with its attributes and adds the element.</summary>
		private XmlElement ParseStartTag(out bool empty)
		{
			string text = _text;
			int nameStart = _pos + 1;
			_pos = nameStart;
			string name = ReadName();

			char after = text[_pos];
			if (!IsSpace(after) && after != '>' && after != '/') throw BadNameChar(_pos);

			List<string>? names = null;
			List<string>? values = null;
			List<int>? places = null;
			bool preserve = _spaces[_spaces.Count - 1];

			while (true)
			{
				bool space = SkipSpace();
				if (_pos >= text.Length) throw Unclosed();
				char c = text[_pos];
				if (c == '>')
				{
					_pos++;
					empty = false;
					break;
				}
				if (c == '/')
				{
					if (_pos + 1 >= text.Length) throw UnexpectedEnd();
					if (text[_pos + 1] != '>') throw Error("'/' is an unexpected token. The expected token is '>'.", _pos);
					_pos += 2;
					empty = true;
					break;
				}
				if (!space) throw ExpectingWhitespace(_pos);

				int place = _pos;
				string attributeName = ReadName();
				SkipSpace();
				if (_pos >= text.Length) throw UnexpectedEnd();
				if (text[_pos] != '=') throw Unexpected(_pos, "=");
				_pos++;
				SkipSpace();
				if (_pos >= text.Length) throw UnexpectedEnd();
				char quote = text[_pos];
				if (quote != '"' && quote != '\'') throw Unexpected(_pos, "\"", "'");
				int quoteAt = _pos;
				_pos++;
				string value = ReadAttributeValue(quote);

				names ??= new List<string>();
				values ??= new List<string>();
				places ??= new List<int>();
				if (names.Contains(attributeName)) throw Error("'" + attributeName + "' is a duplicate attribute name.", place);

				if (attributeName.StartsWith("xmlns:", StringComparison.Ordinal))
				{
					string declared = attributeName.Substring(6);
					if (value.Length == 0) throw Error("Invalid namespace declaration.", quoteAt);
					if (declared == "xml")
					{
						if (value != XmlNamespaceManager.XmlNamespace)
						{
							throw Error("Prefix \"xml\" is reserved for use by XML and can be mapped only to namespace name \"" + XmlNamespaceManager.XmlNamespace + "\".", place);
						}
					}
					else if (declared == "xmlns")
					{
						throw Error("Prefix \"xmlns\" is reserved for use by XML.", place);
					}
				}
				else if (attributeName == "xml:space")
				{
					string kind = value.Trim();
					if (kind == "preserve") preserve = true;
					else if (kind == "default") preserve = false;
					else throw Error("'" + kind + "' is an invalid xml:space value.", place);
				}

				names.Add(attributeName);
				values.Add(value);
				places.Add(place);
			}

			// the declarations of the element are in scope for the element itself
			_scopes.Add(_prefixes.Count);
			_starts.Add(nameStart);
			if (names != null)
			{
				for (int i = 0; i < names.Count; i++)
				{
					string attributeName = names[i];
					if (attributeName == "xmlns") Declare("", values![i]);
					else if (attributeName.StartsWith("xmlns:", StringComparison.Ordinal)) Declare(attributeName.Substring(6), values![i]);
				}
			}
			_spaces.Add(preserve);

			Split(name, out string prefix, out string localName);
			string? namespaceURI = Lookup(prefix);
			if (namespaceURI == null) throw Error("'" + prefix + "' is an undeclared prefix.", nameStart);
			XmlElement element = _document.CreateElement(prefix, localName, namespaceURI);

			if (names != null)
			{
				XmlAttributeCollection attributes = element.Attributes;
				for (int i = 0; i < names.Count; i++)
				{
					Split(names[i], out string attributePrefix, out string attributeLocalName);
					string? attributeNamespace;
					if (attributePrefix.Length == 0) attributeNamespace = attributeLocalName == "xmlns" ? XmlNamespaceManager.XmlnsNamespace : "";
					else attributeNamespace = Lookup(attributePrefix);
					if (attributeNamespace == null) throw Error("'" + attributePrefix + "' is an undeclared prefix.", places![i]);

					if (attributes.IndexOf(attributeLocalName, attributeNamespace) >= 0) throw Error("'" + names[i] + "' is a duplicate attribute name.", places![i]);
					XmlAttribute attribute = _document.CreateAttribute(attributePrefix, attributeLocalName, attributeNamespace);
					attribute.Value = values![i];
					attributes.Append(attribute);
				}
			}

			_current.AppendChild(element);
			return element;
		}

		private static void Split(string name, out string prefix, out string localName)
		{
			int colon = name.IndexOf(':');
			if (colon <= 0 || colon == name.Length - 1)
			{
				prefix = "";
				localName = name;
			}
			else
			{
				prefix = name.Substring(0, colon);
				localName = name.Substring(colon + 1);
			}
		}

		private string ReadAttributeValue(char quote)
		{
			string text = _text;
			int run = _pos;
			StringBuilder? built = null;
			while (true)
			{
				if (_pos >= text.Length) throw Error("There is an unclosed literal string.", text.Length);
				char c = text[_pos];
				if (c == quote) break;
				if (c == '<') throw Error("'<', hexadecimal value 0x3C, is an invalid attribute character.", _pos);
				if (c == '&')
				{
					built ??= new StringBuilder();
					built.Append(text, run, _pos - run);
					ReadReference(built, true);
					run = _pos;
					continue;
				}

				if (c >= 0x20 && c < 0xD800) _pos++;
				else _pos += CheckChar(_pos);
			}

			string value;
			if (built == null)
			{
				value = text.Substring(run, _pos - run);
			}
			else
			{
				built.Append(text, run, _pos - run);
				value = built.ToString();
			}
			_pos++;
			return value;
		}

		/// <summary>Reads a processing instruction.</summary>
		private void ParseInstruction()
		{
			string text = _text;
			_pos += 2;

			// the target is a name without a prefix
			int nameStart = _pos;
			if (_pos >= text.Length) throw UnexpectedEnd("PI");
			if (!IsNameStart(text[_pos])) throw BadNameStart(_pos);
			while (_pos < text.Length && IsNameChar(text[_pos])) _pos++;
			if (_pos >= text.Length) throw UnexpectedEnd("PI");
			if (text[_pos] == ':') throw BadNameChar(_pos);
			string target = _document.NameTable.Add(text.Substring(nameStart, _pos - nameStart));

			if (string.Equals(target, "xml", StringComparison.OrdinalIgnoreCase))
			{
				if (target != "xml") throw Error("'" + target + "' is an invalid name for processing instructions.", nameStart);
				throw Error("Unexpected XML declaration. The XML declaration must be the first node in the document, and no whitespace characters are allowed to appear before it.", nameStart);
			}

			if (!SkipSpace() && !StartsWith("?>")) throw BadNameChar(_pos);

			int start = _pos;
			int i = start;
			while (true)
			{
				if (i >= text.Length) throw UnexpectedEnd("PI");
				if (text[i] == '?' && i + 1 < text.Length && text[i + 1] == '>') break;
				i += CheckChar(i);
			}

			_current.AppendChild(_document.CreateProcessingInstruction(target, text.Substring(start, i - start)));
			_pos = i + 2;
		}

		/// <summary>
		/// Reads the declaration at the start of a document: the version, then the encoding and whether the
		/// document stands alone, which can both be left out.
		/// </summary>
		private void ParseXmlDeclaration()
		{
			string text = _text;
			_pos = 5;

			// what comes next: 0 the version, 1 the encoding or standalone, 2 standalone, 3 nothing
			int state = 0;
			string version = "";
			string encoding = "";
			string standalone = "";

			while (true)
			{
				bool space = SkipSpace();
				if (_pos >= text.Length) throw UnexpectedEnd();
				if (text[_pos] == '?')
				{
					if (_pos + 1 >= text.Length) throw UnexpectedEnd();
					if (text[_pos + 1] != '>') throw Unexpected(_pos + 1, ">");
					if (state == 0) throw Error(InvalidDeclaration, _pos);
					_pos += 2;
					break;
				}
				if (!space && state != 0) throw Unexpected(_pos, "?>");

				int nameStart = _pos;
				string name = ReadName();
				if (name == "version" && state == 0)
				{
				}
				else if (name == "encoding" && state == 1)
				{
				}
				else if (name == "standalone" && (state == 1 || state == 2))
				{
					state = 2;
				}
				else
				{
					throw Error(InvalidDeclaration, nameStart);
				}

				SkipSpace();
				if (_pos >= text.Length) throw UnexpectedEnd();
				if (text[_pos] != '=') throw Unexpected(_pos, "=");
				_pos++;
				SkipSpace();
				if (_pos >= text.Length) throw UnexpectedEnd();
				char quote = text[_pos];
				if (quote != '"' && quote != '\'') throw Unexpected(_pos, "\"", "'");
				int quoteAt = _pos;
				_pos++;

				int valueStart = _pos;
				while (_pos < text.Length)
				{
					char c = text[_pos];
					if (c < 0x20 || c == '"' || c == '\'' || c == '<' || c == '&') break;
					_pos++;
				}
				if (_pos >= text.Length) throw Error("There is an unclosed literal string.", text.Length);
				if (text[_pos] != quote) throw Error(InvalidDeclaration, valueStart);
				string value = text.Substring(valueStart, _pos - valueStart);
				_pos++;

				if (state == 0)
				{
					if (value != "1.0") throw Error("Version number '" + value + "' is invalid.", valueStart);
					version = value;
					state = 1;
				}
				else if (state == 1)
				{
					encoding = value;
					state = 2;
				}
				else
				{
					if (value != "yes" && value != "no") throw Error(InvalidDeclaration, quoteAt);
					standalone = value;
					state = 3;
				}
			}

			_current.AppendChild(_document.CreateXmlDeclaration(version, encoding, standalone));
		}

		/// <summary>Reads what a declaration says: version="1.0" encoding="..." standalone="...".</summary>
		internal static void ParseDeclaration(string text, out string version, out string encoding, out string standalone)
		{
			version = "";
			encoding = "";
			standalone = "";

			int pos = 0;
			int count = 0;
			while (true)
			{
				while (pos < text.Length && IsSpace(text[pos])) pos++;
				if (pos >= text.Length) break;

				int nameStart = pos;
				while (pos < text.Length && IsNameChar(text[pos])) pos++;
				string name = text.Substring(nameStart, pos - nameStart);
				while (pos < text.Length && IsSpace(text[pos])) pos++;
				if (pos >= text.Length || text[pos] != '=') throw new ArgumentException(InvalidDeclaration);
				pos++;
				while (pos < text.Length && IsSpace(text[pos])) pos++;
				if (pos >= text.Length || (text[pos] != '"' && text[pos] != '\'')) throw new ArgumentException(InvalidDeclaration);
				int close = text.IndexOf(text[pos], pos + 1);
				if (close < 0) throw new ArgumentException(InvalidDeclaration);
				string value = text.Substring(pos + 1, close - pos - 1);
				pos = close + 1;

				// in this order, the version first and always
				if (name == "version" && count == 0) version = value;
				else if (name == "encoding" && count == 1) encoding = value;
				else if (name == "standalone" && count >= 1 && standalone.Length == 0 && (value == "yes" || value == "no")) standalone = value;
				else throw new ArgumentException(InvalidDeclaration);
				count = name == "standalone" ? 3 : count + 1;
			}
			if (count == 0) throw new ArgumentException(InvalidDeclaration);
			if (version != "1.0") throw new ArgumentException("Version number '" + version + "' is invalid.");
		}

		/// <summary>
		/// Reads a document type; the place is behind "&lt;!". What is between its brackets is kept as it is
		/// written; like in .NET a document type without brackets has an empty text there.
		/// </summary>
		private void ParseDocumentType()
		{
			string text = _text;
			_pos += 7;
			SkipSpace();

			int nameStart = _pos;
			if (_pos >= text.Length) throw Incomplete();
			if (!IsNameStart(text[_pos])) throw BadNameStart(_pos);
			while (_pos < text.Length && (IsNameChar(text[_pos]) || text[_pos] == ':')) _pos++;
			string name = _document.NameTable.Add(text.Substring(nameStart, _pos - nameStart));

			string? publicId = null;
			string? systemId = null;
			string subset = "";

			SkipSpace();
			if (StartsWith("PUBLIC"))
			{
				_pos += 6;
				SkipSpace();
				publicId = ReadQuoted();
				SkipSpace();
				systemId = ReadQuoted();
				SkipSpace();
			}
			else if (StartsWith("SYSTEM"))
			{
				_pos += 6;
				SkipSpace();
				systemId = ReadQuoted();
				SkipSpace();
			}

			if (_pos < text.Length && text[_pos] == '[')
			{
				int start = ++_pos;
				while (true)
				{
					if (_pos >= text.Length) throw Incomplete();
					char c = text[_pos];
					if (c == ']') break;
					if (c == '"' || c == '\'')
					{
						int close = text.IndexOf(c, _pos + 1);
						if (close < 0) throw Incomplete();
						_pos = close + 1;
					}
					else if (StartsWith("<!--"))
					{
						int close = text.IndexOf("-->", _pos + 4, StringComparison.Ordinal);
						if (close < 0) throw Incomplete();
						_pos = close + 3;
					}
					else
					{
						_pos++;
					}
				}
				subset = text.Substring(start, _pos - start);
				_pos++;
				SkipSpace();
			}

			if (_pos >= text.Length) throw Incomplete();
			if (text[_pos] != '>') throw Unexpected(_pos, ">");
			_pos++;
			_current.AppendChild(_document.CreateDocumentType(name, publicId, systemId, subset));
		}

		private XmlException Incomplete() => Error("Incomplete DTD content.", _text.Length);

		private string ReadQuoted()
		{
			if (_pos >= _text.Length) throw Incomplete();
			char quote = _text[_pos];
			if (quote != '"' && quote != '\'') throw Unexpected(_pos, "\"", "'");
			int close = _text.IndexOf(quote, _pos + 1);
			if (close < 0) throw Error("There is an unclosed literal string.", _text.Length);
			string value = _text.Substring(_pos + 1, close - _pos - 1);
			_pos = close + 1;
			return value;
		}

		// ---- bytes ----

		/// <summary>
		/// The text of a document that is given as bytes: in the encoding of its byte order mark, else in the
		/// encoding its declaration names, else in UTF-8.
		/// </summary>
		internal static string Decode(byte[] bytes)
		{
			int length = bytes.Length;
			if (length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return Encoding.UTF8.GetString(bytes, 3, length - 3);
			if (length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) return Encoding.Unicode.GetString(bytes, 2, length - 2);
			if (length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(bytes, 2, length - 2);

			// UTF-16 without a mark starts with '<' and a zero byte
			if (length >= 2 && bytes[0] == '<' && bytes[1] == 0) return Encoding.Unicode.GetString(bytes, 0, length);
			if (length >= 2 && bytes[0] == 0 && bytes[1] == '<') return Encoding.BigEndianUnicode.GetString(bytes, 0, length);

			// the declaration is ASCII in every other encoding there is here
			Encoding encoding = Encoding.UTF8;
			if (length >= 5 && bytes[0] == '<' && bytes[1] == '?' && bytes[2] == 'x' && bytes[3] == 'm' && bytes[4] == 'l')
			{
				int end = 5;
				while (end < length && bytes[end] != '>' && end < 512) end++;
				char[] start = new char[end];
				for (int i = 0; i < end; i++) start[i] = (char)bytes[i];
				string declaration = new string(start);

				int at = declaration.IndexOf("encoding", StringComparison.Ordinal);
				if (at >= 0)
				{
					int open = at + 8;
					while (open < declaration.Length && (IsSpace(declaration[open]) || declaration[open] == '=')) open++;
					if (open < declaration.Length && (declaration[open] == '"' || declaration[open] == '\''))
					{
						int close = declaration.IndexOf(declaration[open], open + 1);
						if (close > open + 1)
						{
							string name = declaration.Substring(open + 1, close - open - 1);
							try
							{
								encoding = Encoding.GetEncoding(name);
							}
							catch (ArgumentException)
							{
								throw new XmlException("System does not support '" + name + "' encoding.", null, 1, open + 2);
							}
						}
					}
				}
			}
			return encoding.GetString(bytes, 0, length);
		}
	}
}
