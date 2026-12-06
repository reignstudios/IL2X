using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

#pragma warning disable SYSLIB0014 // WebRequest is obsolete in .NET; programs that use it are what this test is for

// An HTTP server (HttpListener) and the HTTP clients (HttpClient, HttpWebRequest, and requests written by
// hand to a socket) talking to each other on the loopback address.
internal static class Program
{
	private static readonly List<string> s_serverLog = new List<string>();
	private static string s_base = "";
	private static int s_port;

	private static int Main()
	{
		try
		{
			RunAsync().GetAwaiter().GetResult();
		}
		catch (Exception e)
		{
			Console.WriteLine("FAILED: " + e);
			return 1;
		}
		return 0;
	}

	private static int FreePort()
	{
		var probe = new TcpListener(IPAddress.Loopback, 0);
		probe.Start();
		int port = ((IPEndPoint)probe.LocalEndpoint).Port;
		probe.Stop();
		return port;
	}

	private static async Task RunAsync()
	{
		s_port = FreePort();
		s_base = "http://localhost:" + s_port + "/app/";

		var listener = new HttpListener();
		listener.Prefixes.Add(s_base);
		Console.WriteLine("prefixes: " + listener.Prefixes.Count + ", listening: " + listener.IsListening);
		listener.Start();
		Console.WriteLine("listening: " + listener.IsListening);

		Task server = ServeAsync(listener);

		await HttpClientAsync();
		await WebRequestAsync();
		await RawAsync();

		listener.Stop();
		await server;
		Console.WriteLine("listening: " + listener.IsListening);
		listener.Close();

		Console.WriteLine("---- server ----");
		foreach (string line in s_serverLog) Console.WriteLine(line);

		await WaitingAsync(false);
		await WaitingAsync(true);
		HeaderValues();
	}

	// what the one who waits for a request gets when the listener is stopped, or closed for good
	private static async Task WaitingAsync(bool close)
	{
		var listener = new HttpListener();
		listener.Prefixes.Add("http://localhost:" + FreePort() + "/");
		listener.Start();
		Task<HttpListenerContext> waiting = listener.GetContextAsync();
		if (close) listener.Close();
		else listener.Stop();

		try
		{
			await waiting;
			Console.WriteLine("waiting: a request?");
		}
		catch (Exception e)
		{
			Console.WriteLine((close ? "closed" : "stopped") + " while waiting: " + e.GetType().Name);
		}

		try
		{
			listener.Stop();
			Console.WriteLine("stop: fine");
		}
		catch (Exception e)
		{
			Console.WriteLine("stop: " + e.GetType().Name);
		}
		listener.Close();
	}

	// what the value of a header may be
	private static void HeaderValues()
	{
		Console.WriteLine("---- header values ----");
		var headers = new WebHeaderCollection();
		foreach (string value in new string[] { "plain", " trimmed\t", "caf\u00E9", "tab\there", "quote\u2019s", "\u0141\u00F3d\u017A", "\u0107", "bell\u0007", "delete\u007F", "\u017F", "line\nbreak", "return\rhere", "" })
		{
			string shown = "";
			foreach (char c in value) shown += c >= ' ' && c < (char)127 ? c.ToString() : "\\u" + ((int)c).ToString("X4");
			try
			{
				headers.Set("X-Value", value);
				Console.WriteLine("'" + shown + "': taken, " + headers["X-Value"]!.Length + " characters");
			}
			catch (ArgumentException e)
			{
				Console.WriteLine("'" + shown + "': " + e.GetType().Name + " for " + e.ParamName);
			}
		}
	}

	// ---- the server ----

	private static void Log(string line)
	{
		lock (s_serverLog) s_serverLog.Add(line);
	}

	private static async Task ServeAsync(HttpListener listener)
	{
		while (true)
		{
			HttpListenerContext context;
			try
			{
				context = await listener.GetContextAsync();
			}
			catch (HttpListenerException)
			{
				Log("listener stopped");
				return;
			}
			catch (ObjectDisposedException)
			{
				Log("listener stopped");
				return;
			}

			// one request after the other: the log has the order of the requests
			await HandleAsync(context);
		}
	}

	private static async Task HandleAsync(HttpListenerContext context)
	{
		HttpListenerRequest request = context.Request;
		HttpListenerResponse response = context.Response;
		string path = request.Url!.AbsolutePath;
		Log(request.HttpMethod + " " + request.RawUrl + " path=" + path + " version=" + request.ProtocolVersion + " local=" + request.IsLocal + " body=" + request.HasEntityBody);

		try
		{
			if (path == "/app/hello")
			{
				string keys = "";
				foreach (string? key in request.QueryString.AllKeys) keys += "[" + (key ?? "null") + "=" + request.QueryString[key] + "]";

				byte[] bytes = Encoding.UTF8.GetBytes("Hello, " + request.QueryString["name"] + "! " + keys);
				response.ContentType = "text/plain; charset=utf-8";
				response.ContentLength64 = bytes.Length;

				// the answer to HEAD has the headers only (.NET refuses the bytes)
				if (request.HttpMethod != "HEAD") await response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
			}
			else if (path == "/app/chunked")
			{
				response.ContentType = "text/plain";
				foreach (string piece in new string[] { "one,", "two-two,", "three" })
				{
					byte[] bytes = Encoding.ASCII.GetBytes(piece);
					await response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
				}
			}
			else if (path == "/app/echo")
			{
				string body;
				using (var reader = new StreamReader(request.InputStream, request.ContentEncoding))
				{
					body = await reader.ReadToEndAsync();
				}
				Log("  type=" + request.ContentType + " length=" + request.ContentLength64 + " action=" + (request.Headers["SOAPACTION"] ?? "(none)"));

				byte[] bytes = Encoding.UTF8.GetBytes("echo: " + body);
				response.ContentType = "text/plain; charset=utf-8";
				response.ContentLength64 = bytes.Length;
				response.AddHeader("X-Echo-Chars", body.Length.ToString());
				response.OutputStream.Write(bytes, 0, bytes.Length);
			}
			else if (path == "/app/redirect")
			{
				response.Redirect(s_base + "hello?name=Redirected");
			}
			else if (path == "/app/headers")
			{
				response.AddHeader("X-Reply", request.Headers["X-Test"] ?? "(none)");
				response.AddHeader("X-Reply-Twice", "first");
				response.AddHeader("X-Reply-Twice", "second");
				response.StatusCode = (int)HttpStatusCode.NoContent;
			}
			else if (path == "/app/large")
			{
				byte[] bytes = new byte[300000];
				for (int i = 0; i != bytes.Length; ++i) bytes[i] = (byte)(i * 31 + 7);
				response.ContentType = "application/octet-stream";
				response.ContentLength64 = bytes.Length;
				response.OutputStream.Write(bytes, 0, bytes.Length);
			}
			else if (path == "/app/error")
			{
				byte[] bytes = Encoding.ASCII.GetBytes("boom");
				response.StatusCode = 500;
				response.StatusDescription = "Custom Failure";
				response.ContentLength64 = bytes.Length;
				response.OutputStream.Write(bytes, 0, bytes.Length);
			}
			else
			{
				byte[] bytes = Encoding.ASCII.GetBytes("nothing here");
				response.StatusCode = (int)HttpStatusCode.NotFound;
				response.ContentLength64 = bytes.Length;
				response.OutputStream.Write(bytes, 0, bytes.Length);
			}
		}
		finally
		{
			response.Close();
		}
	}

	// ---- HttpClient ----

	private static async Task HttpClientAsync()
	{
		Console.WriteLine("---- HttpClient ----");
		using (var client = new HttpClient())
		{
			Console.WriteLine("string: " + await client.GetStringAsync(s_base + "hello?name=World&x=a+b%21%C3%A4&flag&empty="));

			using (HttpResponseMessage response = await client.GetAsync(s_base + "chunked"))
			{
				Console.WriteLine("chunked: " + (int)response.StatusCode + " " + response.ReasonPhrase + " success=" + response.IsSuccessStatusCode
					+ " type=" + response.Content.Headers.ContentType + " body=" + await response.Content.ReadAsStringAsync());
			}

			using (var content = new StringContent("{\"text\":\"p\u00E4yload \u2713\"}", Encoding.UTF8, "application/json"))
			using (HttpResponseMessage response = await client.PostAsync(s_base + "echo", content))
			{
				Console.WriteLine("post: " + (int)response.StatusCode + " chars=" + string.Join("|", response.Headers.GetValues("X-Echo-Chars"))
					+ " type=" + response.Content.Headers.ContentType + " length=" + response.Content.Headers.ContentLength
					+ " body=" + await response.Content.ReadAsStringAsync());
			}

			using (HttpResponseMessage response = await client.GetAsync(s_base + "missing"))
			{
				Console.WriteLine("missing: " + (int)response.StatusCode + " " + response.StatusCode + " success=" + response.IsSuccessStatusCode
					+ " body=" + await response.Content.ReadAsStringAsync());
				try
				{
					response.EnsureSuccessStatusCode();
				}
				catch (HttpRequestException e)
				{
					Console.WriteLine("  " + e.Message + " status=" + (int)e.StatusCode.GetValueOrDefault());
				}
			}

			Console.WriteLine("redirect: " + await client.GetStringAsync(s_base + "redirect"));

			using (var request = new HttpRequestMessage(HttpMethod.Get, s_base + "headers"))
			{
				request.Headers.Add("X-Test", "from the client");
				using (HttpResponseMessage response = await client.SendAsync(request))
				{
					IEnumerable<string>? none;
					Console.WriteLine("headers: " + (int)response.StatusCode + " reply=" + string.Join("|", response.Headers.GetValues("X-Reply"))
						+ " twice=" + string.Join("|", response.Headers.GetValues("X-Reply-Twice"))
						+ " other=" + response.Headers.TryGetValues("X-Other", out none)
						+ " body=" + (await response.Content.ReadAsByteArrayAsync()).Length);
				}
			}

			byte[] large = await client.GetByteArrayAsync(s_base + "large");
			int sum = 0;
			for (int i = 0; i != large.Length; ++i) sum = unchecked(sum * 31 + large[i]);
			Console.WriteLine("large: " + large.Length + " bytes, sum " + sum);

			using (HttpResponseMessage response = await client.GetAsync(s_base + "error"))
			{
				Console.WriteLine("error: " + (int)response.StatusCode + " " + response.ReasonPhrase + " body=" + await response.Content.ReadAsStringAsync());
			}

			using (Stream stream = await client.GetStreamAsync(s_base + "chunked"))
			using (var reader = new StreamReader(stream))
			{
				Console.WriteLine("stream: " + await reader.ReadToEndAsync());
			}

			try
			{
				await client.GetAsync("http://127.0.0.1:" + FreePort() + "/");
				Console.WriteLine("refused: no exception");
			}
			catch (HttpRequestException e)
			{
				Console.WriteLine("refused: HttpRequestException, inner " + (e.InnerException is SocketException ? "SocketException" : "other"));
			}
		}
	}

	// ---- WebRequest ----

	private static async Task WebRequestAsync()
	{
		Console.WriteLine("---- WebRequest ----");

		var get = (HttpWebRequest)WebRequest.Create(s_base + "hello?name=Web");
		using (var response = (HttpWebResponse)get.GetResponse())
		using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
		{
			Console.WriteLine("get: " + (int)response.StatusCode + " " + response.StatusDescription + " length=" + response.ContentLength
				+ " type=" + response.ContentType + " body=" + reader.ReadToEnd());
		}

		byte[] body = Encoding.UTF8.GetBytes("<?xml version=\"1.0\"?><m:Action xmlns:m=\"urn:test\">42</m:Action>");
		HttpWebRequest post = WebRequest.CreateHttp(new Uri(s_base + "echo"));
		post.Method = "POST";
		post.KeepAlive = false;
		post.ContentType = "text/xml; charset=\"utf-8\"";
		post.Headers.Add("SOAPACTION", "\"urn:test#Action\"");
		post.ContentLength = body.Length;
		using (Stream stream = await post.GetRequestStreamAsync())
		{
			stream.Write(body, 0, body.Length);
		}
		using (WebResponse response = await post.GetResponseAsync())
		using (var reader = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
		{
			var http = (HttpWebResponse)response;
			Console.WriteLine("post: " + (int)http.StatusCode + " length=" + response.ContentLength + " chars=" + http.GetResponseHeader("X-Echo-Chars")
				+ " body=" + reader.ReadToEnd());
		}

		try
		{
			WebRequest.Create(s_base + "missing").GetResponse();
			Console.WriteLine("missing: no exception");
		}
		catch (WebException e)
		{
			var response = (HttpWebResponse)e.Response!;
			using (var reader = new StreamReader(response.GetResponseStream()))
			{
				Console.WriteLine("missing: " + e.Status + ", " + e.Message + " body=" + reader.ReadToEnd());
			}
			response.Close();
		}

		try
		{
			await WebRequest.Create("http://127.0.0.1:" + FreePort() + "/").GetResponseAsync();
			Console.WriteLine("refused: no exception");
		}
		catch (WebException e)
		{
			// the status differs between versions of .NET (ConnectFailure, UnknownError)
			Console.WriteLine("refused: WebException, response " + (e.Response == null ? "null" : "set"));
		}
	}

	// ---- requests written by hand ----

	private static async Task RawAsync()
	{
		Console.WriteLine("---- raw ----");

		// two requests on one connection
		using (var client = new TcpClient())
		{
			await client.ConnectAsync(IPAddress.Loopback, s_port);
			NetworkStream stream = client.GetStream();

			await SendAsync(stream, "GET /app/hello?name=Raw HTTP/1.1\r\nHost: localhost:" + s_port + "\r\n\r\n");
			string head = await ReadHeadAsync(stream);
			int length = int.Parse(Header(head, "Content-Length")!);
			Console.WriteLine("first: " + FirstLine(head) + " length=" + length + " body=" + await ReadBodyAsync(stream, length));

			await SendAsync(stream, "GET /app/chunked HTTP/1.1\r\nHost: localhost:" + s_port + "\r\n\r\n");
			head = await ReadHeadAsync(stream);
			Console.WriteLine("second: " + FirstLine(head) + " encoding=" + Header(head, "Transfer-Encoding") + " length=" + (Header(head, "Content-Length") ?? "(none)"));
			Console.WriteLine("  " + Visible(await ReadUntilAsync(stream, "0\r\n\r\n")));

			await SendAsync(stream, "HEAD /app/hello?name=Head HTTP/1.1\r\nHost: localhost:" + s_port + "\r\nConnection: close\r\n\r\n");
			head = await ReadHeadAsync(stream);
			Console.WriteLine("third: " + FirstLine(head) + " length=" + Header(head, "Content-Length") + " rest=" + (await ReadToEndAsync(stream)).Length);
		}

		// a client of HTTP/1.0 gets the body up to the end of the connection
		using (var client = new TcpClient())
		{
			await client.ConnectAsync(IPAddress.Loopback, s_port);
			NetworkStream stream = client.GetStream();
			await SendAsync(stream, "GET /app/chunked HTTP/1.0\r\nHost: localhost:" + s_port + "\r\n\r\n");
			string head = await ReadHeadAsync(stream);
			Console.WriteLine("old: " + FirstLine(head) + " encoding=" + (Header(head, "Transfer-Encoding") ?? "(none)") + " body=" + await ReadToEndAsync(stream));
		}

		// a body in chunks, sent in pieces
		using (var client = new TcpClient())
		{
			await client.ConnectAsync(IPAddress.Loopback, s_port);
			NetworkStream stream = client.GetStream();
			await SendAsync(stream, "POST /app/echo HTTP/1.1\r\nHost: localhost:" + s_port + "\r\nContent-Type: text/plain\r\nTransfer-Encoding: chunked\r\n\r\n5\r\nHello\r\n");
			await Task.Delay(50);
			await SendAsync(stream, "8\r\n, world!\r\n0\r\n\r\n");
			string head = await ReadHeadAsync(stream);
			int length = int.Parse(Header(head, "Content-Length")!);
			Console.WriteLine("chunks: " + FirstLine(head) + " body=" + await ReadBodyAsync(stream, length));
		}

		// not HTTP
		using (var client = new TcpClient())
		{
			await client.ConnectAsync(IPAddress.Loopback, s_port);
			NetworkStream stream = client.GetStream();
			await SendAsync(stream, "HELLO\r\n\r\n");
			string head = await ReadHeadAsync(stream);
			Console.WriteLine("garbage: " + FirstLine(head));
		}
	}

	private static Task SendAsync(NetworkStream stream, string text)
	{
		byte[] bytes = Encoding.ASCII.GetBytes(text);
		return stream.WriteAsync(bytes, 0, bytes.Length);
	}

	private static async Task<string> ReadUntilAsync(NetworkStream stream, string end)
	{
		var text = new StringBuilder();
		byte[] one = new byte[1];
		while (!EndsWith(text, end))
		{
			if (await stream.ReadAsync(one, 0, 1) == 0) break;
			text.Append((char)one[0]);
		}
		return text.ToString();
	}

	private static bool EndsWith(StringBuilder text, string end)
	{
		if (text.Length < end.Length) return false;
		for (int i = 0; i != end.Length; ++i)
		{
			if (text[text.Length - end.Length + i] != end[i]) return false;
		}
		return true;
	}

	private static Task<string> ReadHeadAsync(NetworkStream stream) => ReadUntilAsync(stream, "\r\n\r\n");

	private static async Task<string> ReadBodyAsync(NetworkStream stream, int length)
	{
		byte[] bytes = new byte[length];
		int read = 0;
		while (read < length)
		{
			int count = await stream.ReadAsync(bytes, read, length - read);
			if (count == 0) break;
			read += count;
		}
		return Encoding.UTF8.GetString(bytes, 0, read);
	}

	private static async Task<string> ReadToEndAsync(NetworkStream stream)
	{
		var all = new MemoryStream();
		byte[] bytes = new byte[256];
		while (true)
		{
			int count = await stream.ReadAsync(bytes, 0, bytes.Length);
			if (count == 0) break;
			all.Write(bytes, 0, count);
		}
		return Encoding.UTF8.GetString(all.ToArray());
	}

	private static string FirstLine(string head)
	{
		int end = head.IndexOf("\r\n");
		return end < 0 ? head : head.Substring(0, end);
	}

	private static string? Header(string head, string name)
	{
		foreach (string line in head.Split('\n'))
		{
			if (line.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase)) return line.Substring(name.Length + 1).Trim();
		}
		return null;
	}

	private static string Visible(string text) => text.Replace("\r", "\\r").Replace("\n", "\\n");
}
