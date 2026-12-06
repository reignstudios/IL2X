using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Xml;
using System.Xml.XPath;

// XmlDocument (reading text into nodes, changing them, writing them), XPath expressions with
// SelectNodes / SelectSingleNode, XmlNamespaceManager and XmlTextWriter.
internal static class Program
{
	private const string Library = "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n"
		+ "<!-- a library -->\n"
		+ "<?layout wide?>\n"
		+ "<library xmlns=\"urn:books\" xmlns:m=\"urn:meta\" name=\"City &amp; County\">\n"
		+ "  <book id=\"b1\" m:rating=\"5\" year=\"1999\">\n"
		+ "    <title>The &lt;First&gt; Book</title>\n"
		+ "    <author>Ann</author>\n"
		+ "    <price>12.50</price>\n"
		+ "  </book>\n"
		+ "  <book id=\"b2\" year=\"2005\">\n"
		+ "    <title>Second</title>\n"
		+ "    <author>Bob</author>\n"
		+ "    <author>Cid</author>\n"
		+ "    <price>8</price>\n"
		+ "    <m:note><![CDATA[1 < 2 && 3 > 2]]></m:note>\n"
		+ "  </book>\n"
		+ "  <magazine id=\"m1\" year=\"2005\"><title>Monthly</title><price>3.25</price><empty/><open></open></magazine>\n"
		+ "</library>\n";

	private const string Plain = "<root a=\"1\" b='two'>"
		+ "<item n=\"1\" kind=\"x\">one</item>"
		+ "<item n=\"2\" kind=\"y\">two<sub>deep</sub></item>"
		+ "<item n=\"3\" kind=\"x\">three</item>"
		+ "<other n=\"4\"> 4 </other>"
		+ "<group><item n=\"5\" kind=\"y\">five</item><!--note--><?pi data?></group>"
		+ "<item n=\"10\" kind=\"z\" xml:lang=\"en-US\">ten</item>"
		+ "</root>";

	private static int Main()
	{
		try
		{
			Load();
			Properties();
			Whitespace();
			XPathBasics();
			XPathFunctions();
			XPathNamespaces();
			Changes();
			Writer();
			Saving();
			Errors();
			Upnp();
		}
		catch (Exception e)
		{
			Print("FAILED: " + e);
			return 1;
		}
		return 0;
	}

	/// <summary>Writes a line with every character outside of ASCII as its number, so the output does not depend on the encoding of the console.</summary>
	private static void Print(string text)
	{
		var result = new StringBuilder();
		foreach (char c in text)
		{
			if (c > '~' || (c < ' ' && c != '\n' && c != '\r' && c != '\t')) result.Append("\\u").Append(((int)c).ToString("X4"));
			else result.Append(c);
		}
		Console.WriteLine(result.ToString());
	}

	/// <summary>A text with its line ends and tabs made visible.</summary>
	private static string Show(string? text)
	{
		if (text == null) return "(null)";
		return "'" + text.Replace("\r", "\\r").Replace("\n", "\\n").Replace("\t", "\\t") + "'";
	}

	/// <summary>A text of several lines with the line ends of every system.</summary>
	private static string Lines(string text) => text.Replace("\r\n", "\n");

	private static void Dump(XmlNode node, string indent)
	{
		string line = indent + node.NodeType + " " + node.Name;
		if (node.NodeType == XmlNodeType.Element || node.NodeType == XmlNodeType.Attribute)
		{
			line += " local=" + node.LocalName + " prefix=" + Show(node.Prefix) + " ns=" + Show(node.NamespaceURI);
		}
		if (node.Value != null) line += " value=" + Show(node.Value);
		if (node is XmlElement element) line += " empty=" + element.IsEmpty;
		Print(line);

		if (node.Attributes != null)
		{
			foreach (XmlAttribute attribute in node.Attributes)
			{
				Print(indent + "  @" + attribute.Name + " local=" + attribute.LocalName + " prefix=" + Show(attribute.Prefix) + " ns=" + Show(attribute.NamespaceURI) + " value=" + Show(attribute.Value));
			}
		}
		foreach (XmlNode child in node.ChildNodes) Dump(child, indent + "  ");
	}

	private static void Load()
	{
		Print("-- load");
		var document = new XmlDocument();
		document.LoadXml(Library);
		Dump(document, "");

		var declaration = (XmlDeclaration)document.FirstChild!;
		Print("declaration: " + declaration.Version + " " + declaration.Encoding + " " + Show(declaration.Standalone) + " " + Show(declaration.Value) + " " + Show(declaration.InnerText));
		var instruction = (XmlProcessingInstruction)document.ChildNodes[2]!;
		Print("instruction: " + instruction.Target + " " + Show(instruction.Data));

		// references to characters and the line ends of the text
		document.LoadXml("<t a=\"x&#65;&#x42;&quot;&apos;\ty\">&#x1F600; &#169;\r\nline&#13;&#10;</t>");
		XmlElement t = document.DocumentElement!;
		Print("attribute: " + Show(t.GetAttribute("a")));
		Print("text: " + t.InnerText.Length + " " + Show(t.InnerText.Substring(2)));

		// a document type is kept
		document.LoadXml("<!DOCTYPE note SYSTEM \"note.dtd\" [<!ELEMENT note (#PCDATA)>]><note>text</note>");
		XmlDocumentType type = document.DocumentType!;
		Print("doctype: " + type.Name + " " + Show(type.SystemId) + " " + Show(type.PublicId) + " " + Show(type.InternalSubset));
		Print("outer: " + document.OuterXml);

		// from bytes
		document.Load(new MemoryStream(Encoding.UTF8.GetBytes("<?xml version=\"1.0\" encoding=\"utf-8\"?><b>\u00e4\u20ac</b>")));
		Print("utf-8: " + Codes(document.DocumentElement!.InnerText));
		document.Load(new MemoryStream(Encoding.Unicode.GetBytes("\uFEFF<b>\u00e4\u20ac</b>")));
		Print("utf-16: " + Codes(document.DocumentElement!.InnerText));
		document.Load(new StringReader("<r><c/></r>"));
		Print("reader: " + document.OuterXml);
	}

	private static string Codes(string text)
	{
		var result = new StringBuilder();
		foreach (char c in text) result.Append(((int)c).ToString("X4")).Append(' ');
		return result.ToString().Trim();
	}

	private static void Properties()
	{
		Print("-- properties");
		var document = new XmlDocument();
		document.LoadXml(Plain);
		XmlElement root = document.DocumentElement!;

		Print("document: " + document.Name + " " + document.NodeType + " owner null: " + (document.OwnerDocument == null) + " parent null: " + (document.ParentNode == null));
		Print("root: " + root.Name + " children " + root.ChildNodes.Count + " has " + root.HasChildNodes + " attributes " + root.Attributes.Count + " " + root.HasAttributes);
		Print("owner: " + (root.OwnerDocument == document) + " parent: " + (root.ParentNode == document) + " " + (root.FirstChild!.ParentNode == root));
		Print("first: " + root.FirstChild!.OuterXml);
		Print("last: " + root.LastChild!.OuterXml);
		Print("next: " + root.FirstChild.NextSibling!.Attributes!["n"]!.Value + " previous: " + root.LastChild.PreviousSibling!.Name + " none: " + (root.FirstChild.PreviousSibling == null) + " " + (root.LastChild.NextSibling == null));
		Print("item: " + root.ChildNodes[1]!.InnerText + " " + root.ChildNodes.Item(3)!.Name + " " + (root.ChildNodes[99] == null));
		Print("indexer: " + root["other"]!.InnerText + "|" + (root["missing"] == null) + "|" + root["group"]!["item"]!.InnerText + "|" + root["item", ""]!.InnerText);
		Print("inner text: " + Show(root.InnerText));
		Print("inner xml: " + root["group"]!.InnerXml);
		Print("attributes: " + root.GetAttribute("a") + " " + root.GetAttribute("b") + " " + Show(root.GetAttribute("c")) + " " + root.HasAttribute("b") + " " + root.HasAttribute("c")
			+ " " + root.Attributes["b"]!.OuterXml + " " + (root.Attributes["c"] == null) + " " + root.Attributes[0].Name + " " + root.GetAttributeNode("a")!.OwnerElement!.Name);

		XmlAttribute attribute = root.Attributes["a"]!;
		Print("attribute: " + attribute.NodeType + " " + attribute.Name + " " + attribute.Value + " " + attribute.InnerText + " parent null: " + (attribute.ParentNode == null) + " specified " + attribute.Specified);

		XmlNode text = root.FirstChild.FirstChild!;
		Print("text: " + text.NodeType + " " + text.Name + " " + text.Value + " " + text.InnerText + " " + text.OuterXml + " children " + text.ChildNodes.Count + " " + (text.Attributes == null));
		XmlNode comment = root["group"]!.ChildNodes[1]!;
		Print("comment: " + comment.NodeType + " " + comment.Name + " " + comment.Value + " " + comment.OuterXml + " " + Show(comment.InnerText));
		XmlNode pi = root["group"]!.LastChild!;
		Print("pi: " + pi.NodeType + " " + pi.Name + " " + pi.Value + " " + pi.OuterXml + " " + pi.InnerText);

		var names = new List<string>();
		foreach (XmlNode child in root) names.Add(child.Name);
		Print("enumerated: " + string.Join(",", names));
		XmlNodeList items = document.GetElementsByTagName("item");
		Print("by tag name: " + items.Count + " " + items[4]!.InnerText + " " + root.GetElementsByTagName("*").Count + " " + root["group"]!.GetElementsByTagName("item").Count);

		Print("namespace of prefix: " + Show(root.GetNamespaceOfPrefix("xml")) + " " + Show(root.GetNamespaceOfPrefix("q")) + " " + Show(root.GetPrefixOfNamespace("urn:none")));
		document.LoadXml(Library);
		XmlNode note = document.DocumentElement!.ChildNodes[1]!.LastChild!;
		Print("note: " + note.Name + " " + note.GetNamespaceOfPrefix("m") + " " + note.GetNamespaceOfPrefix("") + " " + Show(note.GetPrefixOfNamespace("urn:meta")) + " " + Show(note.GetPrefixOfNamespace("urn:books"))
			+ " " + note.FirstChild!.NodeType + " " + note.FirstChild.Name + " " + note.InnerText + " " + note.InnerXml);
	}

	private static void Whitespace()
	{
		Print("-- whitespace");
		const string text = "<a>\r\n  <b> </b>\r\n  <c xml:space=\"preserve\"> <d/> </c>\r\n  <e> x </e>\r\n</a>\r\n";

		var document = new XmlDocument();
		document.LoadXml(text);
		Print("default: " + Show(document.OuterXml));
		Print("children: " + document.ChildNodes.Count + " " + document.DocumentElement!.ChildNodes.Count + " " + document.DocumentElement["b"]!.ChildNodes.Count + " " + document.DocumentElement["b"]!.IsEmpty
			+ " " + document.DocumentElement["c"]!.ChildNodes.Count + " " + document.DocumentElement["c"]!.FirstChild!.NodeType + " " + document.DocumentElement["c"]!.FirstChild!.Name + " " + Show(document.DocumentElement["e"]!.InnerText));

		document = new XmlDocument();
		document.PreserveWhitespace = true;
		document.LoadXml(text);
		Print("preserved: " + Show(document.OuterXml));
		Print("children: " + document.ChildNodes.Count + " " + document.DocumentElement!.ChildNodes.Count + " " + document.DocumentElement.FirstChild!.NodeType + " " + document.DocumentElement.FirstChild.Name
			+ " " + Show(document.DocumentElement.FirstChild.Value) + " " + document.LastChild!.NodeType + " " + Show(document.DocumentElement.InnerText));
	}

	private static string Describe(XmlNode node)
	{
		switch (node.NodeType)
		{
			case XmlNodeType.Element:
				return node.Name + (node.Attributes!["n"] != null ? "#" + node.Attributes["n"]!.Value : node.Attributes["id"] != null ? "#" + node.Attributes["id"]!.Value : "");
			case XmlNodeType.Attribute: return "@" + node.Name + "=" + node.Value;
			case XmlNodeType.Document: return "(document)";
			default: return node.NodeType + ":" + Show(node.Value);
		}
	}

	private static void Select(XmlNode context, string xpath, XmlNamespaceManager? namespaces = null)
	{
		try
		{
			XmlNodeList nodes = namespaces == null ? context.SelectNodes(xpath)! : context.SelectNodes(xpath, namespaces)!;
			var parts = new List<string>();
			foreach (XmlNode node in nodes) parts.Add(Describe(node));
			XmlNode? single = namespaces == null ? context.SelectSingleNode(xpath) : context.SelectSingleNode(xpath, namespaces);
			bool same = nodes.Count == 0 ? single == null : single == nodes[0];
			Print(xpath + " -> " + nodes.Count + ": " + string.Join(" ", parts) + (same ? "" : " (single differs)"));
		}
		catch (XPathException)
		{
			Print(xpath + " -> XPathException");
		}
	}

	private static void XPathBasics()
	{
		Print("-- xpath");
		var document = new XmlDocument();
		document.LoadXml(Plain);
		XmlElement root = document.DocumentElement!;
		XmlNode second = root.ChildNodes[1]!;
		XmlNode group = root["group"]!;

		foreach (string xpath in new[]
		{
			"/", "/root", "/root/item", "/item", "//item", "//item/sub", "/root//item", "/*", "/*/*", "//*", "item", "*", ".", "..", "./item", "group/item", "//group/*", "//sub/..",
			"//@n", "/root/@*", "//item/@kind", "@a", "@missing", "//item[@kind]/@n", "//text()", "//comment()", "//processing-instruction()", "//processing-instruction('pi')",
			"//processing-instruction('other')", "//node()", "/root/node()", "/node()", "//group/node()",
			"item[1]", "item[2]", "item[last()]", "item[position() > 1]", "item[position() = 2 or position() = 4]", "//item[1]", "(//item)[1]", "(//item)[last()]", "(//item)[position() < 3]",
			"item[@kind='x']", "item[@kind = 'x'][2]", "item[2][@kind='x']", "item[@kind='x' and @n='3']", "item[@kind='x' or @kind='z']", "item[not(@kind='x')]", "item[@n > 2]", "item[@n >= 2][@n <= 3]",
			"item[sub]", "item[sub='deep']", "item[.='three']", "item[text()='one']", "*[@n=4]", "*[@n!=4]", "//*[@n][not(self::item)]", "//item[../@a]", "//item[@kind=../item[1]/@kind]",
			"item | other", "other | item", "//sub | //group | /root/@a", "(item | other)[last()]", "//item[@n=1] | //item[@n=1]",
			"child::item", "child::*", "child::node()", "descendant::item", "descendant-or-self::*", "self::root", "self::other", "attribute::a", "attribute::*",
			"//sub/parent::*", "//sub/ancestor::*", "//sub/ancestor-or-self::*", "//sub/ancestor::*[1]", "//sub/ancestor::*[last()]", "//group/following-sibling::*", "//group/preceding-sibling::*",
			"//group/preceding-sibling::*[1]", "//group/preceding-sibling::item[2]", "//other/following::*", "//other/preceding::*", "//other/preceding::*[1]", "//sub/following::item[1]",
			"//item[@n=5]/following::node()", "//@kind[.='z']/..", "//@n/parent::other", "//item/@n[. > 3]/../text()",
		})
		{
			Select(root, xpath);
		}

		Print("- from other nodes");
		Select(document, "root/item[2]");
		Select(document, "item");
		Select(document, ".");
		Select(document, "*");
		Select(second, ".");
		Select(second, "..");
		Select(second, "sub");
		Select(second, "/root/other");
		Select(second, "//group");
		Select(second, "following-sibling::item");
		Select(second, "preceding-sibling::*");
		Select(second, "@n | @kind");
		Select(group, "item/text()");
		Select(group, "ancestor::*");
		Select(root.Attributes["a"]!, "..");
		Select(root.Attributes["a"]!, "../@b");
		Select(root.Attributes["a"]!, ".");
		Select(second.FirstChild!, "..");
		Select(second.FirstChild!, "following-sibling::*");

		Print("- errors");
		foreach (string xpath in new[] { "", "//", "item[", "item[1", "item]", "//item[@n=]", "count(item)", "1 + 2", "'text'", "item/", "unknown(item)", "count()", "p:item", "$var", "item[1]]", "@", "item | 1", "..item" })
		{
			Select(root, xpath);
		}
	}

	private static void XPathFunctions()
	{
		Print("-- xpath functions");
		var document = new XmlDocument();
		document.LoadXml(Plain);
		XmlElement root = document.DocumentElement!;

		foreach (string xpath in new[]
		{
			"item[count(*) = 1]", "*[count(@*) = 1]", "*[count(@*) > 2]", "item[last() = 4]", "item[position() = last() - 1]", "item[position() mod 2 = 0]", "item[position() div 2 = 1]",
			"item[2 * position() - 1 = 3]", "item[-position() = -3]", "item[@n + 1 = 3]", "item[@n * 2 = 20]", "item[@n - 1 = 0]", "item[@n div 2 = 5]", "item[@n mod 3 = 1]",
			"item[sum(../item/@n) = 16]", "*[sum(@n) = 4]", "item[number(@n) = 3]", "item[number() != number()]", "item[floor(@n div 4) = 2]", "item[ceiling(@n div 4) = 1]", "item[round(@n div 4) = 1]",
			"item[round(2.5) = 3][1]", "item[round(-2.5) = -2][1]", "item[1 div 0 > 1000][1]", "item[0 div 0 = 0 div 0]", "item[.5 = 0.5][1]", "item[1. = 1][1]",
			"*[name() = 'other']", "*[local-name() = 'group']", "//*[name(..) = 'group']", "//*[local-name(.) = 'sub']", "*[namespace-uri() = '']", "//@*[name() = 'kind'][1]",
			"item[string(@n) = '2']", "item[string() = 'three']", "item[string-length() = 3]", "item[string-length(@kind) = 1][3]", "item[concat(@n, '-', @kind) = '3-x']",
			"item[starts-with(., 't')]", "item[contains(., 'e')]", "item[contains(@kind, '')][1]", "item[substring-before(., 'e') = 'on']", "item[substring-after(., 'h') = 'ree']",
			"item[substring(., 2) = 'wodeep']", "item[substring(., 2, 2) = 'hr']", "item[substring(., 0, 3) = 'te']", "item[substring(., -1) = 'ten']", "item[substring('12345', 1.5, 2.6) = '234'][1]",
			"item[substring('12345', 0 div 0) = ''][1]",
			"other[normalize-space() = '4']", "other[. = ' 4 ']", "other[normalize-space('  a   b  ') = 'a b']", "item[translate(., 'one', 'ONE') = 'ONE']", "item[translate(., 'te', 'T') = 'Tn']",
			"item[boolean(sub)]", "item[not(sub)][last()]", "item[true()][1]", "item[false()]", "item[boolean('')]", "item[boolean('x')][1]", "item[boolean(0)]", "item[boolean(-1)][1]",
			"item[lang('en')]", "item[lang('en-us')]", "item[lang('de')]", "item[lang('e')]",
			"item[@kind = ../other/@n]", "item[@n = ../*/@n][last()]", "item[@n != ../item/@n][1]", "item[@n < ../other/@n]", "item[../item/@n > 9][1]", "item[@kind = true()][1]", "item[@missing = false()][1]",
			"item[@missing != 'x']", "item[not(@missing = 'x')][1]", "item[. = 'one' or . = 'ten']", "item['one' = .]", "item[3 = @n]", "item[@n = '3']", "item[@n = 3.0]", "item[@n = '3.0']",
			"item[1 < 2 and 2 < 3][1]", "item[1 = 1 = 1][1]", "item[3 > 2 > 1]", "item[(1 = 1) = true()][1]", "item['a' < 'b']", "item['2' > '1'][1]", "item[1 or unknown-element][1]",
			"item[div = 1]", "item[@n mod 2 = 1 and @kind = 'x']", "*[self::item or self::other][last()]", "item[(@kind = 'x' or @kind = 'y') and @n > 1]", "item[@kind = 'x' or @kind = 'y' and @n > 1]",
			"item[count(. | ../item[1]) = 1]", "item[count(following-sibling::item) = 2]", "item[preceding-sibling::*[1]/@kind = 'y']", "item[string(following-sibling::*) = ' 4 ']",
			"//item[ancestor::group]", "//*[not(*)][not(text())]", "//*[text() and *]", "//text()[. = 'deep']", "//text()[contains(., 'e')][string-length() > 3]", "//comment()[. = 'note']",
			"//processing-instruction()[name() = 'pi']", "//node()[not(self::*)][not(self::text())]",
			"id('none')", "item[lang('')]", "item[string(round(-0.4)) = '-0'][1]", "item[string(-0) = '-0'][1]", "item[string(0 - 0) = '0'][1]", "item[number('Infinity') > 1][1]", "item[number(' -0 ') = 0][1]",
			"--item", "item[- - 3 = 3][1]", "item[string(1 div 3) = '0.3333333333333333'][1]", "item[string(1 div 0) = 'Infinity'][1]", "item[string(0 div 0) = 'NaN'][1]", "item[string(12345678901234567890) = '1.2345678901234567E+19'][1]",
			"item[string(0.000001) = '1E-06'][1]", "item[string(-2.50) = '-2.5'][1]", "item[string(100 div 3) = '33.333333333333336'][1]",
		})
		{
			Select(root, xpath);
		}
	}

	private static void XPathNamespaces()
	{
		Print("-- xpath namespaces");
		var document = new XmlDocument();
		document.LoadXml(Library);

		var namespaces = new XmlNamespaceManager(document.NameTable);
		namespaces.AddNamespace("b", "urn:books");
		namespaces.AddNamespace("meta", "urn:meta");
		namespaces.AddNamespace("other", "urn:other");
		Print("manager: " + namespaces.LookupNamespace("b") + " " + namespaces.LookupNamespace("xml") + " " + Show(namespaces.LookupNamespace("")) + " " + (namespaces.LookupNamespace("none") == null)
			+ " " + namespaces.LookupPrefix("urn:meta") + " " + (namespaces.LookupPrefix("urn:none") == null) + " " + namespaces.HasNamespace("b") + " " + namespaces.HasNamespace("xml") + " " + Show(namespaces.DefaultNamespace));
		namespaces.PushScope();
		namespaces.AddNamespace("b", "urn:shadow");
		namespaces.AddNamespace("inner", "urn:inner");
		Print("scope: " + namespaces.LookupNamespace("b") + " " + namespaces.LookupNamespace("inner") + " " + namespaces.HasNamespace("inner") + " " + namespaces.HasNamespace("meta") + " " + (namespaces.LookupPrefix("urn:books") == null));
		Print("popped: " + namespaces.PopScope() + " " + namespaces.LookupNamespace("b") + " " + (namespaces.LookupNamespace("inner") == null) + " " + namespaces.PopScope());
		try
		{
			namespaces.AddNamespace("xml", "urn:x");
			Print("no exception");
		}
		catch (ArgumentException)
		{
			Print("xml prefix: ArgumentException");
		}

		foreach (string xpath in new[]
		{
			"//book", "//b:book", "/b:library/b:book/b:title", "//b:*[@id]", "//meta:*", "//other:*", "//b:book/@meta:rating", "//@meta:*", "//b:book[@meta:rating]", "//*[@year=2005]", "//b:book[b:author='Cid']/b:title",
			"//b:book[b:price > 10]/@id", "//b:*[b:price < 10]", "//*[local-name()='note']", "//*[namespace-uri()='urn:meta']", "//*[name()='m:note']", "//b:book[count(b:author) = 2]", "//b:title/text()",
			"/b:library/@name", "/b:library/@*", "//b:empty | //b:open", "//comment()", "/processing-instruction('layout')", "/node()", "//b:magazine/*[last()]", "sum(//b:price)", "//b:book[last()]/meta:note/text()",
			"//b:book[b:title = 'The <First> Book']/@year", "//*[string-length(namespace-uri()) = 0]", "//@*[namespace-uri() != '']", "//none:book",
		})
		{
			Select(document, xpath, namespaces);
		}
		Select(document, "//b:book");
		Select(document.DocumentElement!, "b:book[2]/b:author[2]", namespaces);
	}

	private static void Try(string what, Action action)
	{
		try
		{
			action();
			Print(what + ": no exception");
		}
		catch (Exception e)
		{
			Print(what + ": " + e.GetType().Name);
		}
	}

	private static void Changes()
	{
		Print("-- changes");
		var document = new XmlDocument();
		XmlElement root = document.CreateElement("root");
		Print("created: " + root.OuterXml + " " + root.IsEmpty + " parent null: " + (root.ParentNode == null) + " owner: " + (root.OwnerDocument == document));
		document.AppendChild(root);
		document.InsertBefore(document.CreateXmlDeclaration("1.0", "utf-8", null), root);
		document.InsertBefore(document.CreateComment(" made by hand "), root);

		XmlElement first = document.CreateElement("first");
		first.SetAttribute("id", "1");
		first.SetAttribute("note", "a \"quoted\" <value> & more");
		first.SetAttribute("id", "one");
		root.AppendChild(first);
		XmlElement third = document.CreateElement("third");
		third.InnerText = "text & <more>";
		root.AppendChild(third);
		XmlElement second = document.CreateElement("second");
		root.InsertBefore(second, third);
		second.AppendChild(document.CreateTextNode("a"));
		second.AppendChild(document.CreateCDataSection("<b>"));
		second.AppendChild(document.CreateTextNode("c"));
		root.InsertAfter(document.CreateProcessingInstruction("target", "some data"), first);
		root.PrependChild(document.CreateElement("zero"));
		Print(document.OuterXml);
		Print("second: " + second.ChildNodes.Count + " " + Show(second.InnerText) + " " + second.InnerXml + " " + first.Attributes.Count + " " + first.GetAttribute("id"));

		// with namespaces
		XmlElement spaced = document.CreateElement("p", "spaced", "urn:p");
		spaced.SetAttribute("xmlns:p", "urn:p");
		XmlAttribute qualified = document.CreateAttribute("p", "flag", "urn:p");
		qualified.Value = "yes";
		spaced.Attributes.Append(qualified);
		spaced.SetAttribute("plain", "", "no");
		spaced.AppendChild(document.CreateElement("p:child", "urn:p"));
		spaced.AppendChild(document.CreateElement("free"));
		root.AppendChild(spaced);
		Print(spaced.OuterXml);
		Print("spaced: " + spaced.Name + " " + spaced.LocalName + " " + spaced.Prefix + " " + spaced.NamespaceURI + " " + spaced.GetAttribute("flag", "urn:p") + " " + spaced.GetAttribute("p:flag") + " " + spaced.HasAttribute("flag")
			+ " " + spaced.FirstChild!.NamespaceURI + " " + Show(spaced.LastChild!.NamespaceURI) + " " + spaced.Attributes["flag", "urn:p"]!.Name);

		// removing and replacing
		XmlNode removed = root.RemoveChild(second);
		Print("removed: " + removed.OuterXml + " parent null: " + (removed.ParentNode == null) + " next null: " + (removed.NextSibling == null));
		XmlNode replaced = root.ReplaceChild(document.CreateElement("replacement"), third);
		Print("replaced: " + replaced.OuterXml + " " + root.ChildNodes.Count);
		first.RemoveAttribute("note");
		first.RemoveAttribute("missing");
		Print("attributes: " + first.OuterXml + " " + first.Attributes.Count);
		first.InnerXml = "<a x=\"1\">text<b/></a><!--c-->tail";
		Print("inner xml: " + first.OuterXml + " " + first.ChildNodes.Count + " " + first.FirstChild!.Attributes!["x"]!.Value);
		first.InnerText = "plain";
		Print("inner text: " + first.OuterXml + " " + first.ChildNodes.Count);
		first.IsEmpty = true;
		Print("emptied: " + first.OuterXml);
		first.AppendChild(document.CreateTextNode("x"));
		first.RemoveChild(first.FirstChild!);
		Print("child removed: " + first.OuterXml + " " + first.IsEmpty);
		first.RemoveAll();
		Print("remove all: " + first.OuterXml + " " + first.HasAttributes);

		// moving a node takes it out of where it was
		XmlNode zero = root.FirstChild!;
		spaced.AppendChild(zero);
		Print("moved: " + root.FirstChild!.Name + " " + spaced.LastChild!.Name + " " + root.ChildNodes.Count + " " + spaced.ChildNodes.Count);

		// copies
		XmlNode shallow = spaced.CloneNode(false);
		XmlNode deep = spaced.CloneNode(true);
		Print("shallow: " + shallow.OuterXml);
		Print("deep: " + deep.OuterXml + " " + (deep.ParentNode == null) + " " + (deep.FirstChild != spaced.FirstChild));
		var other = new XmlDocument();
		other.LoadXml("<o/>");
		XmlNode imported = other.ImportNode(spaced, true);
		other.DocumentElement!.AppendChild(imported);
		Print("imported: " + other.OuterXml + " " + (imported.OwnerDocument == other));
		var copy = (XmlDocument)document.CloneNode(true);
		Print("document copy: " + (copy.DocumentElement != document.DocumentElement) + " " + copy.OuterXml);

		// text nodes
		var characters = document.CreateTextNode("hello");
		characters.AppendData(" world");
		characters.InsertData(0, ">> ");
		characters.DeleteData(3, 6);
		characters.ReplaceData(0, 2, "<<");
		Print("text: " + Show(characters.Data) + " " + characters.Length + " " + characters.Substring(3, 3) + " " + characters.OuterXml);

		// what is not allowed
		Try("second root", () => document.AppendChild(document.CreateElement("another")));
		Try("text in document", () => document.AppendChild(document.CreateTextNode("text")));
		Try("other document", () => root.AppendChild(other.CreateElement("foreign")));
		Try("child of itself", () => spaced.AppendChild(root));
		Try("child of text", () => characters.AppendChild(document.CreateElement("e")));
		Try("remove a stranger", () => root.RemoveChild(characters));
		Try("insert before a stranger", () => root.InsertBefore(document.CreateElement("e"), characters));
		Try("attribute of two", () => first.Attributes.Append(qualified));
		Try("empty name", () => document.CreateElement(""));
		Try("version", () => document.CreateXmlDeclaration("2.0", null, null));
		Try("value of an element", () => root.Value = "x");
		Print(document.OuterXml);
	}

	private static string Write(Action<XmlTextWriter> write, bool indented = false)
	{
		var text = new StringWriter();
		var writer = new XmlTextWriter(text);
		if (indented) writer.Formatting = Formatting.Indented;
		try
		{
			write(writer);
			writer.Flush();
		}
		catch (Exception e)
		{
			return text + " !" + e.GetType().Name + " (" + writer.WriteState + ")";
		}
		return text.ToString();
	}

	private static void Writer()
	{
		Print("-- writer");
		Print(Write(w =>
		{
			w.WriteStartElement("root");
			w.WriteAttributeString("a", "1 < 2 & \"q\" 'a' >\ttab\nline");
			w.WriteElementString("text", "a < b & c > d \"q\" 'a'");
			w.WriteElementString("none", "");
			w.WriteElementString("null", null);
			w.WriteStartElement("full");
			w.WriteFullEndElement();
			w.WriteStartElement("short");
			w.WriteEndElement();
			w.WriteStartElement("mixed");
			w.WriteString("one ");
			w.WriteStartElement("b");
			w.WriteString("two");
			w.WriteEndElement();
			w.WriteString(" three");
			w.WriteEndElement();
			w.WriteComment(" a comment ");
			w.WriteCData("1 < 2");
			w.WriteProcessingInstruction("pi", "data");
			w.WriteRaw("<raw/>");
			w.WriteCharEntity('\u00e9');
			w.WriteWhitespace("  ");
			w.WriteValue(42);
			w.WriteValue(true);
			w.WriteEndElement();
		}));

		Print("- indented");
		Print(Lines(Write(w =>
		{
			w.WriteStartDocument();
			w.WriteComment("top");
			w.WriteStartElement("root");
			w.WriteAttributeString("a", "1");
			w.WriteStartElement("list");
			w.WriteElementString("item", "one");
			w.WriteElementString("item", "two");
			w.WriteStartElement("item");
			w.WriteEndElement();
			w.WriteStartElement("item");
			w.WriteFullEndElement();
			w.WriteEndElement();
			w.WriteStartElement("mixed");
			w.WriteString("text");
			w.WriteStartElement("in");
			w.WriteElementString("deep", "x");
			w.WriteEndElement();
			w.WriteEndElement();
			w.WriteStartElement("after");
			w.WriteCData("data");
			w.WriteElementString("x", "y");
			w.WriteEndElement();
			w.WriteComment("in root");
			w.WriteProcessingInstruction("pi", "");
			w.WriteEndElement();
			w.WriteComment("end");
			w.WriteEndDocument();
		}, true)));

		Print("- other indentation");
		Print(Show(Lines(Write(w =>
		{
			w.Indentation = 1;
			w.IndentChar = '\t';
			w.QuoteChar = '\'';
			w.WriteStartDocument(true);
			w.WriteStartElement("a");
			w.WriteAttributeString("q", "it's \"x\"");
			w.WriteStartElement("b");
			w.WriteElementString("c", "d");
			w.WriteEndElement();
			w.WriteEndElement();
		}, true))));

		Print("- namespaces");
		Print(Write(w =>
		{
			w.WriteStartElement("root", "urn:default");
			w.WriteElementString("same", "urn:default", "x");
			w.WriteStartElement("p", "prefixed", "urn:p");
			w.WriteAttributeString("p", "attr", "urn:p", "1");
			w.WriteAttributeString("attr", "urn:q", "2");
			w.WriteAttributeString("other", "urn:q", "3");
			w.WriteAttributeString("plain", "4");
			w.WriteElementString("inner", "urn:p", "y");
			w.WriteElementString("none", "", "z");
			w.WriteEndElement();
			w.WriteStartElement("declared");
			w.WriteAttributeString("xmlns", "d", null, "urn:d");
			w.WriteAttributeString("xmlns", "urn:changed");
			w.WriteElementString("child", "urn:d", "c");
			w.WriteElementString("child", "urn:changed", "c");
			w.WriteEndElement();
			w.WriteStartElement("x", "again", "urn:p");
			w.WriteStartElement("x", "nested", "urn:p");
			w.WriteEndElement();
			w.WriteStartElement("x", "shadow", "urn:other");
			w.WriteElementString("deep", "urn:p", "");
			w.WriteEndElement();
			w.WriteEndElement();
			w.WriteEndElement();
		}));
		Print(Write(w =>
		{
			w.WriteStartElement("a");
			Print("prefix: " + Show(w.LookupPrefix("urn:none")));
			w.WriteAttributeString("xmlns", "k", null, "urn:k");
			Print("prefix: " + Show(w.LookupPrefix("urn:k")));
			w.WriteStartElement("b", "urn:k");
			w.WriteEndElement();
			w.WriteEndElement();
		}));

		Print("- states");
		Print(Write(w =>
		{
			Print("state: " + w.WriteState);
			w.WriteStartDocument();
			Print("state: " + w.WriteState);
			w.WriteStartElement("a");
			Print("state: " + w.WriteState);
			w.WriteStartAttribute("b");
			Print("state: " + w.WriteState);
			w.WriteString("v");
			w.WriteEndAttribute();
			Print("state: " + w.WriteState);
			w.WriteString("t");
			Print("state: " + w.WriteState);
			w.WriteEndElement();
			Print("state: " + w.WriteState);
			w.Close();
			Print("state: " + w.WriteState);
		}));
		Print(Write(w => w.WriteEndElement()));
		Print(Write(w => { w.WriteStartElement("a"); w.WriteEndElement(); w.WriteEndElement(); }));
		Print(Write(w => { w.WriteStartDocument(); w.WriteStartElement("a"); w.WriteEndElement(); w.WriteStartElement("b"); }));
		Print(Write(w => { w.WriteStartDocument(); w.WriteString("text"); }));
		Print(Write(w => { w.WriteStartElement("a"); w.WriteStartDocument(); }));
		Print(Write(w => { w.WriteStartElement("a"); w.WriteString("t"); w.WriteAttributeString("b", "c"); }));
		Print(Write(w => { w.WriteStartElement("a"); w.WriteEndElement(); w.WriteStartElement("b"); w.WriteEndElement(); w.WriteString("text"); }));
		Print(Write(w => { w.WriteStartElement("a"); w.WriteStartElement("b"); w.WriteStartElement("c"); w.Close(); }));
		Print(Write(w => { w.WriteAttributeString("lonely", "1"); }));
		Print(Write(w => { w.WriteStartElement("a"); w.WriteComment("x--y"); }));
		Print(Write(w => { w.WriteStartElement("a"); w.WriteCData("x]]>y"); }));
		Print(Write(w => { w.WriteStartElement("p", "a", null); }));
		Print(Write(w => { w.WriteDocType("html", null, null, null); w.WriteStartElement("html"); w.WriteEndElement(); }, true));
		Print(Write(w => { w.WriteDocType("a", "-//PUB", "a.dtd", "<!ELEMENT a EMPTY>"); w.WriteStartElement("a"); w.WriteEndElement(); }));
	}

	// from the Open.NAT library: the document as a text for people
	private static string ToPrintableXml(XmlDocument document)
	{
		using (var stream = new MemoryStream())
		{
			using (var writer = new XmlTextWriter(stream, Encoding.Unicode))
			{
				writer.Formatting = Formatting.Indented;
				document.WriteContentTo(writer);
				writer.Flush();
				stream.Flush();
				stream.Position = 0;
				var reader = new StreamReader(stream);
				return reader.ReadToEnd();
			}
		}
	}

	private static string Hex(byte[] bytes, int count)
	{
		var text = new StringBuilder();
		for (int i = 0; i < count && i < bytes.Length; i++) text.Append(bytes[i].ToString("X2")).Append(' ');
		return text.ToString().Trim();
	}

	private static void Saving()
	{
		Print("-- saving");
		var document = new XmlDocument();
		document.LoadXml(Library);

		Print(Lines(document.OuterXml));
		Print("- inner of the root");
		Print(Lines(document.DocumentElement!.LastChild!.InnerXml));

		Print("- save to a text writer");
		var text = new StringWriter();
		document.Save(text);
		Print(Lines(text.ToString()));

		Print("- printable");
		Print(Lines(ToPrintableXml(document)));

		Print("- save to a stream");
		var stream = new MemoryStream();
		document.Save(stream);
		byte[] bytes = stream.ToArray();
		Print("starts: " + Hex(bytes, 8) + ", can still write: " + stream.CanWrite);
		Print(Lines(Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3)).Substring(0, 58));

		document.LoadXml("<a><b>\u00e4</b><c/></a>");
		stream = new MemoryStream();
		document.Save(stream);
		bytes = stream.ToArray();
		Print("no declaration: starts " + Hex(bytes, 3));
		Print(Lines(Encoding.UTF8.GetString(bytes)));

		document.LoadXml("<?xml version=\"1.0\" encoding=\"utf-16\" standalone=\"yes\"?><a>\u00e4</a>");
		stream = new MemoryStream();
		document.Save(stream);
		bytes = stream.ToArray();
		Print("utf-16: " + (bytes.Length % 2) + " starts " + Hex(bytes, 6));
		Print(Lines(Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2)));

		var loaded = new XmlDocument();
		loaded.Load(new MemoryStream(bytes));
		Print("loaded again: " + loaded.OuterXml + " " + Codes(loaded.DocumentElement!.InnerText));

		const string path = "il2x_xml_test.xml";
		document.LoadXml("<?xml version=\"1.0\" encoding=\"utf-8\"?><files><file name=\"a\"/><file name=\"b\">\u00fc</file></files>");
		document.Save(path);
		bytes = File.ReadAllBytes(path);
		Print("file: starts " + Hex(bytes, 5) + ", ends " + Hex(new[] { bytes[bytes.Length - 3], bytes[bytes.Length - 2], bytes[bytes.Length - 1] }, 3));
		loaded = new XmlDocument();
		loaded.Load(path);
		Print("loaded: " + loaded.OuterXml + " " + loaded.SelectNodes("//file")!.Count);
		File.Delete(path);

		document.PreserveWhitespace = true;
		document.LoadXml("<a>\n <b/>\n</a>");
		text = new StringWriter();
		document.Save(text);
		Print("preserved: " + Show(text.ToString()));
	}

	private static void Errors()
	{
		Print("-- errors");
		foreach (string xml in new[]
		{
			"", "   ", "text", "<a>", "<a></b>", "<a><b></a></b>", "<a/><b/>", "<a/>text", "</a>", "<a b=\"1\" b=\"2\"/>", "<a b=1/>", "<a b/>", "<a b=\"1/>", "<a b=\"<\"/>", "<a>&unknown;</a>", "<a>&#0;</a>",
			"<a>&#xZZ;</a>", "<a>& </a>", "<p:a/>", "<a p:b=\"1\"/>", "<1a/>", "<a><!-- unclosed</a>", "<a><![CDATA[unclosed</a>", "<a><?pi unclosed</a>", " <?xml version=\"1.0\"?><a/>",
			"<?xml version=\"1.0\"?><?xml version=\"1.0\"?><a/>", "<?xml version=\"2.0\"?><a/>", "<?xml encoding=\"utf-8\"?><a/>", "<a/><!DOCTYPE a>", "<a\n  b=\"1\"\n  c=\"2\"\n>\n<d>\n</e>\n</a>", "<a>\n<b>\n",
			"<a xmlns:p=\"urn:p\"><p:b></p:c></a>", "<a><![CDATA[ok]]></a><![CDATA[not ok]]>",
		})
		{
			var document = new XmlDocument();
			try
			{
				document.LoadXml(xml);
				Print(Show(xml) + ": loaded " + document.OuterXml);
			}
			catch (XmlException e)
			{
				Print(Show(xml) + ": XmlException at " + e.LineNumber + "," + e.LinePosition);
			}
		}

		var messages = new XmlDocument();
		foreach (string xml in new[] { "<a></b>", "text", "<a>", "<a/><b/>", "<a b=\"1\" b=\"2\"/>", "<a>&unknown;</a>", "<p:a/>", "" })
		{
			try
			{
				messages.LoadXml(xml);
			}
			catch (XmlException e)
			{
				Print(e.Message);
			}
		}
		Try("null", () => messages.LoadXml(null!));
		Print("after a failure: " + messages.ChildNodes.Count);

		// what is fine
		foreach (string xml in new[]
		{
			"<a/>", "<a></a>", "<a />", "<a\n/>", "<a b = '1'   c\t=\"2\"/>", "<a>&lt;&gt;&amp;&quot;&apos;</a>", "<a b=\"&lt;&gt;&amp;&quot;&apos;'\"/>", "<a b='\"'/>", "<_a.b-c:d xmlns:_a.b-c=\"u\"/>",
			"<a><!----><!-- - --></a>", "<a><?p?><?q  spaced  ?></a>", "<a><![CDATA[]]><![CDATA[]]]]><![CDATA[>]]></a>", "<a xmlns=\"u\"><b xmlns=\"\"><c/></b></a>", "<a xmlns:p=\"u\" xmlns:q=\"u\"><p:b q:c=\"1\"/></a>",
			"<?xml version='1.0' standalone='no'?><a/>", "<?xml version=\"1.0\" ?>\n<a/>\n<!-- after -->\n", "\uFEFF<a/>", "<a>]]</a>", "<a>\u00e4\u4e2d</a>", "<\u00e4 \u00f6=\"1\"/>",
		})
		{
			var document = new XmlDocument();
			try
			{
				document.LoadXml(xml);
				Print(Show(xml) + ": " + Show(document.OuterXml));
			}
			catch (XmlException e)
			{
				Print(Show(xml) + ": XmlException at " + e.LineNumber + "," + e.LinePosition);
			}
		}
	}

	// what a router answers to the Open.NAT library
	private static void Upnp()
	{
		Print("-- upnp");
		const string description = "<?xml version=\"1.0\"?>\r\n"
			+ "<root xmlns=\"urn:schemas-upnp-org:device-1-0\">\r\n"
			+ " <specVersion><major>1</major><minor>0</minor></specVersion>\r\n"
			+ " <device>\r\n"
			+ "  <deviceType>urn:schemas-upnp-org:device:InternetGatewayDevice:1</deviceType>\r\n"
			+ "  <friendlyName>Router</friendlyName>\r\n"
			+ "  <serviceList>\r\n"
			+ "   <service><serviceType>urn:schemas-upnp-org:service:Layer3Forwarding:1</serviceType><controlURL>/ctl/L3F</controlURL></service>\r\n"
			+ "  </serviceList>\r\n"
			+ "  <deviceList><device><deviceList><device>\r\n"
			+ "   <serviceList>\r\n"
			+ "    <service>\r\n"
			+ "     <serviceType>urn:schemas-upnp-org:service:WANIPConnection:1</serviceType>\r\n"
			+ "     <serviceId>urn:upnp-org:serviceId:WANIPConn1</serviceId>\r\n"
			+ "     <controlURL>/ctl/IPConn</controlURL>\r\n"
			+ "     <eventSubURL>/evt/IPConn</eventSubURL>\r\n"
			+ "    </service>\r\n"
			+ "   </serviceList>\r\n"
			+ "  </device></deviceList></device></deviceList>\r\n"
			+ " </device>\r\n"
			+ "</root>\r\n";

		var document = new XmlDocument();
		document.LoadXml(description);
		var ns = new XmlNamespaceManager(document.NameTable);
		ns.AddNamespace("ns", "urn:schemas-upnp-org:device-1-0");
		XmlNodeList services = document.SelectNodes("//ns:service", ns)!;
		Print("services: " + services.Count);
		foreach (XmlNode service in services)
		{
			XmlElement? type = service["serviceType"];
			XmlElement? control = service["controlURL"];
			XmlElement? missing = service["SCPDURL"];
			Print((type != null ? type.InnerText : "") + " -> " + (control != null ? control.InnerText : "") + " (" + (missing != null ? missing.InnerText : string.Empty) + ")");
		}

		const string response = "<?xml version=\"1.0\"?>\r\n"
			+ "<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\" s:encodingStyle=\"http://schemas.xmlsoap.org/soap/encoding/\">\r\n"
			+ "<s:Body>\r\n"
			+ "<u:GetExternalIPAddressResponse xmlns:u=\"urn:schemas-upnp-org:service:WANIPConnection:1\">\r\n"
			+ "<NewExternalIPAddress>203.0.113.7</NewExternalIPAddress>\r\n"
			+ "</u:GetExternalIPAddressResponse>\r\n"
			+ "</s:Body>\r\n"
			+ "</s:Envelope>\r\n";
		document = new XmlDocument();
		document.LoadXml(response.Trim());
		var nsm = new XmlNamespaceManager(document.NameTable);
		nsm.AddNamespace("errorNs", "urn:schemas-upnp-org:control-1-0");
		Print("error: " + (document.SelectSingleNode("//errorNs:UPnPError", nsm) != null));
		nsm = new XmlNamespaceManager(document.NameTable);
		nsm.AddNamespace("responseNs", "urn:schemas-upnp-org:service:WANIPConnection:1");
		XmlNode node = document.SelectSingleNode("//responseNs:GetExternalIPAddressResponse", nsm)!;
		Print("address: " + node["NewExternalIPAddress"]!.InnerText);
		Print(Lines(ToPrintableXml(document)));

		const string fault = "<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\"><s:Body><s:Fault><faultcode>s:Client</faultcode><faultstring>UPnPError</faultstring>"
			+ "<detail><UPnPError xmlns=\"urn:schemas-upnp-org:control-1-0\"><errorCode>718</errorCode><errorDescription>ConflictInMappingEntry</errorDescription></UPnPError></detail></s:Fault></s:Body></s:Envelope>";
		document = new XmlDocument();
		document.LoadXml(fault);
		nsm = new XmlNamespaceManager(document.NameTable);
		nsm.AddNamespace("errorNs", "urn:schemas-upnp-org:control-1-0");
		XmlNode? error = document.SelectSingleNode("//errorNs:UPnPError", nsm);
		Print("error: " + Convert.ToInt32(error!["errorCode"]!.InnerText) + " " + error["errorDescription"]!.InnerText);
	}
}
