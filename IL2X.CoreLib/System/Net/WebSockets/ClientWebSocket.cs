using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace System.Net.WebSockets
{
	/// <summary>Options of a <see cref="ClientWebSocket"/> before it connects.</summary>
	public sealed class ClientWebSocketOptions
	{
		private readonly List<string> _subProtocols = new List<string>();

		internal ClientWebSocketOptions()
		{
		}

		/// <summary>Deviation from .NET: keep-alive pings are not sent; the value is stored only.</summary>
		public TimeSpan KeepAliveInterval { get; set; } = WebSocket.DefaultKeepAliveInterval;

		public IList<string> RequestedProtocols => _subProtocols;

		public void AddSubProtocol(string subProtocol)
		{
			if (string.IsNullOrWhiteSpace(subProtocol)) throw new ArgumentException("The subprotocol is empty.", "subProtocol");
			_subProtocols.Add(subProtocol);
		}

		/// <summary>Deviation from .NET: collected and sent as request headers; cookies are not applied specially.</summary>
		public void SetRequestHeader(string headerName, string? headerValue)
		{
			if (headerName == null) throw new ArgumentNullException("headerName");
			if (_headers == null) _headers = new List<KeyValuePair<string, string>>();
			_headers.Add(new KeyValuePair<string, string>(headerName, headerValue ?? string.Empty));
		}

		internal List<KeyValuePair<string, string>>? _headers;
	}

	/// <summary>
	/// A WebSocket client for <c>ws://</c> addresses.
	/// Deviation from .NET: <c>wss://</c> (TLS) is not supported.
	/// </summary>
	public sealed class ClientWebSocket : WebSocket
	{
		private ManagedWebSocket? _inner;
		private TcpClient? _client;
		private WebSocketState _state = WebSocketState.None;
		private bool _disposed;

		public ClientWebSocket()
		{
			Options = new ClientWebSocketOptions();
		}

		public ClientWebSocketOptions Options { get; }

		public override WebSocketState State => _inner?.State ?? _state;
		public override WebSocketCloseStatus? CloseStatus => _inner?.CloseStatus;
		public override string? CloseStatusDescription => _inner?.CloseStatusDescription;
		public override string? SubProtocol => _inner?.SubProtocol;

		public Task ConnectAsync(Uri uri, CancellationToken cancellationToken)
		{
			if (uri == null) throw new ArgumentNullException("uri");
			if (_disposed) throw new ObjectDisposedException(nameof(ClientWebSocket));
			if (_state != WebSocketState.None) throw new InvalidOperationException("The WebSocket is already connecting or connected.");
			if (!string.Equals(uri.Scheme, "ws", StringComparison.OrdinalIgnoreCase))
			{
				if (string.Equals(uri.Scheme, "wss", StringComparison.OrdinalIgnoreCase))
				{
					throw new NotSupportedException("Secure WebSockets (wss://) are not supported.");
				}
				throw new ArgumentException("The URI scheme must be ws.", "uri");
			}

			_state = WebSocketState.Connecting;
			return ConnectCoreAsync(uri, cancellationToken);
		}

		private async Task ConnectCoreAsync(Uri uri, CancellationToken cancellationToken)
		{
			TcpClient? client = null;
			try
			{
				string host = uri.Host;
				int port = uri.IsDefaultPort ? 80 : uri.Port;
				client = new TcpClient();
				await client.ConnectAsync(host, port).ConfigureAwait(false);
				NetworkStream stream = client.GetStream();

				string key = ManagedWebSocket.CreateClientKey();
				string path = string.IsNullOrEmpty(uri.PathAndQuery) ? "/" : uri.PathAndQuery;
				var request = new StringBuilder();
				request.Append("GET ").Append(path).Append(" HTTP/1.1\r\n");
				request.Append("Host: ").Append(host);
				if (!uri.IsDefaultPort) request.Append(':').Append(port);
				request.Append("\r\n");
				request.Append("Upgrade: websocket\r\n");
				request.Append("Connection: Upgrade\r\n");
				request.Append("Sec-WebSocket-Version: 13\r\n");
				request.Append("Sec-WebSocket-Key: ").Append(key).Append("\r\n");
				if (Options.RequestedProtocols.Count != 0)
				{
					request.Append("Sec-WebSocket-Protocol: ");
					for (int i = 0; i != Options.RequestedProtocols.Count; ++i)
					{
						if (i != 0) request.Append(", ");
						request.Append(Options.RequestedProtocols[i]);
					}
					request.Append("\r\n");
				}
				if (Options._headers != null)
				{
					for (int i = 0; i != Options._headers.Count; ++i)
					{
						request.Append(Options._headers[i].Key).Append(": ").Append(Options._headers[i].Value).Append("\r\n");
					}
				}
				request.Append("\r\n");

				byte[] requestBytes = Encoding.ASCII.GetBytes(request.ToString());
				await stream.WriteAsync(requestBytes, 0, requestBytes.Length, cancellationToken).ConfigureAwait(false);

				HandshakeResult handshake = await ReadHandshakeAsync(stream, key, cancellationToken).ConfigureAwait(false);
				string? subProtocol = handshake.SubProtocol;
				byte[] leftover = handshake.Leftover;

				_inner = new ManagedWebSocket(stream, isServer: false, leftover, subProtocol, ownsStream: false);
				_state = WebSocketState.Open;
				_client = client;
				client = null;
			}
			catch
			{
				_state = WebSocketState.Closed;
				client?.Dispose();
				throw;
			}
		}

		private sealed class HandshakeResult
		{
			internal byte[] Leftover = Array.Empty<byte>();
			internal string? SubProtocol;
		}

		private static async Task<HandshakeResult> ReadHandshakeAsync(Stream stream, string key, CancellationToken cancellationToken)
		{
			var result = new HandshakeResult();
			var buffer = new byte[4096];
			int used = 0;
			int headerEnd = -1;

			while (headerEnd < 0)
			{
				if (used == buffer.Length)
				{
					if (used >= 64 * 1024) throw new WebSocketException(WebSocketError.Faulted, "The WebSocket handshake response is too large.");
					Array.Resize(ref buffer, buffer.Length * 2);
				}
				int read = await stream.ReadAsync(buffer, used, buffer.Length - used, cancellationToken).ConfigureAwait(false);
				if (read == 0) throw new WebSocketException(WebSocketError.NotAWebSocket, "The server closed the connection during the WebSocket handshake.");
				used += read;
				headerEnd = IndexOfHeaderEnd(buffer, used);
			}

			string head = Encoding.ASCII.GetString(buffer, 0, headerEnd);
			string[] lines = head.Split(new[] { "\r\n" }, StringSplitOptions.None);
			if (lines.Length == 0 || !lines[0].StartsWith("HTTP/1.1 101", StringComparison.Ordinal) && !lines[0].StartsWith("HTTP/1.0 101", StringComparison.Ordinal))
			{
				throw new WebSocketException(WebSocketError.NotAWebSocket, "The server returned '" + (lines.Length == 0 ? "" : lines[0]) + "' instead of switching protocols.");
			}

			string? accept = null;
			string? upgrade = null;
			string? connection = null;
			for (int i = 1; i != lines.Length; ++i)
			{
				string line = lines[i];
				if (line.Length == 0) continue;
				int colon = line.IndexOf(':');
				if (colon <= 0) continue;
				string name = line.Substring(0, colon).Trim();
				string value = line.Substring(colon + 1).Trim();
				if (string.Equals(name, "Sec-WebSocket-Accept", StringComparison.OrdinalIgnoreCase)) accept = value;
				else if (string.Equals(name, "Upgrade", StringComparison.OrdinalIgnoreCase)) upgrade = value;
				else if (string.Equals(name, "Connection", StringComparison.OrdinalIgnoreCase)) connection = value;
				else if (string.Equals(name, "Sec-WebSocket-Protocol", StringComparison.OrdinalIgnoreCase)) result.SubProtocol = value;
			}

			if (upgrade == null || upgrade.IndexOf("websocket", StringComparison.OrdinalIgnoreCase) < 0)
			{
				throw new WebSocketException(WebSocketError.NotAWebSocket, "The server did not upgrade to WebSocket.");
			}
			if (connection == null || connection.IndexOf("Upgrade", StringComparison.OrdinalIgnoreCase) < 0)
			{
				throw new WebSocketException(WebSocketError.HeaderError, "The server did not send Connection: Upgrade.");
			}
			string expected = ManagedWebSocket.ComputeAccept(key);
			if (!string.Equals(accept, expected, StringComparison.Ordinal))
			{
				throw new WebSocketException(WebSocketError.HeaderError, "The Sec-WebSocket-Accept header is invalid.");
			}

			int leftoverCount = used - headerEnd;
			if (leftoverCount > 0)
			{
				result.Leftover = new byte[leftoverCount];
				Buffer.BlockCopy(buffer, headerEnd, result.Leftover, 0, leftoverCount);
			}
			return result;
		}

		private static int IndexOfHeaderEnd(byte[] buffer, int length)
		{
			for (int i = 0; i + 3 < length; ++i)
			{
				if (buffer[i] == (byte)'\r' && buffer[i + 1] == (byte)'\n' && buffer[i + 2] == (byte)'\r' && buffer[i + 3] == (byte)'\n')
				{
					return i + 4;
				}
			}
			return -1;
		}

		public override void Abort()
		{
			_state = WebSocketState.Aborted;
			_inner?.Abort();
		}

		public override Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
			=> Inner().CloseAsync(closeStatus, statusDescription, cancellationToken);

		public override Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
			=> Inner().CloseOutputAsync(closeStatus, statusDescription, cancellationToken);

		public override Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
			=> Inner().ReceiveAsync(buffer, cancellationToken);

		public override Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
			=> Inner().SendAsync(buffer, messageType, endOfMessage, cancellationToken);

		public override void Dispose()
		{
			_disposed = true;
			_inner?.Dispose();
			_client?.Dispose();
			_client = null;
			if (_state != WebSocketState.Aborted) _state = WebSocketState.Closed;
		}

		private ManagedWebSocket Inner() => _inner ?? throw new InvalidOperationException("The WebSocket is not connected.");
	}
}
