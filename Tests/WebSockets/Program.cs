using System;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

// WebSockets on the loopback address: HttpListener upgrade and ClientWebSocket, then the Minimal API
// UseWebSockets / AcceptWebSocketAsync path. Covers handshake, text and binary echo, a fragmented
// message, a large message, and a clean close. Nothing that differs from run to run is printed.

internal static class Program
{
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
		await HttpListenerEchoAsync();
		await MinimalApiEchoAsync();
		Console.WriteLine("done");
	}

	// ---- HttpListener + ClientWebSocket ----

	private static async Task HttpListenerEchoAsync()
	{
		Console.WriteLine("-- httplistener");
		int port = FreePort();
		string prefix = "http://127.0.0.1:" + port + "/ws/";

		var listener = new HttpListener();
		listener.Prefixes.Add(prefix);
		listener.Start();

		Task server = ServeHttpListenerAsync(listener);
		using (var client = new ClientWebSocket())
		{
			await client.ConnectAsync(new Uri("ws://127.0.0.1:" + port + "/ws/"), CancellationToken.None).ConfigureAwait(false);
			Console.WriteLine("state=" + client.State);
			Console.WriteLine("handshake=ok");

			await EchoRoundTripAsync(client, "hello text", WebSocketMessageType.Text).ConfigureAwait(false);
			await EchoRoundTripAsync(client, new byte[] { 1, 2, 3, 4, 5 }, WebSocketMessageType.Binary).ConfigureAwait(false);
			await FragmentedAsync(client).ConfigureAwait(false);
			await LargeAsync(client).ConfigureAwait(false);

			await client.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None).ConfigureAwait(false);
			Console.WriteLine("close=" + client.State + " status=" + client.CloseStatus);
		}

		listener.Stop();
		await server.ConfigureAwait(false);
		listener.Close();
	}

	private static async Task ServeHttpListenerAsync(HttpListener listener)
	{
		try
		{
			HttpListenerContext context = await listener.GetContextAsync().ConfigureAwait(false);
			Console.WriteLine("upgrade=" + context.Request.IsWebSocketRequest);
			HttpListenerWebSocketContext accepted = await context.AcceptWebSocketAsync(null).ConfigureAwait(false);
			await EchoUntilCloseAsync(accepted.WebSocket).ConfigureAwait(false);
		}
		catch (HttpListenerException)
		{
			// listener stopped while waiting
		}
		catch (ObjectDisposedException)
		{
		}
	}

	// ---- Minimal API ----

	private static async Task MinimalApiEchoAsync()
	{
		Console.WriteLine("-- minimal");
		int port = FreePort();
		string baseUrl = "http://127.0.0.1:" + port;

		var builder = WebApplication.CreateSlimBuilder();
		builder.Logging.ClearProviders();
		var app = builder.Build();
		app.Urls.Add(baseUrl);
		app.UseWebSockets();
		app.MapGet("/echo", async (HttpContext context) =>
		{
			if (!context.WebSockets.IsWebSocketRequest)
			{
				context.Response.StatusCode = 400;
				return;
			}
			WebSocket socket = await context.WebSockets.AcceptWebSocketAsync().ConfigureAwait(false);
			await EchoUntilCloseAsync(socket).ConfigureAwait(false);
		});

		await app.StartAsync().ConfigureAwait(false);
		try
		{
			using (var client = new ClientWebSocket())
			{
				await client.ConnectAsync(new Uri("ws://127.0.0.1:" + port + "/echo"), CancellationToken.None).ConfigureAwait(false);
				Console.WriteLine("state=" + client.State);
				await EchoRoundTripAsync(client, "minimal", WebSocketMessageType.Text).ConfigureAwait(false);
				await client.CloseAsync(WebSocketCloseStatus.NormalClosure, null, CancellationToken.None).ConfigureAwait(false);
				Console.WriteLine("close=" + client.State);
			}
		}
		finally
		{
			await app.StopAsync().ConfigureAwait(false);
			await app.DisposeAsync().ConfigureAwait(false);
		}
	}

	// ---- shared echo helpers ----

	private static async Task EchoUntilCloseAsync(WebSocket socket)
	{
		var buffer = new byte[8 * 1024];
		while (socket.State == WebSocketState.Open || socket.State == WebSocketState.CloseSent)
		{
			WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None).ConfigureAwait(false);
			if (result.MessageType == WebSocketMessageType.Close)
			{
				if (socket.State != WebSocketState.Closed && socket.State != WebSocketState.Aborted)
				{
					await socket.CloseAsync(result.CloseStatus ?? WebSocketCloseStatus.NormalClosure, result.CloseStatusDescription, CancellationToken.None).ConfigureAwait(false);
				}
				break;
			}

			int count = result.Count;
			bool end = result.EndOfMessage;
			WebSocketMessageType type = result.MessageType;
			while (!end)
			{
				if (count == buffer.Length)
				{
					var grown = new byte[buffer.Length * 2];
					Buffer.BlockCopy(buffer, 0, grown, 0, count);
					buffer = grown;
				}
				result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer, count, buffer.Length - count), CancellationToken.None).ConfigureAwait(false);
				count += result.Count;
				end = result.EndOfMessage;
			}

			await socket.SendAsync(new ArraySegment<byte>(buffer, 0, count), type, true, CancellationToken.None).ConfigureAwait(false);
		}
		socket.Dispose();
	}

	private static async Task EchoRoundTripAsync(ClientWebSocket client, string text, WebSocketMessageType type)
	{
		byte[] payload = Encoding.UTF8.GetBytes(text);
		await EchoRoundTripAsync(client, payload, type).ConfigureAwait(false);
	}

	private static async Task EchoRoundTripAsync(ClientWebSocket client, byte[] payload, WebSocketMessageType type)
	{
		await client.SendAsync(new ArraySegment<byte>(payload), type, true, CancellationToken.None).ConfigureAwait(false);
		byte[] received = await ReceiveMessageAsync(client).ConfigureAwait(false);
		bool same = received.Length == payload.Length;
		if (same)
		{
			for (int i = 0; i != payload.Length; ++i)
			{
				if (received[i] != payload[i]) { same = false; break; }
			}
		}
		Console.WriteLine(type + " len=" + payload.Length + " ok=" + same);
	}

	private static async Task FragmentedAsync(ClientWebSocket client)
	{
		byte[] part1 = Encoding.UTF8.GetBytes("frag-");
		byte[] part2 = Encoding.UTF8.GetBytes("ment");
		await client.SendAsync(new ArraySegment<byte>(part1), WebSocketMessageType.Text, false, CancellationToken.None).ConfigureAwait(false);
		await client.SendAsync(new ArraySegment<byte>(part2), WebSocketMessageType.Text, true, CancellationToken.None).ConfigureAwait(false);
		byte[] received = await ReceiveMessageAsync(client).ConfigureAwait(false);
		string text = Encoding.UTF8.GetString(received);
		Console.WriteLine("fragment=" + text);
	}

	private static async Task LargeAsync(ClientWebSocket client)
	{
		var payload = new byte[70 * 1024];
		for (int i = 0; i != payload.Length; ++i) payload[i] = (byte)(i & 0xFF);
		await client.SendAsync(new ArraySegment<byte>(payload), WebSocketMessageType.Binary, true, CancellationToken.None).ConfigureAwait(false);
		byte[] received = await ReceiveMessageAsync(client).ConfigureAwait(false);
		bool same = received.Length == payload.Length;
		if (same)
		{
			for (int i = 0; i != payload.Length; ++i)
			{
				if (received[i] != payload[i]) { same = false; break; }
			}
		}
		Console.WriteLine("large len=" + received.Length + " ok=" + same);
	}

	private static async Task<byte[]> ReceiveMessageAsync(ClientWebSocket client)
	{
		var buffer = new byte[8 * 1024];
		int count = 0;
		while (true)
		{
			if (count == buffer.Length)
			{
				var grown = new byte[buffer.Length * 2];
				Buffer.BlockCopy(buffer, 0, grown, 0, count);
				buffer = grown;
			}
			WebSocketReceiveResult result = await client.ReceiveAsync(new ArraySegment<byte>(buffer, count, buffer.Length - count), CancellationToken.None).ConfigureAwait(false);
			if (result.MessageType == WebSocketMessageType.Close)
			{
				throw new InvalidOperationException("Unexpected close while receiving a message.");
			}
			count += result.Count;
			if (result.EndOfMessage) break;
		}
		var message = new byte[count];
		Buffer.BlockCopy(buffer, 0, message, 0, count);
		return message;
	}
}
