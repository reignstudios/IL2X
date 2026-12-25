using System.Threading;
using IL2X.Java.IO;
using IL2X.Java.Lang;
using IL2X.Java.Net;
using IL2X.Runtime;

// The named pipes of the Java target: the functions the pipe classes call, under the names the C library has
// for the functions of its runtime (il2x_pipe.c), written over the channels of java.nio.
//
// A named pipe is a Unix domain socket (java.net.UnixDomainSocketAddress, Java 16) on every system, as it is
// for .NET and for the C library of IL2X on POSIX systems: "CoreFxPipe_<name>" there, in the directory the
// variable TMPDIR names ("/tmp" without it), or the name itself when it starts with '/', so a program of this
// target and one of those meet under the same name. On Windows
// the socket is the file "CoreFxPipe_<name>" in the directory for temporary files, and only programs of this
// target find it there: a named pipe of Windows itself is something Java cannot make.

namespace System.IO.Pipes
{
	/// <summary>Status results of the functions of <see cref="PipeNative"/>.</summary>
	internal static class PipeStatus
	{
		internal const int Ok = 0;
		internal const int NotFound = 1;
		internal const int AccessDenied = 2;
		internal const int Busy = 3;
		internal const int Error = 4;
		internal const int Unsupported = 5;
		internal const int Disconnected = 6;
		internal const int Timeout = 7;
	}

	/// <summary>One end of a pipe.</summary>
	internal sealed class PipeHandle
	{
		/// <summary>The socket of a server that takes the clients; null for a client.</summary>
		internal ServerSocketChannel? Listener;

		/// <summary>The connection; null for a server no client is connected to.</summary>
		internal SocketChannel? Connection;

		internal bool Connected;

		/// <summary>The file of the socket of a server, which goes away with the server.</summary>
		internal string? Path;
	}

	internal static class PipeNative
	{
		private const int ModeByte = 0;
		private const int ModeMessage = 1;

		private static readonly byte[] s_empty = new byte[0];

		/// <summary>Where the socket of a pipe is: see the top of the file.</summary>
		private static string PathOf(string name)
		{
			if (name[0] == '/') return name;
			if (!OperatingSystem.IsWindows())
			{
				// the directory for temporary files as .NET has it there (Path.GetTempPath), not the one of
				// Java, which is "/tmp" on Linux whatever TMPDIR says
				string? temporary = Environment.GetEnvironmentVariable("TMPDIR");
				if (string.IsNullOrEmpty(temporary)) temporary = "/tmp/";
				if (temporary![temporary.Length - 1] != '/') temporary += "/";
				return temporary + "CoreFxPipe_" + name;
			}

			string directory = JavaProperties.Get("java.io.tmpdir") ?? "";
			if (directory.Length != 0 && directory[directory.Length - 1] != '\\' && directory[directory.Length - 1] != '/') directory += "\\";
			return directory + "CoreFxPipe_" + name;
		}

		/// <summary>What went wrong, from what Java said.</summary>
		private static int StatusOf(JavaRuntimeException exception, int otherwise)
		{
			object thrown = exception.Thrown;
			if (thrown is ClosedChannelException) return PipeStatus.Disconnected;
			if (thrown is ConnectException) return PipeStatus.NotFound;

			string message = exception.JavaMessage;
			if (message.Contains("AccessDenied") || message.Contains("ermission denied") || message.Contains("ccess is denied")) return PipeStatus.AccessDenied;
			if (message.Contains("NoSuchFile") || message.Contains("No such file") || message.Contains("refused")) return PipeStatus.NotFound;
			if (message.Contains("Broken pipe") || message.Contains("reset") || message.Contains("aborted") || message.Contains("forcibly closed")) return PipeStatus.Disconnected;
			return otherwise;
		}

		internal static int ServerCreate(string name, int direction, int transmissionMode, int maxInstances, int bufferSize, out PipeHandle? pipe)
		{
			_ = direction;
			_ = maxInstances;
			_ = bufferSize;
			pipe = null;
			if (transmissionMode == ModeMessage) return PipeStatus.Unsupported;
			if (transmissionMode != ModeByte) return PipeStatus.Error;

			string path = PathOf(name);
			ServerSocketChannel? listener = null;
			try
			{
				// a socket file a program left behind would keep the name taken
				JavaFile.Create(path).Delete();

				listener = ServerSocketChannel.Open(ProtocolFamily.Unix);
				listener.Bind(UnixDomainSocketAddress.Of(path), 1);
			}
			catch (NotSupportedException)
			{
				// a JVM or a system without such sockets
				Close(listener);
				return PipeStatus.Unsupported;
			}
			catch (JavaRuntimeException exception)
			{
				Close(listener);
				return StatusOf(exception, PipeStatus.Error);
			}

			var result = new PipeHandle();
			result.Listener = listener;
			result.Path = path;
			pipe = result;
			return PipeStatus.Ok;
		}

		private static void Close(SelectableChannel? channel)
		{
			if (channel == null) return;
			try
			{
				channel.Close();
			}
			catch (JavaRuntimeException)
			{
			}
		}

		/// <summary>Waits for a client.</summary>
		internal static int ServerWait(PipeHandle pipe)
		{
			ServerSocketChannel? listener = pipe.Listener;
			if (listener == null || pipe.Connected) return PipeStatus.Error;

			// the connection of a client that has closed its end, which nothing disconnected
			Close(pipe.Connection);
			pipe.Connection = null;

			try
			{
				SocketChannel? accepted = listener.Accept();
				if (accepted == null) return PipeStatus.Error;
				pipe.Connection = accepted;
				pipe.Connected = true;
				return PipeStatus.Ok;
			}
			catch (JavaRuntimeException exception)
			{
				return StatusOf(exception, PipeStatus.Error);
			}
		}

		/// <summary>Ends the connection, also one the client has ended already, so that the next client can come.</summary>
		internal static int ServerDisconnect(PipeHandle pipe)
		{
			if (pipe.Listener == null) return PipeStatus.Error;

			Close(pipe.Connection);
			pipe.Connection = null;
			pipe.Connected = false;
			return PipeStatus.Ok;
		}

		/// <summary>Connects to a server, trying again until one is there or the time is over (negative: without a limit; 0: once).</summary>
		internal static int ClientConnect(string name, int direction, int timeoutMilliseconds, out PipeHandle? pipe)
		{
			_ = direction;
			pipe = null;
			string path = PathOf(name);
			long started = Environment.TickCount64;

			while (true)
			{
				SocketChannel? channel = null;
				int status;
				try
				{
					channel = SocketChannel.Open(ProtocolFamily.Unix);
					channel.Connect(UnixDomainSocketAddress.Of(path));

					var result = new PipeHandle();
					result.Connection = channel;
					result.Connected = true;
					pipe = result;
					return PipeStatus.Ok;
				}
				catch (NotSupportedException)
				{
					Close(channel);
					return PipeStatus.Unsupported;
				}
				catch (JavaRuntimeException exception)
				{
					Close(channel);

					// no server yet, or one that is not taking clients: that can change
					status = JavaFile.Create(path).Exists() ? StatusOf(exception, PipeStatus.Error) : PipeStatus.NotFound;
					if (status != PipeStatus.NotFound) return status;
				}

				if (timeoutMilliseconds == 0) return PipeStatus.NotFound;
				int pause = 20;
				if (timeoutMilliseconds > 0)
				{
					long remaining = timeoutMilliseconds - (Environment.TickCount64 - started);
					if (remaining <= 0) return PipeStatus.Timeout;
					if (remaining < pause) pause = (int)remaining;
				}
				Thread.Sleep(pause);
			}
		}

		internal static bool IsConnected(PipeHandle pipe) => pipe.Connected;

		/// <summary>The number of bytes read, 0 when the other side closed, -1 on failure.</summary>
		internal static int Read(PipeHandle pipe, Span<byte> buffer)
		{
			SocketChannel? connection = pipe.Connection;
			if (connection == null || !pipe.Connected) return -1;
			if (buffer.Length == 0) return 0;

			try
			{
				int read = connection.Read(ByteBuffer.Wrap(buffer._array ?? s_empty, buffer._start, buffer.Length));
				if (read > 0) return read;
			}
			catch (JavaRuntimeException exception)
			{
				if (StatusOf(exception, PipeStatus.Error) != PipeStatus.Disconnected) return -1;
			}

			pipe.Connected = false;
			return 0;
		}

		internal static bool Write(PipeHandle pipe, ReadOnlySpan<byte> buffer)
		{
			SocketChannel? connection = pipe.Connection;
			if (connection == null || !pipe.Connected) return false;
			if (buffer.Length == 0) return true;

			try
			{
				ByteBuffer bytes = ByteBuffer.Wrap(buffer._array ?? s_empty, buffer._start, buffer.Length);
				int total = 0;
				while (total < buffer.Length)
				{
					int written = connection.Write(bytes);
					if (written <= 0) return false;
					total += written;
				}
				return true;
			}
			catch (JavaRuntimeException exception)
			{
				if (StatusOf(exception, PipeStatus.Error) == PipeStatus.Disconnected) pipe.Connected = false;
				return false;
			}
		}

		internal static void Close(PipeHandle pipe)
		{
			Close(pipe.Connection);
			Close(pipe.Listener);
			pipe.Connection = null;
			pipe.Listener = null;
			pipe.Connected = false;

			string? path = pipe.Path;
			pipe.Path = null;
			if (path != null)
			{
				try
				{
					JavaFile.Create(path).Delete();
				}
				catch (JavaRuntimeException)
				{
				}
			}
		}
	}
}
