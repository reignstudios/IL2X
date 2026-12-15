using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;

// Named pipes: a server waits for a client, they exchange bytes both ways, then the connection ends.
// The server thread only computes; the main thread prints, so the output does not depend on scheduling.
// ExpectedOutput.txt is what the same program prints when it runs on .NET.

internal static class Program
{
	private static readonly string PipeName = "IL2X_NamedPipes_Test_" + Guid.NewGuid().ToString("N").Substring(0, 8);

	private static void Main()
	{
		RoundTrip();
		ServerWritesFirst();
		Reconnect();
		FlushAfterDisconnect();
		Console.WriteLine("done");
	}

	/// <summary>
	/// Flush does not wait for the other end and does not ask it anything: after the server has read what
	/// the client wrote and has disconnected, the client's Flush still returns.
	/// </summary>
	private static void FlushAfterDisconnect()
	{
		Console.WriteLine("-- flush after the server disconnected");
		string pipe = PipeName + "_flush";
		Exception? serverError = null;
		string? received = null;
		var ready = new ManualResetEventSlim(false);
		var disconnected = new ManualResetEventSlim(false);

		var serverThread = new Thread(() =>
		{
			try
			{
				using (var server = new NamedPipeServerStream(pipe, PipeDirection.InOut, 1))
				{
					ready.Set();
					server.WaitForConnection();
					byte[] buffer = new byte[16];
					int read = server.Read(buffer, 0, buffer.Length);
					received = Encoding.UTF8.GetString(buffer, 0, read);
					server.Disconnect();
					disconnected.Set();
				}
			}
			catch (Exception error)
			{
				serverError = error;
				ready.Set();
				disconnected.Set();
			}
		});
		serverThread.Start();
		ready.Wait();

		using (var client = new NamedPipeClientStream(".", pipe, PipeDirection.InOut))
		{
			client.Connect(5000);
			byte[] message = Encoding.UTF8.GetBytes("last");
			client.Write(message, 0, message.Length);
			disconnected.Wait();
			try
			{
				client.Flush();
				Console.WriteLine("flush: no exception");
			}
			catch (Exception error)
			{
				Console.WriteLine("flush: " + error.GetType().Name);
			}
		}

		serverThread.Join();
		if (serverError != null) throw new Exception("server failed: " + serverError);
		Console.WriteLine("server received: " + received);
	}

	/// <summary>Client writes a greeting; server reads it and answers; client reads the answer.</summary>
	private static void RoundTrip()
	{
		Console.WriteLine("-- round trip");
		Exception? serverError = null;
		string? received = null;
		bool serverCreatedConnected = false;
		bool serverCanRead = false;
		bool serverCanWrite = false;
		bool serverCanSeek = false;
		bool serverConnectedAfterWait = false;
		var ready = new ManualResetEventSlim(false);

		var serverThread = new Thread(() =>
		{
			try
			{
				using (var server = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 1))
				{
					serverCreatedConnected = server.IsConnected;
					serverCanRead = server.CanRead;
					serverCanWrite = server.CanWrite;
					serverCanSeek = server.CanSeek;
					ready.Set();
					server.WaitForConnection();
					serverConnectedAfterWait = server.IsConnected;

					byte[] buffer = new byte[64];
					int read = server.Read(buffer, 0, buffer.Length);
					received = Encoding.UTF8.GetString(buffer, 0, read);
					byte[] answer = Encoding.UTF8.GetBytes("hello-from-server");
					server.Write(answer, 0, answer.Length);
					server.Flush();
				}
			}
			catch (Exception error)
			{
				serverError = error;
				ready.Set();
			}
		});
		serverThread.Start();
		ready.Wait();

		Console.WriteLine("server created connected=" + serverCreatedConnected + " canRead=" + serverCanRead + " canWrite=" + serverCanWrite + " canSeek=" + serverCanSeek);

		using (var client = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut))
		{
			Console.WriteLine("client before connect connected=" + client.IsConnected + " canRead=" + client.CanRead + " canWrite=" + client.CanWrite);
			client.Connect(5000);
			Console.WriteLine("client connected=" + client.IsConnected + " canRead=" + client.CanRead + " canWrite=" + client.CanWrite);

			byte[] message = Encoding.UTF8.GetBytes("hello-from-client");
			client.Write(message, 0, message.Length);
			client.Flush();

			byte[] buffer = new byte[64];
			int read = client.Read(buffer, 0, buffer.Length);
			Console.WriteLine("client received: " + Encoding.UTF8.GetString(buffer, 0, read));
		}

		serverThread.Join();
		if (serverError != null) throw new Exception("server failed: " + serverError);
		Console.WriteLine("server connected after wait=" + serverConnectedAfterWait);
		Console.WriteLine("server received: " + received);
	}

	/// <summary>Server writes first; client reads, then writes a reply the server reads.</summary>
	private static void ServerWritesFirst()
	{
		Console.WriteLine("-- server writes first");
		string pipe = PipeName + "_swf";
		Exception? serverError = null;
		string? serverGot = null;
		var ready = new ManualResetEventSlim(false);

		var serverThread = new Thread(() =>
		{
			try
			{
				using (var server = new NamedPipeServerStream(pipe, PipeDirection.InOut))
				{
					ready.Set();
					server.WaitForConnection();
					byte[] message = Encoding.UTF8.GetBytes("ping");
					server.Write(message, 0, message.Length);
					server.Flush();

					byte[] buffer = new byte[32];
					int read = server.Read(buffer, 0, buffer.Length);
					serverGot = Encoding.UTF8.GetString(buffer, 0, read);
				}
			}
			catch (Exception error)
			{
				serverError = error;
				ready.Set();
			}
		});
		serverThread.Start();
		ready.Wait();

		using (var client = new NamedPipeClientStream(".", pipe, PipeDirection.InOut))
		{
			client.Connect(5000);
			byte[] buffer = new byte[32];
			int read = client.Read(buffer, 0, buffer.Length);
			Console.WriteLine("client received: " + Encoding.UTF8.GetString(buffer, 0, read));
			byte[] reply = Encoding.UTF8.GetBytes("pong");
			client.Write(reply, 0, reply.Length);
			client.Flush();
		}

		serverThread.Join();
		if (serverError != null) throw new Exception("server failed: " + serverError);
		Console.WriteLine("server received: " + serverGot);
	}

	/// <summary>After Disconnect, a second client can connect to the same server instance.</summary>
	private static void Reconnect()
	{
		Console.WriteLine("-- reconnect");
		string pipe = PipeName + "_re";
		Exception? serverError = null;
		string? first = null;
		string? second = null;
		bool connectedAfterDisconnect = true;
		var firstReady = new ManualResetEventSlim(false);
		var disconnected = new ManualResetEventSlim(false);
		var secondDone = new ManualResetEventSlim(false);

		var serverThread = new Thread(() =>
		{
			try
			{
				using (var server = new NamedPipeServerStream(pipe, PipeDirection.InOut, 1))
				{
					firstReady.Set();
					server.WaitForConnection();
					byte[] buffer = new byte[16];
					int read = server.Read(buffer, 0, buffer.Length);
					first = Encoding.UTF8.GetString(buffer, 0, read);
					server.Disconnect();
					connectedAfterDisconnect = server.IsConnected;
					disconnected.Set();

					server.WaitForConnection();
					read = server.Read(buffer, 0, buffer.Length);
					second = Encoding.UTF8.GetString(buffer, 0, read);
					secondDone.Set();
				}
			}
			catch (Exception error)
			{
				serverError = error;
				firstReady.Set();
				disconnected.Set();
				secondDone.Set();
			}
		});
		serverThread.Start();
		firstReady.Wait();

		using (var client = new NamedPipeClientStream(".", pipe, PipeDirection.InOut))
		{
			client.Connect(5000);
			byte[] message = Encoding.UTF8.GetBytes("one");
			client.Write(message, 0, message.Length);
			client.Flush();
		}

		disconnected.Wait();

		using (var client = new NamedPipeClientStream(".", pipe, PipeDirection.InOut))
		{
			client.Connect(5000);
			byte[] message = Encoding.UTF8.GetBytes("two");
			client.Write(message, 0, message.Length);
			client.Flush();
		}

		secondDone.Wait();
		serverThread.Join();
		if (serverError != null) throw new Exception("server failed: " + serverError);
		Console.WriteLine("first: " + first);
		Console.WriteLine("disconnected connected=" + connectedAfterDisconnect);
		Console.WriteLine("second: " + second);
	}
}
