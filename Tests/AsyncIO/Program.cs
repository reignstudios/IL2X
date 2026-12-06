using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// Asynchronous input and output: Memory<T>, the async methods of streams, readers and writers, and sockets
// whose operations wait without a thread (AcceptAsync, ConnectAsync, SendAsync, ReceiveAsync, NetworkStream,
// TcpListener, TcpClient), up to a small HTTP server in which no thread ever waits for a connection.
//
// Everything stays on this machine (127.0.0.1) and uses ports the system picks. Nothing that differs from
// run to run is printed. ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal static class Program
{
	private static void Section(string name)
	{
		Console.WriteLine();
		Console.WriteLine("-- " + name + " --");
	}

	private static string Describe(Exception exception)
	{
		string text = exception.GetType().Name;
		if (exception is SocketException socketException) text += " " + socketException.SocketErrorCode;
		if (exception.InnerException is SocketException inner) text += " with SocketException " + inner.SocketErrorCode;
		return text;
	}

	// ---- memory ----

	private static void MemoryBasics()
	{
		Section("memory");

		byte[] array = { 1, 2, 3, 4, 5, 6, 7, 8 };
		Memory<byte> memory = array;
		Memory<byte> middle = memory.Slice(2, 4);
		middle.Span[0] = 30;
		Console.WriteLine("slice: " + middle.Length + " " + array[2] + " " + middle.Span[3] + ", rest " + memory.Slice(6).Length + ", empty " + Memory<byte>.Empty.IsEmpty + " " + default(Memory<byte>).Span.Length);

		ReadOnlyMemory<byte> readOnly = middle;
		Console.WriteLine("read only: " + readOnly.Length + " " + readOnly.Span[1] + ", array " + string.Join(" ", readOnly.Slice(1).ToArray()));

		var target = new byte[6];
		middle.CopyTo(target.AsMemory(1));
		Console.WriteLine("copied: " + string.Join(" ", target) + ", too small " + middle.TryCopyTo(new byte[2]));
		Console.WriteLine("equal: " + middle.Equals(array.AsMemory(2, 4)) + " " + middle.Equals(array.AsMemory(2, 3)));

		var segment = new ArraySegment<byte>(array, 1, 3);
		int sum = 0;
		foreach (byte value in segment) sum += value;
		Console.WriteLine("segment: " + segment.Offset + " " + segment.Count + " " + segment[2] + ", sum " + sum + ", slice " + segment.Slice(1).Count + ", array " + string.Join(" ", segment.ToArray()));

		Memory<byte> fromSegment = segment;
		bool found = MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)fromSegment.Slice(1), out ArraySegment<byte> back);
		Console.WriteLine("back to the array: " + found + " " + ReferenceEquals(back.Array, array) + " " + back.Offset + " " + back.Count);

		char[] letters = "hello world".ToCharArray();
		Console.WriteLine("chars: " + new string(letters.AsMemory(6).Span) + " " + new string(new ReadOnlyMemory<char>(letters, 0, 5).Span));
	}

	// ---- streams ----

	private static async Task Streams()
	{
		Section("streams");

		var stream = new MemoryStream();
		byte[] data = new byte[1000];
		for (int i = 0; i < data.Length; ++i) data[i] = (byte)(i * 7);

		await stream.WriteAsync(data, 0, 600);
		await stream.WriteAsync(new ReadOnlyMemory<byte>(data, 600, 400));
		await stream.FlushAsync();
		Console.WriteLine("written: " + stream.Length);

		stream.Position = 0;
		byte[] buffer = new byte[300];
		int total = 0;
		int checksum = 0;
		int read;
		while ((read = await stream.ReadAsync(buffer, 0, buffer.Length)) != 0)
		{
			for (int i = 0; i < read; ++i) checksum += buffer[i];
			total += read;
		}
		Console.WriteLine("read: " + total + ", checksum " + checksum + ", at the end " + await stream.ReadAsync(buffer.AsMemory()));

		stream.Position = 0;
		var copy = new MemoryStream();
		await stream.CopyToAsync(copy);
		Console.WriteLine("copied: " + copy.Length + ", the same = " + new ReadOnlySpan<byte>(copy.ToArray()).SequenceEqual(data));

		stream.Position = 990;
		await stream.ReadExactlyAsync(buffer, 0, 10);
		Console.WriteLine("exactly: " + buffer[9]);
		stream.Position = 995;
		try
		{
			await stream.ReadExactlyAsync(buffer.AsMemory(0, 10));
		}
		catch (EndOfStreamException)
		{
			Console.WriteLine("exactly, past the end: EndOfStreamException");
		}

		// a stream without asynchronous operations of its own completes them at once
		Task<int> readTask = new MemoryStream(data).ReadAsync(buffer, 0, 10);
		Console.WriteLine("completed at once: " + readTask.IsCompleted + " " + readTask.Result);

		var canceled = new CancellationToken(true);
		Task<int> canceledRead = stream.ReadAsync(buffer, 0, 10, canceled);
		Task canceledWrite = stream.WriteAsync(buffer, 0, 10, canceled);
		Console.WriteLine("with a cancelled token: " + canceledRead.Status + " " + canceledWrite.Status);

		try
		{
			await stream.ReadAsync(buffer, 5, 1000);
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine("bad arguments: " + exception.GetType().Name);
		}

		var closed = new MemoryStream();
		await using (closed)
		{
			await closed.WriteAsync(data, 0, 10);
		}
		Console.WriteLine("await using: can write = " + closed.CanWrite);
		try
		{
			await closed.WriteAsync(data, 0, 10);
		}
		catch (ObjectDisposedException)
		{
			Console.WriteLine("closed: ObjectDisposedException");
		}
	}

	// ---- readers and writers ----

	private static async Task Text()
	{
		Section("readers and writers");

		var stream = new MemoryStream();
		var writer = new StreamWriter(stream, new UTF8Encoding(false), 128, true);
		// the same line ends everywhere (Environment.NewLine is not the same on every platform and runtime)
		writer.NewLine = "\r\n";
		await writer.WriteLineAsync("first line");
		Console.WriteLine("in the buffer of the writer: " + (stream.Length == 0));
		await writer.WriteAsync("second");
		await writer.WriteAsync(' ');
		await writer.WriteAsync(new[] { 'l', 'i', 'n', 'e', '!' }, 0, 4);
		await writer.WriteLineAsync();
		await writer.WriteLineAsync("größer als 128 Zeichen: " + new string('ä', 200) + " €");
		await writer.WriteAsync("with \r in it\rand the end without a line break".AsMemory());
		await writer.FlushAsync();
		await writer.DisposeAsync();
		Console.WriteLine("bytes: " + stream.Length + ", the stream is still open = " + stream.CanRead);

		stream.Position = 0;
		var reader = new StreamReader(stream, Encoding.UTF8, true, 128, true);
		var lines = new List<string>();
		string? line;
		while ((line = await reader.ReadLineAsync()) != null) lines.Add(line);
		Console.WriteLine("lines: " + lines.Count);
		foreach (string text in lines) Console.WriteLine("  " + (text.Length > 40 ? text.Substring(0, 30) + "... (" + text.Length + ")" : text));
		Console.WriteLine("after the end: " + (await reader.ReadLineAsync() == null) + " '" + await reader.ReadToEndAsync() + "'");

		stream.Position = 0;
		reader = new StreamReader(stream, Encoding.UTF8, true, 128, true);
		string all = await reader.ReadToEndAsync();
		Console.WriteLine("all: " + all.Length + " " + all.EndsWith("line break"));

		stream.Position = 0;
		reader = new StreamReader(stream, Encoding.UTF8, true, 128, true);
		char[] chars = new char[300];
		int some = await reader.ReadAsync(chars, 0, 5);
		int block = await reader.ReadBlockAsync(chars, 5, 250);
		Console.WriteLine("chars: " + some + " " + block + " " + new string(chars, 0, 10));

		// the ends of lines at every place of the buffer of the reader
		int matches = 0;
		for (int length = 120; length < 136; ++length)
		{
			var bytes = Encoding.UTF8.GetBytes(new string('x', length) + "\r\n" + "second\n" + "third\r" + "fourth");
			var lineReader = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, false, 128);
			string? a = await lineReader.ReadLineAsync();
			string? b = await lineReader.ReadLineAsync();
			string? c = await lineReader.ReadLineAsync();
			string? d = await lineReader.ReadLineAsync();
			string? e = await lineReader.ReadLineAsync();
			if (a!.Length == length && b == "second" && c == "third" && d == "fourth" && e == null) ++matches;
		}
		Console.WriteLine("line ends: " + matches + " of 16");

		// readers and writers of strings: what they do is done when the call returns
		var stringReader = new StringReader("one\ntwo\nthree");
		Task<string?> firstLine = stringReader.ReadLineAsync();
		Console.WriteLine("StringReader: " + firstLine.IsCompleted + " " + await firstLine + " " + (await stringReader.ReadToEndAsync()).Replace('\n', '|'));

		var stringWriter = new StringWriter();
		await stringWriter.WriteAsync("a");
		await stringWriter.WriteLineAsync("b");
		await stringWriter.WriteAsync('c');
		await stringWriter.FlushAsync();
		Console.WriteLine("StringWriter: " + stringWriter.ToString().Replace("\r", "").Replace('\n', '|'));

		// the console
		await Console.Out.WriteLineAsync("Console.Out.WriteLineAsync");
		await Console.Out.FlushAsync();
	}

	// ---- sockets ----

	private static Socket Listen(out IPEndPoint endPoint)
	{
		var listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
		listener.Bind(new IPEndPoint(IPAddress.Loopback, 0));
		listener.Listen(512);
		endPoint = (IPEndPoint)listener.LocalEndPoint!;
		return listener;
	}

	private static async Task<int> ReceiveAllAsync(Socket socket, byte[] buffer, int count)
	{
		int total = 0;
		while (total < count)
		{
			int received = await socket.ReceiveAsync(buffer.AsMemory(total, count - total));
			if (received == 0) break;
			total += received;
		}
		return total;
	}

	private static async Task Sockets()
	{
		Section("sockets");

		Socket listener = Listen(out IPEndPoint endPoint);

		// nobody has connected yet: the task waits, and no thread does
		Task<Socket> accepting = listener.AcceptAsync();
		await Task.Delay(30);
		Console.WriteLine("AcceptAsync waits: " + !accepting.IsCompleted);

		var client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
		await client.ConnectAsync(endPoint);
		Socket server = await accepting;
		Console.WriteLine("connected: " + client.Connected + " " + server.Connected + ", the same ports = "
			+ (((IPEndPoint)server.RemoteEndPoint!).Port == ((IPEndPoint)client.LocalEndPoint!).Port) + " " + (((IPEndPoint)client.RemoteEndPoint!).Port == endPoint.Port));

		// data that is not there yet
		byte[] buffer = new byte[100];
		ValueTask<int> receiving = server.ReceiveAsync(buffer.AsMemory());
		await Task.Delay(30);
		Console.WriteLine("ReceiveAsync waits: " + !receiving.IsCompleted);
		int sent = await client.SendAsync(Encoding.ASCII.GetBytes("hello").AsMemory());
		int received = await receiving;
		Console.WriteLine("sent " + sent + ", received " + received + ": " + Encoding.ASCII.GetString(buffer, 0, received));

		// data that is there already, and the methods with array segments
		await server.SendAsync(new ArraySegment<byte>(Encoding.ASCII.GetBytes("--answer--"), 2, 6));
		await Task.Delay(30);
		Task<int> ready = client.ReceiveAsync(new ArraySegment<byte>(buffer, 10, 50));
		received = await ready;
		Console.WriteLine("with segments: " + Encoding.ASCII.GetString(buffer, 10, received));

		// several receives that wait are served in their order
		byte[] one = new byte[1];
		byte[] two = new byte[1];
		byte[] three = new byte[1];
		Task<int> first = server.ReceiveAsync(one.AsMemory()).AsTask();
		Task<int> second = server.ReceiveAsync(two.AsMemory()).AsTask();
		Task<int> third = server.ReceiveAsync(three.AsMemory()).AsTask();
		await client.SendAsync(new byte[] { 65, 66, 67 }.AsMemory());
		await Task.WhenAll(first, second, third);
		Console.WriteLine("in order: " + (char)one[0] + (char)two[0] + (char)three[0]);

		// more than the system buffers: where the system does not take it all at once, the send waits for
		// the other side to receive
		byte[] large = new byte[8 * 1024 * 1024];
		for (int i = 0; i < large.Length; ++i) large[i] = (byte)(i * 31 + (i >> 8));
		Task<int> sending = client.SendAsync(large.AsMemory()).AsTask();
		await Task.Delay(50);
		byte[] incoming = new byte[large.Length];
		int total = await ReceiveAllAsync(server, incoming, incoming.Length);
		Console.WriteLine("large: sent " + await sending + ", received " + total + ", the same = " + new ReadOnlySpan<byte>(incoming).SequenceEqual(large));

		// a receive that is given up; the connection is as it was
		var source = new CancellationTokenSource();
		ValueTask<int> abandoned = server.ReceiveAsync(buffer.AsMemory(), source.Token);
		source.Cancel();
		try
		{
			await abandoned;
		}
		catch (OperationCanceledException exception)
		{
			Console.WriteLine("cancelled: OperationCanceledException = " + (exception is OperationCanceledException) + ", its token = " + (exception.CancellationToken == source.Token));
		}
		try
		{
			await server.ReceiveAsync(buffer.AsMemory(), new CancellationToken(true));
		}
		catch (OperationCanceledException)
		{
			Console.WriteLine("with a cancelled token: cancelled");
		}
		await client.SendAsync(new byte[] { 1, 2, 3 }.AsMemory());
		Console.WriteLine("after that: " + await server.ReceiveAsync(buffer.AsMemory()));

		// the calls that wait, on sockets that have had asynchronous operations
		client.Send(Encoding.ASCII.GetBytes("sync"));
		received = server.Receive(buffer);
		Console.WriteLine("Send and Receive: " + Encoding.ASCII.GetString(buffer, 0, received) + ", blocking = " + client.Blocking + " " + server.Blocking);
		server.ReceiveTimeout = 50;
		try
		{
			server.Receive(buffer);
		}
		catch (SocketException exception)
		{
			Console.WriteLine("Receive with a time limit: " + exception.SocketErrorCode);
		}
		server.ReceiveTimeout = 0;
		var later = new Thread(() =>
		{
			Thread.Sleep(30);
			client.Send(new byte[] { 9 });
		});
		later.Start();
		Console.WriteLine("Receive that waits: " + server.Receive(buffer) + " " + buffer[0]);
		later.Join();

		var syncClient = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
		syncClient.Connect(endPoint);
		Socket syncServer = listener.Accept();
		syncClient.Send(new byte[] { 7 });
		Console.WriteLine("Accept: " + syncServer.Receive(buffer) + " " + buffer[0] + ", blocking = " + syncServer.Blocking);
		syncClient.Close();
		Console.WriteLine("the other side closed: " + syncServer.Receive(buffer));
		syncServer.Close();

		// the end of a connection
		client.Shutdown(SocketShutdown.Send);
		Console.WriteLine("after Shutdown: " + await server.ReceiveAsync(buffer.AsMemory()));
		Task<int> pending = server.ReceiveAsync(buffer.AsMemory()).AsTask();
		Console.WriteLine("at the end again: " + await pending);

		// closing a socket ends what waits for it
		var other = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
		accepting = listener.AcceptAsync();
		await other.ConnectAsync(endPoint.Address, endPoint.Port);
		Socket otherServer = await accepting;
		Task<int> waiting = otherServer.ReceiveAsync(buffer.AsMemory()).AsTask();
		await Task.Delay(20);
		otherServer.Close();
		try
		{
			await waiting;
		}
		catch (Exception exception)
		{
			Console.WriteLine("closed while receiving: " + Describe(exception));
		}
		try
		{
			await otherServer.ReceiveAsync(buffer.AsMemory());
		}
		catch (Exception exception)
		{
			Console.WriteLine("receiving when closed: " + Describe(exception));
		}
		// the end of the data, or that the connection was broken off: .NET on Windows does that to a
		// connection it was still receiving from
		bool ended;
		try
		{
			ended = await other.ReceiveAsync(buffer.AsMemory()) == 0;
		}
		catch (SocketException exception)
		{
			ended = exception.SocketErrorCode == SocketError.ConnectionReset;
		}
		Console.WriteLine("the other side sees the end: " + ended);
		other.Close();

		accepting = listener.AcceptAsync();
		await Task.Delay(20);
		listener.Close();
		try
		{
			await accepting;
		}
		catch (Exception exception)
		{
			Console.WriteLine("closed while accepting: " + Describe(exception));
		}

		// nobody listens
		var refused = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
		try
		{
			await refused.ConnectAsync(endPoint);
		}
		catch (SocketException exception)
		{
			Console.WriteLine("nobody listens: " + exception.SocketErrorCode + ", connected = " + refused.Connected);
		}
		refused.Close();

		try
		{
			await new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp).AcceptAsync();
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("AcceptAsync without Bind: InvalidOperationException");
		}

		client.Close();
		server.Close();

		IPAddress[] addresses = await Dns.GetHostAddressesAsync("localhost");
		bool loopback = false;
		foreach (IPAddress address in addresses) loopback |= IPAddress.IsLoopback(address);
		Console.WriteLine("Dns.GetHostAddressesAsync: " + loopback);
	}

	// ---- connections as streams ----

	/// <summary>Answers every line with its number and the line in upper case, until the client says "bye".</summary>
	private static async Task ServeLinesAsync(TcpClient client)
	{
		using (client)
		{
			NetworkStream stream = client.GetStream();
			var reader = new StreamReader(stream, Encoding.UTF8, false, 256, true);
			var writer = new StreamWriter(stream, new UTF8Encoding(false), 256, true);
			int number = 0;
			string? line;
			while ((line = await reader.ReadLineAsync()) != null)
			{
				if (line == "bye")
				{
					await writer.WriteLineAsync("bye after " + number);
					await writer.FlushAsync();
					break;
				}
				await writer.WriteLineAsync(++number + ": " + line.ToUpperInvariant());
				await writer.FlushAsync();
			}
		}
	}

	private static async Task<string> TalkAsync(IPEndPoint endPoint, int id, int lines)
	{
		using (var client = new TcpClient())
		{
			await client.ConnectAsync(endPoint.Address, endPoint.Port);
			NetworkStream stream = client.GetStream();
			var reader = new StreamReader(stream, Encoding.UTF8, false, 256, true);
			var writer = new StreamWriter(stream, new UTF8Encoding(false), 256, true) { AutoFlush = true };

			string? last = null;
			for (int i = 0; i < lines; ++i)
			{
				await writer.WriteLineAsync("client " + id + " line " + i);
				last = await reader.ReadLineAsync();
				if (id % 5 == 0) await Task.Yield();
			}
			await writer.WriteLineAsync("bye");
			string? bye = await reader.ReadLineAsync();
			string? end = await reader.ReadLineAsync();
			return last + " / " + bye + " / " + (end == null ? "closed" : "open");
		}
	}

	private static async Task Connections()
	{
		Section("connections as streams");

		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start();
		var endPoint = (IPEndPoint)listener.LocalEndpoint;

		// a server that takes connections until it is stopped
		var serving = new List<Task>();
		int accepted = 0;
		var stop = new CancellationTokenSource();
		async Task AcceptLoop()
		{
			try
			{
				while (true)
				{
					TcpClient client = await listener.AcceptTcpClientAsync(stop.Token);
					++accepted;
					lock (serving) serving.Add(ServeLinesAsync(client));
				}
			}
			catch (OperationCanceledException)
			{
			}
		}
		Task acceptLoop = AcceptLoop();

		Console.WriteLine(await TalkAsync(endPoint, 1, 3));

		// many clients at the same time
		var clients = new Task<string>[100];
		for (int i = 0; i < clients.Length; ++i) clients[i] = TalkAsync(endPoint, i, 20);
		string[] results = await Task.WhenAll(clients);
		int right = 0;
		for (int i = 0; i < results.Length; ++i)
		{
			if (results[i] == "20: CLIENT " + i + " LINE 19 / bye after 20 / closed") ++right;
		}
		Console.WriteLine("100 clients with 20 lines each: " + right + " right");

		// reading and writing bytes, and what is read when the other side goes away
		using (var client = new TcpClient())
		{
			await client.ConnectAsync(endPoint);
			NetworkStream stream = client.GetStream();
			byte[] request = Encoding.ASCII.GetBytes("bytes\nbye\n");
			await stream.WriteAsync(request, 0, 6);
			await stream.WriteAsync(new ReadOnlyMemory<byte>(request, 6, 4));
			await stream.FlushAsync();

			var answer = new MemoryStream();
			await stream.CopyToAsync(answer);
			Console.WriteLine("bytes: " + Encoding.ASCII.GetString(answer.ToArray()).Replace("\r", "").Replace('\n', '|') + ", then " + await stream.ReadAsync(new byte[10], 0, 10));
		}

		// a read that is given up
		using (var client = new TcpClient())
		{
			await client.ConnectAsync(IPAddress.Loopback.ToString(), endPoint.Port);
			NetworkStream stream = client.GetStream();
			var source = new CancellationTokenSource();
			Task<int> reading = stream.ReadAsync(new byte[10], 0, 10, source.Token);
			await Task.Delay(20);
			Console.WriteLine("a read that waits: " + !reading.IsCompleted);
			source.Cancel();
			try
			{
				await reading;
			}
			catch (OperationCanceledException)
			{
				// (the task of .NET has failed with the exception instead of being cancelled)
				Console.WriteLine("given up: completed = " + reading.IsCompleted);
			}

			// with a time limit
			var limit = new CancellationTokenSource(30);
			try
			{
				int read = await stream.ReadAsync(new byte[10].AsMemory(), limit.Token);
				Console.WriteLine("not cancelled: " + read);
			}
			catch (OperationCanceledException)
			{
				Console.WriteLine("time limit: cancelled");
			}
		}

		stop.Cancel();
		await acceptLoop;
		Task[] all;
		lock (serving) all = serving.ToArray();
		await Task.WhenAll(all);
		Console.WriteLine("connections: " + accepted + ", all served = " + (all.Length == accepted));

		try
		{
			await listener.AcceptTcpClientAsync(new CancellationToken(true));
		}
		catch (OperationCanceledException)
		{
			Console.WriteLine("accepting with a cancelled token: cancelled");
		}
		listener.Stop();
		try
		{
			await listener.AcceptTcpClientAsync();
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("accepting when stopped: InvalidOperationException");
		}

		using (var client = new TcpClient())
		{
			try
			{
				await client.ConnectAsync(endPoint);
			}
			catch (SocketException exception)
			{
				Console.WriteLine("connecting when stopped: " + exception.SocketErrorCode);
			}
		}
	}

	// ---- an HTTP server ----

	private static async Task<string?> ReadHeadAsync(NetworkStream stream, byte[] buffer)
	{
		// up to the empty line; the requests and answers here have their bodies in the same read or the next ones
		int length = 0;
		while (true)
		{
			int read = await stream.ReadAsync(buffer, length, buffer.Length - length);
			if (read == 0) return null;
			length += read;
			for (int i = 3; i < length; ++i)
			{
				if (buffer[i] == '\n' && buffer[i - 1] == '\r' && buffer[i - 2] == '\n' && buffer[i - 3] == '\r')
				{
					return Encoding.ASCII.GetString(buffer, 0, length);
				}
			}
		}
	}

	private static async Task ServeHttpAsync(TcpClient client, int[] counters)
	{
		using (client)
		{
			NetworkStream stream = client.GetStream();
			byte[] buffer = new byte[4096];
			while (true)
			{
				string? request = await ReadHeadAsync(stream, buffer);
				if (request == null) break;

				string path = request.Split(' ')[1];
				string body;
				string status = "200 OK";
				if (path == "/count") body = "count " + Interlocked.Increment(ref counters[0]);
				else if (path.StartsWith("/square/")) body = (int.Parse(path.Substring(8)) * int.Parse(path.Substring(8))).ToString();
				else if (path == "/slow")
				{
					await Task.Delay(40);
					body = "slow";
				}
				else
				{
					status = "404 Not Found";
					body = "nothing at " + path;
				}

				bool close = request.Contains("Connection: close");
				byte[] answer = Encoding.ASCII.GetBytes("HTTP/1.1 " + status + "\r\nContent-Type: text/plain\r\nContent-Length: " + body.Length
					+ "\r\nConnection: " + (close ? "close" : "keep-alive") + "\r\n\r\n" + body);
				await stream.WriteAsync(answer, 0, answer.Length);
				if (close) break;
			}
		}
	}

	private static async Task<string> GetAsync(NetworkStream stream, string path, bool close)
	{
		byte[] request = Encoding.ASCII.GetBytes("GET " + path + " HTTP/1.1\r\nHost: localhost\r\n" + (close ? "Connection: close\r\n" : "") + "\r\n");
		await stream.WriteAsync(request, 0, request.Length);

		byte[] buffer = new byte[4096];
		string? head = await ReadHeadAsync(stream, buffer);
		if (head == null) return "no answer";

		int headEnd = head.IndexOf("\r\n\r\n") + 4;
		int lengthAt = head.IndexOf("Content-Length: ") + 16;
		int length = int.Parse(head.Substring(lengthAt, head.IndexOf('\r', lengthAt) - lengthAt));
		string body = head.Substring(headEnd);
		while (body.Length < length)
		{
			int read = await stream.ReadAsync(buffer, 0, buffer.Length);
			if (read == 0) break;
			body += Encoding.ASCII.GetString(buffer, 0, read);
		}
		return head.Substring(9, head.IndexOf('\r') - 9) + ": " + body;
	}

	private static async Task Http()
	{
		Section("an HTTP server");

		var listener = new TcpListener(IPAddress.Loopback, 0);
		listener.Start(512);
		var endPoint = (IPEndPoint)listener.LocalEndpoint;
		var counters = new int[1];
		var serving = new List<Task>();
		var stop = new CancellationTokenSource();

		async Task Serve()
		{
			try
			{
				while (true)
				{
					TcpClient client = await listener.AcceptTcpClientAsync(stop.Token);
					serving.Add(ServeHttpAsync(client, counters));
				}
			}
			catch (OperationCanceledException)
			{
			}
		}
		Task server = Serve();

		using (var client = new TcpClient())
		{
			await client.ConnectAsync(endPoint);
			NetworkStream stream = client.GetStream();
			Console.WriteLine(await GetAsync(stream, "/square/12", false));
			Console.WriteLine(await GetAsync(stream, "/missing", false));
			Console.WriteLine(await GetAsync(stream, "/count", true));
			Console.WriteLine("closed by the server: " + (await stream.ReadAsync(new byte[1], 0, 1) == 0));
		}

		// requests that take their time, all at once: together they take as long as one
		var watch = System.Diagnostics.Stopwatch.StartNew();
		var slow = new Task<string>[40];
		for (int i = 0; i < slow.Length; ++i)
		{
			slow[i] = Task.Run(async () =>
			{
				using (var client = new TcpClient())
				{
					await client.ConnectAsync(endPoint);
					return await GetAsync(client.GetStream(), "/slow", true);
				}
			});
		}
		string[] slowAnswers = await Task.WhenAll(slow);
		int slowRight = 0;
		foreach (string answer in slowAnswers)
		{
			if (answer == "200 OK: slow") ++slowRight;
		}
		Console.WriteLine("40 slow requests: " + slowRight + " right, at the same time = " + (watch.ElapsedMilliseconds < 40 * 40));

		// many connections that are open at the same time, each with several requests
		const int Connections = 300;
		var open = new TcpClient[Connections];
		for (int i = 0; i < Connections; ++i)
		{
			open[i] = new TcpClient();
			await open[i].ConnectAsync(endPoint);
		}
		var requests = new Task<string>[Connections];
		long sum = 0;
		for (int round = 0; round < 3; ++round)
		{
			for (int i = 0; i < Connections; ++i) requests[i] = GetAsync(open[i].GetStream(), "/square/" + (i + round), round == 2);
			string[] answers = await Task.WhenAll(requests);
			for (int i = 0; i < Connections; ++i)
			{
				if (answers[i] == "200 OK: " + (i + round) * (i + round)) sum += (i + round) * (i + round);
			}
		}
		foreach (TcpClient client in open) client.Dispose();
		Console.WriteLine(Connections + " connections with 3 requests each: " + sum);

		for (int i = 0; i < 50; ++i)
		{
			using (var client = new TcpClient())
			{
				await client.ConnectAsync(endPoint);
				await GetAsync(client.GetStream(), "/count", true);
			}
		}
		Console.WriteLine("count: " + counters[0]);

		stop.Cancel();
		await server;
		await Task.WhenAll(serving);
		listener.Stop();
		Console.WriteLine("served " + serving.Count + " connections");
	}

	private static async Task Main()
	{
		MemoryBasics();
		await Streams();
		await Text();
		await Sockets();
		await Connections();
		await Http();

		Section("the end");
		Console.WriteLine("done");
	}
}
