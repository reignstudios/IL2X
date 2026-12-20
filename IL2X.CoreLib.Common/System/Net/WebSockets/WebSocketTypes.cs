using System.IO;
using System.Threading;
using System.Threading.Tasks;


namespace System.Net.WebSockets
{
	/// <summary>Where a WebSocket connection is in its life.</summary>
	public enum WebSocketState
	{
		None = 0,
		Connecting = 1,
		Open = 2,
		CloseSent = 3,
		CloseReceived = 4,
		Closed = 5,
		Aborted = 6
	}

	/// <summary>The kind of a WebSocket message.</summary>
	public enum WebSocketMessageType
	{
		Text = 0,
		Binary = 1,
		Close = 2
	}

	/// <summary>Why a WebSocket connection was closed (RFC 6455 status codes).</summary>
	public enum WebSocketCloseStatus
	{
		NormalClosure = 1000,
		EndpointUnavailable = 1001,
		ProtocolError = 1002,
		InvalidMessageType = 1003,
		Empty = 1005,
		InvalidPayloadData = 1007,
		PolicyViolation = 1008,
		MessageTooBig = 1009,
		MandatoryExtension = 1010,
		InternalServerError = 1011
	}

	/// <summary>What <see cref="WebSocket.ReceiveAsync"/> returned.</summary>
	public class WebSocketReceiveResult
	{
		public WebSocketReceiveResult(int count, WebSocketMessageType messageType, bool endOfMessage)
			: this(count, messageType, endOfMessage, null, null)
		{
		}

		public WebSocketReceiveResult(int count, WebSocketMessageType messageType, bool endOfMessage, WebSocketCloseStatus? closeStatus, string? closeStatusDescription)
		{
			if (count < 0) throw new ArgumentOutOfRangeException("count");
			Count = count;
			MessageType = messageType;
			EndOfMessage = endOfMessage;
			CloseStatus = closeStatus;
			CloseStatusDescription = closeStatusDescription;
		}

		public int Count { get; }
		public bool EndOfMessage { get; }
		public WebSocketMessageType MessageType { get; }
		public WebSocketCloseStatus? CloseStatus { get; }
		public string? CloseStatusDescription { get; }
	}

	/// <summary>An error of a WebSocket connection.</summary>
	public sealed class WebSocketException : Exception
	{
		public WebSocketException() : base("The WebSocket connection failed.")
		{
		}

		public WebSocketException(string? message) : base(message)
		{
		}

		public WebSocketException(string? message, Exception? innerException) : base(message, innerException)
		{
		}

		public WebSocketException(WebSocketError error) : base(error.ToString())
		{
			WebSocketErrorCode = error;
		}

		public WebSocketException(WebSocketError error, string? message) : base(message)
		{
			WebSocketErrorCode = error;
		}

		public WebSocketError WebSocketErrorCode { get; }
	}

	/// <summary>A more specific reason a <see cref="WebSocketException"/> was thrown.</summary>
	public enum WebSocketError
	{
		Success = 0,
		InvalidMessageType = 1,
		Faulted = 2,
		NativeError = 3,
		NotAWebSocket = 4,
		UnsupportedVersion = 5,
		UnsupportedProtocol = 6,
		HeaderError = 7,
		ConnectionClosedPrematurely = 8,
		InvalidState = 9
	}

	/// <summary>
	/// A WebSocket connection (RFC 6455).
	/// Deviations from .NET:
	/// - No per-message deflate (RSV1 / compression extensions).
	/// - Keep-alive pings are not sent on a timer; ping frames from the peer are answered with pong.
	/// - <see cref="ClientWebSocket"/> speaks <c>ws://</c> only (no <c>wss://</c> / TLS).
	/// </summary>
	public abstract class WebSocket : IDisposable
	{
		/// <summary>Deviation from .NET: unused; keep-alive pings are not sent automatically.</summary>
		public static TimeSpan DefaultKeepAliveInterval => Timeout.InfiniteTimeSpan;

		public abstract WebSocketCloseStatus? CloseStatus { get; }
		public abstract string? CloseStatusDescription { get; }
		public abstract string? SubProtocol { get; }
		public abstract WebSocketState State { get; }

		public abstract void Abort();
		public abstract Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken);
		public abstract Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken);
		public abstract void Dispose();
		public abstract Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken);
		public abstract Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken);

		public static WebSocket CreateFromStream(Stream stream, bool isServer, string? subProtocol, TimeSpan keepAliveInterval)
		{
			if (stream == null) throw new ArgumentNullException("stream");
			if (!stream.CanRead || !stream.CanWrite) throw new ArgumentException("The stream must be readable and writable.", "stream");
			_ = keepAliveInterval;
			return new ManagedWebSocket(stream, isServer, Array.Empty<byte>(), subProtocol);
		}
	}
}
