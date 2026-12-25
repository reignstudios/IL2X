using System.Collections.Generic;
using System.IO;
using System.Text;

// Writing XML: XmlWriter and XmlTextWriter.
//
// Intentional differences from .NET:
// - XmlTextWriter is the only writer. XmlWriter.Create and XmlWriterSettings are not implemented.
// - XmlTextWriter writes what the one of .NET writes for the same calls, with the same indentation and the
//   same namespace declarations. Not there: WriteBase64, WriteBinHex, WriteEntityRef, WriteQualifiedName,
//   WriteNode, WriteAttributes, the Namespaces property (namespaces are always on) and XmlSpace / XmlLang.
// - Names are not checked: a name that is not one is written as it is.
namespace System.Xml
{
	public enum Formatting
	{
		None,
		Indented
	}

	public enum WriteState
	{
		Start,
		Prolog,
		Element,
		Attribute,
		Content,
		Closed,
		Error
	}

	/// <summary>Writes XML piece by piece.</summary>
	public abstract class XmlWriter : IDisposable
	{
		public abstract WriteState WriteState { get; }

		public abstract void WriteStartDocument();
		public abstract void WriteStartDocument(bool standalone);
		public abstract void WriteEndDocument();
		public abstract void WriteDocType(string name, string? pubid, string? sysid, string? subset);
		public abstract void WriteStartElement(string? prefix, string localName, string? ns);
		public abstract void WriteEndElement();
		public abstract void WriteFullEndElement();
		public abstract void WriteStartAttribute(string? prefix, string localName, string? ns);
		public abstract void WriteEndAttribute();
		public abstract void WriteCData(string? text);
		public abstract void WriteComment(string? text);
		public abstract void WriteProcessingInstruction(string name, string? text);
		public abstract void WriteCharEntity(char ch);
		public abstract void WriteWhitespace(string? ws);
		public abstract void WriteString(string? text);
		public abstract void WriteChars(char[] buffer, int index, int count);
		public abstract void WriteRaw(char[] buffer, int index, int count);
		public abstract void WriteRaw(string data);
		public abstract void Flush();
		public abstract string? LookupPrefix(string ns);

		public void WriteStartElement(string localName, string? ns) => WriteStartElement(null, localName, ns);

		public void WriteStartElement(string localName) => WriteStartElement(null, localName, null);

		public void WriteStartAttribute(string localName, string? ns) => WriteStartAttribute(null, localName, ns);

		public void WriteStartAttribute(string localName) => WriteStartAttribute(null, localName, null);

		public void WriteAttributeString(string localName, string? ns, string? value)
		{
			WriteStartAttribute(null, localName, ns);
			WriteString(value);
			WriteEndAttribute();
		}

		public void WriteAttributeString(string localName, string? value)
		{
			WriteStartAttribute(null, localName, null);
			WriteString(value);
			WriteEndAttribute();
		}

		public void WriteAttributeString(string? prefix, string localName, string? ns, string? value)
		{
			WriteStartAttribute(prefix, localName, ns);
			WriteString(value);
			WriteEndAttribute();
		}

		/// <summary>Writes an element with text in it; in the short form when there is no text.</summary>
		public void WriteElementString(string localName, string? value) => WriteElementString(null, localName, null, value);

		public void WriteElementString(string localName, string? ns, string? value) => WriteElementString(null, localName, ns, value);

		public void WriteElementString(string? prefix, string localName, string? ns, string? value)
		{
			WriteStartElement(prefix, localName, ns);
			if (value != null && value.Length != 0) WriteString(value);
			WriteEndElement();
		}

		public virtual void WriteValue(string? value) => WriteString(value);

		public virtual void WriteValue(bool value) => WriteString(value ? "true" : "false");

		public virtual void WriteValue(int value) => WriteString(value.ToString());

		public virtual void WriteValue(long value) => WriteString(value.ToString());

		public virtual void Close() { }

		public void Dispose()
		{
			Dispose(true);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (disposing && WriteState != WriteState.Closed) Close();
		}
	}

	/// <summary>Writes XML as text, to a stream, a file or a TextWriter.</summary>
	public class XmlTextWriter : XmlWriter
	{
		// where the writer is
		private const int StateStart = 0;
		private const int StateProlog = 1;
		private const int StatePostDTD = 2;
		private const int StateElement = 3;
		private const int StateAttribute = 4;
		private const int StateContent = 5;
		private const int StateAttrOnly = 6;
		private const int StateEpilog = 7;
		private const int StateError = 8;
		private const int StateClosed = 9;

		// what is written next
		private const int TokenPI = 0;
		private const int TokenDoctype = 1;
		private const int TokenComment = 2;
		private const int TokenCData = 3;
		private const int TokenStartElement = 4;
		private const int TokenEndElement = 5;
		private const int TokenLongEndElement = 6;
		private const int TokenStartAttribute = 7;
		private const int TokenEndAttribute = 8;
		private const int TokenContent = 9;
		private const int TokenRawData = 10;
		private const int TokenWhitespace = 11;

		// what an element knows about the namespace without a prefix
		private const int DefaultUninitialized = 0;
		private const int DefaultNotDeclaredButInScope = 1;
		private const int DefaultDeclaredButNotWrittenOut = 2;
		private const int DefaultDeclaredAndWrittenOut = 3;

		private const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

		/// <summary>An element that is open; the first one stands for the document.</summary>
		private sealed class Open
		{
			internal string? Name;
			internal string? Prefix;
			internal string DefaultNamespace = "";
			internal int DefaultState;
			internal bool Mixed;
			internal int PreviousNamespaceTop;
			internal int PrefixCount;
		}

		/// <summary>A prefix with the namespace it stands for and whether a declaration of it is written.</summary>
		private sealed class Declaration
		{
			internal string Prefix = "";
			internal string Namespace = "";
			internal bool Declared;
		}

		private readonly TextWriter _textWriter;
		private readonly Encoding? _encoding;
		private readonly Stream? _stream;
		private readonly List<Open> _stack = new List<Open>();
		private readonly List<Declaration> _namespaces = new List<Declaration>();
		private int _state;
		private int _lastToken = -1;
		private bool _documentMode;
		private Formatting _formatting;
		private int _indentation = 2;
		private char _indentChar = ' ';
		private char _quoteChar = '"';

		// an attribute that declares a namespace: its value is needed when it ends
		private bool _namespaceAttribute;
		private string? _namespaceAttributePrefix;
		private StringBuilder? _namespaceAttributeValue;

		/// <summary>Writes to a stream in an encoding; null is UTF-8, and then a declaration does not name an encoding.</summary>
		public XmlTextWriter(Stream w, Encoding? encoding)
		{
			_encoding = encoding;
			_stream = w;
			_textWriter = encoding != null ? new StreamWriter(w, encoding) : new StreamWriter(w);
			Reset();
		}

		/// <summary>Writes to a file, which is created or replaced.</summary>
		public XmlTextWriter(string filename, Encoding? encoding)
			: this(new FileStream(filename, FileMode.Create, FileAccess.Write, FileShare.Read), encoding)
		{
		}

		public XmlTextWriter(TextWriter w)
		{
			_textWriter = w;
			_encoding = w.Encoding;
			Reset();
		}

		private void Reset()
		{
			Open document = new Open();
			document.PreviousNamespaceTop = -1;
			_stack.Add(document);
		}

		private Open Top => _stack[_stack.Count - 1];
		private int Depth => _stack.Count - 1;
		private int NamespaceTop => _namespaces.Count - 1;

		/// <summary>The stream that is written to, null when the writer was created with a TextWriter.</summary>
		public Stream? BaseStream => _stream;

		/// <summary>Whether elements start on lines of their own, indented by how deep they are.</summary>
		public Formatting Formatting
		{
			get => _formatting;
			set => _formatting = value;
		}

		/// <summary>How many <see cref="IndentChar"/> there are for each level.</summary>
		public int Indentation
		{
			get => _indentation;
			set
			{
				if (value < 0) throw new ArgumentException("Indentation value must be greater than 0.");
				_indentation = value;
			}
		}

		public char IndentChar
		{
			get => _indentChar;
			set => _indentChar = value;
		}

		/// <summary>The character around the values of attributes: " or '.</summary>
		public char QuoteChar
		{
			get => _quoteChar;
			set
			{
				if (value != '"' && value != '\'') throw new ArgumentException("Invalid XML attribute quote character. Valid attribute quote characters are ' and \".");
				_quoteChar = value;
			}
		}

		public override WriteState WriteState
		{
			get
			{
				switch (_state)
				{
					case StateStart: return WriteState.Start;
					case StateProlog:
					case StatePostDTD: return WriteState.Prolog;
					case StateElement: return WriteState.Element;
					case StateAttribute:
					case StateAttrOnly: return WriteState.Attribute;
					case StateContent:
					case StateEpilog: return WriteState.Content;
					case StateError: return WriteState.Error;
					default: return WriteState.Closed;
				}
			}
		}

		// ---- the order of things ----

		/// <summary>Where the writer is after a token; <see cref="StateError"/> when the token cannot be written now.</summary>
		private int Next(int token)
		{
			int state = _state;
			bool before = state == StateStart || state == StateProlog || state == StatePostDTD;
			switch (token)
			{
				case TokenPI:
				case TokenComment:
					if (state == StateStart) return StateProlog;
					if (state == StateElement || state == StateAttribute) return StateContent;
					return state == StateAttrOnly ? StateError : state;

				case TokenWhitespace:
					if (state == StateStart) return StateProlog;
					return state == StateElement ? StateContent : state;

				case TokenDoctype:
					return state == StateStart || state == StateProlog ? StatePostDTD : StateError;

				case TokenStartElement:
					if (state == StateAttrOnly || (state == StateEpilog && _documentMode)) return StateError;
					return StateElement;

				case TokenEndElement:
				case TokenLongEndElement:
					return state == StateElement || state == StateAttribute || state == StateContent ? StateContent : StateError;

				case TokenStartAttribute:
					if (state == StateStart && !_documentMode) return StateAttrOnly;
					return state == StateElement || state == StateAttribute ? StateAttribute : StateError;

				case TokenEndAttribute:
					if (state == StateAttribute) return StateElement;
					return state == StateAttrOnly ? StateEpilog : StateError;

				case TokenRawData:
					if (before) return _documentMode ? StateProlog : StateContent;
					if (state == StateElement) return StateContent;
					return state;

				default:
					// text and CDATA
					if (before || state == StateEpilog)
					{
						if (_documentMode) return StateError;
						return before ? StateContent : state;
					}
					if (state == StateElement) return StateContent;
					if (token == TokenCData && (state == StateAttribute || state == StateAttrOnly)) return StateError;
					return state;
			}
		}

		/// <summary>Ends what has to end before a token can be written, and writes the line end and indentation it gets.</summary>
		private void AutoComplete(int token)
		{
			if (_state == StateClosed) throw new InvalidOperationException("The Writer is closed.");
			if (_state == StateError) throw new InvalidOperationException("Token " + TokenName(token) + " in state Error would result in an invalid XML document.");

			int next = Next(token);
			if (next == StateError)
			{
				string message = "Token " + TokenName(token) + " in state " + StateName(_state) + " would result in an invalid XML document.";
				_state = StateError;
				throw new InvalidOperationException(message);
			}

			bool indented = _formatting == Formatting.Indented;
			switch (token)
			{
				case TokenDoctype:
					if (indented && _state != StateStart) Indent(false);
					break;

				case TokenStartElement:
				case TokenComment:
				case TokenPI:
				case TokenCData:
					if (_state == StateAttribute)
					{
						WriteEndAttributeQuote();
						WriteEndStartTag(false);
					}
					else if (_state == StateElement)
					{
						WriteEndStartTag(false);
					}
					if (token == TokenCData) Top.Mixed = true;
					else if (indented && _state != StateStart) Indent(false);
					break;

				case TokenEndElement:
				case TokenLongEndElement:
					if (_state == StateAttribute) WriteEndAttributeQuote();
					if (_state == StateContent) token = TokenLongEndElement;
					else WriteEndStartTag(token == TokenEndElement);
					if (_documentMode && Depth == 1) next = StateEpilog;
					break;

				case TokenStartAttribute:
					if (_state == StateAttribute)
					{
						WriteEndAttributeQuote();
						_textWriter.Write(' ');
					}
					else if (_state == StateElement)
					{
						_textWriter.Write(' ');
					}
					break;

				case TokenEndAttribute:
					WriteEndAttributeQuote();
					break;

				default:
					// text, raw text and white space
					if (_state == StateElement && _lastToken != TokenContent) WriteEndStartTag(false);
					if (next == StateContent) Top.Mixed = true;
					break;
			}

			_state = next;
			_lastToken = token;
		}

		private static string TokenName(int token)
		{
			switch (token)
			{
				case TokenPI: return "PI";
				case TokenDoctype: return "Doctype";
				case TokenComment: return "Comment";
				case TokenCData: return "CData";
				case TokenStartElement: return "StartElement";
				case TokenEndElement: return "EndElement";
				case TokenLongEndElement: return "LongEndElement";
				case TokenStartAttribute: return "StartAttribute";
				case TokenEndAttribute: return "EndAttribute";
				case TokenContent: return "Content";
				case TokenRawData: return "RawData";
				default: return "Whitespace";
			}
		}

		private static string StateName(int state)
		{
			switch (state)
			{
				case StateStart: return "Start";
				case StateProlog: return "Prolog";
				case StatePostDTD: return "PostDTD";
				case StateElement: return "Element";
				case StateAttribute: return "Attribute";
				case StateContent: return "Content";
				case StateAttrOnly: return "AttrOnly";
				case StateEpilog: return "Epilog";
				case StateError: return "Error";
				default: return "Closed";
			}
		}

		/// <summary>A new line, indented for the element that is open unless it has text of its own.</summary>
		private void Indent(bool beforeEndElement)
		{
			if (Depth == 0)
			{
				_textWriter.WriteLine();
			}
			else if (!Top.Mixed)
			{
				_textWriter.WriteLine();
				int count = (beforeEndElement ? Depth - 1 : Depth) * _indentation;
				for (int i = 0; i < count; i++) _textWriter.Write(_indentChar);
			}
		}

		/// <summary>Ends a start tag: the declarations of the namespaces that were used without one, and the bracket.</summary>
		private void WriteEndStartTag(bool empty)
		{
			Open top = Top;
			for (int i = NamespaceTop; i > top.PreviousNamespaceTop; i--)
			{
				Declaration declaration = _namespaces[i];
				if (declaration.Declared) continue;
				_textWriter.Write(" xmlns:");
				_textWriter.Write(declaration.Prefix);
				_textWriter.Write('=');
				_textWriter.Write(_quoteChar);
				WriteEscaped(declaration.Namespace, true);
				_textWriter.Write(_quoteChar);
			}

			if (top.DefaultNamespace != _stack[_stack.Count - 2].DefaultNamespace && top.DefaultState == DefaultDeclaredButNotWrittenOut)
			{
				_textWriter.Write(" xmlns=");
				_textWriter.Write(_quoteChar);
				WriteEscaped(top.DefaultNamespace, true);
				_textWriter.Write(_quoteChar);
				top.DefaultState = DefaultDeclaredAndWrittenOut;
			}

			if (empty) _textWriter.Write(" /");
			_textWriter.Write('>');
		}

		private void WriteEndAttributeQuote()
		{
			if (_namespaceAttribute)
			{
				_namespaceAttribute = false;
				PushNamespace(_namespaceAttributePrefix, _namespaceAttributeValue!.ToString(), true);
			}
			_textWriter.Write(_quoteChar);
		}

		// ---- namespaces ----

		private int LookupNamespace(string? prefix)
		{
			for (int i = NamespaceTop; i >= 0; i--)
			{
				if (_namespaces[i].Prefix == prefix) return i;
			}
			return -1;
		}

		private int LookupNamespaceInCurrentScope(string prefix)
		{
			for (int i = NamespaceTop; i > Top.PreviousNamespaceTop; i--)
			{
				if (_namespaces[i].Prefix == prefix) return i;
			}
			return -1;
		}

		/// <summary>A prefix that stands for the namespace now, null when there is none.</summary>
		private string? FindPrefix(string ns)
		{
			for (int i = NamespaceTop; i >= 0; i--)
			{
				if (_namespaces[i].Namespace == ns && LookupNamespace(_namespaces[i].Prefix) == i) return _namespaces[i].Prefix;
			}
			return null;
		}

		private void PushNamespace(string? prefix, string ns, bool declared)
		{
			if (ns == XmlnsNamespace) throw new ArgumentException("Cannot bind to the reserved namespace.");

			Open top = Top;
			if (prefix == null)
			{
				switch (top.DefaultState)
				{
					case DefaultDeclaredButNotWrittenOut:
						break;
					case DefaultUninitialized:
					case DefaultNotDeclaredButInScope:
						top.DefaultNamespace = ns;
						break;
					default:
						return;
				}
				top.DefaultState = declared ? DefaultDeclaredAndWrittenOut : DefaultDeclaredButNotWrittenOut;
				return;
			}

			if (prefix.Length != 0 && ns.Length == 0) throw new ArgumentException("Cannot use a prefix with an empty namespace.");

			int existing = LookupNamespace(prefix);
			if (existing != -1 && _namespaces[existing].Namespace == ns)
			{
				if (declared) _namespaces[existing].Declared = true;
				return;
			}

			// a declaration that is written replaces one of this element that was not
			if (declared && existing != -1 && existing > top.PreviousNamespaceTop) _namespaces[existing].Declared = true;

			Declaration added = new Declaration();
			added.Prefix = prefix;
			added.Namespace = ns;
			added.Declared = declared;
			_namespaces.Add(added);
		}

		public override string? LookupPrefix(string ns)
		{
			if (ns == null || ns.Length == 0) throw new ArgumentException("The empty string '' is not a valid name.");
			string? prefix = FindPrefix(ns);
			if (prefix == null && ns == Top.DefaultNamespace) prefix = "";
			return prefix;
		}

		// ---- text ----

		/// <summary>Writes text with the characters that mean something in XML replaced.</summary>
		private void WriteEscaped(string text, bool attribute)
		{
			TextWriter writer = _textWriter;
			int run = 0;
			for (int i = 0; i < text.Length; i++)
			{
				char c = text[i];
				string? replacement = null;
				switch (c)
				{
					case '&': replacement = "&amp;"; break;
					case '<': replacement = "&lt;"; break;
					case '>': replacement = "&gt;"; break;
					case '"': if (attribute && _quoteChar == '"') replacement = "&quot;"; break;
					case '\'': if (attribute && _quoteChar == '\'') replacement = "&apos;"; break;
					case '\n': if (attribute) replacement = "&#xA;"; break;
					case '\r': if (attribute) replacement = "&#xD;"; break;
					case '\t': break;
					default:
						if (c < 0x20 || c >= 0xFFFE)
						{
							replacement = "&#x" + ((int)c).ToString("X") + ";";
						}
						else if (c >= 0xD800 && c <= 0xDFFF)
						{
							// the two halves of a pair are written as they are, half a pair cannot be written
							if (c > 0xDBFF || i + 1 >= text.Length || text[i + 1] < 0xDC00 || text[i + 1] > 0xDFFF)
							{
								throw new ArgumentException("Invalid high surrogate character (0x" + ((int)c).ToString("X") + "). A high surrogate character must have a value from range (0xD800 - 0xDBFF).");
							}
							i++;
						}
						break;
				}
				if (replacement == null) continue;

				if (i != run) writer.Write(text.Substring(run, i - run));
				writer.Write(replacement);
				run = i + 1;
			}

			if (run == 0) writer.Write(text);
			else if (run != text.Length) writer.Write(text.Substring(run));
		}

		// ---- what is written ----
		// Like in .NET a writer that has thrown an exception is in the state Error, in which it writes nothing more.

		public override void WriteStartDocument() => StartDocument(-1);

		public override void WriteStartDocument(bool standalone) => StartDocument(standalone ? 1 : 0);

		private void StartDocument(int standalone)
		{
			try
			{
				if (_state != StateStart) throw new InvalidOperationException("WriteStartDocument needs to be the first call.");
				_documentMode = true;
				_state = StateProlog;

				string text = "version=" + _quoteChar.ToString() + "1.0" + _quoteChar.ToString();
				if (_encoding != null) text += " encoding=" + _quoteChar.ToString() + _encoding.WebName + _quoteChar.ToString();
				if (standalone >= 0) text += " standalone=" + _quoteChar.ToString() + (standalone == 0 ? "no" : "yes") + _quoteChar.ToString();
				WriteInstruction("xml", text);
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		/// <summary>Ends the elements that are open; after it a new document can start.</summary>
		public override void WriteEndDocument()
		{
			try
			{
				while (Depth > 0) WriteEndElement();
				if (_state != StateEpilog && _state != StateContent)
				{
					if (_state == StateClosed) throw new InvalidOperationException("The Writer is closed.");
					throw new ArgumentException("Document does not have a root element.");
				}
				_documentMode = false;
				_state = StateStart;
				_lastToken = -1;
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		public override void WriteDocType(string name, string? pubid, string? sysid, string? subset)
		{
			try
			{
				AutoComplete(TokenDoctype);
				TextWriter writer = _textWriter;
				writer.Write("<!DOCTYPE ");
				writer.Write(name);
				if (pubid != null)
				{
					writer.Write(" PUBLIC ");
					writer.Write(_quoteChar);
					writer.Write(pubid);
					writer.Write(_quoteChar);
					writer.Write(' ');
					writer.Write(_quoteChar);
					writer.Write(sysid);
					writer.Write(_quoteChar);
				}
				else if (sysid != null)
				{
					writer.Write(" SYSTEM ");
					writer.Write(_quoteChar);
					writer.Write(sysid);
					writer.Write(_quoteChar);
				}
				if (subset != null)
				{
					writer.Write('[');
					writer.Write(subset);
					writer.Write(']');
				}
				writer.Write('>');
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		/// <summary>
		/// Starts an element. With a namespace and no prefix the element gets a prefix that stands for the
		/// namespace, or the namespace becomes the one without a prefix; what is not declared yet is declared
		/// in the start tag.
		/// </summary>
		public override void WriteStartElement(string? prefix, string localName, string? ns)
		{
			try
			{
				AutoComplete(TokenStartElement);

				Open parent = Top;
				Open element = new Open();
				element.PreviousNamespaceTop = NamespaceTop;
				element.DefaultNamespace = parent.DefaultNamespace;
				if (parent.DefaultState != DefaultUninitialized) element.DefaultState = DefaultNotDeclaredButInScope;
				element.Mixed = parent.Mixed;
				_stack.Add(element);
				_textWriter.Write('<');

				if (ns == null)
				{
					if (prefix != null && prefix.Length != 0 && LookupNamespace(prefix) == -1) throw new ArgumentException("An undefined prefix is in use.");
				}
				else if (prefix == null)
				{
					string? defined = FindPrefix(ns);
					if (defined != null) prefix = defined;
					else PushNamespace(null, ns, false);
				}
				else if (prefix.Length == 0)
				{
					PushNamespace(null, ns, false);
				}
				else
				{
					if (ns.Length == 0) prefix = null;
					PushNamespace(prefix, ns, false);
				}

				if (prefix != null && prefix.Length != 0)
				{
					element.Prefix = prefix;
					_textWriter.Write(prefix);
					_textWriter.Write(':');
				}
				element.Name = localName;
				_textWriter.Write(localName);
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		/// <summary>Ends the element that is open: in the short form when nothing was written into it.</summary>
		public override void WriteEndElement() => EndElement(false);

		/// <summary>Ends the element that is open with an end tag, also when nothing was written into it.</summary>
		public override void WriteFullEndElement() => EndElement(true);

		private void EndElement(bool longFormat)
		{
			try
			{
				if (Depth <= 0) throw new InvalidOperationException("There was no XML start tag open.");

				AutoComplete(longFormat ? TokenLongEndElement : TokenEndElement);
				Open top = Top;
				if (_lastToken == TokenLongEndElement)
				{
					if (_formatting == Formatting.Indented) Indent(true);
					_textWriter.Write('<');
					_textWriter.Write('/');
					if (top.Prefix != null)
					{
						_textWriter.Write(top.Prefix);
						_textWriter.Write(':');
					}
					_textWriter.Write(top.Name);
					_textWriter.Write('>');
				}

				// what the element declared is not known after it
				int previous = top.PreviousNamespaceTop;
				_namespaces.RemoveRange(previous + 1, _namespaces.Count - previous - 1);
				_stack.RemoveAt(_stack.Count - 1);
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		public override void WriteStartAttribute(string? prefix, string localName, string? ns)
		{
			try
			{
				AutoComplete(TokenStartAttribute);
				_namespaceAttribute = false;

				if (prefix != null && prefix.Length == 0) prefix = null;
				if (ns == XmlnsNamespace && prefix == null && localName != "xmlns") prefix = "xmlns";

				if (prefix == "xml")
				{
					// xml:lang and xml:space are attributes like every other here
				}
				else if (prefix == "xmlns")
				{
					if (ns != null && ns != XmlnsNamespace) throw new ArgumentException("The 'xmlns' attribute is bound to the reserved namespace 'http://www.w3.org/2000/xmlns/'.");
					if (localName == null || localName.Length == 0)
					{
						localName = prefix;
						prefix = null;
						_namespaceAttributePrefix = null;
					}
					else
					{
						_namespaceAttributePrefix = localName;
					}
					_namespaceAttribute = true;
				}
				else if (prefix == null && localName == "xmlns")
				{
					if (ns != null && ns != XmlnsNamespace) throw new ArgumentException("The 'xmlns' attribute is bound to the reserved namespace 'http://www.w3.org/2000/xmlns/'.");
					_namespaceAttribute = true;
					_namespaceAttributePrefix = null;
				}
				else if (ns == null)
				{
					if (prefix != null && LookupNamespace(prefix) == -1) throw new ArgumentException("An undefined prefix is in use.");
				}
				else if (ns.Length == 0)
				{
					prefix = "";
				}
				else
				{
					if (prefix != null && LookupNamespaceInCurrentScope(prefix) != -1) prefix = null;

					string? defined = FindPrefix(ns);
					if (defined != null && (prefix == null || prefix == defined))
					{
						prefix = defined;
					}
					else
					{
						if (prefix == null)
						{
							Open top = Top;
							top.PrefixCount++;
							prefix = "d" + Depth.ToString() + "p" + top.PrefixCount.ToString();
						}
						PushNamespace(prefix, ns, false);
					}
				}

				if (prefix != null && prefix.Length != 0)
				{
					_textWriter.Write(prefix);
					_textWriter.Write(':');
				}
				if (_namespaceAttribute)
				{
					if (_namespaceAttributeValue == null) _namespaceAttributeValue = new StringBuilder();
					else _namespaceAttributeValue.Length = 0;
				}
				_textWriter.Write(localName);
				_textWriter.Write('=');
				_textWriter.Write(_quoteChar);
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		public override void WriteEndAttribute()
		{
			try
			{
				AutoComplete(TokenEndAttribute);
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		public override void WriteCData(string? text)
		{
			try
			{
				AutoComplete(TokenCData);
				if (text != null && text.Contains("]]>")) throw new ArgumentException("Cannot have ']]>' inside an XML CDATA block.");
				_textWriter.Write("<![CDATA[");
				if (text != null) _textWriter.Write(text);
				_textWriter.Write("]]>");
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		public override void WriteComment(string? text)
		{
			try
			{
				if (text != null && (text.Contains("--") || (text.Length != 0 && text[text.Length - 1] == '-'))) throw new ArgumentException("An XML comment cannot contain '--', and '-' cannot be the last character.");
				AutoComplete(TokenComment);
				_textWriter.Write("<!--");
				if (text != null) _textWriter.Write(text);
				_textWriter.Write("-->");
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		public override void WriteProcessingInstruction(string name, string? text)
		{
			try
			{
				if (text != null && text.Contains("?>")) throw new ArgumentException("Cannot have '?>' inside an XML processing instruction.");
				if (string.Equals(name, "xml", StringComparison.OrdinalIgnoreCase) && _documentMode) throw new ArgumentException("Cannot write XML declaration. WriteStartDocument method has already written it.");
				AutoComplete(TokenPI);
				WriteInstruction(name, text);
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		private void WriteInstruction(string name, string? text)
		{
			_textWriter.Write("<?");
			_textWriter.Write(name);
			_textWriter.Write(' ');
			if (text != null) _textWriter.Write(text);
			_textWriter.Write("?>");
		}

		public override void WriteCharEntity(char ch)
		{
			try
			{
				AutoComplete(TokenContent);
				_textWriter.Write("&#x" + ((int)ch).ToString("X") + ";");
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		public override void WriteWhitespace(string? ws)
		{
			try
			{
				ws ??= "";
				for (int i = 0; i < ws.Length; i++)
				{
					char c = ws[i];
					if (c != ' ' && c != '\t' && c != '\n' && c != '\r') throw new ArgumentException("Only white space characters should be used.");
				}
				AutoComplete(TokenWhitespace);
				if (_namespaceAttribute) _namespaceAttributeValue!.Append(ws);
				_textWriter.Write(ws);
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		public override void WriteString(string? text)
		{
			try
			{
				if (text == null || text.Length == 0) return;
				AutoComplete(TokenContent);
				bool attribute = _state == StateAttribute || _state == StateAttrOnly;
				if (attribute && _namespaceAttribute) _namespaceAttributeValue!.Append(text);
				WriteEscaped(text, attribute);
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		public override void WriteChars(char[] buffer, int index, int count)
		{
			WriteString(new string(buffer, index, count));
		}

		/// <summary>Writes text as it is.</summary>
		public override void WriteRaw(string data)
		{
			try
			{
				AutoComplete(TokenRawData);
				_textWriter.Write(data);
			}
			catch
			{
				_state = StateError;
				throw;
			}
		}

		public override void WriteRaw(char[] buffer, int index, int count)
		{
			WriteRaw(new string(buffer, index, count));
		}

		public override void Flush()
		{
			_textWriter.Flush();
		}

		/// <summary>Ends the elements that are open and closes what is written to.</summary>
		public override void Close()
		{
			if (_state == StateClosed) return;
			try
			{
				if (_state != StateError)
				{
					while (Depth > 0) WriteEndElement();
				}
			}
			finally
			{
				_state = StateClosed;
				_textWriter.Close();
			}
		}
	}
}
