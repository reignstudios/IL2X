using System.IO;
using System.Security.Authentication;
using System.Threading;
using System.Threading.Tasks;
using IL2X.Java.Net;
using IL2X.Runtime;

// Secure connections (TLS) on top of another stream, for clients.
//
// The library has no cryptography of its own: the work is done by the JVM (javax.net.ssl.SSLEngine), on
// every system.
//
// Deviations from .NET:
// - Clients only (no AuthenticateAsServer), no client certificates, no callbacks for the validation or the
//   selection of certificates: the certificate of the server is checked by the JVM, against the
//   certificates the JVM trusts (its own list, not the one of the operating system) and the name of the
//   host, and a certificate that fails is an AuthenticationException. Certificate revocation lists are
//   looked at only where the settings of the JVM say so.
// - The versions of TLS are those the JVM has switched on (TLS 1.3 and 1.2 on a current one).
// - The properties that describe the session (SslProtocol, cipher, certificates) are missing.
// - SslStream derives from Stream, there is no AuthenticatedStream.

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
	/// <summary>A secure connection of the JVM, and why it failed when it did.</summary>
	internal sealed class TlsSession
	{
		internal readonly SslEngine Engine;
		internal readonly int Packet;
		internal readonly int Application;

		/// <summary>What Java said about the failure.</summary>
		internal string Problem = "";

		/// <summary>Room for bytes of the program that arrive during the handshake; there are none, but the engine wants the room.</summary>
		internal byte[]? Scratch;

		internal TlsSession(SslEngine engine)
		{
			Engine = engine;
			SslSession session = engine.GetSession();
			Packet = session.GetPacketBufferSize();
			Application = session.GetApplicationBufferSize();
		}
	}

	/// <summary>
	/// The functions behind <see cref="SslStream"/>, under the names the C library has for the functions of its
	/// runtime, written over the engine of the JVM (javax.net.ssl.SSLEngine). Each returns 0 or
	/// <see cref="Failed"/>, and the session then says why.
	/// </summary>
	internal static class TlsNative
	{
		internal const int Failed = 1;

		internal const int Done = 0;
		internal const int More = 1;
		internal const int Closed = 2;
		internal const int Renegotiate = 3;
		internal const int Continue = 4;

		private static readonly byte[] s_nothing = new byte[0];

		private static int Fail(TlsSession session, JavaRuntimeException exception)
		{
			session.Problem = exception.Message;
			return Failed;
		}

		private static int Fail(TlsSession session, string problem)
		{
			session.Problem = problem;
			return Failed;
		}

		internal static int Create(string host, out TlsSession? session, out string problem)
		{
			session = null;
			problem = "";
			try
			{
				// the port only tells the engine which earlier session it may take up again
				SslEngine engine = SslContext.GetDefault().CreateEngine(host, 443);
				engine.SetUseClientMode(true);

				// without this the engine checks that the certificate is trusted, but not that it is the one of this host
				SslParameters parameters = engine.GetParameters();
				parameters.SetEndpointIdentificationAlgorithm("HTTPS");
				engine.SetParameters(parameters);

				engine.BeginHandshake();
				session = new TlsSession(engine);
				return 0;
			}
			catch (JavaRuntimeException exception)
			{
				problem = exception.Message;
				return Failed;
			}
		}

		internal static void Free(TlsSession session)
		{
			_ = session;
		}

		/// <summary>Does the work the engine leaves to its user: checking certificates, computing keys.</summary>
		private static void RunTasks(SslEngine engine)
		{
			while (true)
			{
				object? task = engine.GetDelegatedTask();
				if (task == null) return;
				JavaTasks.Run(task);
			}
		}

		/// <summary>
		/// A step of the handshake: takes bytes of the server from the input and writes the bytes to send to
		/// the output. The state is Done, More (more bytes of the server are needed) or Continue.
		/// </summary>
		internal static int Handshake(TlsSession session, byte[] input, int inputStart, int inputCount, out int inputUsed, byte[] output, out int outputCount, out int state)
		{
			inputUsed = 0;
			outputCount = 0;
			state = Continue;
			SslEngine engine = session.Engine;
			try
			{
				while (true)
				{
					string status = JavaEnums.Name(engine.GetHandshakeStatus());
					if (status == "NEED_TASK")
					{
						RunTasks(engine);
						continue;
					}
					if (status == "NEED_WRAP")
					{
						if (output.Length - outputCount < session.Packet) return 0; // sent first, then the rest
						SslEngineResult result = engine.Wrap(ByteBuffer.Wrap(s_nothing, 0, 0), ByteBuffer.Wrap(output, outputCount, output.Length - outputCount));
						outputCount += result.BytesProduced();
						string made = JavaEnums.Name(result.GetStatus());
						if (made == "CLOSED") return Fail(session, "the connection was closed during the handshake");
						if (made != "OK") return Fail(session, "the engine has no room for a message of the handshake");
						if (JavaEnums.Name(result.GetHandshakeStatus()) == "FINISHED")
						{
							state = Done;
							return 0;
						}
						continue;
					}
					if (status == "NEED_UNWRAP" || status == "NEED_UNWRAP_AGAIN")
					{
						if (inputUsed == inputCount)
						{
							state = More;
							return 0;
						}
						session.Scratch ??= new byte[session.Application];
						SslEngineResult result = engine.Unwrap(ByteBuffer.Wrap(input, inputStart + inputUsed, inputCount - inputUsed), ByteBuffer.Wrap(session.Scratch, 0, session.Scratch.Length));
						inputUsed += result.BytesConsumed();
						string read = JavaEnums.Name(result.GetStatus());
						if (read == "BUFFER_UNDERFLOW")
						{
							state = More;
							return 0;
						}
						if (read == "CLOSED") return Fail(session, "the server closed the connection during the handshake");
						if (read != "OK") return Fail(session, "the engine has no room for a message of the handshake");
						if (JavaEnums.Name(result.GetHandshakeStatus()) == "FINISHED")
						{
							state = Done;
							return 0;
						}
						continue;
					}

					// FINISHED or NOT_HANDSHAKING
					state = Done;
					return 0;
				}
			}
			catch (JavaRuntimeException exception)
			{
				return Fail(session, exception);
			}
		}

		/// <summary>
		/// The sizes a stream needs: room in front of and behind the bytes of the program in what Encrypt
		/// writes, and the most bytes of the program for one call. A call can make two records, and a
		/// message of the engine's own besides.
		/// </summary>
		internal static int Sizes(TlsSession session, out int header, out int trailer, out int maximum)
		{
			maximum = session.Application;
			header = session.Packet;
			trailer = session.Packet * 2;
			return 0;
		}

		internal static int Encrypt(TlsSession session, byte[] data, int offset, int count, byte[] output, out int outputCount)
		{
			outputCount = 0;
			SslEngine engine = session.Engine;
			try
			{
				int taken = 0;
				while (taken < count)
				{
					if (JavaEnums.Name(engine.GetHandshakeStatus()) == "NEED_TASK") RunTasks(engine);
					SslEngineResult result = engine.Wrap(ByteBuffer.Wrap(data, offset + taken, count - taken), ByteBuffer.Wrap(output, outputCount, output.Length - outputCount));
					taken += result.BytesConsumed();
					outputCount += result.BytesProduced();
					string status = JavaEnums.Name(result.GetStatus());
					if (status == "CLOSED") return Fail(session, "the session has ended");
					if (status != "OK") return Fail(session, "the engine has no room for a record");
					if (result.BytesConsumed() == 0 && result.BytesProduced() == 0) return Fail(session, "the engine takes no data");
				}
				return 0;
			}
			catch (JavaRuntimeException exception)
			{
				return Fail(session, exception);
			}
		}

		/// <summary>
		/// Decrypts the next record of the input. The state is Continue (there may be more in the input),
		/// More (the record is not all there yet) or Closed (the other side has ended the session).
		/// </summary>
		internal static int Decrypt(TlsSession session, byte[] input, int inputStart, int inputCount, out int inputUsed, byte[] output, out int outputCount, out int state)
		{
			inputUsed = 0;
			outputCount = 0;
			state = Continue;
			SslEngine engine = session.Engine;
			try
			{
				if (JavaEnums.Name(engine.GetHandshakeStatus()) == "NEED_TASK") RunTasks(engine);
				SslEngineResult result = engine.Unwrap(ByteBuffer.Wrap(input, inputStart, inputCount), ByteBuffer.Wrap(output, 0, output.Length));
				inputUsed = result.BytesConsumed();
				outputCount = result.BytesProduced();
				string status = JavaEnums.Name(result.GetStatus());
				if (status == "BUFFER_UNDERFLOW") state = More;
				else if (status == "CLOSED") state = Closed;
				else if (status != "OK") return Fail(session, "the engine has no room for a record");
				if (JavaEnums.Name(result.GetHandshakeStatus()) == "NEED_TASK") RunTasks(engine);
				return 0;
			}
			catch (JavaRuntimeException exception)
			{
				return Fail(session, exception);
			}
		}

		/// <summary>Writes the message that tells the other side that the session ends.</summary>
		internal static int Shutdown(TlsSession session, byte[] output, out int outputCount)
		{
			outputCount = 0;
			SslEngine engine = session.Engine;
			try
			{
				engine.CloseOutbound();
				SslEngineResult result = engine.Wrap(ByteBuffer.Wrap(s_nothing, 0, 0), ByteBuffer.Wrap(output, 0, output.Length));
				outputCount = result.BytesProduced();
				return 0;
			}
			catch (JavaRuntimeException exception)
			{
				return Fail(session, exception);
			}
		}
	}

	/// <summary>A stream that encrypts what is written to it and decrypts what is read from it. See the top of this file.</summary>
	public class SslStream : Stream
	{
		/// <summary>Room for the messages of a handshake.</summary>
		private const int HandshakeBufferSize = 32 * 1024;

		private readonly Stream _inner;
		private readonly bool _leaveInnerStreamOpen;

		private TlsSession? _session;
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

		private void StartHandshake(string targetHost)
		{
			if (targetHost == null) throw new ArgumentNullException("targetHost");
			if (_disposed != 0) throw new ObjectDisposedException(GetType().FullName);
			if (_authenticated || _session != null) throw new InvalidOperationException("This operation is only allowed once per object.");

			int error = TlsNative.Create(targetHost, out TlsSession? session, out string problem);
			if (error != 0) throw Failure(problem);
			_session = session;
		}

		/// <summary>
		/// A step of the handshake with the bytes of the server that are there. Returns the number of bytes to
		/// send (they are in output); done says whether the handshake is complete, read whether more bytes
		/// of the server are needed before the next step.
		/// </summary>
		private int HandshakeStep(byte[] output, out bool done, out bool read)
		{
			TlsSession session = _session!;
			int error = TlsNative.Handshake(session, _input, _inputStart, _inputEnd - _inputStart, out int used, output, out int produced, out int state);
			if (error != 0) throw Failure(session.Problem);

			_inputStart += used;
			done = state == TlsNative.Done;
			read = !done && state == TlsNative.More;
			if (done) FinishHandshake();
			return produced;
		}

		private void FinishHandshake()
		{
			TlsSession session = _session!;
			int error = TlsNative.Sizes(session, out int header, out int trailer, out int maximum);
			if (error != 0) throw Failure(session.Problem);

			_maximum = maximum;
			_output = new byte[header + maximum + trailer];
			_plain = new byte[maximum];
			_authenticated = true;
		}

		/// <summary>The exception of a handshake that failed; <paramref name="problem"/> is what Java said about it.</summary>
		private static AuthenticationException Failure(string problem)
		{
			string reason;
			if (problem.Contains("No subject alternative") || problem.Contains("No name matching")) reason = "the name of the server is not the one of its certificate";
			else if (problem.Contains("certificate_expired") || problem.Contains("validity check failed") || problem.Contains("NotAfter") || problem.Contains("NotBefore")) reason = "the certificate of the server has expired or is not valid yet";
			else if (problem.Contains("PKIX path") || problem.Contains("unable to find valid certification path")) reason = "the certificate of the server was issued by an authority that is not trusted";
			else if (problem.Contains("protocol_version") || problem.Contains("handshake_failure") || problem.Contains("No appropriate protocol")) reason = "the client and the server have no protocol version or algorithm in common";
			else reason = "the JVM reported an error";
			return new AuthenticationException("The secure connection could not be established: " + reason + " (" + problem + ").");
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
			TlsSession? session = _session;
			_session = null;
			_authenticated = false;
			if (session != null) TlsNative.Free(session);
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
		private int TryRead(byte[] buffer, int offset, int count)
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

				TlsSession session = _session!;
				int error = TlsNative.Decrypt(session, _input, _inputStart, _inputEnd - _inputStart, out int used, _plain, out int produced, out int state);
				if (error != 0) throw new IOException("The decryption operation failed (" + session.Problem + ").");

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
		private int Encrypt(byte[] buffer, int offset, int count, out int taken)
		{
			taken = count > _maximum ? _maximum : count;
			TlsSession session = _session!;
			int error = TlsNative.Encrypt(session, buffer, offset, taken, _output, out int produced);
			if (error != 0) throw new IOException("The encryption operation failed (" + session.Problem + ").");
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
		protected override void Dispose(bool disposing)
		{
			if (Interlocked.Exchange(ref _disposed, 1) != 0) return;

			try
			{
				if (_authenticated && _session != null)
				{
					byte[] output = new byte[_session.Packet];
					int error = TlsNative.Shutdown(_session, output, out int count);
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
