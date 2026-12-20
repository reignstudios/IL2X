using System.IO;

namespace System.Net.Sockets
{
	/// <summary>
	/// The data of a connection as a stream. Errors of the socket are IOExceptions with the SocketException
	/// as their inner exception, like in .NET.
	///
	/// Deviations from .NET: the stream is not closed by a finalizer. Reading and writing have no buffer
	/// of their own: every call is one of the socket. The asynchronous operations are in SocketAsync.cs.
	/// </summary>
	public partial class NetworkStream : Stream
	{
		private readonly Socket _socket;
		private readonly bool _ownsSocket;
		private bool _readable;
		private bool _writeable;
		private bool _disposed;

		public NetworkStream(Socket socket) : this(socket, FileAccess.ReadWrite, false) { }

		public NetworkStream(Socket socket, bool ownsSocket) : this(socket, FileAccess.ReadWrite, ownsSocket) { }

		public NetworkStream(Socket socket, FileAccess access) : this(socket, access, false) { }

		/// <param name="ownsSocket">Closing the stream closes the socket as well.</param>
		public NetworkStream(Socket socket, FileAccess access, bool ownsSocket)
		{
			if (socket == null) throw new ArgumentNullException("socket");
			if (!socket.Blocking) throw new IOException("The operation is not allowed on a non-blocking Socket.");
			if (!socket.Connected) throw new IOException("The operation is not allowed on non-connected sockets.");
			if (socket.SocketType != SocketType.Stream) throw new IOException("The operation is not allowed on non-stream oriented sockets.");

			_socket = socket;
			_ownsSocket = ownsSocket;
			_readable = (access & FileAccess.Read) != 0;
			_writeable = (access & FileAccess.Write) != 0;
		}

		public Socket Socket => _socket;

		public override bool CanRead => _readable;
		public override bool CanSeek => false;
		public override bool CanWrite => _writeable;
		public override bool CanTimeout => true;

		/// <summary>Whether a Read would return at once: data has arrived.</summary>
		public virtual bool DataAvailable
		{
			get
			{
				ThrowIfDisposed();
				return _socket.Available != 0;
			}
		}

		/// <summary>How long a Read waits for data, in milliseconds; -1 for no limit. A Read that takes longer is an IOException.</summary>
		public override int ReadTimeout
		{
			get
			{
				int timeout = _socket.ReceiveTimeout;
				return timeout == 0 ? -1 : timeout;
			}
			set
			{
				if (value <= 0 && value != -1) throw new ArgumentOutOfRangeException("value", "Timeout can be only be set to 'System.Threading.Timeout.Infinite' or a value > 0.");
				_socket.ReceiveTimeout = value;
			}
		}

		public override int WriteTimeout
		{
			get
			{
				int timeout = _socket.SendTimeout;
				return timeout == 0 ? -1 : timeout;
			}
			set
			{
				if (value <= 0 && value != -1) throw new ArgumentOutOfRangeException("value", "Timeout can be only be set to 'System.Threading.Timeout.Infinite' or a value > 0.");
				_socket.SendTimeout = value;
			}
		}

		public override long Length => throw new NotSupportedException("This stream does not support seek operations.");

		public override long Position
		{
			get => throw new NotSupportedException("This stream does not support seek operations.");
			set => throw new NotSupportedException("This stream does not support seek operations.");
		}

		public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException("This stream does not support seek operations.");

		public override void SetLength(long value) => throw new NotSupportedException("This stream does not support seek operations.");

		/// <summary>Does nothing: written data is handed to the socket at once.</summary>
		public override void Flush() { }

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException("System.Net.Sockets.NetworkStream");
		}

		/// <summary>Waits for data and returns how many bytes were read: 0 when the other side has closed the connection.</summary>
		public override int Read(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			ThrowIfDisposed();
			if (!_readable) throw new InvalidOperationException("The stream does not support reading.");

			try
			{
				return _socket.Receive(buffer, offset, count, SocketFlags.None);
			}
			catch (SocketException exception)
			{
				throw new IOException("Unable to read data from the transport connection: " + exception.Message + ".", exception);
			}
		}

		public override int Read(Span<byte> buffer)
		{
			ThrowIfDisposed();
			if (!_readable) throw new InvalidOperationException("The stream does not support reading.");

			try
			{
				return _socket.Receive(buffer, SocketFlags.None);
			}
			catch (SocketException exception)
			{
				throw new IOException("Unable to read data from the transport connection: " + exception.Message + ".", exception);
			}
		}

		/// <summary>Sends all of the bytes.</summary>
		public override void Write(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			ThrowIfDisposed();
			if (!_writeable) throw new InvalidOperationException("The stream does not support writing.");

			try
			{
				_socket.Send(buffer, offset, count, SocketFlags.None);
			}
			catch (SocketException exception)
			{
				throw new IOException("Unable to write data to the transport connection: " + exception.Message + ".", exception);
			}
		}

		public override void Write(ReadOnlySpan<byte> buffer)
		{
			ThrowIfDisposed();
			if (!_writeable) throw new InvalidOperationException("The stream does not support writing.");

			try
			{
				_socket.Send(buffer, SocketFlags.None);
			}
			catch (SocketException exception)
			{
				throw new IOException("Unable to write data to the transport connection: " + exception.Message + ".", exception);
			}
		}

		public void Close(int timeout)
		{
			if (timeout < -1) throw new ArgumentOutOfRangeException("timeout");
			Dispose();
		}

		protected override void Dispose(bool disposing)
		{
			if (_disposed) return;
			_disposed = true;
			_readable = false;
			_writeable = false;

			if (_ownsSocket)
			{
				// tells the other side that nothing follows before the connection goes away
				try
				{
					_socket.Shutdown(SocketShutdown.Both);
				}
				catch (SocketException)
				{
				}
				catch (ObjectDisposedException)
				{
				}
				_socket.Close();
			}
			base.Dispose(disposing);
		}
	}
}
