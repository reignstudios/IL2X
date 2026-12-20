using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace System.Net.WebSockets
{
	/// <summary>A WebSocket on a stream: framing of RFC 6455 (text, binary, close, ping/pong).</summary>
	internal sealed class ManagedWebSocket : WebSocket
	{
		private const int MaxControlPayload = 125;
		private const int ReceiveBufferSize = 16 * 1024;
		internal const string Magic = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

		private readonly Stream _stream;
		private readonly bool _ownsStream;
		private readonly bool _isServer;
		private readonly string? _subProtocol;
		private readonly SemaphoreSlim _sendLock = new SemaphoreSlim(1, 1);
		private readonly byte[] _receiveBuffer = new byte[ReceiveBufferSize];

		private WebSocketState _state = WebSocketState.Open;
		private WebSocketCloseStatus? _closeStatus;
		private string? _closeStatusDescription;

		// leftover from the HTTP handshake, then bytes read ahead of the current frame
		private byte[] _pending;
		private int _pendingStart;
		private int _pendingCount;

		// fragmentation of a data message across frames
		private bool _fragmented;
		private WebSocketMessageType _fragmentType;

		// unread payload of the current frame
		private long _frameLeft;
		private bool _frameFin;
		private bool _frameMasked;
		private WebSocketMessageType _frameType;
		private readonly byte[] _mask = new byte[4];
		private int _maskOffset;
		private bool _frameActive;

		internal ManagedWebSocket(Stream stream, bool isServer, byte[] leftover, string? subProtocol, bool ownsStream = true)
		{
			_stream = stream;
			_ownsStream = ownsStream;
			_isServer = isServer;
			_subProtocol = subProtocol;
			_pending = leftover ?? Array.Empty<byte>();
			_pendingCount = _pending.Length;
		}

		public override WebSocketState State => _state;
		public override WebSocketCloseStatus? CloseStatus => _closeStatus;
		public override string? CloseStatusDescription => _closeStatusDescription;
		public override string? SubProtocol => _subProtocol;

		public override void Abort()
		{
			_state = WebSocketState.Aborted;
			if (_ownsStream)
			{
				try { _stream.Dispose(); } catch (Exception) { }
			}
		}

		public override void Dispose()
		{
			if (_state != WebSocketState.Aborted) _state = WebSocketState.Closed;
			if (_ownsStream)
			{
				try { _stream.Dispose(); } catch (Exception) { }
			}
			_sendLock.Dispose();
		}

		public override async Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType messageType, bool endOfMessage, CancellationToken cancellationToken)
		{
			if (messageType != WebSocketMessageType.Text && messageType != WebSocketMessageType.Binary)
			{
				throw new ArgumentException("The message type must be Text or Binary.", "messageType");
			}
			ThrowIfInvalidState(forSend: true);

			byte opcode = !_fragmented
				? (messageType == WebSocketMessageType.Text ? (byte)0x1 : (byte)0x2)
				: (byte)0x0;
			if (!endOfMessage)
			{
				_fragmented = true;
				_fragmentType = messageType;
			}
			else
			{
				_fragmented = false;
			}

			await SendFrameAsync(opcode, endOfMessage, buffer, cancellationToken).ConfigureAwait(false);
		}

		public override async Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken)
		{
			if (buffer.Array == null) throw new ArgumentNullException("buffer");
			ThrowIfInvalidState(forSend: false);

			int total = 0;
			WebSocketMessageType type = WebSocketMessageType.Binary;
			bool end = false;

			while (true)
			{
				if (!_frameActive)
				{
					await ReadFrameHeaderAsync(cancellationToken).ConfigureAwait(false);
				}

				if (_frameType == WebSocketMessageType.Close)
				{
					await ConsumeClosePayloadAsync(cancellationToken).ConfigureAwait(false);
					return new WebSocketReceiveResult(0, WebSocketMessageType.Close, true, _closeStatus, _closeStatusDescription);
				}

				type = _frameType;
				int space = buffer.Count - total;
				if (space == 0 && _frameLeft > 0)
				{
					// the caller's buffer is full; return what we have as a partial message
					return new WebSocketReceiveResult(total, type, false);
				}

				int toRead = space;
				if (_frameLeft < toRead) toRead = (int)_frameLeft;
				if (toRead > 0)
				{
					int read = await ReadPayloadAsync(buffer.Array!, buffer.Offset + total, toRead, cancellationToken).ConfigureAwait(false);
					total += read;
					_frameLeft -= read;
				}

				if (_frameLeft == 0)
				{
					end = _frameFin;
					_frameActive = false;
					if (end || total > 0) return new WebSocketReceiveResult(total, type, end);
					// empty non-final continuation: keep going
				}
				else if (total > 0)
				{
					return new WebSocketReceiveResult(total, type, false);
				}
			}
		}

		public override async Task CloseAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
		{
			await CloseOutputAsync(closeStatus, statusDescription, cancellationToken).ConfigureAwait(false);

			if (_state == WebSocketState.CloseSent)
			{
				// wait for the peer's close
				var sink = new byte[256];
				while (_state == WebSocketState.CloseSent)
				{
					WebSocketReceiveResult result = await ReceiveAsync(new ArraySegment<byte>(sink), cancellationToken).ConfigureAwait(false);
					if (result.MessageType == WebSocketMessageType.Close) break;
				}
			}

			_state = WebSocketState.Closed;
		}

		public override async Task CloseOutputAsync(WebSocketCloseStatus closeStatus, string? statusDescription, CancellationToken cancellationToken)
		{
			ThrowIfInvalidState(forSend: true);
			byte[] payload = EncodeClosePayload(closeStatus, statusDescription);
			await SendFrameAsync(0x8, true, new ArraySegment<byte>(payload), cancellationToken).ConfigureAwait(false);
			_closeStatus = closeStatus;
			_closeStatusDescription = statusDescription;
			_state = _state == WebSocketState.CloseReceived ? WebSocketState.Closed : WebSocketState.CloseSent;
		}

		private void ThrowIfInvalidState(bool forSend)
		{
			if (_state == WebSocketState.Open) return;
			if (forSend && _state == WebSocketState.CloseReceived) return;
			if (!forSend && (_state == WebSocketState.CloseSent || _state == WebSocketState.CloseReceived)) return;
			throw new WebSocketException(WebSocketError.InvalidState, "The WebSocket is in an invalid state ('" + _state + "') for this operation.");
		}

		private async Task SendFrameAsync(byte opcode, bool fin, ArraySegment<byte> payload, CancellationToken cancellationToken)
		{
			await _sendLock.WaitAsync(cancellationToken).ConfigureAwait(false);
			try
			{
				int headerLength = 2;
				long length = payload.Count;
				if (length >= 65536) headerLength += 8;
				else if (length >= 126) headerLength += 2;
				if (!_isServer) headerLength += 4;

				byte[] frame = new byte[headerLength + payload.Count];
				frame[0] = (byte)((fin ? 0x80 : 0) | (opcode & 0x0F));

				int offset = 2;
				if (length < 126)
				{
					frame[1] = (byte)length;
				}
				else if (length < 65536)
				{
					frame[1] = 126;
					frame[2] = (byte)(length >> 8);
					frame[3] = (byte)length;
					offset = 4;
				}
				else
				{
					frame[1] = 127;
					for (int i = 0; i != 8; ++i) frame[2 + i] = (byte)(length >> (56 - 8 * i));
					offset = 10;
				}

				if (!_isServer)
				{
					frame[1] |= 0x80;
					byte[] mask = RandomNumberGenerator.GetBytes(4);
					Buffer.BlockCopy(mask, 0, frame, offset, 4);
					offset += 4;
					for (int i = 0; i != payload.Count; ++i)
					{
						frame[offset + i] = (byte)(payload.Array![payload.Offset + i] ^ mask[i & 3]);
					}
				}
				else if (payload.Count != 0)
				{
					Buffer.BlockCopy(payload.Array!, payload.Offset, frame, offset, payload.Count);
				}

				await _stream.WriteAsync(frame, 0, frame.Length, cancellationToken).ConfigureAwait(false);
				await _stream.FlushAsync(cancellationToken).ConfigureAwait(false);
			}
			finally
			{
				_sendLock.Release();
			}
		}

		private async Task ReadFrameHeaderAsync(CancellationToken cancellationToken)
		{
			while (true)
			{
				byte b0 = await ReadByteAsync(cancellationToken).ConfigureAwait(false);
				byte b1 = await ReadByteAsync(cancellationToken).ConfigureAwait(false);

				bool fin = (b0 & 0x80) != 0;
				int opcode = b0 & 0x0F;
				bool masked = (b1 & 0x80) != 0;
				long length = b1 & 0x7F;

				if ((b0 & 0x70) != 0) throw new WebSocketException(WebSocketError.Faulted, "Reserved bits of a WebSocket frame must be 0 (compression is not supported).");
				if (_isServer && !masked) throw new WebSocketException(WebSocketError.Faulted, "Client frames must be masked.");
				if (!_isServer && masked) throw new WebSocketException(WebSocketError.Faulted, "Server frames must not be masked.");

				if (length == 126)
				{
					length = (await ReadByteAsync(cancellationToken).ConfigureAwait(false) << 8)
						| await ReadByteAsync(cancellationToken).ConfigureAwait(false);
				}
				else if (length == 127)
				{
					length = 0;
					for (int i = 0; i != 8; ++i) length = (length << 8) | await ReadByteAsync(cancellationToken).ConfigureAwait(false);
					if (length < 0) throw new WebSocketException(WebSocketError.Faulted, "Invalid WebSocket payload length.");
				}

				if (masked)
				{
					for (int i = 0; i != 4; ++i) _mask[i] = await ReadByteAsync(cancellationToken).ConfigureAwait(false);
					_maskOffset = 0;
				}

				_frameFin = fin;
				_frameMasked = masked;
				_frameLeft = length;
				_frameActive = true;

				if (opcode == 0x8)
				{
					_frameType = WebSocketMessageType.Close;
					return;
				}
				if (opcode == 0x9)
				{
					await HandlePingAsync(cancellationToken).ConfigureAwait(false);
					_frameActive = false;
					continue;
				}
				if (opcode == 0xA)
				{
					await SkipPayloadAsync(cancellationToken).ConfigureAwait(false);
					_frameActive = false;
					continue;
				}
				if (opcode == 0x1 || opcode == 0x2)
				{
					_frameType = opcode == 0x1 ? WebSocketMessageType.Text : WebSocketMessageType.Binary;
					_fragmentType = _frameType;
					return;
				}
				if (opcode == 0x0)
				{
					_frameType = _fragmentType;
					return;
				}

				throw new WebSocketException(WebSocketError.Faulted, "Unknown WebSocket opcode.");
			}
		}

		private async Task HandlePingAsync(CancellationToken cancellationToken)
		{
			if (_frameLeft > MaxControlPayload) throw new WebSocketException(WebSocketError.Faulted, "A control frame payload is too large.");
			byte[] payload = new byte[(int)_frameLeft];
			int offset = 0;
			while (offset < payload.Length)
			{
				offset += await ReadPayloadAsync(payload, offset, payload.Length - offset, cancellationToken).ConfigureAwait(false);
			}
			_frameActive = false;
			await SendFrameAsync(0xA, true, new ArraySegment<byte>(payload), cancellationToken).ConfigureAwait(false);
		}

		private async Task SkipPayloadAsync(CancellationToken cancellationToken)
		{
			var sink = new byte[256];
			while (_frameLeft > 0)
			{
				int toRead = _frameLeft > sink.Length ? sink.Length : (int)_frameLeft;
				int read = await ReadPayloadAsync(sink, 0, toRead, cancellationToken).ConfigureAwait(false);
				_frameLeft -= read;
			}
		}

		private async Task ConsumeClosePayloadAsync(CancellationToken cancellationToken)
		{
			if (_frameLeft > MaxControlPayload) throw new WebSocketException(WebSocketError.Faulted, "A close frame payload is too large.");
			byte[] payload = new byte[(int)_frameLeft];
			int offset = 0;
			while (offset < payload.Length)
			{
				offset += await ReadPayloadAsync(payload, offset, payload.Length - offset, cancellationToken).ConfigureAwait(false);
			}
			_frameActive = false;
			_frameLeft = 0;

			if (payload.Length >= 2)
			{
				_closeStatus = (WebSocketCloseStatus)((payload[0] << 8) | payload[1]);
				_closeStatusDescription = payload.Length > 2 ? Encoding.UTF8.GetString(payload, 2, payload.Length - 2) : null;
			}
			else
			{
				_closeStatus = WebSocketCloseStatus.NormalClosure;
				_closeStatusDescription = null;
			}

			if (_state == WebSocketState.CloseSent) _state = WebSocketState.Closed;
			else
			{
				_state = WebSocketState.CloseReceived;
				// reply with a close so the peer can finish
				try
				{
					byte[] reply = EncodeClosePayload(_closeStatus.Value, _closeStatusDescription);
					await SendFrameAsync(0x8, true, new ArraySegment<byte>(reply), cancellationToken).ConfigureAwait(false);
					_state = WebSocketState.Closed;
				}
				catch (Exception)
				{
					_state = WebSocketState.Aborted;
				}
			}
		}

		private static byte[] EncodeClosePayload(WebSocketCloseStatus status, string? description)
		{
			byte[] text = string.IsNullOrEmpty(description) ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(description!);
			byte[] payload = new byte[2 + text.Length];
			int code = (int)status;
			payload[0] = (byte)(code >> 8);
			payload[1] = (byte)code;
			if (text.Length != 0) Buffer.BlockCopy(text, 0, payload, 2, text.Length);
			return payload;
		}

		private async Task<int> ReadPayloadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			int read = await ReadExactAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
			if (_frameMasked)
			{
				for (int i = 0; i != read; ++i)
				{
					buffer[offset + i] ^= _mask[_maskOffset & 3];
					_maskOffset++;
				}
			}
			return read;
		}

		private async Task<byte> ReadByteAsync(CancellationToken cancellationToken)
		{
			byte[] one = new byte[1];
			int read = await ReadExactAsync(one, 0, 1, cancellationToken).ConfigureAwait(false);
			if (read != 1) throw new WebSocketException(WebSocketError.ConnectionClosedPrematurely);
			return one[0];
		}

		private async Task<int> ReadExactAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			int total = 0;
			while (total < count)
			{
				if (_pendingCount > 0)
				{
					int take = Math.Min(count - total, _pendingCount);
					Buffer.BlockCopy(_pending, _pendingStart, buffer, offset + total, take);
					_pendingStart += take;
					_pendingCount -= take;
					total += take;
					continue;
				}

				int read = await _stream.ReadAsync(buffer, offset + total, count - total, cancellationToken).ConfigureAwait(false);
				if (read == 0)
				{
					if (total == 0) throw new WebSocketException(WebSocketError.ConnectionClosedPrematurely);
					break;
				}
				total += read;
			}
			return total;
		}

		internal static string ComputeAccept(string secWebSocketKey)
		{
			byte[] hash = SHA1.HashData(Encoding.ASCII.GetBytes(secWebSocketKey + Magic));
			return Convert.ToBase64String(hash);
		}

		internal static string CreateClientKey()
		{
			return Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
		}
	}
}
