using System;
using System.Collections.Specialized;

// Addresses (Uri, UriBuilder) and the collection of names with values that the parts of the network
// library hand out (NameValueCollection).
internal static class Program
{
	private static int Main()
	{
		try
		{
			Absolute();
			Relative();
			Invalid();
			Escaping();
			Comparing();
			Builder();
			Collection();
		}
		catch (Exception e)
		{
			Console.WriteLine("FAILED: " + e);
			return 1;
		}

		Console.WriteLine("done");
		return 0;
	}

	/// <summary>Text with what is not printable ASCII shown as \uXXXX.</summary>
	private static string Plain(string? text)
	{
		if (text == null) return "(null)";
		string plain = "";
		foreach (char c in text) plain += c >= ' ' && c < (char)127 ? c.ToString() : "\\u" + ((int)c).ToString("X4");
		return plain;
	}

	private static void Print(string text)
	{
		Console.WriteLine(Plain(text));
	}

	private static void Absolute()
	{
		Print("-- absolute");
		foreach (string text in new string[]
		{
			"http://example.com",
			"http://example.com/",
			"HTTP://Example.COM:80/Path/File.htm?Query=1&b=2#Frag",
			"https://user:secret@example.com:8443/a/b/c?x=y",
			"http://localhost:8085/?files=$root$&pass=abc",
			"http://127.0.0.1:8085/?download=D%3A%5CVideos%5Cfile%20name.mp4&pass=abc",
			"http://[::1]:8080/index.htm",
			"http://[fe80::1%25eth0]/x",
			"http://192.168.1.10/a%20b/c+d?e%20f=g+h",
			"http://example.com/a/../b/./c",
			"http://example.com/a/b/../../../c",
			"http://example.com/caf\u00E9/\u65E5\u672C?q=\u00E9#\u00E9",
			"http://example.com/a b?c d#e f",
			"http://example.com/%7Euser/%41%2f%2F%25",
			"http://example.com?query",
			"http://example.com#fragment",
			"http://example.com:8080",
			"https://example.com:443/",
			"http://example.com:443/",
			"ftp://ftp.example.com/pub/file.txt",
			"ws://example.com/socket",
			"mailto:someone@example.com",
			"urn:uuid:6e8bc430-9c3a-11d9-9669-0800200c9a66",
			"file:///C:/folder/file.txt",
			"file:///folder/file.txt",
			"http://example.com/path;params?q",
			"http://example.com//double//slashes/",
			"http://www.example.com./",
			"  http://example.com/trimmed  ",
			"http://239.255.255.250:1900/",
			"http://example.com/a?b?c#d#e",
			"http://example.com/?",
			"http://example.com/#",
			"custom-scheme://host:1234/path",
			"http://EXAMPLE.com/UPPER/lower",
		})
		{
			Uri? uri;
			if (!Uri.TryCreate(text, UriKind.Absolute, out uri))
			{
				Print("'" + text + "': not an absolute address");
				continue;
			}

			Print("'" + text + "'");
			Print("  " + uri!.AbsoluteUri + " | " + uri.ToString() + " | " + uri.OriginalString);
			Print("  scheme " + uri.Scheme + " host '" + uri.Host + "' " + uri.HostNameType + " port " + uri.Port + " default " + uri.IsDefaultPort + " authority '" + uri.Authority + "' user '" + uri.UserInfo + "'");
			Print("  path '" + uri.AbsolutePath + "' query '" + uri.Query + "' fragment '" + uri.Fragment + "' path and query '" + uri.PathAndQuery + "'");
			Print("  local '" + uri.LocalPath + "' file " + uri.IsFile + " unc " + uri.IsUnc + " loopback " + uri.IsLoopback + " dns '" + uri.DnsSafeHost + "'");
			Print("  segments " + uri.Segments.Length + ": " + string.Join(" | ", uri.Segments));
			Print("  left parts: " + uri.GetLeftPart(UriPartial.Scheme) + " , " + uri.GetLeftPart(UriPartial.Authority) + " , " + uri.GetLeftPart(UriPartial.Path) + " , " + uri.GetLeftPart(UriPartial.Query));
		}
	}

	private static void Relative()
	{
		Print("-- relative");
		var bases = new Uri[]
		{
			new Uri("http://example.com/a/b/c.htm?q=1#f"),
			new Uri("http://example.com/a/b/"),
			new Uri("http://example.com"),
			new Uri("http://192.168.1.1:5000/rootDesc.xml"),
		};
		var relatives = new string[] { "d.htm", "/d.htm", "../d.htm", "../../../d.htm", "./d.htm", "d/e/", "?x=y", "#top", "", "//other.com/p", "http://third.com/q?r", "ctl/IPConn", "/ctl/IPConn", "d e.htm", "a%20b?c=%26", ".", "..", "x/../y" };
		foreach (Uri baseUri in bases)
		{
			Print("base " + baseUri.AbsoluteUri);
			foreach (string relative in relatives)
			{
				Uri? combined;
				if (Uri.TryCreate(baseUri, relative, out combined)) Print("  '" + relative + "' -> " + combined!.AbsoluteUri);
				else Print("  '" + relative + "' -> nothing");
			}
		}

		var first = new Uri("x/y?z", UriKind.Relative);
		Print("relative: absolute " + first.IsAbsoluteUri + " original '" + first.OriginalString + "' text '" + first.ToString() + "'");
		Print("combined with a relative Uri: " + new Uri(bases[1], first).AbsoluteUri);
		try
		{
			Print("host of a relative address: " + first.Host);
		}
		catch (Exception e)
		{
			Print("host of a relative address: " + e.GetType().Name);
		}

		Uri? either;
		Print("either: " + Uri.TryCreate("a/b", UriKind.RelativeOrAbsolute, out either) + " " + either!.IsAbsoluteUri + ", " + Uri.TryCreate("http://a/b", UriKind.RelativeOrAbsolute, out either) + " " + either!.IsAbsoluteUri);
		Print("relative only: " + Uri.TryCreate("http://a/b", UriKind.Relative, out either) + ", " + Uri.TryCreate("a/b", UriKind.Relative, out either));
	}

	private static void Invalid()
	{
		Print("-- invalid");
		foreach (string? text in new string?[] { "", " ", "example.com", "/path/only", "http://", "http:///path", "http://host:port/", "http://host:99999/", "http://host:-1/", "://host", "1http://host", "http://ho st/", "http://[::1/", "http:host", "http://exa<mple.com/", "http://host:80:80/", null })
		{
			Uri? uri;
			bool created = Uri.TryCreate(text, UriKind.Absolute, out uri);
			Print("'" + (text ?? "(null)") + "': " + (created ? "taken as " + uri!.AbsoluteUri : "refused"));
		}

		try
		{
			new Uri("not an address");
			Print("constructor: taken");
		}
		catch (UriFormatException e)
		{
			Print("constructor: " + e.GetType().Name + ": " + e.Message);
		}
		try
		{
			new Uri((string)null!);
			Print("null: taken");
		}
		catch (Exception e)
		{
			Print("null: " + e.GetType().Name);
		}
		try
		{
			new Uri("");
			Print("empty: taken");
		}
		catch (Exception e)
		{
			Print("empty: " + e.GetType().Name + ": " + e.Message);
		}

		Print("scheme names: " + Uri.CheckSchemeName("http") + " " + Uri.CheckSchemeName("a+b-c.d") + " " + Uri.CheckSchemeName("1a") + " " + Uri.CheckSchemeName("") + " " + Uri.CheckSchemeName("a b") + " " + Uri.CheckSchemeName(null));
		Print("well formed: " + Uri.IsWellFormedUriString("http://example.com/a%20b", UriKind.Absolute) + " " + Uri.IsWellFormedUriString("http://example.com/a b", UriKind.Absolute) + " " + Uri.IsWellFormedUriString("a/b", UriKind.Relative) + " " + Uri.IsWellFormedUriString("a/b", UriKind.Absolute) + " " + Uri.IsWellFormedUriString(null, UriKind.Absolute));
		Print("hex: " + Uri.IsHexDigit('a') + " " + Uri.IsHexDigit('F') + " " + Uri.IsHexDigit('g') + " " + Uri.FromHex('a') + " " + Uri.FromHex('F') + " " + Uri.FromHex('7'));
	}

	private static void Escaping()
	{
		Print("-- escaping");
		foreach (string text in new string[] { "plain", "a b&c=d/e?f#g", "D:\\Videos\\file name.mp4", "caf\u00E9 \u65E5\u672C \uD83D\uDE00", "-._~!*'()", "100%", "a+b", "$root$", "", "\u0001\u007F", "T\u00E9st \u2019quote\u2019 vid\u00E9o.bin" })
		{
			string escaped = Uri.EscapeDataString(text);
			Print("'" + text + "' -> '" + escaped + "' -> '" + Uri.UnescapeDataString(escaped) + "'");
		}
		foreach (string text in new string[] { "a%20b", "a+b", "%41%42%43", "%zz", "%4", "%", "100%25", "%C3%A9", "%E6%97%A5", "%F0%9F%98%80", "%C3", "%FF", "%C3%28", "a%2Fb%2fc", "%E2%80%99", "%00", "%u0041" })
		{
			Print("unescape '" + text + "' -> '" + Uri.UnescapeDataString(text) + "'");
		}
#pragma warning disable SYSLIB0013 // EscapeUriString is obsolete in .NET; programs that use it are what this is for
		Print("uri string: " + Uri.EscapeUriString("http://example.com/a b?c=d e&f=\u00E9#g h"));
#pragma warning restore SYSLIB0013

		var uri = new Uri("http://example.com/a%20b/c%2Fd?e=%26%3D&f=g%20h#i%20j");
		Print("kept: path '" + uri.AbsolutePath + "' query '" + uri.Query + "' fragment '" + uri.Fragment + "' local '" + uri.LocalPath + "'");
		Print("text: " + uri.ToString() + " | " + uri.AbsoluteUri);
	}

	private static void Comparing()
	{
		Print("-- comparing");
		var a = new Uri("http://example.com/path?q=1");
		Print("same: " + (a == new Uri("http://example.com/path?q=1")) + " " + a.Equals(new Uri("HTTP://EXAMPLE.COM/path?q=1")) + " " + (a.GetHashCode() == new Uri("HTTP://EXAMPLE.COM/path?q=1").GetHashCode()));
		Print("port: " + (a == new Uri("http://example.com:80/path?q=1")) + " " + (a == new Uri("http://example.com:81/path?q=1")));
		Print("path case: " + (a == new Uri("http://example.com/Path?q=1")) + ", query: " + (a == new Uri("http://example.com/path?q=2")) + ", fragment: " + (a == new Uri("http://example.com/path?q=1#x")));
		Print("scheme: " + (a == new Uri("https://example.com/path?q=1")) + ", null: " + (a == null) + " " + a.Equals((object?)null) + " " + ((Uri?)null == (Uri?)null));
		Print("with text: " + a.Equals("http://example.com/path?q=1") + " " + a.Equals("nonsense"));
		Print("escaped: " + (new Uri("http://example.com/a%20b") == new Uri("http://example.com/a b")) + " " + (new Uri("http://example.com/%7Ea") == new Uri("http://example.com/~a")));
	}

	private static void Builder()
	{
		Print("-- builder");
		var builder = new UriBuilder("http", "example.com", 8080, "/path/file.htm");
		Print(builder.ToString() + " | " + builder.Uri.AbsoluteUri);
		builder.Query = "a=1&b=2";
		builder.Fragment = "top";
		Print(builder.ToString() + " | query '" + builder.Query + "' fragment '" + builder.Fragment + "'");
		builder.Port = 80;
		builder.Scheme = "https";
		builder.Host = "other.org";
		builder.Path = "x y";
		Print(builder.ToString() + " | port " + builder.Port + " path '" + builder.Path + "'");
		builder.Port = -1;
		builder.UserName = "user";
		builder.Password = "pass";
		Print(builder.ToString());

		var parsed = new UriBuilder("http://localhost:5000/api/items?id=3#x");
		Print(parsed.Scheme + " " + parsed.Host + " " + parsed.Port + " " + parsed.Path + " " + parsed.Query + " " + parsed.Fragment);
		parsed.Query = "?id=4";
		parsed.Fragment = "#y";
		Print(parsed.Uri.AbsoluteUri);
		Print(new UriBuilder(new Uri("https://example.com/a")).ToString() + " | " + new UriBuilder("example.org").ToString() + " | " + new UriBuilder("http", "h").ToString() + " | " + new UriBuilder("http", "h", 81).ToString() + " | " + new UriBuilder().ToString());
		Print(new UriBuilder("http", "h", 81, "p", "?q#f").ToString());
	}

	private static void Collection()
	{
		Print("-- name value collection");
		var values = new NameValueCollection();
		Print("empty: " + values.Count + " " + (values["nothing"] ?? "(null)") + " " + values.AllKeys.Length + " " + values.HasKeys());
		values.Add("one", "1");
		values.Add("two", "2");
		values.Add("ONE", "uno");
		values["three"] = "3";
		values.Add("null value", null);
		values.Add(null, "no name");
		Print("count: " + values.Count + ", keys: " + string.Join(",", values.AllKeys) + " " + values.HasKeys());
		Print("one: " + values["one"] + " | " + values.Get("One") + " | " + string.Join("+", values.GetValues("one")!) + " | " + values.Get(0) + " | " + values.GetKey(0));
		Print("null value: " + (values["null value"] ?? "(null)") + " " + (values.GetValues("null value") == null) + ", no name: " + values[null] + ", missing: " + (values["missing"] ?? "(null)") + " " + (values.GetValues("missing") == null));

		values.Set("one", "only");
		values["two"] = "second";
		Print("set: " + values["one"] + " " + values["two"] + " " + values.Count);
		values.Remove("TWO");
		Print("removed: " + values.Count + ", keys: " + string.Join(",", values.AllKeys));

		string all = "";
		foreach (string? key in values) all += "[" + (key ?? "(null)") + "]";
		Print("enumerated: " + all);
		for (int i = 0; i != values.Count; ++i) all += "<" + (values.GetKey(i) ?? "(null)") + "=" + (values.Get(i) ?? "(null)") + ">";
		Print("by index: " + all);

		var copy = new NameValueCollection(values);
		copy.Add("four", "4");
		var more = new NameValueCollection();
		more.Add("one", "again");
		more.Add("five", "5");
		copy.Add(more);
		Print("copy: " + copy.Count + " " + values.Count + " " + copy["one"] + " " + copy["five"]);

		var target = new string[copy.Count + 1];
		copy.CopyTo(target, 1);
		Print("copied: " + string.Join("|", target));
		copy.Clear();
		Print("cleared: " + copy.Count + " " + copy.AllKeys.Length);
	}
}
