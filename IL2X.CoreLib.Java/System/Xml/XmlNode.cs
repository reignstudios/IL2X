using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Xml.XPath;

// The document object model of XML: XmlDocument and its nodes.
//
// Intentional differences from .NET:
// - There is no XmlReader: the text of a document is read by a parser of this library (XmlParser.cs) that
//   builds the nodes directly. It reads what XmlDocument.LoadXml of .NET reads, with these limits:
//   the declarations inside a document type (<!DOCTYPE name [...]>) are kept as text and not understood, so
//   entities other than the five of XML and character references are an XmlException ("undeclared entity"),
//   attributes get no default values and nothing is validated. External entities are never loaded (.NET
//   does not load them either without an XmlResolver).
// - An attribute holds its value as a string: it has no child nodes (in .NET the value is an XmlText child).
// - GetElementsByTagName returns the elements that are there when it is called, not a list that follows
//   later changes of the document. ChildNodes does follow them.
// - No events (NodeInserted, ...), no XmlDocumentFragment, XmlEntityReference, XmlEntity, XmlNotation,
//   no schema information, no CreateNavigator: XPath expressions are evaluated on the nodes (XPath.cs).
// - The messages of exceptions name the same problem as the ones of .NET, mostly in other words.
namespace System.Xml
{
	public enum XmlNodeType
	{
		None,
		Element,
		Attribute,
		Text,
		CDATA,
		EntityReference,
		Entity,
		ProcessingInstruction,
		Comment,
		Document,
		DocumentType,
		DocumentFragment,
		Notation,
		Whitespace,
		SignificantWhitespace,
		EndElement,
		EndEntity,
		XmlDeclaration
	}

	/// <summary>Text that is not XML, with the place where it stops being it.</summary>
	public class XmlException : SystemException
	{
		public XmlException() : this("An XML error has occurred.") { }

		public XmlException(string? message) : this(message, null, 0, 0) { }

		public XmlException(string? message, Exception? innerException) : this(message, innerException, 0, 0) { }

		public XmlException(string? message, Exception? innerException, int lineNumber, int linePosition)
			: base(lineNumber == 0 ? message : message + " Line " + lineNumber.ToString() + ", position " + linePosition.ToString() + ".", innerException)
		{
			LineNumber = lineNumber;
			LinePosition = linePosition;
		}

		/// <summary>The line of the problem, counted from 1; 0 when it has no place.</summary>
		public int LineNumber { get; }

		/// <summary>The character in the line, counted from 1.</summary>
		public int LinePosition { get; }
	}

	/// <summary>A table of names. Names of one table that are equal are the same object.</summary>
	public abstract class XmlNameTable
	{
		public abstract string? Get(char[] array, int offset, int length);
		public abstract string? Get(string array);
		public abstract string Add(char[] array, int offset, int length);
		public abstract string Add(string array);
	}

	public class NameTable : XmlNameTable
	{
		private readonly Dictionary<string, string> _names = new Dictionary<string, string>();

		public override string? Get(string array)
		{
			if (array == null) throw new ArgumentNullException("array");
			return _names.TryGetValue(array, out string? name) ? name : null;
		}

		public override string? Get(char[] array, int offset, int length) => Get(new string(array, offset, length));

		public override string Add(string array)
		{
			if (array == null) throw new ArgumentNullException("array");
			if (_names.TryGetValue(array, out string? name)) return name;
			_names[array] = array;
			return array;
		}

		public override string Add(char[] array, int offset, int length) => Add(new string(array, offset, length));
	}

	/// <summary>The namespaces prefixes stand for, in scopes that can be opened and closed.</summary>
	public class XmlNamespaceManager : IEnumerable
	{
		internal const string XmlNamespace = "http://www.w3.org/XML/1998/namespace";
		internal const string XmlnsNamespace = "http://www.w3.org/2000/xmlns/";

		private readonly XmlNameTable? _nameTable;
		private readonly List<string> _prefixes = new List<string>();
		private readonly List<string> _uris = new List<string>();
		private readonly List<int> _scopes = new List<int>();

		public XmlNamespaceManager(XmlNameTable nameTable)
		{
			_nameTable = nameTable;
			_prefixes.Add("xmlns");
			_uris.Add(XmlnsNamespace);
			_prefixes.Add("xml");
			_uris.Add(XmlNamespace);
			_prefixes.Add("");
			_uris.Add("");
			_scopes.Add(_prefixes.Count);
		}

		public virtual XmlNameTable? NameTable => _nameTable;

		public virtual string DefaultNamespace => LookupNamespace("") ?? "";

		private int ScopeStart => _scopes[_scopes.Count - 1];

		public virtual void PushScope()
		{
			_scopes.Add(_prefixes.Count);
		}

		public virtual bool PopScope()
		{
			if (_scopes.Count <= 1) return false;
			int start = ScopeStart;
			_prefixes.RemoveRange(start, _prefixes.Count - start);
			_uris.RemoveRange(start, _uris.Count - start);
			_scopes.RemoveAt(_scopes.Count - 1);
			return true;
		}

		public virtual void AddNamespace(string prefix, string uri)
		{
			if (uri == null) throw new ArgumentNullException("uri");
			if (prefix == null) throw new ArgumentNullException("prefix");
			if (prefix == "xml" || prefix == "xmlns") throw new ArgumentException("Prefixes beginning with \"xml\" (regardless of whether the characters are uppercase, lowercase, or some combination thereof) are reserved for use by XML.");

			for (int i = _prefixes.Count - 1; i >= ScopeStart; i--)
			{
				if (_prefixes[i] != prefix) continue;
				_uris[i] = uri;
				return;
			}
			_prefixes.Add(prefix);
			_uris.Add(uri);
		}

		public virtual void RemoveNamespace(string prefix, string uri)
		{
			if (uri == null) throw new ArgumentNullException("uri");
			if (prefix == null) throw new ArgumentNullException("prefix");

			for (int i = _prefixes.Count - 1; i >= ScopeStart; i--)
			{
				if (_prefixes[i] != prefix || _uris[i] != uri) continue;
				_prefixes.RemoveAt(i);
				_uris.RemoveAt(i);
				return;
			}
		}

		/// <summary>The namespace of a prefix, null when the prefix is not known.</summary>
		public virtual string? LookupNamespace(string prefix)
		{
			if (prefix == null) return null;
			for (int i = _prefixes.Count - 1; i >= 0; i--)
			{
				if (_prefixes[i] == prefix) return _uris[i];
			}
			return null;
		}

		/// <summary>A prefix of a namespace, null when it has none.</summary>
		public virtual string? LookupPrefix(string uri)
		{
			if (uri == null) return null;
			for (int i = _prefixes.Count - 1; i >= 0; i--)
			{
				if (_uris[i] == uri && LookupNamespace(_prefixes[i]) == uri) return _prefixes[i];
			}
			return null;
		}

		/// <summary>Whether the prefix was added in the scope that is open now.</summary>
		public virtual bool HasNamespace(string prefix)
		{
			for (int i = _prefixes.Count - 1; i >= ScopeStart; i--)
			{
				if (_prefixes[i] == prefix) return true;
			}
			return false;
		}

		/// <summary>The prefixes that are known.</summary>
		public virtual IEnumerator GetEnumerator()
		{
			List<string> prefixes = new List<string>();
			for (int i = 0; i < _prefixes.Count; i++)
			{
				if (!prefixes.Contains(_prefixes[i])) prefixes.Add(_prefixes[i]);
			}
			return prefixes.GetEnumerator();
		}
	}

	/// <summary>A list of nodes.</summary>
	public abstract class XmlNodeList : IEnumerable, IDisposable
	{
		public abstract int Count { get; }
		public abstract XmlNode? Item(int index);
		public abstract IEnumerator GetEnumerator();

		[IndexerName("ItemOf")]
		public virtual XmlNode? this[int i] => Item(i);

		void IDisposable.Dispose() { }
	}

	/// <summary>The children of a node as they are when the list is asked.</summary>
	internal sealed class XmlChildNodes : XmlNodeList
	{
		private readonly XmlNode _parent;

		internal XmlChildNodes(XmlNode parent)
		{
			_parent = parent;
		}

		public override int Count
		{
			get
			{
				int count = 0;
				for (XmlNode? child = _parent._first; child != null; child = child._next) count++;
				return count;
			}
		}

		public override XmlNode? Item(int index)
		{
			if (index < 0) return null;
			XmlNode? child = _parent._first;
			while (child != null && index != 0)
			{
				child = child._next;
				index--;
			}
			return child;
		}

		public override IEnumerator GetEnumerator() => new XmlChildEnumerator(_parent);
	}

	internal sealed class XmlChildEnumerator : IEnumerator
	{
		private readonly XmlNode _parent;
		private XmlNode? _current;
		private bool _started;

		internal XmlChildEnumerator(XmlNode parent)
		{
			_parent = parent;
		}

		public object Current => _current ?? throw new InvalidOperationException("Enumeration has either not started or has already finished.");

		public bool MoveNext()
		{
			if (!_started)
			{
				_started = true;
				_current = _parent._first;
			}
			else if (_current != null)
			{
				_current = _current._next;
			}
			return _current != null;
		}

		public void Reset()
		{
			_started = false;
			_current = null;
		}
	}

	/// <summary>A list of nodes that does not change.</summary>
	internal sealed class XmlFixedNodeList : XmlNodeList
	{
		private readonly List<XmlNode> _nodes;

		internal XmlFixedNodeList(List<XmlNode> nodes)
		{
			_nodes = nodes;
		}

		public override int Count => _nodes.Count;
		public override XmlNode? Item(int index) => index >= 0 && index < _nodes.Count ? _nodes[index] : null;
		public override IEnumerator GetEnumerator() => _nodes.GetEnumerator();
	}

	/// <summary>A node of a document.</summary>
	public abstract class XmlNode : IEnumerable
	{
		internal XmlDocument? _document;
		internal XmlNode? _parent;
		internal XmlNode? _next;
		internal XmlNode? _previous;
		internal XmlNode? _first;
		internal XmlNode? _last;

		/// <summary>The place of the node in its document while an XPath expression is evaluated.</summary>
		internal int _order;

		internal XmlNode(XmlDocument? document)
		{
			_document = document;
		}

		public abstract string Name { get; }
		public abstract string LocalName { get; }
		public abstract XmlNodeType NodeType { get; }

		public virtual string? Value
		{
			get => null;
			set => throw new InvalidOperationException("Cannot set a value on node type '" + NodeType.ToString() + "'.");
		}

		public virtual string Prefix
		{
			get => "";
			set { }
		}

		public virtual string NamespaceURI => "";
		public virtual string BaseURI => "";
		public virtual bool IsReadOnly => false;
		public virtual XmlNode? ParentNode => _parent;
		public virtual XmlDocument? OwnerDocument => _document;
		public virtual XmlAttributeCollection? Attributes => null;
		public virtual XmlNodeList ChildNodes => new XmlChildNodes(this);
		public virtual XmlNode? FirstChild => _first;
		public virtual XmlNode? LastChild => _last;
		public virtual XmlNode? NextSibling => null;
		public virtual XmlNode? PreviousSibling => null;
		public virtual bool HasChildNodes => _first != null;

		/// <summary>Whether the node can have children at all.</summary>
		internal virtual bool IsContainer => false;

		/// <summary>Whether a node of that kind can be a child of this one.</summary>
		internal virtual bool AllowsChild(XmlNode child) => false;

		internal static bool IsTextNode(XmlNode node)
		{
			XmlNodeType type = node.NodeType;
			return type == XmlNodeType.Text || type == XmlNodeType.CDATA || type == XmlNodeType.Whitespace || type == XmlNodeType.SignificantWhitespace;
		}

		/// <summary>The text of the node and of everything in it.</summary>
		public virtual string InnerText
		{
			get
			{
				XmlNode? first = _first;
				if (first == null) return "";
				if (first._next == null && IsTextNode(first)) return first.Value ?? "";

				StringBuilder text = new StringBuilder();
				AppendText(text);
				return text.ToString();
			}
			set
			{
				XmlNode? first = _first;
				if (first != null && first._next == null && first.NodeType == XmlNodeType.Text)
				{
					first.Value = value;
					return;
				}
				RemoveChildren();
				AppendChild(OwnerDocument!.CreateTextNode(value));
			}
		}

		private void AppendText(StringBuilder text)
		{
			for (XmlNode? child = _first; child != null; child = child._next)
			{
				if (child._first != null) child.AppendText(text);
				else if (IsTextNode(child)) text.Append(child.Value);
			}
		}

		/// <summary>The node and everything in it as XML.</summary>
		public virtual string OuterXml
		{
			get
			{
				StringWriter text = new StringWriter();
				XmlTextWriter writer = new XmlTextWriter(text);
				WriteTo(writer);
				writer.Flush();
				return text.ToString();
			}
		}

		/// <summary>What is in the node as XML.</summary>
		public virtual string InnerXml
		{
			get
			{
				StringWriter text = new StringWriter();
				XmlTextWriter writer = new XmlTextWriter(text);
				WriteContentTo(writer);
				writer.Flush();
				return text.ToString();
			}
			set => throw new InvalidOperationException("Cannot set the 'InnerXml' for the current node because it is either read-only or cannot have children.");
		}

		/// <summary>The first child element with the name, null when there is none.</summary>
		public virtual XmlElement? this[string name]
		{
			get
			{
				for (XmlNode? child = _first; child != null; child = child._next)
				{
					if (child.NodeType == XmlNodeType.Element && child.Name == name) return (XmlElement)child;
				}
				return null;
			}
		}

		/// <summary>The first child element with the local name in the namespace, null when there is none.</summary>
		public virtual XmlElement? this[string localname, string ns]
		{
			get
			{
				for (XmlNode? child = _first; child != null; child = child._next)
				{
					if (child.NodeType == XmlNodeType.Element && child.LocalName == localname && child.NamespaceURI == ns) return (XmlElement)child;
				}
				return null;
			}
		}

		// ---- changing the children ----

		private void CheckNewChild(XmlNode newChild)
		{
			if (!IsContainer) throw new InvalidOperationException("The current node cannot contain other nodes.");
			if (newChild == null) throw new ArgumentNullException("newChild");

			XmlDocument? document = this as XmlDocument ?? _document;
			if (newChild._document != document || newChild is XmlDocument) throw new ArgumentException("The node to be inserted is from a different document context.");
			for (XmlNode? node = this; node != null; node = node._parent)
			{
				if (node == newChild) throw new ArgumentException("Cannot insert a node or any ancestor of that node as a child of itself.");
			}
			if (!AllowsChild(newChild)) throw new InvalidOperationException("The specified node cannot be inserted as the valid child of this node, because the specified node is the wrong type.");
		}

		/// <summary>Takes a node out of where it is.</summary>
		private static void Detach(XmlNode node)
		{
			XmlNode? parent = node._parent;
			if (parent == null) return;

			if (node._previous != null) node._previous._next = node._next;
			else parent._first = node._next;
			if (node._next != null) node._next._previous = node._previous;
			else parent._last = node._previous;

			node._parent = null;
			node._next = null;
			node._previous = null;
		}

		/// <summary>Called when a child was added.</summary>
		internal virtual void OnChildAdded() { }

		public virtual XmlNode? AppendChild(XmlNode newChild)
		{
			CheckNewChild(newChild);
			Detach(newChild);

			newChild._parent = this;
			newChild._previous = _last;
			if (_last != null) _last._next = newChild;
			else _first = newChild;
			_last = newChild;
			OnChildAdded();
			return newChild;
		}

		public virtual XmlNode? PrependChild(XmlNode newChild) => InsertBefore(newChild, _first);

		public virtual XmlNode? InsertBefore(XmlNode newChild, XmlNode? refChild)
		{
			if (refChild == null) return AppendChild(newChild);
			CheckNewChild(newChild);
			if (refChild._parent != this) throw new ArgumentException("The reference node is not a child of this node.");
			if (newChild == refChild) return newChild;
			Detach(newChild);

			newChild._parent = this;
			newChild._next = refChild;
			newChild._previous = refChild._previous;
			if (refChild._previous != null) refChild._previous._next = newChild;
			else _first = newChild;
			refChild._previous = newChild;
			OnChildAdded();
			return newChild;
		}

		public virtual XmlNode? InsertAfter(XmlNode newChild, XmlNode? refChild)
		{
			if (refChild == null) return InsertBefore(newChild, _first);
			if (refChild._parent != this) throw new ArgumentException("The reference node is not a child of this node.");
			if (newChild == refChild) return newChild;
			return InsertBefore(newChild, refChild._next == newChild ? newChild._next : refChild._next);
		}

		public virtual XmlNode RemoveChild(XmlNode oldChild)
		{
			if (!IsContainer) throw new InvalidOperationException("The current node cannot contain other nodes, so the node to be removed is not its child.");
			if (oldChild == null || oldChild._parent != this) throw new ArgumentException("The node to be removed is not a child of this node.");
			Detach(oldChild);
			return oldChild;
		}

		public virtual XmlNode ReplaceChild(XmlNode newChild, XmlNode oldChild)
		{
			if (oldChild == null || oldChild._parent != this) throw new ArgumentException("The node to be removed is not a child of this node.");
			if (newChild == oldChild) return oldChild;
			XmlNode? next = oldChild._next == newChild ? newChild._next : oldChild._next;
			RemoveChild(oldChild);
			InsertBefore(newChild, next);
			return oldChild;
		}

		internal void RemoveChildren()
		{
			while (_first != null) Detach(_first);
		}

		/// <summary>Removes the children, and the attributes of an element.</summary>
		public virtual void RemoveAll()
		{
			RemoveChildren();
		}

		// ---- copies ----

		/// <summary>A copy of the node for a document; with what is in it when asked for.</summary>
		internal abstract XmlNode CloneInto(XmlDocument document, bool deep);

		public virtual XmlNode CloneNode(bool deep) => CloneInto(OwnerDocument!, deep);

		public virtual XmlNode Clone() => CloneNode(true);

		// ---- namespaces ----

		/// <summary>The namespace a prefix stands for at this node; an empty string when it stands for none.</summary>
		public virtual string GetNamespaceOfPrefix(string prefix)
		{
			if (prefix == "xml") return XmlNamespaceManager.XmlNamespace;
			if (prefix == "xmlns") return XmlNamespaceManager.XmlnsNamespace;

			string declaration = prefix.Length == 0 ? "xmlns" : "xmlns:" + prefix;
			for (XmlNode? node = this is XmlAttribute attribute ? attribute.OwnerElement : this; node != null; node = node._parent)
			{
				if (node is not XmlElement element || !element.HasAttributes) continue;
				XmlAttribute? found = element.GetAttributeNode(declaration);
				if (found != null) return found.Value;
			}
			return "";
		}

		/// <summary>A prefix that stands for a namespace at this node; an empty string when there is none.</summary>
		public virtual string GetPrefixOfNamespace(string namespaceURI)
		{
			if (namespaceURI == XmlNamespaceManager.XmlNamespace) return "xml";
			if (namespaceURI == XmlNamespaceManager.XmlnsNamespace) return "xmlns";

			for (XmlNode? node = this is XmlAttribute attribute ? attribute.OwnerElement : this; node != null; node = node._parent)
			{
				if (node is not XmlElement element || !element.HasAttributes) continue;
				XmlAttributeCollection attributes = element.Attributes;
				for (int i = 0; i < attributes.Count; i++)
				{
					XmlAttribute candidate = attributes[i];
					if (candidate.Value != namespaceURI) continue;
					string prefix;
					if (candidate.Prefix == "xmlns") prefix = candidate.LocalName;
					else if (candidate.Prefix.Length == 0 && candidate.LocalName == "xmlns") prefix = "";
					else continue;

					// not when a nearer declaration gave the prefix another meaning
					if (GetNamespaceOfPrefix(prefix) == namespaceURI) return prefix;
				}
			}
			return "";
		}

		// ---- XPath ----

		/// <summary>The nodes an XPath expression selects from this node, in the order of the document.</summary>
		public XmlNodeList? SelectNodes(string xpath) => SelectNodes(xpath, null);

		public XmlNodeList? SelectNodes(string xpath, XmlNamespaceManager? nsmgr)
		{
			return new XmlFixedNodeList(XPathEvaluator.Select(this, xpath, nsmgr));
		}

		/// <summary>The first node an XPath expression selects from this node, null when it selects none.</summary>
		public XmlNode? SelectSingleNode(string xpath) => SelectSingleNode(xpath, null);

		public XmlNode? SelectSingleNode(string xpath, XmlNamespaceManager? nsmgr)
		{
			List<XmlNode> nodes = XPathEvaluator.Select(this, xpath, nsmgr);
			return nodes.Count == 0 ? null : nodes[0];
		}

		// ---- writing ----

		/// <summary>Writes the node.</summary>
		public abstract void WriteTo(XmlWriter w);

		/// <summary>Writes what is in the node.</summary>
		public abstract void WriteContentTo(XmlWriter w);

		internal void WriteChildrenTo(XmlWriter w)
		{
			for (XmlNode? child = _first; child != null; child = child._next) child.WriteTo(w);
		}

		/// <summary>The children.</summary>
		public IEnumerator GetEnumerator() => new XmlChildEnumerator(this);
	}

	/// <summary>A node that has nodes before and after it.</summary>
	public abstract class XmlLinkedNode : XmlNode
	{
		internal XmlLinkedNode(XmlDocument document) : base(document) { }

		public override XmlNode? NextSibling => _next;
		public override XmlNode? PreviousSibling => _previous;
	}

	public class XmlAttribute : XmlNode
	{
		private readonly string _prefix;
		private readonly string _localName;
		private readonly string _namespace;
		private readonly string _name;
		private string _value = "";
		internal XmlElement? _owner;

		protected internal XmlAttribute(string? prefix, string localName, string? namespaceURI, XmlDocument doc) : base(doc)
		{
			_prefix = prefix ?? "";
			_localName = localName;
			_namespace = namespaceURI ?? "";
			_name = _prefix.Length == 0 ? localName : _prefix + ":" + localName;
		}

		public override string Name => _name;
		public override string LocalName => _localName;
		public override string NamespaceURI => _namespace;
		public override XmlNodeType NodeType => XmlNodeType.Attribute;
		public override XmlNode? ParentNode => null;
		public virtual XmlElement? OwnerElement => _owner;
		public virtual bool Specified => true;

		public override string Prefix
		{
			get => _prefix;
			set { }
		}

		public override string Value
		{
			get => _value;
			set => _value = value ?? "";
		}

		public override string InnerText
		{
			get => _value;
			set => _value = value ?? "";
		}

		internal override XmlNode CloneInto(XmlDocument document, bool deep)
		{
			XmlAttribute copy = document.CreateAttribute(_prefix, _localName, _namespace);
			copy._value = _value;
			return copy;
		}

		public override void WriteTo(XmlWriter w)
		{
			w.WriteStartAttribute(_prefix, _localName, _namespace);
			WriteContentTo(w);
			w.WriteEndAttribute();
		}

		public override void WriteContentTo(XmlWriter w)
		{
			w.WriteString(_value);
		}
	}

	/// <summary>The attributes of an element, in the order they were added.</summary>
	public class XmlNamedNodeMap : IEnumerable
	{
		internal readonly List<XmlAttribute> _items = new List<XmlAttribute>();
		internal readonly XmlElement _element;

		internal XmlNamedNodeMap(XmlElement element)
		{
			_element = element;
		}

		public virtual int Count => _items.Count;

		public virtual XmlNode? Item(int index) => index >= 0 && index < _items.Count ? _items[index] : null;

		internal int IndexOf(string name)
		{
			for (int i = 0; i < _items.Count; i++)
			{
				if (_items[i].Name == name) return i;
			}
			return -1;
		}

		internal int IndexOf(string localName, string? namespaceURI)
		{
			namespaceURI ??= "";
			for (int i = 0; i < _items.Count; i++)
			{
				if (_items[i].LocalName == localName && _items[i].NamespaceURI == namespaceURI) return i;
			}
			return -1;
		}

		public virtual XmlNode? GetNamedItem(string name)
		{
			int index = IndexOf(name);
			return index < 0 ? null : _items[index];
		}

		public virtual XmlNode? GetNamedItem(string localName, string? namespaceURI)
		{
			int index = IndexOf(localName, namespaceURI);
			return index < 0 ? null : _items[index];
		}

		/// <summary>An attribute that can become one of this element.</summary>
		internal XmlAttribute CheckNew(XmlNode node)
		{
			if (node is not XmlAttribute attribute) throw new ArgumentException("The named node is of the wrong type.");
			if (attribute._document != _element._document) throw new ArgumentException("The named node is from a different document context.");
			if (attribute._owner != null && attribute._owner != _element) throw new InvalidOperationException("The 'Attribute' node cannot be inserted because it is already an attribute of another element.");
			return attribute;
		}

		/// <summary>Adds an attribute; one with the same name is replaced and returned.</summary>
		public virtual XmlNode? SetNamedItem(XmlNode? node)
		{
			if (node == null) return null;
			XmlAttribute attribute = CheckNew(node);

			int index = IndexOf(attribute.LocalName, attribute.NamespaceURI);
			if (index >= 0 && _items[index] == attribute) return attribute;

			XmlAttribute? old = null;
			if (index >= 0)
			{
				old = _items[index];
				old._owner = null;
				_items[index] = attribute;
			}
			else
			{
				_items.Add(attribute);
			}
			attribute._owner = _element;
			return old;
		}

		public virtual XmlNode? RemoveNamedItem(string name)
		{
			int index = IndexOf(name);
			return index < 0 ? null : RemoveAtIndex(index);
		}

		public virtual XmlNode? RemoveNamedItem(string localName, string? namespaceURI)
		{
			int index = IndexOf(localName, namespaceURI);
			return index < 0 ? null : RemoveAtIndex(index);
		}

		internal XmlAttribute RemoveAtIndex(int index)
		{
			XmlAttribute attribute = _items[index];
			_items.RemoveAt(index);
			attribute._owner = null;
			return attribute;
		}

		public virtual IEnumerator GetEnumerator() => _items.GetEnumerator();
	}

	public sealed class XmlAttributeCollection : XmlNamedNodeMap, ICollection
	{
		internal XmlAttributeCollection(XmlElement element) : base(element) { }

		[IndexerName("ItemOf")]
		public XmlAttribute this[int i] => _items[i];

		[IndexerName("ItemOf")]
		public XmlAttribute? this[string name] => (XmlAttribute?)GetNamedItem(name);

		[IndexerName("ItemOf")]
		public XmlAttribute? this[string localName, string? namespaceURI] => (XmlAttribute?)GetNamedItem(localName, namespaceURI);

		/// <summary>Adds an attribute at the end; one with the same name is removed. An attribute of another element is taken away from it.</summary>
		public XmlAttribute Append(XmlAttribute node)
		{
			if (node._document != _element._document) throw new ArgumentException("The named node is from a different document context.");
			if (node._owner != null) node._owner.Attributes.Remove(node);
			int index = IndexOf(node.LocalName, node.NamespaceURI);
			if (index >= 0) RemoveAtIndex(index);
			_items.Add(node);
			node._owner = _element;
			return node;
		}

		/// <summary>Adds an attribute at the start; one with the same name is removed.</summary>
		public XmlAttribute Prepend(XmlAttribute node)
		{
			Append(node);
			_items.RemoveAt(_items.Count - 1);
			_items.Insert(0, node);
			return node;
		}

		public XmlAttribute? Remove(XmlAttribute? node)
		{
			if (node == null) return null;
			int index = _items.IndexOf(node);
			return index < 0 ? null : RemoveAtIndex(index);
		}

		public XmlAttribute? RemoveAt(int i) => i >= 0 && i < _items.Count ? RemoveAtIndex(i) : null;

		public void RemoveAll()
		{
			while (_items.Count != 0) RemoveAtIndex(_items.Count - 1);
		}

		public void CopyTo(XmlAttribute[] array, int index)
		{
			for (int i = 0; i < _items.Count; i++) array[index + i] = _items[i];
		}

		void ICollection.CopyTo(Array array, int index)
		{
			XmlAttribute[] target = (XmlAttribute[])array;
			CopyTo(target, index);
		}

		bool ICollection.IsSynchronized => false;
		object ICollection.SyncRoot => this;
		int ICollection.Count => _items.Count;
	}

	public class XmlElement : XmlLinkedNode
	{
		private readonly string _prefix;
		private readonly string _localName;
		private readonly string _namespace;
		private readonly string _name;
		private XmlAttributeCollection? _attributes;
		private bool _isEmpty = true;

		protected internal XmlElement(string? prefix, string localName, string? namespaceURI, XmlDocument doc) : base(doc)
		{
			_prefix = prefix ?? "";
			_localName = localName;
			_namespace = namespaceURI ?? "";
			_name = _prefix.Length == 0 ? localName : _prefix + ":" + localName;
		}

		public override string Name => _name;
		public override string LocalName => _localName;
		public override string NamespaceURI => _namespace;
		public override XmlNodeType NodeType => XmlNodeType.Element;
		public override XmlAttributeCollection Attributes => _attributes ??= new XmlAttributeCollection(this);
		public virtual bool HasAttributes => _attributes != null && _attributes.Count != 0;

		public override string Prefix
		{
			get => _prefix;
			set { }
		}

		internal override bool IsContainer => true;

		internal override bool AllowsChild(XmlNode child)
		{
			switch (child.NodeType)
			{
				case XmlNodeType.Element:
				case XmlNodeType.Text:
				case XmlNodeType.CDATA:
				case XmlNodeType.Comment:
				case XmlNodeType.ProcessingInstruction:
				case XmlNodeType.Whitespace:
				case XmlNodeType.SignificantWhitespace:
					return true;
				default:
					return false;
			}
		}

		/// <summary>
		/// Whether the element is written in the short form (<![CDATA[<a />]]>). An element that was given a child
		/// is not, also when the child is gone again.
		/// </summary>
		public bool IsEmpty
		{
			get => _isEmpty;
			set
			{
				if (value) RemoveChildren();
				_isEmpty = value;
			}
		}

		internal override void OnChildAdded()
		{
			_isEmpty = false;
		}

		public override string InnerXml
		{
			get => base.InnerXml;
			set
			{
				RemoveChildren();
				XmlParser.ParseInto(this, value ?? "");
			}
		}

		public override void RemoveAll()
		{
			RemoveChildren();
			RemoveAllAttributes();
		}

		public virtual void RemoveAllAttributes()
		{
			_attributes?.RemoveAll();
		}

		/// <summary>The value of an attribute; an empty string when the element does not have it.</summary>
		public virtual string GetAttribute(string name)
		{
			XmlAttribute? attribute = GetAttributeNode(name);
			return attribute != null ? attribute.Value : "";
		}

		public virtual string GetAttribute(string localName, string? namespaceURI)
		{
			XmlAttribute? attribute = GetAttributeNode(localName, namespaceURI);
			return attribute != null ? attribute.Value : "";
		}

		public virtual XmlAttribute? GetAttributeNode(string name) => _attributes == null ? null : (XmlAttribute?)_attributes.GetNamedItem(name);

		public virtual XmlAttribute? GetAttributeNode(string localName, string? namespaceURI) => _attributes == null ? null : (XmlAttribute?)_attributes.GetNamedItem(localName, namespaceURI);

		public virtual bool HasAttribute(string name) => GetAttributeNode(name) != null;

		public virtual bool HasAttribute(string localName, string? namespaceURI) => GetAttributeNode(localName, namespaceURI) != null;

		public virtual void SetAttribute(string name, string? value)
		{
			XmlAttribute? attribute = GetAttributeNode(name);
			if (attribute == null)
			{
				attribute = OwnerDocument!.CreateAttribute(name);
				Attributes.Append(attribute);
			}
			attribute.Value = value ?? "";
		}

		public virtual string? SetAttribute(string localName, string? namespaceURI, string? value)
		{
			XmlAttribute? attribute = GetAttributeNode(localName, namespaceURI);
			if (attribute == null)
			{
				attribute = OwnerDocument!.CreateAttribute(localName, namespaceURI);
				Attributes.Append(attribute);
			}
			attribute.Value = value ?? "";
			return value;
		}

		/// <summary>Adds an attribute; one with the same name is replaced and returned.</summary>
		public virtual XmlAttribute? SetAttributeNode(XmlAttribute newAttr) => (XmlAttribute?)Attributes.SetNamedItem(newAttr);

		public virtual void RemoveAttribute(string name)
		{
			_attributes?.RemoveNamedItem(name);
		}

		public virtual void RemoveAttribute(string localName, string? namespaceURI)
		{
			_attributes?.RemoveNamedItem(localName, namespaceURI);
		}

		public virtual XmlAttribute? RemoveAttributeNode(XmlAttribute oldAttr) => _attributes?.Remove(oldAttr);

		/// <summary>The elements with the name in this one, in the order of the document; "*" is every name.</summary>
		public virtual XmlNodeList GetElementsByTagName(string name)
		{
			List<XmlNode> found = new List<XmlNode>();
			XmlDocument.CollectElements(this, name, found);
			return new XmlFixedNodeList(found);
		}

		internal override XmlNode CloneInto(XmlDocument document, bool deep)
		{
			XmlElement copy = document.CreateElement(_prefix, _localName, _namespace);
			if (_attributes != null)
			{
				for (int i = 0; i < _attributes.Count; i++) copy.Attributes.Append((XmlAttribute)_attributes[i].CloneInto(document, true));
			}
			if (deep)
			{
				for (XmlNode? child = _first; child != null; child = child._next) copy.AppendChild(child.CloneInto(document, true));
			}
			copy._isEmpty = _isEmpty;
			return copy;
		}

		public override void WriteTo(XmlWriter w)
		{
			w.WriteStartElement(_prefix, _localName, _namespace);
			if (_attributes != null)
			{
				for (int i = 0; i < _attributes.Count; i++) _attributes[i].WriteTo(w);
			}

			if (_isEmpty)
			{
				w.WriteEndElement();
			}
			else
			{
				WriteChildrenTo(w);
				w.WriteFullEndElement();
			}
		}

		public override void WriteContentTo(XmlWriter w)
		{
			WriteChildrenTo(w);
		}
	}

	/// <summary>A node that is text.</summary>
	public abstract class XmlCharacterData : XmlLinkedNode
	{
		private string _data;

		protected internal XmlCharacterData(string? data, XmlDocument doc) : base(doc)
		{
			_data = data ?? "";
		}

		public override string? Value
		{
			get => _data;
			set => _data = value ?? "";
		}

		public override string InnerText
		{
			get => _data;
			set => _data = value ?? "";
		}

		public virtual string Data
		{
			get => _data;
			set => _data = value ?? "";
		}

		public virtual int Length => _data.Length;

		public virtual string Substring(int offset, int count)
		{
			if (offset + count > _data.Length) count = _data.Length - offset;
			return count > 0 ? _data.Substring(offset, count) : "";
		}

		public virtual void AppendData(string? strData)
		{
			_data += strData;
		}

		public virtual void InsertData(int offset, string? strData)
		{
			_data = _data.Insert(offset, strData ?? "");
		}

		public virtual void DeleteData(int offset, int count)
		{
			if (offset + count > _data.Length) count = _data.Length - offset;
			if (count > 0) _data = _data.Remove(offset, count);
		}

		public virtual void ReplaceData(int offset, int count, string? strData)
		{
			DeleteData(offset, count);
			InsertData(offset, strData);
		}

		public override void WriteContentTo(XmlWriter w) { }
	}

	public class XmlText : XmlCharacterData
	{
		protected internal XmlText(string? strData, XmlDocument doc) : base(strData, doc) { }

		public override string Name => "#text";
		public override string LocalName => "#text";
		public override XmlNodeType NodeType => XmlNodeType.Text;

		internal override XmlNode CloneInto(XmlDocument document, bool deep) => document.CreateTextNode(Data);

		public override void WriteTo(XmlWriter w)
		{
			w.WriteString(Data);
		}
	}

	public class XmlCDataSection : XmlCharacterData
	{
		protected internal XmlCDataSection(string? data, XmlDocument doc) : base(data, doc) { }

		public override string Name => "#cdata-section";
		public override string LocalName => "#cdata-section";
		public override XmlNodeType NodeType => XmlNodeType.CDATA;

		internal override XmlNode CloneInto(XmlDocument document, bool deep) => document.CreateCDataSection(Data);

		public override void WriteTo(XmlWriter w)
		{
			w.WriteCData(Data);
		}
	}

	public class XmlComment : XmlCharacterData
	{
		protected internal XmlComment(string? comment, XmlDocument doc) : base(comment, doc) { }

		public override string Name => "#comment";
		public override string LocalName => "#comment";
		public override XmlNodeType NodeType => XmlNodeType.Comment;

		internal override XmlNode CloneInto(XmlDocument document, bool deep) => document.CreateComment(Data);

		public override void WriteTo(XmlWriter w)
		{
			w.WriteComment(Data);
		}
	}

	/// <summary>Spaces and line ends between elements, kept when the document preserves them.</summary>
	public class XmlWhitespace : XmlCharacterData
	{
		protected internal XmlWhitespace(string? strData, XmlDocument doc) : base(strData, doc) { }

		public override string Name => "#whitespace";
		public override string LocalName => "#whitespace";
		public override XmlNodeType NodeType => XmlNodeType.Whitespace;

		internal override XmlNode CloneInto(XmlDocument document, bool deep) => document.CreateWhitespace(Data);

		public override void WriteTo(XmlWriter w)
		{
			w.WriteWhitespace(Data);
		}
	}

	/// <summary>Spaces and line ends in an element that says they matter (xml:space="preserve").</summary>
	public class XmlSignificantWhitespace : XmlCharacterData
	{
		protected internal XmlSignificantWhitespace(string? strData, XmlDocument doc) : base(strData, doc) { }

		public override string Name => "#significant-whitespace";
		public override string LocalName => "#significant-whitespace";
		public override XmlNodeType NodeType => XmlNodeType.SignificantWhitespace;

		internal override XmlNode CloneInto(XmlDocument document, bool deep) => document.CreateSignificantWhitespace(Data);

		public override void WriteTo(XmlWriter w)
		{
			w.WriteString(Data);
		}
	}

	public class XmlProcessingInstruction : XmlLinkedNode
	{
		private readonly string _target;
		private string _data;

		protected internal XmlProcessingInstruction(string target, string? data, XmlDocument doc) : base(doc)
		{
			_target = target;
			_data = data ?? "";
		}

		public override string Name => _target;
		public override string LocalName => _target;
		public override XmlNodeType NodeType => XmlNodeType.ProcessingInstruction;
		public string Target => _target;

		public string Data
		{
			get => _data;
			set => _data = value ?? "";
		}

		public override string? Value
		{
			get => _data;
			set => _data = value ?? "";
		}

		public override string InnerText
		{
			get => _data;
			set => _data = value ?? "";
		}

		internal override XmlNode CloneInto(XmlDocument document, bool deep) => document.CreateProcessingInstruction(_target, _data);

		public override void WriteTo(XmlWriter w)
		{
			w.WriteProcessingInstruction(_target, _data);
		}

		public override void WriteContentTo(XmlWriter w) { }
	}

	/// <summary>The declaration at the start of a document: <![CDATA[<?xml version="1.0" encoding="utf-8"?>]]>.</summary>
	public class XmlDeclaration : XmlLinkedNode
	{
		private string _encoding;
		private string _standalone;

		protected internal XmlDeclaration(string version, string? encoding, string? standalone, XmlDocument doc) : base(doc)
		{
			if (version != "1.0") throw new ArgumentException("Wrong XML version information. The XML must match production \"VersionNum ::= '1.' [0-9]+\".");
			if (standalone != null && standalone.Length != 0 && standalone != "yes" && standalone != "no") throw new ArgumentException("Wrong value for the XML declaration standalone attribute of '" + standalone + "'.");
			_encoding = encoding ?? "";
			_standalone = standalone ?? "";
		}

		public override string Name => "xml";
		public override string LocalName => "xml";
		public override XmlNodeType NodeType => XmlNodeType.XmlDeclaration;
		public string Version => "1.0";

		public string Encoding
		{
			get => _encoding;
			set => _encoding = value ?? "";
		}

		public string Standalone
		{
			get => _standalone;
			set
			{
				if (value != null && value.Length != 0 && value != "yes" && value != "no") throw new ArgumentException("Wrong value for the XML declaration standalone attribute of '" + value + "'.");
				_standalone = value ?? "";
			}
		}

		public override string? Value
		{
			get => InnerText;
			set => InnerText = value ?? "";
		}

		/// <summary>What is between the name and the end of the declaration.</summary>
		public override string InnerText
		{
			get
			{
				string text = "version=\"1.0\"";
				if (_encoding.Length != 0) text += " encoding=\"" + _encoding + "\"";
				if (_standalone.Length != 0) text += " standalone=\"" + _standalone + "\"";
				return text;
			}
			set
			{
				XmlParser.ParseDeclaration(value ?? "", out string version, out string encoding, out string standalone);
				if (version != "1.0") throw new ArgumentException("Wrong XML version information. The XML must match production \"VersionNum ::= '1.' [0-9]+\".");
				_encoding = encoding;
				Standalone = standalone;
			}
		}

		internal override XmlNode CloneInto(XmlDocument document, bool deep) => document.CreateXmlDeclaration("1.0", _encoding, _standalone);

		public override void WriteTo(XmlWriter w)
		{
			w.WriteProcessingInstruction("xml", InnerText);
		}

		public override void WriteContentTo(XmlWriter w) { }
	}

	/// <summary>The document type declaration. What is inside it is kept as text.</summary>
	public class XmlDocumentType : XmlLinkedNode
	{
		private readonly string _name;
		private readonly string? _publicId;
		private readonly string? _systemId;
		private readonly string? _internalSubset;

		protected internal XmlDocumentType(string name, string? publicId, string? systemId, string? internalSubset, XmlDocument doc) : base(doc)
		{
			_name = name;
			_publicId = publicId;
			_systemId = systemId;
			_internalSubset = internalSubset;
		}

		public override string Name => _name;
		public override string LocalName => _name;
		public override XmlNodeType NodeType => XmlNodeType.DocumentType;
		public string? PublicId => _publicId;
		public string? SystemId => _systemId;
		public string? InternalSubset => _internalSubset;

		internal override XmlNode CloneInto(XmlDocument document, bool deep) => document.CreateDocumentType(_name, _publicId, _systemId, _internalSubset);

		public override void WriteTo(XmlWriter w)
		{
			w.WriteDocType(_name, _publicId, _systemId, _internalSubset);
		}

		public override void WriteContentTo(XmlWriter w) { }
	}

	/// <summary>An XML document.</summary>
	public class XmlDocument : XmlNode
	{
		private readonly XmlNameTable _nameTable;
		private bool _preserveWhitespace;

		public XmlDocument() : this(new NameTable()) { }

		public XmlDocument(XmlNameTable nt) : base(null)
		{
			_nameTable = nt ?? new NameTable();
		}

		public override string Name => "#document";
		public override string LocalName => "#document";
		public override XmlNodeType NodeType => XmlNodeType.Document;
		public override XmlNode? ParentNode => null;
		public override XmlDocument? OwnerDocument => null;
		public XmlNameTable NameTable => _nameTable;

		/// <summary>Whether spaces and line ends between elements become nodes when a text is loaded, and whether saving leaves the text as it is instead of indenting it.</summary>
		public bool PreserveWhitespace
		{
			get => _preserveWhitespace;
			set => _preserveWhitespace = value;
		}

		/// <summary>The element of the document, null when it has none.</summary>
		public XmlElement? DocumentElement
		{
			get
			{
				for (XmlNode? child = _first; child != null; child = child._next)
				{
					if (child.NodeType == XmlNodeType.Element) return (XmlElement)child;
				}
				return null;
			}
		}

		public virtual XmlDocumentType? DocumentType
		{
			get
			{
				for (XmlNode? child = _first; child != null; child = child._next)
				{
					if (child.NodeType == XmlNodeType.DocumentType) return (XmlDocumentType)child;
				}
				return null;
			}
		}

		internal override bool IsContainer => true;

		internal override bool AllowsChild(XmlNode child)
		{
			switch (child.NodeType)
			{
				case XmlNodeType.Element:
					if (DocumentElement != null && DocumentElement != child) throw new InvalidOperationException("This document already has a 'DocumentElement' node.");
					return true;
				case XmlNodeType.XmlDeclaration:
				case XmlNodeType.DocumentType:
				case XmlNodeType.Comment:
				case XmlNodeType.ProcessingInstruction:
				case XmlNodeType.Whitespace:
				case XmlNodeType.SignificantWhitespace:
					return true;
				default:
					return false;
			}
		}

		public override string InnerText
		{
			set => throw new InvalidOperationException("The 'InnerText' of a 'Document' node is read-only and cannot be set.");
		}

		public override string InnerXml
		{
			get => base.InnerXml;
			set => LoadXml(value);
		}

		// ---- creating nodes ----

		private static void SplitName(string name, out string prefix, out string localName)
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

		public XmlElement CreateElement(string name)
		{
			SplitName(name, out string prefix, out string localName);
			return CreateElement(prefix, localName, "");
		}

		public XmlElement CreateElement(string qualifiedName, string? namespaceURI)
		{
			SplitName(qualifiedName, out string prefix, out string localName);
			return CreateElement(prefix, localName, namespaceURI);
		}

		public virtual XmlElement CreateElement(string? prefix, string localName, string? namespaceURI)
		{
			if (localName == null || localName.Length == 0) throw new ArgumentException("The local name for elements or attributes cannot be null or an empty string.");
			return new XmlElement(_nameTable.Add(prefix ?? ""), _nameTable.Add(localName), _nameTable.Add(namespaceURI ?? ""), this);
		}

		public XmlAttribute CreateAttribute(string name)
		{
			SplitName(name, out string prefix, out string localName);
			string namespaceURI = "";
			if (prefix == "xmlns" || (prefix.Length == 0 && localName == "xmlns")) namespaceURI = XmlNamespaceManager.XmlnsNamespace;
			else if (prefix == "xml") namespaceURI = XmlNamespaceManager.XmlNamespace;
			return CreateAttribute(prefix, localName, namespaceURI);
		}

		public XmlAttribute CreateAttribute(string qualifiedName, string? namespaceURI)
		{
			SplitName(qualifiedName, out string prefix, out string localName);
			return CreateAttribute(prefix, localName, namespaceURI);
		}

		public virtual XmlAttribute CreateAttribute(string? prefix, string localName, string? namespaceURI)
		{
			if (localName == null || localName.Length == 0) throw new ArgumentException("The local name for elements or attributes cannot be null or an empty string.");
			return new XmlAttribute(_nameTable.Add(prefix ?? ""), _nameTable.Add(localName), _nameTable.Add(namespaceURI ?? ""), this);
		}

		public virtual XmlText CreateTextNode(string? text) => new XmlText(text, this);

		public virtual XmlCDataSection CreateCDataSection(string? data) => new XmlCDataSection(data, this);

		public virtual XmlComment CreateComment(string? data) => new XmlComment(data, this);

		public virtual XmlWhitespace CreateWhitespace(string? text) => new XmlWhitespace(text, this);

		public virtual XmlSignificantWhitespace CreateSignificantWhitespace(string? text) => new XmlSignificantWhitespace(text, this);

		public virtual XmlProcessingInstruction CreateProcessingInstruction(string target, string? data) => new XmlProcessingInstruction(target, data, this);

		public virtual XmlDeclaration CreateXmlDeclaration(string version, string? encoding, string? standalone) => new XmlDeclaration(version, encoding, standalone, this);

		public virtual XmlDocumentType CreateDocumentType(string name, string? publicId, string? systemId, string? internalSubset) => new XmlDocumentType(name, publicId, systemId, internalSubset, this);

		/// <summary>A copy of a node of another document for this one.</summary>
		public virtual XmlNode ImportNode(XmlNode node, bool deep)
		{
			if (node == null) throw new InvalidOperationException("Cannot import a null node.");
			if (node is XmlDocument || node is XmlDocumentType) throw new InvalidOperationException("Cannot import nodes of type '" + node.NodeType.ToString() + "'.");
			XmlNode copy = node.CloneInto(this, deep);
			ForgetEndTags(copy);
			return copy;
		}

		/// <summary>
		/// Like in .NET an imported element without children is written as an empty element, also when the
		/// one it was copied from has an end tag ("&lt;a&gt;&lt;/a&gt;" becomes "&lt;a /&gt;"); a copy made by CloneNode keeps it.
		/// </summary>
		private static void ForgetEndTags(XmlNode node)
		{
			if (node is XmlElement element && element._first == null) element.IsEmpty = true;
			for (XmlNode? child = node._first; child != null; child = child._next) ForgetEndTags(child);
		}

		internal override XmlNode CloneInto(XmlDocument document, bool deep)
		{
			// (the nodes of the copy are imported ones, like in .NET)
			XmlDocument copy = new XmlDocument();
			copy._preserveWhitespace = _preserveWhitespace;
			if (deep)
			{
				for (XmlNode? child = _first; child != null; child = child._next) copy.AppendChild(copy.ImportNode(child, true));
			}
			return copy;
		}

		public override XmlNode CloneNode(bool deep) => CloneInto(this, deep);

		internal static void CollectElements(XmlNode parent, string name, List<XmlNode> found)
		{
			for (XmlNode? child = parent._first; child != null; child = child._next)
			{
				if (child.NodeType != XmlNodeType.Element) continue;
				if (name == "*" || child.Name == name) found.Add(child);
				CollectElements(child, name, found);
			}
		}

		/// <summary>The elements with the name, in the order of the document; "*" is every name.</summary>
		public virtual XmlNodeList GetElementsByTagName(string name)
		{
			List<XmlNode> found = new List<XmlNode>();
			CollectElements(this, name, found);
			return new XmlFixedNodeList(found);
		}

		// ---- loading ----

		/// <summary>Replaces what the document has with what a text says.</summary>
		public virtual void LoadXml(string xml)
		{
			if (xml == null) throw new ArgumentNullException("xml");
			RemoveChildren();
			XmlParser.ParseDocument(this, xml);
		}

		public virtual void Load(TextReader txtReader)
		{
			if (txtReader == null) throw new ArgumentNullException("txtReader");
			LoadXml(txtReader.ReadToEnd());
		}

		/// <summary>Loads from bytes. The encoding is the one of a byte order mark, else the one the declaration names, else UTF-8.</summary>
		public virtual void Load(Stream inStream)
		{
			if (inStream == null) throw new ArgumentNullException("inStream");
			MemoryStream bytes = new MemoryStream();
			inStream.CopyTo(bytes);
			LoadXml(XmlParser.Decode(bytes.ToArray()));
		}

		public virtual void Load(string filename)
		{
			if (filename == null) throw new ArgumentNullException("filename");
			LoadXml(XmlParser.Decode(File.ReadAllBytes(filename)));
		}

		// ---- saving ----

		/// <summary>The encoding the declaration of the document names, null when it names none.</summary>
		private Encoding? DeclaredEncoding
		{
			get
			{
				if (_first is not XmlDeclaration declaration || declaration.Encoding.Length == 0) return null;
				return Encoding.GetEncoding(declaration.Encoding);
			}
		}

		/// <summary>
		/// Writes the document to a file in the encoding its declaration names, UTF-8 when there is none.
		/// Like in .NET the declaration is written as it is, and none when the document has none.
		/// </summary>
		public virtual void Save(string filename)
		{
			if (_first == null) throw new XmlException("Invalid XML document. The document does not have a root element.");

			XmlTextWriter writer = new XmlTextWriter(filename, DeclaredEncoding);
			try
			{
				if (!_preserveWhitespace) writer.Formatting = Formatting.Indented;
				WriteTo(writer);
				writer.Flush();
			}
			finally
			{
				writer.Close();
			}
		}

		/// <summary>Writes the document to a stream the way <see cref="Save(string)"/> writes it to a file; the stream stays open.</summary>
		public virtual void Save(Stream outStream)
		{
			XmlTextWriter writer = new XmlTextWriter(outStream, DeclaredEncoding);
			if (!_preserveWhitespace) writer.Formatting = Formatting.Indented;
			WriteTo(writer);
			writer.Flush();
		}

		/// <summary>Writes the document with a declaration that names the encoding of the writer, see <see cref="Save(XmlWriter)"/>.</summary>
		public virtual void Save(TextWriter writer)
		{
			XmlTextWriter xml = new XmlTextWriter(writer);
			if (!_preserveWhitespace) xml.Formatting = Formatting.Indented;
			Save(xml);
		}

		/// <summary>Writes the document with a declaration, also when it has none; the declaration names the encoding of the writer.</summary>
		public virtual void Save(XmlWriter w)
		{
			XmlNode? node = _first;
			if (node == null) return;

			if (w.WriteState == WriteState.Start)
			{
				if (node is XmlDeclaration declaration)
				{
					if (declaration.Standalone.Length == 0) w.WriteStartDocument();
					else w.WriteStartDocument(declaration.Standalone == "yes");
					node = node._next;
				}
				else
				{
					w.WriteStartDocument();
				}
			}

			for (; node != null; node = node._next) node.WriteTo(w);
			w.Flush();
		}

		public override void WriteTo(XmlWriter w)
		{
			WriteChildrenTo(w);
		}

		public override void WriteContentTo(XmlWriter xw)
		{
			WriteChildrenTo(xw);
		}
	}
}
