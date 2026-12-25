using System.Collections.Generic;
using System.Text;

// XPath 1.0 for XmlNode.SelectNodes and XmlNode.SelectSingleNode.
//
// The whole language is there: paths with all axes but the namespace axis, node tests, predicates, the
// operators and the functions of the core library; id() finds nothing, because no attribute is known to be an ID.
//
// Intentional differences from .NET:
// - There is no XPathNavigator, XPathDocument or compiled XPathExpression: an expression is read each time
//   it is used and evaluated on the nodes of the document.
// - No variables and no functions of an XsltContext.
// - Text nodes that follow each other (text next to a CDATA section) are nodes of their own; .NET selects
//   the first of them for the whole text.
// - The messages of XPathException are not the ones of .NET.
namespace System.Xml.XPath
{
	/// <summary>An XPath expression that cannot be read or evaluated.</summary>
	public class XPathException : SystemException
	{
		public XPathException() : this("") { }

		public XPathException(string? message) : base(message) { }

		public XPathException(string? message, Exception? innerException) : base(message, innerException) { }
	}

	/// <summary>A part of an expression.</summary>
	internal sealed class XPathPart
	{
		// kinds
		internal const int Or = 0;
		internal const int And = 1;
		internal const int Equal = 2;
		internal const int NotEqual = 3;
		internal const int Less = 4;
		internal const int LessOrEqual = 5;
		internal const int Greater = 6;
		internal const int GreaterOrEqual = 7;
		internal const int Add = 8;
		internal const int Subtract = 9;
		internal const int Multiply = 10;
		internal const int Divide = 11;
		internal const int Modulo = 12;
		internal const int Negate = 13;
		internal const int Union = 14;
		internal const int Number = 15;
		internal const int Literal = 16;
		internal const int Function = 17;
		internal const int Path = 18;
		internal const int Step = 19;
		internal const int Filter = 20;

		// axes
		internal const int AxisChild = 0;
		internal const int AxisDescendant = 1;
		internal const int AxisDescendantOrSelf = 2;
		internal const int AxisParent = 3;
		internal const int AxisAncestor = 4;
		internal const int AxisAncestorOrSelf = 5;
		internal const int AxisFollowingSibling = 6;
		internal const int AxisPrecedingSibling = 7;
		internal const int AxisFollowing = 8;
		internal const int AxisPreceding = 9;
		internal const int AxisAttribute = 10;
		internal const int AxisSelf = 11;

		// node tests
		internal const int TestName = 0;
		internal const int TestAnyName = 1;
		internal const int TestNamespace = 2;
		internal const int TestNode = 3;
		internal const int TestText = 4;
		internal const int TestComment = 5;
		internal const int TestInstruction = 6;

		internal int Kind;
		internal XPathPart? Left;
		internal XPathPart? Right;

		/// <summary>The text of a literal, the name of a function, the local name of a name test, the target of an instruction test.</summary>
		internal string? Text;

		/// <summary>The namespace of a name test.</summary>
		internal string Namespace = "";

		internal double Value;

		/// <summary>The arguments of a function, the steps of a path.</summary>
		internal List<XPathPart>? Items;

		/// <summary>The predicates of a step or of a filter.</summary>
		internal List<XPathPart>? Predicates;

		internal int Axis;
		internal int Test;

		/// <summary>Whether a path starts at the root of the document.</summary>
		internal bool Absolute;

		internal XPathPart(int kind)
		{
			Kind = kind;
		}
	}

	/// <summary>Reads an expression.</summary>
	internal sealed class XPathParser
	{
		// tokens
		private const int End = 0;
		private const int Slash = 1;
		private const int DoubleSlash = 2;
		private const int Dot = 3;
		private const int DotDot = 4;
		private const int At = 5;
		private const int LeftParen = 6;
		private const int RightParen = 7;
		private const int LeftBracket = 8;
		private const int RightBracket = 9;
		private const int Comma = 10;
		private const int Pipe = 11;
		private const int Plus = 12;
		private const int Minus = 13;
		private const int Equal = 14;
		private const int NotEqual = 15;
		private const int Less = 16;
		private const int LessOrEqual = 17;
		private const int Greater = 18;
		private const int GreaterOrEqual = 19;
		private const int Star = 20;
		private const int Multiply = 21;
		private const int ColonColon = 22;
		private const int Dollar = 23;
		private const int Number = 24;
		private const int Literal = 25;
		private const int Name = 26;
		private const int And = 27;
		private const int Or = 28;
		private const int Mod = 29;
		private const int Div = 30;

		private readonly string _text;
		private readonly XmlNamespaceManager? _namespaces;
		private readonly List<int> _kinds = new List<int>();
		private readonly List<string> _texts = new List<string>();
		private readonly List<double> _numbers = new List<double>();
		private int _index;

		internal XPathParser(string text, XmlNamespaceManager? namespaces)
		{
			_text = text;
			_namespaces = namespaces;
		}

		private XPathException Invalid() => new XPathException("'" + _text + "' has an invalid token.");

		// ---- tokens ----

		private void AddToken(int kind, string text)
		{
			_kinds.Add(kind);
			_texts.Add(text);
			_numbers.Add(0);
		}

		/// <summary>Whether what comes next is an operator: after something that can end an operand.</summary>
		private bool OperatorExpected()
		{
			if (_kinds.Count == 0) return false;
			switch (_kinds[_kinds.Count - 1])
			{
				case At:
				case ColonColon:
				case LeftParen:
				case LeftBracket:
				case Comma:
				case And:
				case Or:
				case Mod:
				case Div:
				case Multiply:
				case Slash:
				case DoubleSlash:
				case Pipe:
				case Plus:
				case Minus:
				case Equal:
				case NotEqual:
				case Less:
				case LessOrEqual:
				case Greater:
				case GreaterOrEqual:
					return false;
				default:
					return true;
			}
		}

		private static bool IsNameStart(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_' || c >= 0xC0;

		private static bool IsNameChar(char c) => IsNameStart(c) || (c >= '0' && c <= '9') || c == '-' || c == '.' || c == 0xB7;

		private void Tokenize()
		{
			string text = _text;
			int pos = 0;
			while (true)
			{
				while (pos < text.Length && (text[pos] == ' ' || text[pos] == '\t' || text[pos] == '\n' || text[pos] == '\r')) pos++;
				if (pos >= text.Length) break;

				char c = text[pos];
				char next = pos + 1 < text.Length ? text[pos + 1] : '\0';
				switch (c)
				{
					case '/':
						if (next == '/') { AddToken(DoubleSlash, "//"); pos += 2; }
						else { AddToken(Slash, "/"); pos++; }
						continue;
					case '(': AddToken(LeftParen, "("); pos++; continue;
					case ')': AddToken(RightParen, ")"); pos++; continue;
					case '[': AddToken(LeftBracket, "["); pos++; continue;
					case ']': AddToken(RightBracket, "]"); pos++; continue;
					case ',': AddToken(Comma, ","); pos++; continue;
					case '|': AddToken(Pipe, "|"); pos++; continue;
					case '+': AddToken(Plus, "+"); pos++; continue;
					case '-': AddToken(Minus, "-"); pos++; continue;
					case '=': AddToken(Equal, "="); pos++; continue;
					case '@': AddToken(At, "@"); pos++; continue;
					case '$': AddToken(Dollar, "$"); pos++; continue;
					case '*': AddToken(OperatorExpected() ? Multiply : Star, "*"); pos++; continue;
					case '!':
						if (next != '=') throw Invalid();
						AddToken(NotEqual, "!=");
						pos += 2;
						continue;
					case '<':
						if (next == '=') { AddToken(LessOrEqual, "<="); pos += 2; }
						else { AddToken(Less, "<"); pos++; }
						continue;
					case '>':
						if (next == '=') { AddToken(GreaterOrEqual, ">="); pos += 2; }
						else { AddToken(Greater, ">"); pos++; }
						continue;
					case ':':
						if (next != ':') throw Invalid();
						AddToken(ColonColon, "::");
						pos += 2;
						continue;
					case '"':
					case '\'':
					{
						int close = text.IndexOf(c, pos + 1);
						if (close < 0) throw new XPathException("'" + _text + "' has an unclosed string.");
						AddToken(Literal, text.Substring(pos + 1, close - pos - 1));
						pos = close + 1;
						continue;
					}
				}

				if (c == '.' && next == '.')
				{
					AddToken(DotDot, "..");
					pos += 2;
					continue;
				}
				if (c == '.' && !(next >= '0' && next <= '9'))
				{
					AddToken(Dot, ".");
					pos++;
					continue;
				}

				if ((c >= '0' && c <= '9') || c == '.')
				{
					int start = pos;
					double value = 0;
					while (pos < text.Length && text[pos] >= '0' && text[pos] <= '9') value = value * 10 + (text[pos++] - '0');
					if (pos < text.Length && text[pos] == '.')
					{
						pos++;
						double scale = 0.1;
						while (pos < text.Length && text[pos] >= '0' && text[pos] <= '9')
						{
							value += (text[pos++] - '0') * scale;
							scale /= 10;
						}
					}

					// the digits as they are written give the nearest number
					string digits = text.Substring(start, pos - start);
					if (double.TryParse(digits, out double parsed)) value = parsed;
					AddToken(Number, digits);
					_numbers[_numbers.Count - 1] = value;
					continue;
				}

				if (!IsNameStart(c)) throw Invalid();
				{
					int start = pos;
					while (pos < text.Length && IsNameChar(text[pos])) pos++;
					string name = text.Substring(start, pos - start);

					if (OperatorExpected())
					{
						int kind = name == "and" ? And : name == "or" ? Or : name == "mod" ? Mod : name == "div" ? Div : End;
						if (kind == End) throw Invalid();
						AddToken(kind, name);
						continue;
					}

					// a prefix; two colons are an axis
					if (pos + 1 < text.Length && text[pos] == ':' && text[pos + 1] != ':')
					{
						if (text[pos + 1] == '*')
						{
							pos += 2;
						}
						else if (IsNameStart(text[pos + 1]))
						{
							pos++;
							while (pos < text.Length && IsNameChar(text[pos])) pos++;
						}
						else
						{
							throw Invalid();
						}
						name = text.Substring(start, pos - start);
					}
					AddToken(Name, name);
				}
			}
			AddToken(End, "");
		}

		private int Kind => _kinds[_index];
		private int NextKind => _index + 1 < _kinds.Count ? _kinds[_index + 1] : End;

		private void Expect(int kind)
		{
			if (Kind != kind) throw Invalid();
			_index++;
		}

		// ---- the grammar ----

		internal XPathPart Parse()
		{
			Tokenize();
			XPathPart result = ParseOr();
			if (Kind != End) throw Invalid();
			return result;
		}

		private static XPathPart Binary(int kind, XPathPart left, XPathPart right)
		{
			XPathPart part = new XPathPart(kind);
			part.Left = left;
			part.Right = right;
			return part;
		}

		private XPathPart ParseOr()
		{
			XPathPart left = ParseAnd();
			while (Kind == Or)
			{
				_index++;
				left = Binary(XPathPart.Or, left, ParseAnd());
			}
			return left;
		}

		private XPathPart ParseAnd()
		{
			XPathPart left = ParseEquality();
			while (Kind == And)
			{
				_index++;
				left = Binary(XPathPart.And, left, ParseEquality());
			}
			return left;
		}

		private XPathPart ParseEquality()
		{
			XPathPart left = ParseRelational();
			while (Kind == Equal || Kind == NotEqual)
			{
				int kind = Kind == Equal ? XPathPart.Equal : XPathPart.NotEqual;
				_index++;
				left = Binary(kind, left, ParseRelational());
			}
			return left;
		}

		private XPathPart ParseRelational()
		{
			XPathPart left = ParseAdditive();
			while (Kind == Less || Kind == LessOrEqual || Kind == Greater || Kind == GreaterOrEqual)
			{
				int kind = Kind == Less ? XPathPart.Less : Kind == LessOrEqual ? XPathPart.LessOrEqual : Kind == Greater ? XPathPart.Greater : XPathPart.GreaterOrEqual;
				_index++;
				left = Binary(kind, left, ParseAdditive());
			}
			return left;
		}

		private XPathPart ParseAdditive()
		{
			XPathPart left = ParseMultiplicative();
			while (Kind == Plus || Kind == Minus)
			{
				int kind = Kind == Plus ? XPathPart.Add : XPathPart.Subtract;
				_index++;
				left = Binary(kind, left, ParseMultiplicative());
			}
			return left;
		}

		private XPathPart ParseMultiplicative()
		{
			XPathPart left = ParseUnary();
			while (Kind == Multiply || Kind == Div || Kind == Mod)
			{
				int kind = Kind == Multiply ? XPathPart.Multiply : Kind == Div ? XPathPart.Divide : XPathPart.Modulo;
				_index++;
				left = Binary(kind, left, ParseUnary());
			}
			return left;
		}

		private XPathPart ParseUnary()
		{
			// like in .NET two signs are none: "--x" is "x", also when x is no number
			bool negative = false;
			while (Kind == Minus)
			{
				_index++;
				negative = !negative;
			}
			if (!negative) return ParseUnion();

			XPathPart part = new XPathPart(XPathPart.Negate);
			part.Left = ParseUnion();
			return part;
		}

		private XPathPart ParseUnion()
		{
			XPathPart left = ParsePath();
			while (Kind == Pipe)
			{
				_index++;
				left = Binary(XPathPart.Union, left, ParsePath());
			}
			return left;
		}

		private static bool IsNodeType(string name) => name == "node" || name == "text" || name == "comment" || name == "processing-instruction";

		private bool StepStarts()
		{
			int kind = Kind;
			return kind == Name || kind == Star || kind == At || kind == Dot || kind == DotDot;
		}

		private static XPathPart AnyNode(int axis)
		{
			XPathPart step = new XPathPart(XPathPart.Step);
			step.Axis = axis;
			step.Test = XPathPart.TestNode;
			return step;
		}

		private XPathPart ParsePath()
		{
			XPathPart path = new XPathPart(XPathPart.Path);
			path.Items = new List<XPathPart>();

			int kind = Kind;
			bool primary = kind == LeftParen || kind == Literal || kind == Number || kind == Dollar
				|| (kind == Name && NextKind == LeftParen && !IsNodeType(_texts[_index]));
			if (primary)
			{
				XPathPart start = ParsePrimary();
				if (Kind == LeftBracket)
				{
					XPathPart filter = new XPathPart(XPathPart.Filter);
					filter.Left = start;
					filter.Predicates = ParsePredicates();
					start = filter;
				}
				if (Kind != Slash && Kind != DoubleSlash) return start;
				path.Left = start;
			}
			else if (kind == Slash)
			{
				_index++;
				path.Absolute = true;
				if (!StepStarts()) return path;
				path.Items.Add(ParseStep());
			}
			else if (kind == DoubleSlash)
			{
				path.Absolute = true;
			}
			else
			{
				path.Items.Add(ParseStep());
			}

			while (Kind == Slash || Kind == DoubleSlash)
			{
				if (Kind == DoubleSlash) path.Items.Add(AnyNode(XPathPart.AxisDescendantOrSelf));
				_index++;
				path.Items.Add(ParseStep());
			}
			return path;
		}

		private List<XPathPart> ParsePredicates()
		{
			List<XPathPart> predicates = new List<XPathPart>();
			while (Kind == LeftBracket)
			{
				_index++;
				predicates.Add(ParseOr());
				Expect(RightBracket);
			}
			return predicates;
		}

		private string Resolve(string prefix)
		{
			if (_namespaces == null) throw new XPathException("Namespace Manager or XsltContext needed. This query has a prefix, variable, or user-defined function.");
			string? uri = _namespaces.LookupNamespace(prefix);
			if (uri == null) throw new XPathException("Namespace prefix '" + prefix + "' is not defined.");
			return uri;
		}

		private XPathPart ParseStep()
		{
			if (Kind == Dot)
			{
				_index++;
				return AnyNode(XPathPart.AxisSelf);
			}
			if (Kind == DotDot)
			{
				_index++;
				return AnyNode(XPathPart.AxisParent);
			}

			XPathPart step = new XPathPart(XPathPart.Step);
			step.Axis = XPathPart.AxisChild;
			if (Kind == At)
			{
				_index++;
				step.Axis = XPathPart.AxisAttribute;
			}
			else if (Kind == Name && NextKind == ColonColon)
			{
				switch (_texts[_index])
				{
					case "child": step.Axis = XPathPart.AxisChild; break;
					case "descendant": step.Axis = XPathPart.AxisDescendant; break;
					case "descendant-or-self": step.Axis = XPathPart.AxisDescendantOrSelf; break;
					case "parent": step.Axis = XPathPart.AxisParent; break;
					case "ancestor": step.Axis = XPathPart.AxisAncestor; break;
					case "ancestor-or-self": step.Axis = XPathPart.AxisAncestorOrSelf; break;
					case "following-sibling": step.Axis = XPathPart.AxisFollowingSibling; break;
					case "preceding-sibling": step.Axis = XPathPart.AxisPrecedingSibling; break;
					case "following": step.Axis = XPathPart.AxisFollowing; break;
					case "preceding": step.Axis = XPathPart.AxisPreceding; break;
					case "attribute": step.Axis = XPathPart.AxisAttribute; break;
					case "self": step.Axis = XPathPart.AxisSelf; break;
					case "namespace": throw new XPathException("The namespace axis is not supported.");
					default: throw Invalid();
				}
				_index += 2;
			}

			if (Kind == Star)
			{
				_index++;
				step.Test = XPathPart.TestAnyName;
			}
			else if (Kind == Name)
			{
				string name = _texts[_index++];
				if (Kind == LeftParen && IsNodeType(name))
				{
					_index++;
					switch (name)
					{
						case "node": step.Test = XPathPart.TestNode; break;
						case "text": step.Test = XPathPart.TestText; break;
						case "comment": step.Test = XPathPart.TestComment; break;
						default:
							step.Test = XPathPart.TestInstruction;
							if (Kind == Literal) step.Text = _texts[_index++];
							break;
					}
					Expect(RightParen);
				}
				else
				{
					int colon = name.IndexOf(':');
					if (colon < 0)
					{
						step.Test = XPathPart.TestName;
						step.Text = name;
					}
					else
					{
						step.Namespace = Resolve(name.Substring(0, colon));
						if (name.Length == colon + 2 && name[colon + 1] == '*')
						{
							step.Test = XPathPart.TestNamespace;
						}
						else
						{
							step.Test = XPathPart.TestName;
							step.Text = name.Substring(colon + 1);
						}
					}
				}
			}
			else
			{
				throw Invalid();
			}

			if (Kind == LeftBracket) step.Predicates = ParsePredicates();
			return step;
		}

		private XPathPart ParsePrimary()
		{
			XPathPart part;
			switch (Kind)
			{
				case LeftParen:
					_index++;
					part = ParseOr();
					Expect(RightParen);
					return part;

				case Literal:
					part = new XPathPart(XPathPart.Literal);
					part.Text = _texts[_index++];
					return part;

				case Number:
					part = new XPathPart(XPathPart.Number);
					part.Value = _numbers[_index++];
					return part;

				case Dollar:
					throw new XPathException("Namespace Manager or XsltContext needed. This query has a prefix, variable, or user-defined function.");
			}

			// a function
			string name = _texts[_index];
			_index += 2;
			part = new XPathPart(XPathPart.Function);
			part.Text = name;
			part.Items = new List<XPathPart>();
			if (Kind != RightParen)
			{
				part.Items.Add(ParseOr());
				while (Kind == Comma)
				{
					_index++;
					part.Items.Add(ParseOr());
				}
			}
			Expect(RightParen);

			int count = part.Items.Count;
			int least;
			int most;
			switch (name)
			{
				case "last":
				case "position":
				case "true":
				case "false":
					least = 0; most = 0; break;
				case "count":
				case "boolean":
				case "not":
				case "lang":
				case "sum":
				case "id":
				case "floor":
				case "ceiling":
				case "round":
					least = 1; most = 1; break;
				case "local-name":
				case "namespace-uri":
				case "name":
				case "string":
				case "string-length":
				case "normalize-space":
				case "number":
					least = 0; most = 1; break;
				case "starts-with":
				case "contains":
				case "substring-before":
				case "substring-after":
					least = 2; most = 2; break;
				case "substring": least = 2; most = 3; break;
				case "translate": least = 3; most = 3; break;
				case "concat": least = 2; most = int.MaxValue; break;
				default:
					throw new XPathException("XsltContext is needed for this query because of an unknown function.");
			}
			if (count < least || count > most) throw new XPathException("Function '" + name + "' in '" + _text + "' has an invalid number of arguments.");
			return part;
		}
	}

	/// <summary>
	/// Evaluates an expression. A value is a list of nodes in the order of the document, a string, a double
	/// or a bool.
	/// </summary>
	internal sealed class XPathEvaluator
	{
		private readonly XmlNode _root;
		private bool _ordered;

		private XPathEvaluator(XmlNode context)
		{
			XmlNode root = context;
			while (true)
			{
				XmlNode? parent = Parent(root);
				if (parent == null) break;
				root = parent;
			}
			_root = root;
		}

		/// <summary>The nodes an expression selects from a node, in the order of the document.</summary>
		internal static List<XmlNode> Select(XmlNode context, string xpath, XmlNamespaceManager? namespaces)
		{
			if (xpath == null) throw new ArgumentNullException("xpath");
			XPathPart expression = new XPathParser(xpath, namespaces).Parse();
			XPathEvaluator evaluator = new XPathEvaluator(context);
			if (evaluator.Evaluate(expression, context, 1, 1) is not List<XmlNode> nodes) throw new XPathException("Expression must evaluate to a node-set.");
			return nodes;
		}

		// ---- the tree as XPath sees it ----

		private static XmlNode? Parent(XmlNode node) => node is XmlAttribute attribute ? attribute.OwnerElement : node.ParentNode;

		/// <summary>The declaration and the document type are no nodes for XPath.</summary>
		private static bool Hidden(XmlNode node)
		{
			XmlNodeType type = node.NodeType;
			return type == XmlNodeType.XmlDeclaration || type == XmlNodeType.DocumentType;
		}

		private static bool IsNamespaceDeclaration(XmlAttribute attribute) => attribute.Prefix == "xmlns" || attribute.Name == "xmlns";

		private static bool IsText(XmlNode node)
		{
			XmlNodeType type = node.NodeType;
			return type == XmlNodeType.Text || type == XmlNodeType.CDATA || type == XmlNodeType.Whitespace || type == XmlNodeType.SignificantWhitespace;
		}

		private static string StringValue(XmlNode node)
		{
			switch (node.NodeType)
			{
				case XmlNodeType.Element:
				case XmlNodeType.Document:
					return node.InnerText;
				default:
					return node.Value ?? "";
			}
		}

		/// <summary>Numbers the nodes in the order of the document.</summary>
		private void EnsureOrder()
		{
			if (_ordered) return;
			_ordered = true;
			int next = 0;
			Number(_root, ref next);
		}

		private static void Number(XmlNode node, ref int next)
		{
			node._order = next++;
			if (node is XmlElement element && element.HasAttributes)
			{
				XmlAttributeCollection attributes = element.Attributes;
				for (int i = 0; i < attributes.Count; i++) attributes[i]._order = next++;
			}
			for (XmlNode? child = node._first; child != null; child = child._next) Number(child, ref next);
		}

		/// <summary>Puts nodes into the order of the document, each one once.</summary>
		private void Order(List<XmlNode> nodes)
		{
			if (nodes.Count < 2) return;
			EnsureOrder();

			bool sorted = true;
			for (int i = 1; i < nodes.Count; i++)
			{
				if (nodes[i - 1]._order >= nodes[i]._order)
				{
					sorted = false;
					break;
				}
			}
			if (sorted) return;

			nodes.Sort(CompareOrder);
			int kept = 1;
			for (int i = 1; i < nodes.Count; i++)
			{
				if (nodes[i] != nodes[kept - 1]) nodes[kept++] = nodes[i];
			}
			nodes.RemoveRange(kept, nodes.Count - kept);
		}

		private static int CompareOrder(XmlNode left, XmlNode right) => left._order < right._order ? -1 : left._order > right._order ? 1 : 0;

		// ---- steps ----

		private static bool Matches(XmlNode node, XPathPart step)
		{
			bool principal = step.Axis == XPathPart.AxisAttribute ? node.NodeType == XmlNodeType.Attribute : node.NodeType == XmlNodeType.Element;
			switch (step.Test)
			{
				case XPathPart.TestName: return principal && node.LocalName == step.Text && node.NamespaceURI == step.Namespace;
				case XPathPart.TestAnyName: return principal;
				case XPathPart.TestNamespace: return principal && node.NamespaceURI == step.Namespace;
				case XPathPart.TestText: return IsText(node);
				case XPathPart.TestComment: return node.NodeType == XmlNodeType.Comment;
				case XPathPart.TestInstruction: return node.NodeType == XmlNodeType.ProcessingInstruction && (step.Text == null || node.Name == step.Text);
				default: return true;
			}
		}

		private static void Take(XmlNode node, XPathPart step, List<XmlNode> into)
		{
			if (!Hidden(node) && Matches(node, step)) into.Add(node);
		}

		private static void TakeDescendants(XmlNode node, XPathPart step, List<XmlNode> into)
		{
			for (XmlNode? child = node._first; child != null; child = child._next)
			{
				Take(child, step, into);
				TakeDescendants(child, step, into);
			}
		}

		/// <summary>A node and what is in it, the last first.</summary>
		private static void TakeBackwards(XmlNode node, XPathPart step, List<XmlNode> into)
		{
			for (XmlNode? child = node._last; child != null; child = child._previous) TakeBackwards(child, step, into);
			Take(node, step, into);
		}

		/// <summary>The nodes of the axis of a step that pass its test, in the order of the axis.</summary>
		private static void Collect(XmlNode context, XPathPart step, List<XmlNode> into)
		{
			bool isAttribute = context.NodeType == XmlNodeType.Attribute;
			switch (step.Axis)
			{
				case XPathPart.AxisChild:
					for (XmlNode? child = context._first; child != null; child = child._next) Take(child, step, into);
					break;

				case XPathPart.AxisDescendant:
					TakeDescendants(context, step, into);
					break;

				case XPathPart.AxisDescendantOrSelf:
					Take(context, step, into);
					TakeDescendants(context, step, into);
					break;

				case XPathPart.AxisParent:
				{
					XmlNode? parent = Parent(context);
					if (parent != null) Take(parent, step, into);
					break;
				}

				case XPathPart.AxisAncestor:
				case XPathPart.AxisAncestorOrSelf:
					if (step.Axis == XPathPart.AxisAncestorOrSelf) Take(context, step, into);
					for (XmlNode? ancestor = Parent(context); ancestor != null; ancestor = Parent(ancestor)) Take(ancestor, step, into);
					break;

				case XPathPart.AxisFollowingSibling:
					if (isAttribute) break;
					for (XmlNode? sibling = context._next; sibling != null; sibling = sibling._next) Take(sibling, step, into);
					break;

				case XPathPart.AxisPrecedingSibling:
					if (isAttribute) break;
					for (XmlNode? sibling = context._previous; sibling != null; sibling = sibling._previous) Take(sibling, step, into);
					break;

				case XPathPart.AxisFollowing:
				{
					// what is in the element of an attribute follows the attribute
					if (isAttribute) TakeDescendants(Parent(context)!, step, into);
					for (XmlNode? node = isAttribute ? Parent(context) : context; node != null; node = Parent(node))
					{
						for (XmlNode? sibling = node._next; sibling != null; sibling = sibling._next)
						{
							Take(sibling, step, into);
							TakeDescendants(sibling, step, into);
						}
					}
					break;
				}

				case XPathPart.AxisPreceding:
					for (XmlNode? node = isAttribute ? Parent(context) : context; node != null; node = Parent(node))
					{
						for (XmlNode? sibling = node._previous; sibling != null; sibling = sibling._previous) TakeBackwards(sibling, step, into);
					}
					break;

				case XPathPart.AxisAttribute:
					if (context is XmlElement element && element.HasAttributes)
					{
						XmlAttributeCollection attributes = element.Attributes;
						for (int i = 0; i < attributes.Count; i++)
						{
							if (!IsNamespaceDeclaration(attributes[i]) && Matches(attributes[i], step)) into.Add(attributes[i]);
						}
					}
					break;

				default:
					Take(context, step, into);
					break;
			}
		}

		private static bool IsReverse(int axis)
		{
			return axis == XPathPart.AxisAncestor || axis == XPathPart.AxisAncestorOrSelf || axis == XPathPart.AxisPrecedingSibling || axis == XPathPart.AxisPreceding;
		}

		/// <summary>Keeps the nodes a predicate is true for; a number is true for the node at that place.</summary>
		private List<XmlNode> Filter(List<XmlNode> nodes, XPathPart predicate)
		{
			List<XmlNode> kept = new List<XmlNode>();
			int count = nodes.Count;
			for (int i = 0; i < count; i++)
			{
				object value = Evaluate(predicate, nodes[i], i + 1, count);
				bool keep = value is double number ? number == i + 1 : ToBoolean(value);
				if (keep) kept.Add(nodes[i]);
			}
			return kept;
		}

		private List<XmlNode> EvaluatePath(XPathPart path, XmlNode context, int position, int size)
		{
			List<XmlNode> nodes;
			if (path.Left != null)
			{
				if (Evaluate(path.Left, context, position, size) is not List<XmlNode> start) throw new XPathException("Expression must evaluate to a node-set.");
				nodes = start;
			}
			else
			{
				nodes = new List<XmlNode>();
				nodes.Add(path.Absolute ? _root : context);
			}

			List<XPathPart> steps = path.Items!;
			for (int s = 0; s < steps.Count; s++)
			{
				XPathPart step = steps[s];
				List<XmlNode> result = new List<XmlNode>();
				for (int i = 0; i < nodes.Count; i++)
				{
					if (step.Predicates == null)
					{
						Collect(nodes[i], step, result);
						continue;
					}

					// the places of a predicate count along the axis, from this node
					List<XmlNode> found = new List<XmlNode>();
					Collect(nodes[i], step, found);
					for (int p = 0; p < step.Predicates.Count; p++) found = Filter(found, step.Predicates[p]);
					result.AddRange(found);
				}

				if (nodes.Count > 1 || IsReverse(step.Axis)) Order(result);
				nodes = result;
			}
			return nodes;
		}

		// ---- values ----

		private static bool ToBoolean(object value)
		{
			if (value is bool boolean) return boolean;
			if (value is double number) return number != 0 && !double.IsNaN(number);
			if (value is string text) return text.Length != 0;
			return ((List<XmlNode>)value).Count != 0;
		}

		private static string ToText(object value)
		{
			if (value is string text) return text;
			if (value is bool boolean) return boolean ? "true" : "false";
			if (value is double number) return NumberText(number);
			List<XmlNode> nodes = (List<XmlNode>)value;
			return nodes.Count == 0 ? "" : StringValue(nodes[0]);
		}

		private static double ToNumber(object value)
		{
			if (value is double number) return number;
			if (value is bool boolean) return boolean ? 1 : 0;
			return TextNumber(ToText(value));
		}

		private static string NumberText(double number)
		{
			if (double.IsNaN(number)) return "NaN";
			if (double.IsPositiveInfinity(number)) return "Infinity";
			if (double.IsNegativeInfinity(number)) return "-Infinity";
			if (number == 0) return 1 / number < 0 ? "-0" : "0";
			if (number == Math.Floor(number) && Math.Abs(number) < 1e15) return ((long)number).ToString();
			return number.ToString();
		}

		/// <summary>
		/// The number a text is: digits with an optional sign and point, and nothing else but white space
		/// around them. Like in .NET "Infinity" and "-Infinity" are numbers as well.
		/// </summary>
		private static double TextNumber(string text)
		{
			int start = 0;
			int end = text.Length;
			while (start < end && IsSpace(text[start])) start++;
			while (end > start && IsSpace(text[end - 1])) end--;
			if (start == end) return double.NaN;

			int pos = start;
			bool negative = text[pos] == '-';
			if (negative) pos++;
			if (end - pos == 8 && string.CompareOrdinal(text, pos, "Infinity", 0, 8) == 0) return negative ? double.NegativeInfinity : double.PositiveInfinity;
			int digits = 0;
			while (pos < end && text[pos] >= '0' && text[pos] <= '9') { pos++; digits++; }
			if (pos < end && text[pos] == '.')
			{
				pos++;
				while (pos < end && text[pos] >= '0' && text[pos] <= '9') { pos++; digits++; }
			}
			if (pos != end || digits == 0) return double.NaN;
			if (!double.TryParse(text.Substring(start, end - start), out double value)) return double.NaN;
			return value == 0 && negative ? -0.0 : value;
		}

		private static bool IsSpace(char c) => c == ' ' || c == '\t' || c == '\n' || c == '\r';

		private static double Round(double number)
		{
			if (double.IsNaN(number) || double.IsInfinity(number)) return number;
			if (number < 0 && number >= -0.5) return -0.0;
			return Math.Floor(number + 0.5);
		}

		private static bool CompareNumbers(int kind, double left, double right)
		{
			switch (kind)
			{
				case XPathPart.Equal: return left == right;
				case XPathPart.NotEqual: return left != right;
				case XPathPart.Less: return left < right;
				case XPathPart.LessOrEqual: return left <= right;
				case XPathPart.Greater: return left > right;
				default: return left >= right;
			}
		}

		private static bool CompareValues(int kind, object left, object right)
		{
			bool equality = kind == XPathPart.Equal || kind == XPathPart.NotEqual;
			if (!equality) return CompareNumbers(kind, ToNumber(left), ToNumber(right));

			bool equal;
			if (left is bool || right is bool) equal = ToBoolean(left) == ToBoolean(right);
			else if (left is double || right is double) equal = ToNumber(left) == ToNumber(right);
			else equal = ToText(left) == ToText(right);
			return kind == XPathPart.Equal ? equal : !equal;
		}

		/// <summary>A comparison; with nodes it is true when it is true for one of them.</summary>
		private static bool Compare(int kind, object left, object right)
		{
			List<XmlNode>? leftNodes = left as List<XmlNode>;
			List<XmlNode>? rightNodes = right as List<XmlNode>;
			if (leftNodes == null && rightNodes == null) return CompareValues(kind, left, right);

			if (leftNodes != null && rightNodes != null)
			{
				for (int i = 0; i < leftNodes.Count; i++)
				{
					string leftText = StringValue(leftNodes[i]);
					for (int j = 0; j < rightNodes.Count; j++)
					{
						if (CompareValues(kind, leftText, StringValue(rightNodes[j]))) return true;
					}
				}
				return false;
			}

			// nodes and a value that is none
			List<XmlNode> nodes = leftNodes ?? rightNodes!;
			object other = leftNodes != null ? right : left;
			if (other is bool)
			{
				object asBoolean = nodes.Count != 0;
				return leftNodes != null ? CompareValues(kind, asBoolean, other) : CompareValues(kind, other, asBoolean);
			}
			for (int i = 0; i < nodes.Count; i++)
			{
				object text = StringValue(nodes[i]);
				if (leftNodes != null ? CompareValues(kind, text, other) : CompareValues(kind, other, text)) return true;
			}
			return false;
		}

		private object Evaluate(XPathPart part, XmlNode context, int position, int size)
		{
			switch (part.Kind)
			{
				case XPathPart.Or:
					return ToBoolean(Evaluate(part.Left!, context, position, size)) || ToBoolean(Evaluate(part.Right!, context, position, size));

				case XPathPart.And:
					return ToBoolean(Evaluate(part.Left!, context, position, size)) && ToBoolean(Evaluate(part.Right!, context, position, size));

				case XPathPart.Equal:
				case XPathPart.NotEqual:
				case XPathPart.Less:
				case XPathPart.LessOrEqual:
				case XPathPart.Greater:
				case XPathPart.GreaterOrEqual:
					return Compare(part.Kind, Evaluate(part.Left!, context, position, size), Evaluate(part.Right!, context, position, size));

				case XPathPart.Add:
				case XPathPart.Subtract:
				case XPathPart.Multiply:
				case XPathPart.Divide:
				case XPathPart.Modulo:
				{
					double left = ToNumber(Evaluate(part.Left!, context, position, size));
					double right = ToNumber(Evaluate(part.Right!, context, position, size));
					switch (part.Kind)
					{
						case XPathPart.Add: return left + right;
						case XPathPart.Subtract: return left - right;
						case XPathPart.Multiply: return left * right;
						case XPathPart.Divide: return left / right;
						default: return left % right;
					}
				}

				case XPathPart.Negate:
					return -ToNumber(Evaluate(part.Left!, context, position, size));

				case XPathPart.Union:
				{
					if (Evaluate(part.Left!, context, position, size) is not List<XmlNode> left || Evaluate(part.Right!, context, position, size) is not List<XmlNode> right)
					{
						throw new XPathException("Expression must evaluate to a node-set.");
					}
					List<XmlNode> both = new List<XmlNode>(left);
					both.AddRange(right);
					Order(both);
					return both;
				}

				case XPathPart.Number:
					return part.Value;

				case XPathPart.Literal:
					return part.Text!;

				case XPathPart.Path:
					return EvaluatePath(part, context, position, size);

				case XPathPart.Filter:
				{
					if (Evaluate(part.Left!, context, position, size) is not List<XmlNode> nodes) throw new XPathException("Expression must evaluate to a node-set.");
					for (int p = 0; p < part.Predicates!.Count; p++) nodes = Filter(nodes, part.Predicates[p]);
					return nodes;
				}

				default:
					return Call(part, context, position, size);
			}
		}

		// ---- functions ----

		private string TextArgument(XPathPart call, int index, XmlNode context, int position, int size)
		{
			if (index >= call.Items!.Count) return StringValue(context);
			return ToText(Evaluate(call.Items[index], context, position, size));
		}

		private double NumberArgument(XPathPart call, int index, XmlNode context, int position, int size)
		{
			return ToNumber(Evaluate(call.Items![index], context, position, size));
		}

		/// <summary>The node a function about names is asked for: the first of its argument, the context node without one.</summary>
		private XmlNode? NodeArgument(XPathPart call, XmlNode context, int position, int size)
		{
			if (call.Items!.Count == 0) return context;
			if (Evaluate(call.Items[0], context, position, size) is not List<XmlNode> nodes) throw new XPathException("Expression must evaluate to a node-set.");
			return nodes.Count == 0 ? null : nodes[0];
		}

		private static bool HasName(XmlNode node)
		{
			XmlNodeType type = node.NodeType;
			return type == XmlNodeType.Element || type == XmlNodeType.Attribute || type == XmlNodeType.ProcessingInstruction;
		}

		private object Call(XPathPart call, XmlNode context, int position, int size)
		{
			switch (call.Text)
			{
				case "last": return (double)size;
				case "position": return (double)position;
				case "true": return true;
				case "false": return false;
				case "not": return !ToBoolean(Evaluate(call.Items![0], context, position, size));
				case "boolean": return ToBoolean(Evaluate(call.Items![0], context, position, size));

				case "count":
				{
					if (Evaluate(call.Items![0], context, position, size) is not List<XmlNode> nodes) throw new XPathException("Expression must evaluate to a node-set.");
					return (double)nodes.Count;
				}

				case "sum":
				{
					if (Evaluate(call.Items![0], context, position, size) is not List<XmlNode> nodes) throw new XPathException("Expression must evaluate to a node-set.");
					double sum = 0;
					for (int i = 0; i < nodes.Count; i++) sum += TextNumber(StringValue(nodes[i]));
					return sum;
				}

				case "name":
				{
					XmlNode? node = NodeArgument(call, context, position, size);
					return node != null && HasName(node) ? node.Name : "";
				}

				case "local-name":
				{
					XmlNode? node = NodeArgument(call, context, position, size);
					return node != null && HasName(node) ? node.LocalName : "";
				}

				case "namespace-uri":
				{
					XmlNode? node = NodeArgument(call, context, position, size);
					return node != null && HasName(node) ? node.NamespaceURI : "";
				}

				case "string": return TextArgument(call, 0, context, position, size);
				case "string-length": return (double)TextArgument(call, 0, context, position, size).Length;

				case "number":
					if (call.Items!.Count == 0) return TextNumber(StringValue(context));
					return NumberArgument(call, 0, context, position, size);

				case "floor": return Math.Floor(NumberArgument(call, 0, context, position, size));
				case "ceiling": return Math.Ceiling(NumberArgument(call, 0, context, position, size));
				case "round": return Round(NumberArgument(call, 0, context, position, size));

				case "concat":
				{
					StringBuilder text = new StringBuilder();
					for (int i = 0; i < call.Items!.Count; i++) text.Append(TextArgument(call, i, context, position, size));
					return text.ToString();
				}

				case "starts-with":
					return TextArgument(call, 0, context, position, size).StartsWith(TextArgument(call, 1, context, position, size), StringComparison.Ordinal);

				case "contains":
					return TextArgument(call, 0, context, position, size).IndexOf(TextArgument(call, 1, context, position, size), StringComparison.Ordinal) >= 0;

				case "substring-before":
				{
					string text = TextArgument(call, 0, context, position, size);
					int at = text.IndexOf(TextArgument(call, 1, context, position, size), StringComparison.Ordinal);
					return at <= 0 ? "" : text.Substring(0, at);
				}

				case "substring-after":
				{
					string text = TextArgument(call, 0, context, position, size);
					string part = TextArgument(call, 1, context, position, size);
					int at = text.IndexOf(part, StringComparison.Ordinal);
					return at < 0 ? "" : text.Substring(at + part.Length);
				}

				case "substring":
				{
					// the characters whose place, counted from 1, is not before the start and before start + length
					string text = TextArgument(call, 0, context, position, size);
					double first = Round(NumberArgument(call, 1, context, position, size));
					double end = call.Items!.Count == 3 ? first + Round(NumberArgument(call, 2, context, position, size)) : double.PositiveInfinity;
					StringBuilder result = new StringBuilder();
					for (int i = 0; i < text.Length; i++)
					{
						if (i + 1 >= first && i + 1 < end) result.Append(text[i]);
					}
					return result.ToString();
				}

				case "normalize-space":
				{
					string text = TextArgument(call, 0, context, position, size);
					StringBuilder result = new StringBuilder();
					bool pending = false;
					for (int i = 0; i < text.Length; i++)
					{
						if (IsSpace(text[i]))
						{
							pending = result.Length != 0;
							continue;
						}
						if (pending) result.Append(' ');
						pending = false;
						result.Append(text[i]);
					}
					return result.ToString();
				}

				case "translate":
				{
					string text = TextArgument(call, 0, context, position, size);
					string from = TextArgument(call, 1, context, position, size);
					string to = TextArgument(call, 2, context, position, size);
					StringBuilder result = new StringBuilder();
					for (int i = 0; i < text.Length; i++)
					{
						int at = from.IndexOf(text[i]);
						if (at < 0) result.Append(text[i]);
						else if (at < to.Length) result.Append(to[at]);
					}
					return result.ToString();
				}

				case "id":
				{
					// no document type is understood, so no attribute is known to be an ID: nothing is found
					Evaluate(call.Items![0], context, position, size);
					return new List<XmlNode>();
				}

				default:
				{
					// lang: the language of the nearest xml:lang is the one asked for, or a part of it. Like in
					// .NET that is so for an empty text when no language is given.
					string wanted = TextArgument(call, 0, context, position, size);
					string language = "";
					for (XmlNode? node = context; node != null; node = Parent(node))
					{
						if (node is not XmlElement element || !element.HasAttribute("xml:lang")) continue;
						language = element.GetAttribute("xml:lang");
						break;
					}
					return language.StartsWith(wanted, StringComparison.OrdinalIgnoreCase) && (language.Length == wanted.Length || language[wanted.Length] == '-');
				}
			}
		}
	}
}
