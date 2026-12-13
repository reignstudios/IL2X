using System.IO;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using IL2X;

// Secure connections (TLS) on top of another stream, for clients.
//
// The runtime has no cryptography of its own: the work is done by the operating system, see il2x_tls.h. On
// Windows that is Schannel; on other systems there is no implementation yet, and AuthenticateAsClient
// throws PlatformNotSupportedException.
//
// Deviations from .NET:
// - Clients only (no AuthenticateAsServer), no client certificates, no callbacks for the validation or the
//   selection of certificates: the certificate of the server is checked by the system, against the
//   certificates it trusts and the name of the host, and a certificate that fails is an
//   AuthenticationException. No certificate revocation lists are looked at (the default of .NET as well).
// - TLS 1.2 at most (see il2x_tls.c), and a server that asks for a new handshake in the middle of a
//   session ends it with an IOException.
// - The properties that describe the session (SslProtocol, cipher, certificates) are missing.
// - SslStream derives from Stream, there is no AuthenticatedStream.
// - A stream that is not disposed keeps the memory of its session: there are no finalizers that free it.

namespace System.Security.Authentication
{
	/// <summary>A secure connection that could not be made.</summary>
	public class AuthenticationException : SystemException
	{
		public AuthenticationException() : base("Authentication failed.")
		{
		}

		public AuthenticationException(string? message) : base(message)
		{
		}

		public AuthenticationException(string? message, Exception? innerException) : base(message, innerException)
		{
		}
	}
}

namespace System.Net.Security
{
	/// <summary>The functions of the C runtime behind <see cref="SslStream"/> (il2x_tls.c).</summary>
	internal static unsafe class TlsNative
	{
		internal const int NotSupported = -1;

		internal const int Done = 0;
		internal const int More = 1;
		internal const int Closed = 2;
		internal const int Renegotiate = 3;
		internal const int Continue = 4;

		[NativeExtern(NativeTarget.C, "il2x_tls_create", Header = "il2x_tls.h")]
		internal static extern int Create(char* host, nint* session);

		[NativeExtern(NativeTarget.C, "il2x_tls_free", Header = "il2x_tls.h")]
		internal static extern void Free(nint session);

		[NativeExtern(NativeTarget.C, "il2x_tls_handshake", Header = "il2x_tls.h")]
		internal static extern int Handshake(nint session, byte* input, int inputCount, int* inputUsed, byte* output, int outputCapacity, int* outputCount, int* state);

		[NativeExtern(NativeTarget.C, "il2x_tls_sizes", Header = "il2x_tls.h")]
		internal static extern int Sizes(nint session, int* header, int* trailer, int* maximum);

		[NativeExtern(NativeTarget.C, "il2x_tls_encrypt", Header = "il2x_tls.h")]
		internal static extern int Encrypt(nint session, byte* data, int count, byte* output, int outputCapacity, int* outputCount);

		[NativeExtern(NativeTarget.C, "il2x_tls_decrypt", Header = "il2x_tls.h")]
		internal static extern int Decrypt(nint session, byte* input, int inputCount, int* inputUsed, byte* output, int outputCapacity, int* outputCount, int* state);

		[NativeExtern(NativeTarget.C, "il2x_tls_shutdown", Header = "il2x_tls.h")]
		internal static extern int Shutdown(nint session, byte* output, int outputCapacity, int* outputCount);
	}

	/// <summary>A stream that encrypts what is written to it and decrypts what is read from it. See the top of this file.</summary>
	public class SslStream : Stream
	{
		/// <summary>Room for the messages of a handshake.</summary>
		private const int HandshakeBufferSize = 32 * 1024;

		private readonly Stream _inner;
		private readonly bool _leaveInnerStreamOpen;

		private nint _session;
		private bool _authenticated;
		private int _disposed;
		private bool _ended;

		// bytes of the other side that were not decrypted yet
		private byte[] _input = new byte[HandshakeBufferSize];
		private int _inputStart;
		private int _inputEnd;

		// decrypted bytes that were not read yet
		private byte[] _plain = Array.Empty<byte>();
		private int _plainStart;
		private int _plainEnd;

		// a record to send
		private byte[] _output = Array.Empty<byte>();
		private int _maximum;

		public SslStream(Stream innerStream) : this(innerStream, false)
		{
		}

		public SslStream(Stream innerStream, bool leaveInnerStreamOpen)
		{
			if (innerStream == null) throw new ArgumentNullException("innerStream");
			if (!innerStream.CanRead || !innerStream.CanWrite) throw new ArgumentException("The stream has to be read/write.", "innerStream");
			_inner = innerStream;
			_leaveInnerStreamOpen = leaveInnerStreamOpen;
		}

		public virtual bool IsAuthenticated => _authenticated;
		public virtual bool IsEncrypted => _authenticated;
		public virtual bool IsSigned => _authenticated;
		public virtual bool IsMutuallyAuthenticated => false;
		public virtual bool IsServer => false;

		public override bool CanRead => _authenticated && _disposed == 0;
		public override bool CanWrite => _authenticated && _disposed == 0;
		public override bool CanSeek => false;
		public override bool CanTimeout => _inner.CanTimeout;
		public override long Length => throw new NotSupportedException("This stream does not support seek operations.");

		public override long Position
		{
			get => throw new NotSupportedException("This stream does not support seek operations.");
			set => throw new NotSupportedException("This stream does not support seek operations.");
		}

		public override int ReadTimeout
		{
			get => _inner.ReadTimeout;
			set => _inner.ReadTimeout = value;
		}

		public override int WriteTimeout
		{
			get => _inner.WriteTimeout;
			set => _inner.WriteTimeout = value;
		}

		public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("This stream does not support seek operations.");
		public override void SetLength(long value) => throw new NotSupportedException("This stream does not support seek operations.");

		// ---- the handshake ----

		private unsafe void StartHandshake(string targetHost)
		{
			if (targetHost == null) throw new ArgumentNullException("targetHost");
			if (_disposed != 0) throw new ObjectDisposedException(GetType().FullName);
			if (_authenticated || _session != 0) throw new InvalidOperationException("This operation is only allowed once per object.");

			// the name with a zero at its end
			char[] host = new char[targetHost.Length + 1];
			targetHost.CopyTo(0, host, 0, targetHost.Length);

			nint session = 0;
			int error;
			fixed (char* first = &host[0])
			{
				error = TlsNative.Create(first, &session);
			}
			if (error == TlsNative.NotSupported) throw new PlatformNotSupportedException("Secure connections (TLS) are not supported on this system by this runtime.");
			if (error != 0) throw Failure(error);
			_session = session;
		}

		/// <summary>
		/// A step of the handshake with the bytes of the server that are there. Returns the number of bytes to
		/// send (they are in output); done says whether the handshake is complete, read whether more bytes
		/// of the server are needed before the next step.
		/// </summary>
		private unsafe int HandshakeStep(byte[] output, out bool done, out bool read)
		{
			int used = 0;
			int produced = 0;
			int state = 0;
			int error;
			fixed (byte* input = &_input[0])
			fixed (byte* outputStart = &output[0])
			{
				error = TlsNative.Handshake(_session, input + _inputStart, _inputEnd - _inputStart, &used, outputStart, output.Length, &produced, &state);
			}
			if (error != 0) throw Failure(error);

			_inputStart += used;
			done = state == TlsNative.Done;
			read = !done && (state == TlsNative.More || _inputStart == _inputEnd);
			if (done) FinishHandshake();
			return produced;
		}

		private unsafe void FinishHandshake()
		{
			int header = 0;
			int trailer = 0;
			int maximum = 0;
			int error = TlsNative.Sizes(_session, &header, &trailer, &maximum);
			if (error != 0) throw Failure(error);

			_maximum = maximum;
			_output = new byte[header + maximum + trailer];
			_plain = new byte[maximum];
			_authenticated = true;
		}

		private static AuthenticationException Failure(int error)
		{
			string reason;
			switch ((uint)error)
			{
				case 0x80090322: reason = "the name of the server is not the one of its certificate"; break;
				case 0x80090325: reason = "the certificate of the server was issued by an authority that is not trusted"; break;
				case 0x80090328: reason = "the certificate of the server has expired"; break;
				case 0x80090326: reason = "a message of the server is not valid or not expected"; break;
				case 0x80090331: reason = "the client and the server have no protocol version or algorithm in common"; break;
				case 0x800B0109: reason = "the certificate of the server was issued by an authority that is not trusted"; break;
				case 0x800B010F: reason = "the name of the server is not the one of its certificate"; break;
				case 0x800B0101: reason = "the certificate of the server has expired or is not valid yet"; break;
				default: reason = "the system reported an error"; break;
			}
			return new AuthenticationException("The secure connection could not be established: " + reason + " (0x" + ((uint)error).ToString("X8") + ").");
		}

		/// <summary>Makes room for more bytes of the other side.</summary>
		private void PrepareInput()
		{
			if (_inputStart == _inputEnd)
			{
				_inputStart = 0;
				_inputEnd = 0;
			}
			else if (_inputStart != 0)
			{
				Buffer.BlockCopy(_input, _inputStart, _input, 0, _inputEnd - _inputStart);
				_inputEnd -= _inputStart;
				_inputStart = 0;
			}
			if (_inputEnd == _input.Length) Array.Resize(ref _input, _input.Length * 2);
		}

		/// <summary>Makes the connection secure: the server shows who it is, and the keys are agreed on.</summary>
		/// <param name="targetHost">The name of the server, which its certificate has to be for.</param>
		public virtual void AuthenticateAsClient(string targetHost)
		{
			StartHandshake(targetHost);
			byte[] output = new byte[HandshakeBufferSize];
			try
			{
				while (true)
				{
					bool done;
					bool read;
					int count = HandshakeStep(output, out done, out read);
					if (count != 0) _inner.Write(output, 0, count);
					if (done) break;
					if (!read) continue;

					PrepareInput();
					int received = _inner.Read(_input, _inputEnd, _input.Length - _inputEnd);
					if (received == 0) throw new IOException("Received an unexpected EOF or 0 bytes from the transport stream.");
					_inputEnd += received;
				}
			}
			catch (AuthenticationException)
			{
				FreeSession();
				throw;
			}
		}

		public virtual Task AuthenticateAsClientAsync(string targetHost) => AuthenticateAsClientAsync(targetHost, CancellationToken.None);

		internal async Task AuthenticateAsClientAsync(string targetHost, CancellationToken cancellationToken)
		{
			StartHandshake(targetHost);
			byte[] output = new byte[HandshakeBufferSize];
			try
			{
				while (true)
				{
					bool done;
					bool read;
					int count = HandshakeStep(output, out done, out read);
					if (count != 0) await _inner.WriteAsync(output, 0, count, cancellationToken).ConfigureAwait(false);
					if (done) break;
					if (!read) continue;

					PrepareInput();
					int received = await _inner.ReadAsync(_input, _inputEnd, _input.Length - _inputEnd, cancellationToken).ConfigureAwait(false);
					if (received == 0) throw new IOException("Received an unexpected EOF or 0 bytes from the transport stream.");
					_inputEnd += received;
				}
			}
			catch (AuthenticationException)
			{
				FreeSession();
				throw;
			}
		}

		private void FreeSession()
		{
			nint session = _session;
			_session = 0;
			_authenticated = false;
			if (session != 0) TlsNative.Free(session);
		}

		private void CheckReady()
		{
			if (_disposed != 0) throw new ObjectDisposedException(GetType().FullName);
			if (!_authenticated) throw new InvalidOperationException("This operation is only allowed using a successfully authenticated context.");
		}

		// ---- reading ----

		/// <summary>
		/// Takes decrypted bytes, decrypting what was received as far as that is needed. Returns their
		/// number, 0 at the end of the session, and -1 when more bytes of the other side are needed first.
		/// </summary>
		private unsafe int TryRead(byte[] buffer, int offset, int count)
		{
			while (true)
			{
				if (_plainStart != _plainEnd)
				{
					int available = _plainEnd - _plainStart;
					if (count > available) count = available;
					Buffer.BlockCopy(_plain, _plainStart, buffer, offset, count);
					_plainStart += count;
					return count;
				}
				if (_ended || count == 0) return 0;
				if (_inputStart == _inputEnd) return -1;

				int used = 0;
				int produced = 0;
				int state = 0;
				int error;
				fixed (byte* input = &_input[0])
				fixed (byte* plain = &_plain[0])
				{
					error = TlsNative.Decrypt(_session, input + _inputStart, _inputEnd - _inputStart, &used, plain, _plain.Length, &produced, &state);
				}
				if (error != 0) throw new IOException("The decryption operation failed (0x" + ((uint)error).ToString("X8") + ").");

				_inputStart += used;
				if (state == TlsNative.More) return -1;
				if (state == TlsNative.Renegotiate) throw new IOException("The server asked for a new handshake, which is not supported.");
				if (state == TlsNative.Closed)
				{
					_ended = true;
					return 0;
				}

				// a record, maybe one without bytes
				_plainStart = 0;
				_plainEnd = produced;
			}
		}

		public override int Read(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			CheckReady();

			while (true)
			{
				int read = TryRead(buffer, offset, count);
				if (read >= 0) return read;

				PrepareInput();
				int received = _inner.Read(_input, _inputEnd, _input.Length - _inputEnd);
				if (received == 0)
				{
					// the connection ended without the message that ends the session: what has a length says
					// whether something is missing (the bodies of HTTP do)
					_ended = true;
					return 0;
				}
				_inputEnd += received;
			}
		}

		public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			ValidateBufferArguments(buffer, offset, count);
			CheckReady();
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);

			int read = TryRead(buffer, offset, count);
			return read >= 0 ? Task.FromResult(read) : ReadMoreAsync(buffer, offset, count, cancellationToken);
		}

		public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
		{
			ArraySegment<byte> segment;
			if (System.Runtime.InteropServices.MemoryMarshal.TryGetArray((ReadOnlyMemory<byte>)buffer, out segment))
			{
				return new ValueTask<int>(ReadAsync(segment.Array!, segment.Offset, segment.Count, cancellationToken));
			}
			return base.ReadAsync(buffer, cancellationToken);
		}

		private async Task<int> ReadMoreAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			while (true)
			{
				PrepareInput();
				int received = await _inner.ReadAsync(_input, _inputEnd, _input.Length - _inputEnd, cancellationToken).ConfigureAwait(false);
				if (received == 0)
				{
					_ended = true;
					return 0;
				}
				_inputEnd += received;

				int read = TryRead(buffer, offset, count);
				if (read >= 0) return read;
			}
		}

		// ---- writing ----

		/// <summary>Encrypts the next bytes into a record. Returns its length; taken receives how many bytes are in it.</summary>
		private unsafe int Encrypt(byte[] buffer, int offset, int count, out int taken)
		{
			taken = count > _maximum ? _maximum : count;
			int produced = 0;
			int error;
			fixed (byte* data = &buffer[0])
			fixed (byte* output = &_output[0])
			{
				error = TlsNative.Encrypt(_session, data + offset, taken, output, _output.Length, &produced);
			}
			if (error != 0) throw new IOException("The encryption operation failed (0x" + ((uint)error).ToString("X8") + ").");
			return produced;
		}

		public override void Write(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			CheckReady();

			while (count > 0)
			{
				int taken;
				int length = Encrypt(buffer, offset, count, out taken);
				_inner.Write(_output, 0, length);
				offset += taken;
				count -= taken;
			}
		}

		public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			ValidateBufferArguments(buffer, offset, count);
			CheckReady();
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			return count == 0 ? Task.CompletedTask : WriteRecordsAsync(buffer, offset, count, cancellationToken);
		}

		public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
		{
			ArraySegment<byte> segment;
			if (System.Runtime.InteropServices.MemoryMarshal.TryGetArray(buffer, out segment))
			{
				return new ValueTask(WriteAsync(segment.Array!, segment.Offset, segment.Count, cancellationToken));
			}

			byte[] copy = buffer.ToArray();
			return new ValueTask(WriteAsync(copy, 0, copy.Length, cancellationToken));
		}

		private async Task WriteRecordsAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			while (count > 0)
			{
				int taken;
				int length = Encrypt(buffer, offset, count, out taken);
				await _inner.WriteAsync(_output, 0, length, cancellationToken).ConfigureAwait(false);
				offset += taken;
				count -= taken;
			}
		}

		public override void Flush() => _inner.Flush();

		public override Task FlushAsync(CancellationToken cancellationToken) => _inner.FlushAsync(cancellationToken);

		// ---- the end ----

		/// <summary>Tells the other side that the session ends (when that can still be said) and frees the session.</summary>
		protected override unsafe void Dispose(bool disposing)
		{
			if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

			try
			{
				if (_authenticated && _session != 0)
				{
					byte[] output = new byte[1024];
					int count = 0;
					int error;
					fixed (byte* first = &output[0])
					{
						error = TlsNative.Shutdown(_session, first, output.Length, &count);
					}
					if (error == 0 && count != 0) _inner.Write(output, 0, count);
				}
			}
			catch (IOException)
			{
			}
			catch (ObjectDisposedException)
			{
			}
			finally
			{
				FreeSession();
				if (!_leaveInnerStreamOpen) _inner.Dispose();
			}
		}
	}
}
