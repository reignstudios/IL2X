using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

// A small HTTP/1.1 server on a TcpListener and the clients that talk to it, in one program: the server takes
// connections on a port of the loopback address that the system picks and handles each one on a thread of
// its own; the main thread plays the clients. What is tested is the network part of the core library
// (IPAddress, IPEndPoint, Dns, Socket, NetworkStream, TcpListener, TcpClient) together with threads, streams
// and text.
//
// Nothing that differs from run to run is printed: no port numbers, no times.
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal sealed class HttpFormatException : Exception
{
	public HttpFormatException(string message) : base(message) { }
}

/// <summary>A request as the server sees it, or a response as a client does.</summary>
internal sealed class HttpMessage
{
	// requests
	public string Method = "";
	public string Target = "";
	public string Path = "";
	public Dictionary<string, string> Query = new Dictionary<string, string>();

	// responses
	public int Status;
	public string Reason = "";

	public string Version = "";
	public Dictionary<string, string> Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
	public byte[] Body = new byte[0];

	public string Header(string name)
	{
		string? value;
		return Headers.TryGetValue(name, out value) ? value : "";
	}

	public string Text => Encoding.UTF8.GetString(Body);
}

/// <summary>What the server answers.</summary>
internal sealed class HttpReply
{
	public int Status = 200;
	public string ContentType = "text/plain; charset=utf-8";
	public byte[] Body = new byte[0];
	public string? Allow;
	public string[]? Chunks;

	public static HttpReply FromText(int status, string text)
	{
		return new HttpReply { Status = status, Body = Encoding.UTF8.GetBytes(text) };
	}

	public static string ReasonOf(int status)
	{
		switch (status)
		{
			case 200: return "OK";
			case 201: return "Created";
			case 204: return "No Content";
			case 400: return "Bad Request";
			case 404: return "Not Found";
			case 405: return "Method Not Allowed";
			default: return "Unknown";
		}
	}
}

/// <summary>Reads the lines and bodies of HTTP messages from a stream, through a buffer of its own.</summary>
internal sealed class HttpReader
{
	private readonly Stream stream;
	private readonly byte[] buffer = new byte[2048];
	private int start;
	private int end;

	public HttpReader(Stream stream)
	{
		this.stream = stream;
	}

	private bool Fill()
	{
		if (start == end)
		{
			start = 0;
			end = 0;
		}
		else if (end == buffer.Length)
		{
			if (start == 0) throw new HttpFormatException("line too long");
			Array.Copy(buffer, start, buffer, 0, end - start);
			end -= start;
			start = 0;
		}

		int read = stream.Read(buffer, end, buffer.Length - end);
		end += read;
		return read != 0;
	}

	/// <summary>The next line without its line break, or null when the stream ended before one started.</summary>
	public string? ReadLine()
	{
		int scanned = start;
		while (true)
		{
			for (; scanned < end; ++scanned)
			{
				if (buffer[scanned] != (byte)'\n') continue;
				int length = scanned - start;
				if (length > 0 && buffer[scanned - 1] == (byte)'\r') --length;
				string line = Encoding.ASCII.GetString(buffer, start, length);
				start = scanned + 1;
				return line;
			}

			int consumed = start;
			if (!Fill())
			{
				if (start == end) return null;
				throw new HttpFormatException("connection ended inside a line");
			}
			scanned -= consumed - start; // the buffer may have been moved to its front
		}
	}

	public byte[] ReadBytes(int count)
	{
		byte[] result = new byte[count];
		int done = 0;
		while (done < count)
		{
			if (start == end && !Fill()) throw new HttpFormatException("connection ended inside a body");
			int step = Math.Min(count - done, end - start);
			Array.Copy(buffer, start, result, done, step);
			start += step;
			done += step;
		}
		return result;
	}

	public byte[] ReadToEnd()
	{
		var all = new MemoryStream();
		do
		{
			all.Write(buffer, start, end - start);
			start = end;
		}
		while (Fill());
		return all.ToArray();
	}

	private static void ReadHeaders(HttpReader reader, HttpMessage message)
	{
		while (true)
		{
			string? line = reader.ReadLine();
			if (line == null) throw new HttpFormatException("connection ended inside the headers");
			if (line.Length == 0) return;

			int colon = line.IndexOf(':');
			if (colon <= 0) throw new HttpFormatException("header without a name");
			message.Headers[line.Substring(0, colon).Trim()] = line.Substring(colon + 1).Trim();
		}
	}

	/// <summary>The next request, or null when the client has closed the connection.</summary>
	public HttpMessage? ReadRequest()
	{
		string? line = ReadLine();
		if (line == null) return null;

		string[] parts = line.Split(' ');
		if (parts.Length != 3 || !parts[2].StartsWith("HTTP/1.", StringComparison.Ordinal)) throw new HttpFormatException("malformed request line");

		var request = new HttpMessage { Method = parts[0], Target = parts[1], Version = parts[2] };
		int question = request.Target.IndexOf('?');
		request.Path = Decode(question < 0 ? request.Target : request.Target.Substring(0, question));
		if (question >= 0)
		{
			foreach (string pair in request.Target.Substring(question + 1).Split('&'))
			{
				if (pair.Length == 0) continue;
				int equals = pair.IndexOf('=');
				if (equals < 0) request.Query[Decode(pair)] = "";
				else request.Query[Decode(pair.Substring(0, equals))] = Decode(pair.Substring(equals + 1));
			}
		}

		ReadHeaders(this, request);

		int length;
		string lengthText = request.Header("Content-Length");
		if (lengthText.Length != 0)
		{
			if (!int.TryParse(lengthText, out length) || length < 0) throw new HttpFormatException("malformed Content-Length");
			request.Body = ReadBytes(length);
		}
		return request;
	}

	/// <summary>The next response. A response to HEAD has no body, whatever its headers say.</summary>
	public HttpMessage ReadResponse(bool head)
	{
		string? line = ReadLine();
		if (line == null) throw new HttpFormatException("connection ended before the response");

		int firstSpace = line.IndexOf(' ');
		int secondSpace = firstSpace < 0 ? -1 : line.IndexOf(' ', firstSpace + 1);
		if (secondSpace < 0) throw new HttpFormatException("malformed status line");

		var response = new HttpMessage
		{
			Version = line.Substring(0, firstSpace),
			Status = int.Parse(line.Substring(firstSpace + 1, secondSpace - firstSpace - 1)),
			Reason = line.Substring(secondSpace + 1)
		};
		ReadHeaders(this, response);
		if (head) return response;

		if (response.Header("Transfer-Encoding") == "chunked")
		{
			// every chunk: its length in hexadecimal, a line break, the data, a line break; the last one is empty
			var body = new MemoryStream();
			while (true)
			{
				string? sizeLine = ReadLine();
				if (sizeLine == null) throw new HttpFormatException("connection ended inside the chunks");
				int size = Convert.ToInt32(sizeLine, 16);
				byte[] chunk = ReadBytes(size);
				body.Write(chunk, 0, chunk.Length);
				if (ReadLine() != "") throw new HttpFormatException("chunk without its line break");
				if (size == 0) break;
			}
			response.Body = body.ToArray();
		}
		else if (response.Headers.ContainsKey("Content-Length"))
		{
			response.Body = ReadBytes(int.Parse(response.Header("Content-Length")));
		}
		else
		{
			response.Body = ReadToEnd();
		}
		return response;
	}

	/// <summary>Text of a URL as it was meant: "%41" is a byte of UTF-8 text, "+" a space.</summary>
	public static string Decode(string text)
	{
		if (text.IndexOf('%') < 0 && text.IndexOf('+') < 0) return text;

		byte[] bytes = new byte[text.Length];
		int count = 0;
		for (int i = 0; i < text.Length; ++i)
		{
			char c = text[i];
			if (c == '%' && i + 2 < text.Length && IsHex(text[i + 1]) && IsHex(text[i + 2]))
			{
				bytes[count++] = Convert.ToByte(text.Substring(i + 1, 2), 16);
				i += 2;
			}
			else
			{
				bytes[count++] = c == '+' ? (byte)' ' : (byte)c;
			}
		}
		return Encoding.UTF8.GetString(bytes, 0, count);
	}

	private static bool IsHex(char c)
	{
		return (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
	}
}

internal static class Data
{
	/// <summary>Bytes that are easy to make again on the other side.</summary>
	public static byte[] Pattern(int count)
	{
		byte[] bytes = new byte[count];
		for (int i = 0; i < count; ++i) bytes[i] = (byte)(i * 31 + (i >> 8) * 7 + 3);
		return bytes;
	}

	/// <summary>FNV-1a.</summary>
	public static uint Checksum(byte[] bytes)
	{
		uint hash = 2166136261;
		for (int i = 0; i < bytes.Length; ++i) hash = (hash ^ bytes[i]) * 16777619;
		return hash;
	}
}

internal sealed class HttpServer
{
	private readonly TcpListener listener;
	private readonly Thread acceptThread;
	private readonly List<Thread> handlers = new List<Thread>();
	private readonly Dictionary<string, string> store = new Dictionary<string, string>();
	private readonly object gate = new object();
	private int requests;
	private int connections;
	private string acceptEnd = "";

	public HttpServer()
	{
		listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		EndPoint = (IPEndPoint)listener.LocalEndpoint;
		acceptThread = new Thread(AcceptLoop);
		acceptThread.Start();
	}

	public IPEndPoint EndPoint { get; }
	public int Port => EndPoint.Port;
	public int Requests => requests;
	public int Connections => connections;

	private void AcceptLoop()
	{
		while (true)
		{
			TcpClient client;
			try
			{
				client = listener.AcceptTcpClient();
			}
			catch (SocketException)
			{
				// the listener was stopped while this thread waited for a connection
				acceptEnd = "stopped";
				return;
			}
			catch (InvalidOperationException)
			{
				// the listener was stopped between two connections
				acceptEnd = "stopped";
				return;
			}

			var handler = new Thread(() => Handle(client));
			lock (gate)
			{
				++connections;
				handlers.Add(handler);
			}
			handler.Start();
		}
	}

	/// <summary>Stops taking connections and waits for the ones that are being handled.</summary>
	public string Stop()
	{
		listener.Stop();
		acceptThread.Join();

		Thread[] running;
		lock (gate)
		{
			running = handlers.ToArray();
		}
		foreach (Thread handler in running) handler.Join();
		return acceptEnd;
	}

	public bool AcceptAfterStop()
	{
		try
		{
			listener.AcceptTcpClient();
			return false;
		}
		catch (InvalidOperationException)
		{
			return true;
		}
	}

	private void Handle(TcpClient client)
	{
		try
		{
			using (client)
			{
				client.NoDelay = true;
				NetworkStream stream = client.GetStream();
				var reader = new HttpReader(stream);

				while (true)
				{
					HttpMessage? request;
					try
					{
						request = reader.ReadRequest();
					}
					catch (HttpFormatException exception)
					{
						Write(stream, null, HttpReply.FromText(400, exception.Message + "\n"), false);
						break;
					}
					if (request == null) break;

					Interlocked.Increment(ref requests);
					HttpReply reply = Dispatch(request);

					bool keepAlive = request.Version == "HTTP/1.1"
						? !request.Header("Connection").Equals("close", StringComparison.OrdinalIgnoreCase)
						: request.Header("Connection").Equals("keep-alive", StringComparison.OrdinalIgnoreCase);
					Write(stream, request, reply, keepAlive);
					if (!keepAlive) break;
				}
			}
		}
		catch (IOException)
		{
			// the client went away in the middle of something
		}
	}

	private static void Write(Stream stream, HttpMessage? request, HttpReply reply, bool keepAlive)
	{
		var head = new StringBuilder();
		head.Append("HTTP/1.1 ").Append(reply.Status).Append(' ').Append(HttpReply.ReasonOf(reply.Status)).Append("\r\n");
		head.Append("Server: IL2X-Test\r\n");
		if (reply.Allow != null) head.Append("Allow: ").Append(reply.Allow).Append("\r\n");
		if (reply.Status != 204) head.Append("Content-Type: ").Append(reply.ContentType).Append("\r\n");
		if (reply.Chunks != null) head.Append("Transfer-Encoding: chunked\r\n");
		else head.Append("Content-Length: ").Append(reply.Body.Length).Append("\r\n");
		head.Append("Connection: ").Append(keepAlive ? "keep-alive" : "close").Append("\r\n\r\n");

		// head and body in one piece: two small pieces would wait for each other's acknowledgement
		var message = new MemoryStream();
		byte[] headBytes = Encoding.ASCII.GetBytes(head.ToString());
		message.Write(headBytes, 0, headBytes.Length);
		bool withBody = request == null || request.Method != "HEAD";
		if (withBody && reply.Chunks == null) message.Write(reply.Body, 0, reply.Body.Length);
		stream.Write(message.GetBuffer(), 0, (int)message.Length);

		if (withBody && reply.Chunks != null)
		{
			foreach (string chunk in reply.Chunks)
			{
				byte[] data = Encoding.UTF8.GetBytes(chunk);
				byte[] line = Encoding.ASCII.GetBytes(data.Length.ToString("x") + "\r\n");
				stream.Write(line, 0, line.Length);
				stream.Write(data, 0, data.Length);
				stream.Write(new byte[] { 13, 10 }, 0, 2);
			}
			byte[] last = Encoding.ASCII.GetBytes("0\r\n\r\n");
			stream.Write(last, 0, last.Length);
		}
		stream.Flush();
	}

	private static HttpReply MethodNotAllowed(string allow)
	{
		HttpReply reply = HttpReply.FromText(405, "Use " + allow + "\n");
		reply.Allow = allow;
		return reply;
	}

	private HttpReply Dispatch(HttpMessage request)
	{
		string path = request.Path;
		string method = request.Method;

		if (path == "/")
		{
			if (method != "GET" && method != "HEAD") return MethodNotAllowed("GET, HEAD");
			return HttpReply.FromText(200, "Hello from the IL2X test server\n");
		}

		if (path == "/echo")
		{
			if (method != "GET") return MethodNotAllowed("GET");
			string? text;
			string? timesText;
			int times = 1;
			if (!request.Query.TryGetValue("text", out text)) text = "";
			if (request.Query.TryGetValue("times", out timesText) && !int.TryParse(timesText, out times)) return HttpReply.FromText(400, "times is not a number\n");

			var result = new StringBuilder();
			for (int i = 0; i < times; ++i) result.Append(text).Append('\n');
			return HttpReply.FromText(200, result.ToString());
		}

		if (path == "/headers")
		{
			if (method != "GET") return MethodNotAllowed("GET");
			var names = new List<string>();
			foreach (KeyValuePair<string, string> header in request.Headers)
			{
				if (header.Key.StartsWith("X-", StringComparison.OrdinalIgnoreCase)) names.Add(header.Key.ToLowerInvariant());
			}
			names.Sort(StringComparer.Ordinal);

			var result = new StringBuilder();
			foreach (string name in names) result.Append(name).Append(" = ").Append(request.Header(name.ToUpperInvariant())).Append('\n');
			result.Append("host is loopback: ").Append(request.Header("host").StartsWith("127.0.0.1:", StringComparison.Ordinal) ? "yes" : "no").Append('\n');
			return HttpReply.FromText(200, result.ToString());
		}

		if (path == "/sum")
		{
			if (method != "POST") return MethodNotAllowed("POST");
			long sum = 0;
			int count = 0;
			foreach (string item in request.Text.Split(new char[] { ',', ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
			{
				int value;
				if (!int.TryParse(item, out value)) return HttpReply.FromText(400, "'" + item + "' is not a number\n");
				sum += value;
				++count;
			}
			return HttpReply.FromText(200, "sum of " + count + " = " + sum + "\n");
		}

		if (path == "/upper")
		{
			if (method != "POST") return MethodNotAllowed("POST");
			return HttpReply.FromText(200, request.Text.ToUpperInvariant());
		}

		if (path == "/store")
		{
			if (method != "GET") return MethodNotAllowed("GET");
			lock (gate)
			{
				return HttpReply.FromText(200, "entries = " + store.Count + "\n");
			}
		}

		if (path.StartsWith("/store/", StringComparison.Ordinal))
		{
			string key = path.Substring("/store/".Length);
			lock (gate)
			{
				string? value;
				switch (method)
				{
					case "PUT":
						bool existed = store.ContainsKey(key);
						store[key] = request.Text;
						return HttpReply.FromText(existed ? 200 : 201, (existed ? "replaced " : "created ") + key + "\n");
					case "GET":
						return store.TryGetValue(key, out value) ? HttpReply.FromText(200, value) : HttpReply.FromText(404, "no entry " + key + "\n");
					case "DELETE":
						return store.Remove(key) ? new HttpReply { Status = 204 } : HttpReply.FromText(404, "no entry " + key + "\n");
					default:
						return MethodNotAllowed("GET, PUT, DELETE");
				}
			}
		}

		if (path == "/bytes")
		{
			if (method != "GET") return MethodNotAllowed("GET");
			return new HttpReply { ContentType = "application/octet-stream", Body = Data.Pattern(int.Parse(request.Query["count"])) };
		}

		if (path == "/checksum")
		{
			if (method != "POST") return MethodNotAllowed("POST");
			return HttpReply.FromText(200, "length = " + request.Body.Length + ", checksum = " + Data.Checksum(request.Body).ToString("x8") + "\n");
		}

		if (path == "/chunked")
		{
			if (method != "GET") return MethodNotAllowed("GET");
			string[] chunks = new string[int.Parse(request.Query["parts"])];
			for (int i = 0; i < chunks.Length; ++i) chunks[i] = "part " + (i + 1) + " of " + chunks.Length + "\n";
			return new HttpReply { Chunks = chunks };
		}

		if (path == "/stats")
		{
			if (method != "GET") return MethodNotAllowed("GET");
			return HttpReply.FromText(200, "requests = " + requests + ", connections = " + connections + "\n");
		}

		return HttpReply.FromText(404, "No such resource: " + path + "\n");
	}
}

/// <summary>One connection of a client to the server.</summary>
internal sealed class HttpConnection : IDisposable
{
	private readonly TcpClient client;
	private readonly NetworkStream stream;
	private readonly HttpReader reader;
	private readonly int port;

	public HttpConnection(int port)
	{
		this.port = port;
		client = new TcpClient();
		client.Connect(IPAddress.Loopback, port);
		client.NoDelay = true;
		stream = client.GetStream();
		reader = new HttpReader(stream);
	}

	public HttpReader Reader => reader;
	public NetworkStream Stream => stream;

	public static byte[] Request(int port, string method, string target, byte[]? body, params string[] headers)
	{
		var text = new StringBuilder();
		text.Append(method).Append(' ').Append(target).Append(" HTTP/1.1\r\n");
		text.Append("Host: 127.0.0.1:").Append(port).Append("\r\n");
		foreach (string header in headers) text.Append(header).Append("\r\n");
		if (body != null) text.Append("Content-Length: ").Append(body.Length).Append("\r\n");
		text.Append("\r\n");

		var message = new MemoryStream();
		byte[] head = Encoding.ASCII.GetBytes(text.ToString());
		message.Write(head, 0, head.Length);
		if (body != null) message.Write(body, 0, body.Length);
		return message.ToArray();
	}

	public HttpMessage Send(string method, string target, byte[]? body, params string[] headers)
	{
		byte[] request = Request(port, method, target, body, headers);
		stream.Write(request, 0, request.Length);
		return reader.ReadResponse(method == "HEAD");
	}

	public HttpMessage Get(string target) => Send("GET", target, null);

	public HttpMessage Post(string target, string text) => Send("POST", target, Encoding.UTF8.GetBytes(text));

	public void Dispose() => client.Dispose();
}

internal static class Program
{
	private static void Section(string name)
	{
		Console.WriteLine();
		Console.WriteLine("-- " + name + " --");
	}

	private static string Show(string text)
	{
		return text.Replace("\r", "\\r").Replace("\n", "\\n");
	}

	private static void Print(string label, HttpMessage response)
	{
		string type = response.Header("Content-Type");
		string body = type.StartsWith("text/", StringComparison.Ordinal) ? "\"" + Show(response.Text) + "\"" : response.Body.Length + " bytes";
		Console.WriteLine(label + " -> " + response.Status + " " + response.Reason + ", " + response.Header("Connection") + ", " + body);
	}

	// ---- addresses: no network needed ----

	private static void ParseAddress(string text)
	{
		IPAddress? address;
		if (IPAddress.TryParse(text, out address)) Console.WriteLine("'" + text + "' -> " + address + " (" + address!.AddressFamily + ")");
		else Console.WriteLine("'" + text + "' -> not an address");
	}

	private static void ParseEndPoint(string text)
	{
		IPEndPoint? endPoint;
		if (IPEndPoint.TryParse(text, out endPoint)) Console.WriteLine("'" + text + "' -> " + endPoint!.Address + " port " + endPoint.Port + " -> " + endPoint);
		else Console.WriteLine("'" + text + "' -> not an end point");
	}

	private static void Addresses()
	{
		Section("addresses");
		Console.WriteLine("Loopback = " + IPAddress.Loopback + ", Any = " + IPAddress.Any + ", Broadcast = " + IPAddress.Broadcast);
		Console.WriteLine("IPv6Loopback = " + IPAddress.IPv6Loopback + ", IPv6Any = " + IPAddress.IPv6Any);

		foreach (string text in new string[]
		{
			"127.0.0.1", "192.168.1.200", "0.0.0.0", "255.255.255.255", "10.1", "2130706433", "0x7f.1", "010.0.0.1",
			"256.1.1.1", "1.2.3.4.5", "1.2.3.", "", "a.b.c.d", " 1.2.3.4",
			"::1", "::", "2001:db8::ff00:42:8329", "2001:0DB8:0000:0000:0000:FF00:0042:8329", "fe80::1%7", "[::1]",
			"::ffff:192.168.1.1", "1:0:0:2:0:0:0:3", "1:2:3:4:5:6:7:8", "0:0:1::", "::1.2.3.4", "64:ff9b::192.0.2.33",
			"1::2::3", "1:2:3:4:5:6:7", "12345::", ":1", "1:2:3:4:5:6:7:8:9", "g::1"
		})
		{
			ParseAddress(text);
		}

		var address = new IPAddress(new byte[] { 192, 168, 7, 9 });
		byte[] bytes = address.GetAddressBytes();
		Console.WriteLine("bytes of " + address + " = " + bytes[0] + " " + bytes[1] + " " + bytes[2] + " " + bytes[3]);
		Console.WriteLine("from a number = " + new IPAddress(0x0100007FL));
		Console.WriteLine("equal = " + address.Equals(IPAddress.Parse("192.168.7.9")) + ", different = " + address.Equals(IPAddress.Loopback) + ", same hash = " + (address.GetHashCode() == IPAddress.Parse("192.168.7.9").GetHashCode()));
		Console.WriteLine("mapped = " + address.MapToIPv6() + ", is mapped = " + address.MapToIPv6().IsIPv4MappedToIPv6 + ", back = " + address.MapToIPv6().MapToIPv4());
		Console.WriteLine("loopback: " + IPAddress.IsLoopback(IPAddress.Parse("127.5.6.7")) + " " + IPAddress.IsLoopback(IPAddress.IPv6Loopback) + " " + IPAddress.IsLoopback(address) + " " + IPAddress.IsLoopback(IPAddress.Parse("::ffff:127.0.0.1")));
		Console.WriteLine("IPv6 bytes = " + IPAddress.Parse("1:2::ff").GetAddressBytes().Length + ", scope = " + IPAddress.Parse("fe80::1%7").ScopeId + ", link local = " + IPAddress.Parse("fe80::1%7").IsIPv6LinkLocal);
		Console.WriteLine("network order: " + IPAddress.HostToNetworkOrder((short)0x1234).ToString("x") + " " + IPAddress.HostToNetworkOrder(0x12345678).ToString("x")
			+ " " + IPAddress.NetworkToHostOrder(IPAddress.HostToNetworkOrder(0x1122334455667788L)).ToString("x"));

		try
		{
			IPAddress.Parse("not an address");
		}
		catch (FormatException)
		{
			Console.WriteLine("Parse of nonsense: FormatException");
		}
		try
		{
			new IPAddress(new byte[5]);
		}
		catch (ArgumentException)
		{
			Console.WriteLine("5 bytes: ArgumentException");
		}

		var endPoint = new IPEndPoint(IPAddress.Parse("10.20.30.40"), 8080);
		Console.WriteLine(endPoint + " " + endPoint.AddressFamily + " equal = " + endPoint.Equals(new IPEndPoint(IPAddress.Parse("10.20.30.40"), 8080)) + ", other port = " + endPoint.Equals(new IPEndPoint(endPoint.Address, 81)));
		Console.WriteLine(new IPEndPoint(IPAddress.IPv6Loopback, 443) + " " + new IPEndPoint(IPAddress.IPv6Loopback, 443).AddressFamily);
		foreach (string text in new string[] { "1.2.3.4:80", "1.2.3.4", "[::1]:8080", "::1", "[2001:db8::1]", "1.2.3.4:", "1.2.3.4:99999", "host:80" })
		{
			ParseEndPoint(text);
		}
		try
		{
			new IPEndPoint(IPAddress.Any, 70000);
		}
		catch (ArgumentOutOfRangeException)
		{
			Console.WriteLine("port 70000: ArgumentOutOfRangeException");
		}
	}

	// ---- the tests against the server ----

	private static void SimpleGet(HttpServer server)
	{
		Section("a request written and read as text");
		using (var client = new TcpClient())
		{
			client.Connect(server.EndPoint);
			Console.WriteLine("connected = " + client.Connected);

			NetworkStream stream = client.GetStream();
			Console.WriteLine("stream: read " + stream.CanRead + ", write " + stream.CanWrite + ", seek " + stream.CanSeek + ", timeout " + stream.CanTimeout);

			var writer = new StreamWriter(stream, Encoding.ASCII);
			writer.Write("GET / HTTP/1.1\r\n");
			writer.Write("Host: 127.0.0.1:" + server.Port + "\r\n");
			writer.Write("Connection: close\r\n\r\n");
			writer.Flush();

			var reader = new StreamReader(stream, Encoding.UTF8);
			string? line;
			while ((line = reader.ReadLine()) != null) Console.WriteLine("| " + line);
		}
	}

	private static void KeepAlive(HttpServer server)
	{
		Section("several requests on one connection");
		using (var connection = new HttpConnection(server.Port))
		{
			Print("GET /", connection.Get("/"));
			Print("GET /echo", connection.Get("/echo?text=hello+world&times=3"));
			Print("GET /echo decoded", connection.Get("/echo?text=%C3%A4%C3%B6%C3%BC%20%E2%82%AC%21&ignored"));
			Print("POST /sum", connection.Post("/sum", "1, 2, 3\n40 500\r\n-46"));
			Print("POST /sum bad", connection.Post("/sum", "1, two"));
			Print("POST /upper", connection.Post("/upper", "Grüße from a client"));

			HttpMessage head = connection.Send("HEAD", "/", null);
			Console.WriteLine("HEAD / -> " + head.Status + ", length header " + head.Header("content-length") + ", body " + head.Body.Length + " bytes, server " + head.Header("SERVER"));

			Print("GET /headers", connection.Send("GET", "/headers", null, "X-First:  one  ", "x-second:two", "X-THIRD: 3", "Accept: */*"));
			Print("GET / again", connection.Get("/"));
		}
	}

	private static void Store(HttpServer server)
	{
		Section("state on the server");
		using (var connection = new HttpConnection(server.Port))
		{
			Print("GET missing", connection.Get("/store/colour"));
			Print("PUT", connection.Send("PUT", "/store/colour", Encoding.UTF8.GetBytes("blue")));
			Print("PUT again", connection.Send("PUT", "/store/colour", Encoding.UTF8.GetBytes("green")));
			Print("PUT other", connection.Send("PUT", "/store/a%20key", Encoding.UTF8.GetBytes("with a space")));
		}

		// another connection sees what the first one stored
		using (var connection = new HttpConnection(server.Port))
		{
			Print("GET", connection.Get("/store/colour"));
			Print("GET other", connection.Get("/store/a key".Replace(" ", "%20")));
			Print("count", connection.Get("/store"));
			HttpMessage deleted = connection.Send("DELETE", "/store/colour", null);
			Console.WriteLine("DELETE -> " + deleted.Status + " " + deleted.Reason + ", " + deleted.Body.Length + " bytes, type '" + deleted.Header("Content-Type") + "'");
			Print("DELETE again", connection.Send("DELETE", "/store/colour", null));
			Print("count", connection.Get("/store"));
		}
	}

	private static void Errors(HttpServer server)
	{
		Section("errors");
		using (var connection = new HttpConnection(server.Port))
		{
			Print("unknown path", connection.Get("/nothing/here"));
			HttpMessage notAllowed = connection.Send("DELETE", "/", null);
			Print("wrong method", notAllowed);
			Console.WriteLine("allow = " + notAllowed.Header("Allow"));
			Print("still usable", connection.Get("/"));
		}

		// not HTTP at all: the server answers and closes the connection
		using (var connection = new HttpConnection(server.Port))
		{
			byte[] nonsense = Encoding.ASCII.GetBytes("BROKEN\r\n\r\n");
			connection.Stream.Write(nonsense, 0, nonsense.Length);
			Print("malformed", connection.Reader.ReadResponse(false));
			Console.WriteLine("closed by the server = " + (connection.Stream.Read(new byte[16], 0, 16) == 0));
		}

		// HTTP/1.0: one request per connection, and a body that ends with the connection
		using (var connection = new HttpConnection(server.Port))
		{
			byte[] old = Encoding.ASCII.GetBytes("GET /echo?text=old HTTP/1.0\r\n\r\n");
			connection.Stream.Write(old, 0, old.Length);
			Print("HTTP/1.0", connection.Reader.ReadResponse(false));
			Console.WriteLine("closed by the server = " + (connection.Reader.ReadLine() == null));
		}
	}

	private static void Large(HttpServer server)
	{
		Section("large bodies");
		using (var connection = new HttpConnection(server.Port))
		{
			const int count = 300000;
			HttpMessage download = connection.Get("/bytes?count=" + count);
			byte[] expected = Data.Pattern(count);
			bool same = download.Body.Length == expected.Length;
			for (int i = 0; same && i < expected.Length; ++i) same = download.Body[i] == expected[i];
			Print("download", download);
			Console.WriteLine("content as expected = " + same + ", checksum = " + Data.Checksum(download.Body).ToString("x8"));

			byte[] upload = Data.Pattern(250000);
			Print("upload", connection.Send("POST", "/checksum", upload, "Content-Type: application/octet-stream"));
			Console.WriteLine("checksum here = " + Data.Checksum(upload).ToString("x8"));
			Print("empty upload", connection.Send("POST", "/checksum", new byte[0]));
		}
	}

	private static void Chunked(HttpServer server)
	{
		Section("a response in chunks");
		using (var connection = new HttpConnection(server.Port))
		{
			HttpMessage response = connection.Get("/chunked?parts=4");
			Print("chunked", response);
			Console.WriteLine("transfer encoding = " + response.Header("Transfer-Encoding") + ", has length = " + response.Headers.ContainsKey("Content-Length"));
			Print("none", connection.Get("/chunked?parts=0"));
			Print("after chunks", connection.Get("/"));
		}
	}

	private static void Pieces(HttpServer server)
	{
		Section("requests that do not arrive one by one");
		using (var connection = new HttpConnection(server.Port))
		{
			// two requests in one piece
			var both = new MemoryStream();
			byte[] first = HttpConnection.Request(server.Port, "POST", "/sum", Encoding.ASCII.GetBytes("1 2 3"));
			byte[] second = HttpConnection.Request(server.Port, "GET", "/echo?text=second", null);
			both.Write(first, 0, first.Length);
			both.Write(second, 0, second.Length);
			connection.Stream.Write(both.ToArray(), 0, (int)both.Length);
			Print("first of two", connection.Reader.ReadResponse(false));
			Print("second of two", connection.Reader.ReadResponse(false));

			// one request in many pieces
			byte[] request = HttpConnection.Request(server.Port, "POST", "/upper", Encoding.ASCII.GetBytes("sent in small pieces"), "X-Padding: " + new string('p', 100));
			int pieces = 0;
			for (int offset = 0; offset < request.Length; offset += 17)
			{
				connection.Stream.Write(request, offset, Math.Min(17, request.Length - offset));
				++pieces;
			}
			Print("in " + (pieces > 5 ? "many" : "few") + " pieces", connection.Reader.ReadResponse(false));
		}
	}

	private static void RawSocket(HttpServer server)
	{
		Section("a socket");
		using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
		{
			Console.WriteLine(socket.AddressFamily + " " + socket.SocketType + " " + socket.ProtocolType + ", connected = " + socket.Connected + ", blocking = " + socket.Blocking);
			Console.WriteLine("end points before connecting: " + (socket.LocalEndPoint == null) + " " + (socket.RemoteEndPoint == null));

			socket.Connect(new IPEndPoint(IPAddress.Loopback, server.Port));
			var local = (IPEndPoint)socket.LocalEndPoint!;
			var remote = (IPEndPoint)socket.RemoteEndPoint!;
			Console.WriteLine("connected = " + socket.Connected + ", local " + local.Address + " with a port = " + (local.Port != 0 && local.Port != server.Port)
				+ ", remote " + remote.Address + " is the server = " + remote.Equals(server.EndPoint));

			socket.NoDelay = true;
			Console.WriteLine("no delay = " + socket.NoDelay + ", available = " + socket.Available + ", readable = " + socket.Poll(0, SelectMode.SelectRead) + ", writable = " + socket.Poll(0, SelectMode.SelectWrite));
			Console.WriteLine("type option = " + socket.GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Type) + ", buffers = " + (socket.ReceiveBufferSize > 0 && socket.SendBufferSize > 0));

			byte[] request = HttpConnection.Request(server.Port, "GET", "/echo?text=raw", null, "Connection: close");
			Console.WriteLine("sent all = " + (socket.Send(request) == request.Length));

			// nothing more to send: the server still answers
			socket.Shutdown(SocketShutdown.Send);

			var response = new MemoryStream();
			byte[] buffer = new byte[64];
			int received;
			bool wasReadable = socket.Poll(5000000, SelectMode.SelectRead);
			while ((received = socket.Receive(buffer, 0, buffer.Length, SocketFlags.None)) != 0) response.Write(buffer, 0, received);
			string text = Encoding.ASCII.GetString(response.ToArray());
			Console.WriteLine("became readable = " + wasReadable + ", first line = " + text.Substring(0, text.IndexOf('\r')) + ", ends with = " + Show(text.Substring(text.Length - 8)));

			socket.Close();
			try
			{
				socket.Send(request);
			}
			catch (ObjectDisposedException)
			{
				Console.WriteLine("after Close: ObjectDisposedException");
			}
		}
	}

	private static void Timeouts(HttpServer server)
	{
		Section("time limits");

		// the server waits for a request that never comes, so nothing arrives
		using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
		{
			socket.Connect(IPAddress.Loopback, server.Port);
			socket.ReceiveTimeout = 250;
			Console.WriteLine("receive timeout = " + socket.ReceiveTimeout);

			var watch = Stopwatch.StartNew();
			try
			{
				socket.Receive(new byte[16]);
				Console.WriteLine("received something");
			}
			catch (SocketException exception)
			{
				watch.Stop();
				Console.WriteLine("Receive: SocketException " + exception.SocketErrorCode + ", waited = " + (watch.ElapsedMilliseconds >= 100 && watch.ElapsedMilliseconds < 20000));
			}
		}

		using (var client = new TcpClient())
		{
			client.Connect("127.0.0.1", server.Port);
			NetworkStream stream = client.GetStream();
			Console.WriteLine("read timeout before = " + stream.ReadTimeout);
			stream.ReadTimeout = 250;
			Console.WriteLine("read timeout = " + stream.ReadTimeout + ", of the client = " + client.ReceiveTimeout);
			try
			{
				int count = stream.Read(new byte[16], 0, 16);
				Console.WriteLine("read " + count + " bytes");
			}
			catch (IOException exception)
			{
				var inner = exception.InnerException as SocketException;
				Console.WriteLine("Read: IOException with " + (inner != null ? "SocketException " + inner.SocketErrorCode : "nothing"));
			}
		}

		try
		{
			new MemoryStream().ReadTimeout = 5;
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("MemoryStream.ReadTimeout: InvalidOperationException");
		}
	}

	private static void NonBlocking()
	{
		Section("sockets that do not wait");
		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		int port = ((IPEndPoint)listener.LocalEndpoint).Port;

		listener.Server.Blocking = false;
		Console.WriteLine("blocking = " + listener.Server.Blocking + ", pending = " + listener.Pending());
		try
		{
			listener.AcceptSocket();
			Console.WriteLine("accepted");
		}
		catch (SocketException exception)
		{
			Console.WriteLine("Accept: SocketException " + exception.SocketErrorCode);
		}
		Console.WriteLine("readable = " + listener.Server.Poll(1000, SelectMode.SelectRead));

		using (var client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
		{
			client.Connect(IPAddress.Loopback, port);
			Console.WriteLine("readable after a connect = " + listener.Server.Poll(5000000, SelectMode.SelectRead) + ", pending = " + listener.Pending());

			using (Socket accepted = listener.AcceptSocket())
			{
				var buffer = new byte[16];
				accepted.Blocking = false;
				Console.WriteLine("blocking = " + accepted.Blocking);

				int count = accepted.Receive(buffer, 0, buffer.Length, SocketFlags.None, out SocketError error);
				Console.WriteLine("nothing there: " + count + " " + error + ", connected = " + accepted.Connected);
				try
				{
					accepted.Receive(buffer);
					Console.WriteLine("received");
				}
				catch (SocketException exception)
				{
					Console.WriteLine("Receive: SocketException " + exception.SocketErrorCode + ", connected = " + accepted.Connected);
				}

				client.Send(Encoding.ASCII.GetBytes("abc"));
				Console.WriteLine("readable = " + accepted.Poll(5000000, SelectMode.SelectRead) + ", available = " + accepted.Available);
				count = accepted.Receive(buffer, 0, buffer.Length, SocketFlags.None, out error);
				Console.WriteLine("now: " + count + " " + error + " '" + Encoding.ASCII.GetString(buffer, 0, count) + "'");

				accepted.Blocking = true;
				Console.WriteLine("blocking = " + accepted.Blocking);
				Console.WriteLine("readable = " + accepted.Poll(1000, SelectMode.SelectRead) + ", writable = " + accepted.Poll(0, SelectMode.SelectWrite) + ", error = " + accepted.Poll(0, SelectMode.SelectError));

				// the end of the data: readable, and nothing is read
				client.Shutdown(SocketShutdown.Send);
				Console.WriteLine("client after Shutdown: connected = " + client.Connected);
				Console.WriteLine("readable at the end = " + accepted.Poll(5000000, SelectMode.SelectRead) + ", available = " + accepted.Available);
				Console.WriteLine("read at the end = " + accepted.Receive(buffer) + ", connected = " + accepted.Connected);

				// the other direction still works
				accepted.Send(Encoding.ASCII.GetBytes("still open"));
				count = client.Receive(buffer);
				Console.WriteLine("client got '" + Encoding.ASCII.GetString(buffer, 0, count) + "'");

				try
				{
					client.Connect(IPAddress.Loopback, port);
					Console.WriteLine("connected again");
				}
				catch (InvalidOperationException)
				{
					Console.WriteLine("Connect after Shutdown: InvalidOperationException");
				}
			}
		}
		listener.Stop();
	}

	private static void Refused()
	{
		Section("nobody listens");

		// a port that was free a moment ago
		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		int port = ((IPEndPoint)listener.LocalEndpoint).Port;
		Console.WriteLine("pending = " + listener.Pending());
		listener.Stop();

		using (var client = new TcpClient())
		{
			try
			{
				client.Connect(IPAddress.Loopback, port);
				Console.WriteLine("connected");
			}
			catch (SocketException exception)
			{
				Console.WriteLine("Connect: SocketException " + exception.SocketErrorCode + ", connected = " + client.Connected);
			}

			try
			{
				client.GetStream();
			}
			catch (InvalidOperationException)
			{
				Console.WriteLine("GetStream: InvalidOperationException");
			}
		}

		// a port that is taken
		var first = new TcpListener(IPAddress.Loopback, 0);
		first.Start();
		var second = new TcpListener(IPAddress.Loopback, ((IPEndPoint)first.LocalEndpoint).Port);
		try
		{
			second.Start();
			Console.WriteLine("started twice");
		}
		catch (SocketException exception)
		{
			Console.WriteLine("second listener: SocketException " + exception.SocketErrorCode);
		}
		second.Stop();
		first.Stop();
	}

	private static void Names(HttpServer server)
	{
		Section("names");
		IPAddress[] literal = Dns.GetHostAddresses("127.0.0.1");
		Console.WriteLine("of an address: " + literal.Length + " " + literal[0]);

		bool loopback = false;
		foreach (IPAddress address in Dns.GetHostAddresses("localhost")) loopback |= IPAddress.IsLoopback(address);
		Console.WriteLine("localhost is a loopback address = " + loopback);
		Console.WriteLine("this machine has a name = " + (Dns.GetHostName().Length != 0));

		// a host as text: only the port is compared, .NET connects such a client through a dual mode socket
		// and reports the server as ::ffff:127.0.0.1
		using (var client = new TcpClient("127.0.0.1", server.Port))
		{
			Console.WriteLine("connected by text = " + client.Connected + ", to the server = " + (((IPEndPoint)client.Client.RemoteEndPoint!).Port == server.Port));
		}
	}

	private static void Concurrent(HttpServer server)
	{
		Section("many clients at once");
		const int clients = 8;
		const int requestsEach = 25;
		int correct = 0;
		int failed = 0;
		var threads = new Thread[clients];

		for (int c = 0; c < clients; ++c)
		{
			int id = c;
			threads[c] = new Thread(() =>
			{
				try
				{
					using (var connection = new HttpConnection(server.Port))
					{
						for (int i = 0; i < requestsEach; ++i)
						{
							HttpMessage sum = connection.Post("/sum", id + " " + i + " " + (id * i));
							if (sum.Status == 200 && sum.Text == "sum of 3 = " + (id + i + id * i) + "\n") Interlocked.Increment(ref correct);

							HttpMessage put = connection.Send("PUT", "/store/client" + id + "-" + (i % 5), Encoding.ASCII.GetBytes("value " + i));
							if (put.Status == (i < 5 ? 201 : 200)) Interlocked.Increment(ref correct);
						}
					}
				}
				catch (Exception)
				{
					Interlocked.Increment(ref failed);
				}
			});
		}
		foreach (Thread thread in threads) thread.Start();
		foreach (Thread thread in threads) thread.Join();

		Console.WriteLine("correct answers = " + correct + " of " + (clients * requestsEach * 2) + ", failed clients = " + failed);
		using (var connection = new HttpConnection(server.Port))
		{
			Print("entries", connection.Get("/store"));
			Print("last value", connection.Get("/store/client7-4"));
		}
	}

	private static int Main()
	{
		Addresses();

		Section("the server");
		var server = new HttpServer();
		Console.WriteLine("listening on " + server.EndPoint.Address + " (" + server.EndPoint.AddressFamily + "), has a port = " + (server.Port > 0 && server.Port <= IPEndPoint.MaxPort));

		SimpleGet(server);
		KeepAlive(server);
		Store(server);
		Errors(server);
		Large(server);
		Chunked(server);
		Pieces(server);
		RawSocket(server);
		Timeouts(server);
		NonBlocking();
		Refused();
		Names(server);
		Concurrent(server);

		Section("the end");
		using (var connection = new HttpConnection(server.Port))
		{
			Print("stats", connection.Get("/stats"));
		}
		Console.WriteLine("accept loop: " + server.Stop());
		Console.WriteLine("requests = " + server.Requests + ", connections = " + server.Connections);
		Console.WriteLine("accept after stop: InvalidOperationException = " + server.AcceptAfterStop());
		return server.Requests > 400 ? 7 : 1;
	}
}
