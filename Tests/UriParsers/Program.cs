using System;

// UriParser: which schemes are known, and registering one more, as windowing libraries do for the scheme
// of their resources.
internal static class Program
{
	private static void Main()
	{
		Console.WriteLine("http: " + UriParser.IsKnownScheme("http"));
		Console.WriteLine("HTTPS: " + UriParser.IsKnownScheme("HTTPS"));
		Console.WriteLine("net.pipe: " + UriParser.IsKnownScheme("net.pipe"));
		Console.WriteLine("resource: " + UriParser.IsKnownScheme("resource"));

		// a scheme without a parser: the host is in lower case
		var before = new Uri("resource://Some.Assembly/Assets/Images/logo.png");
		Console.WriteLine(before.Host + " | " + before + " | " + before.Equals(new Uri("resource://some.assembly/Assets/Images/logo.png")));

		// with a parser the host is kept as it is written
		UriParser.Register(new GenericUriParser(
			GenericUriParserOptions.GenericAuthority | GenericUriParserOptions.NoUserInfo | GenericUriParserOptions.NoPort
			| GenericUriParserOptions.NoQuery | GenericUriParserOptions.NoFragment), "resource", -1);
		Console.WriteLine("resource: " + UriParser.IsKnownScheme("resource"));
		Console.WriteLine("Resource: " + UriParser.IsKnownScheme("Resource"));

		var uri = new Uri("resource://Some.Assembly/Assets/Images/logo.png");
		Console.WriteLine(uri.Scheme + " | " + uri.Host + " | " + uri.AbsolutePath + " | " + uri.IsAbsoluteUri + " | " + uri.Port);
		Console.WriteLine(uri);
		Console.WriteLine(new Uri(uri, "../Fonts/text.ttf"));
		Console.WriteLine(new Uri(uri, "/Styles.xaml").AbsolutePath);
		Console.WriteLine(uri.Equals(new Uri("resource://some.assembly/Assets/Images/logo.png")));
		Console.WriteLine(uri.Equals(new Uri("RESOURCE://Some.Assembly/Assets/Images/logo.png")) + " " + before.Host);
		var plain = new Uri("unknown://Some.Host/Path?Query#Fragment");
		Console.WriteLine(plain.Host + " | " + plain.AbsolutePath + " | " + plain.Query + " | " + plain.Fragment);
		var withQuery = new Uri("resource://Some.Assembly/Path?Query#Fragment");
		Console.WriteLine(withQuery.Host + " | " + withQuery.AbsolutePath + " | " + withQuery.Query + " | " + withQuery.Fragment);

		Check("again", () => UriParser.Register(new GenericUriParser(GenericUriParserOptions.Default), "resource", -1));
		Check("built in", () => UriParser.Register(new GenericUriParser(GenericUriParserOptions.Default), "http", -1));
		var parser = new GenericUriParser(GenericUriParserOptions.Default);
		UriParser.Register(parser, "other", 99);
		Check("parser twice", () => UriParser.Register(parser, "another", -1));
		Check("no name", () => UriParser.IsKnownScheme(null!));
		Check("empty name", () => UriParser.IsKnownScheme(""));
		Check("bad name", () => UriParser.IsKnownScheme("1a"));
		Check("bad port", () => UriParser.Register(new GenericUriParser(GenericUriParserOptions.Default), "ported", 70000));
		Check("no parser", () => UriParser.Register(null!, "none", -1));
	}

	private static void Check(string label, Action action)
	{
		try
		{
			action();
			Console.WriteLine(label + ": no exception");
		}
		catch (Exception e)
		{
			Console.WriteLine(label + ": " + e.GetType().Name);
		}
	}
}
