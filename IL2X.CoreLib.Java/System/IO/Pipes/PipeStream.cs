namespace System.IO.Pipes
{
	/// <summary>
	/// A named or anonymous pipe as a stream.
	/// Deviations from .NET:
	/// - There are no anonymous pipes (<c>AnonymousPipeServerStream</c> / <c>AnonymousPipeClientStream</c>).
	/// - There is no pipe handle exposure (<c>SafePipeHandle</c>), no impersonation, no access control,
	///   and no <c>GetAccessControl</c> / <c>SetAccessControl</c>.
	/// - <see cref="IsAsync"/> is always false: the asynchronous operations are the synchronous ones
	///   (see AsyncIO.cs). <see cref="PipeOptions.Asynchronous"/> is accepted and ignored.
	/// - A stream that is not disposed is not closed when the program ends: the class has no finalizer.
	/// - There is no message mode; see <see cref="PipeTransmissionMode"/>.
	/// - A pipe is a Unix domain socket on every system, which the JVM makes: see PipeNative.cs.
	/// </summary>
	public abstract class PipeStream : Stream
	{
		private PipeHandle? _handle; // the pipe, null when closed
		private readonly PipeDirection _direction;
		private readonly PipeTransmissionMode _transmissionMode;
		private bool _isConnected;
		private bool _isMessageComplete = true;
		private bool _disposed;

		private protected PipeStream(PipeDirection direction, PipeTransmissionMode transmissionMode)
		{
			if (direction < PipeDirection.In || direction > PipeDirection.InOut)
			{
				throw new ArgumentOutOfRangeException("direction", "Enum value was out of legal range.");
			}
			if (transmissionMode < PipeTransmissionMode.Byte || transmissionMode > PipeTransmissionMode.Message)
			{
				throw new ArgumentOutOfRangeException("transmissionMode", "Enum value was out of legal range.");
			}

			_direction = direction;
			_transmissionMode = transmissionMode;
		}

		private protected PipeDirection Direction => _direction;

		private protected bool IsDisposed => _disposed;

		private protected PipeHandle? Handle => _handle;

		private protected void SetHandle(PipeHandle? handle, bool isConnected)
		{
			_handle = handle;
			_isConnected = isConnected;
		}

		private protected void SetConnected(bool connected) => _isConnected = connected;

		/// <summary>Whether the other side of the pipe is connected.</summary>
		public bool IsConnected
		{
			get
			{
				if (_handle == null) return false;
				_isConnected = PipeNative.IsConnected(_handle);
				return _isConnected;
			}
			protected set => _isConnected = value;
		}

		/// <summary>Always false: the asynchronous operations are the synchronous ones (see AsyncIO.cs).</summary>
		public virtual bool IsAsync => false;

		/// <summary>How the bytes of this pipe are grouped.</summary>
		public PipeTransmissionMode TransmissionMode => _transmissionMode;

		/// <summary>
		/// How reads are grouped. Deviation from .NET: always the transmission mode the pipe was opened with;
		/// changing it is not supported.
		/// </summary>
		public PipeTransmissionMode ReadMode
		{
			get => _transmissionMode;
			set
			{
				if (value != _transmissionMode)
				{
					throw new NotSupportedException("Changing the pipe read mode is not supported.");
				}
			}
		}

		/// <summary>
		/// Whether the last read finished a message. Always true in byte mode; in message mode, true when
		/// the last Read returned a complete message. Deviation from .NET: message boundaries are not
		/// reported yet, so this stays true.
		/// </summary>
		public bool IsMessageComplete => _isMessageComplete;

		/// <summary>Deviation from .NET: the system buffer size is not reported; always 0.</summary>
		public virtual int InBufferSize => 0;

		/// <summary>Deviation from .NET: the system buffer size is not reported; always 0.</summary>
		public virtual int OutBufferSize => 0;

		public override bool CanRead => !_disposed && (_direction & PipeDirection.In) != 0;

		public override bool CanWrite => !_disposed && (_direction & PipeDirection.Out) != 0;

		public override bool CanSeek => false;

		public override long Length => throw new NotSupportedException("Pipe streams do not support seek operations.");

		public override long Position
		{
			get => throw new NotSupportedException("Pipe streams do not support seek operations.");
			set => throw new NotSupportedException("Pipe streams do not support seek operations.");
		}

		public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("Pipe streams do not support seek operations.");

		public override void SetLength(long value) => throw new NotSupportedException("Pipe streams do not support seek operations.");

		private void ThrowIfDisposed()
		{
			if (_disposed || _handle == null) throw new ObjectDisposedException(GetType().FullName);
		}

		private void ThrowIfNotConnected()
		{
			ThrowIfDisposed();
			if (!IsConnected) throw new InvalidOperationException("Pipe is not connected.");
		}

		/// <summary>
		/// Does nothing, as in .NET: a pipe stream has no buffer of its own, and a write is handed to the system
		/// when it is made. It does not wait until the other end has read, which is WaitForPipeDrain in .NET.
		/// </summary>
		public override void Flush()
		{
			ThrowIfDisposed();
		}

		public override int Read(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			ThrowIfNotConnected();
			if ((_direction & PipeDirection.In) == 0) throw new NotSupportedException("Stream does not support reading.");
			if (count == 0) return 0;

			int read = PipeNative.Read(_handle!, new Span<byte>(buffer, offset, count));
			if (read < 0) throw new IOException("The pipe could not be read.");
			if (read == 0) _isConnected = false;
			return read;
		}

		public override int Read(Span<byte> buffer)
		{
			ThrowIfNotConnected();
			if ((_direction & PipeDirection.In) == 0) throw new NotSupportedException("Stream does not support reading.");
			if (buffer.Length == 0) return 0;

			int read = PipeNative.Read(_handle!, buffer);
			if (read < 0) throw new IOException("The pipe could not be read.");
			if (read == 0) _isConnected = false;
			return read;
		}

		public override void Write(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			ThrowIfNotConnected();
			if ((_direction & PipeDirection.Out) == 0) throw new NotSupportedException("Stream does not support writing.");
			if (count == 0) return;

			if (!PipeNative.Write(_handle!, new ReadOnlySpan<byte>(buffer, offset, count)))
			{
				_isConnected = PipeNative.IsConnected(_handle!);
				throw new IOException("The pipe could not be written.");
			}
		}

		public override void Write(ReadOnlySpan<byte> buffer)
		{
			ThrowIfNotConnected();
			if ((_direction & PipeDirection.Out) == 0) throw new NotSupportedException("Stream does not support writing.");
			if (buffer.Length == 0) return;

			if (!PipeNative.Write(_handle!, buffer))
			{
				_isConnected = PipeNative.IsConnected(_handle!);
				throw new IOException("The pipe could not be written.");
			}
		}

		/// <summary>
		/// Waits until the other side has read everything that was written. Deviation from .NET: not
		/// supported; always throws <see cref="NotSupportedException"/>.
		/// </summary>
		public void WaitForPipeDrain() => throw new NotSupportedException("Waiting for a pipe to drain is not supported.");

		protected override void Dispose(bool disposing)
		{
			if (_disposed) return;
			_disposed = true;
			PipeHandle? handle = _handle;
			_handle = null;
			_isConnected = false;
			if (handle != null) PipeNative.Close(handle);
			base.Dispose(disposing);
		}

		internal static Exception CreateException(int status, string? pipeName)
		{
			string name = string.IsNullOrEmpty(pipeName) ? "pipe" : pipeName!;
			switch (status)
			{
				case PipeStatus.NotFound:
					return new IOException("The pipe '" + name + "' was not found.");
				case PipeStatus.AccessDenied:
					return new UnauthorizedAccessException("Access to the pipe '" + name + "' is denied.");
				case PipeStatus.Busy:
					return new IOException("All instances of the pipe '" + name + "' are busy.");
				case PipeStatus.Timeout:
					return new TimeoutException("The operation has timed out.");
				case PipeStatus.Disconnected:
					return new IOException("Pipe is broken.");
				case PipeStatus.Unsupported:
					return new PlatformNotSupportedException("This named pipe is not supported: a pipe of the Java target is a stream of bytes over a Unix domain socket, which the JVM and the system have to have.");
				default:
					return new IOException("The pipe '" + name + "' could not be accessed.");
			}
		}

		internal static void ValidatePipeName(string pipeName)
		{
			if (pipeName == null) throw new ArgumentNullException("pipeName");
			if (pipeName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "pipeName");
			if (pipeName.IndexOf('\0') >= 0) throw new ArgumentException("Null character in pipe name.", "pipeName");
		}
	}
}
