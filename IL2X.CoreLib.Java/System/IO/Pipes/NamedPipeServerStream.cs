using System.Threading;
using System.Threading.Tasks;

namespace System.IO.Pipes
{
	/// <summary>
	/// The server end of a named pipe: creates the pipe, waits for a client, then reads and writes.
	/// Deviations from .NET: see <see cref="PipeStream"/>. Remote clients of another machine are not
	/// supported. The pipe is a Unix domain socket: on POSIX systems "CoreFxPipe_&lt;name&gt;" in the
	/// directory TMPDIR names, "/tmp" without it (or the absolute path when the name starts with '/'),
	/// like .NET Core, and on Windows in the
	/// directory for temporary files (see PipeNative.cs). The number of server instances is not
	/// enforced: a second server of the same name takes the name from the first.
	/// </summary>
	public sealed class NamedPipeServerStream : PipeStream
	{
		/// <summary>As many server instances of the same name as the system allows.</summary>
		public const int MaxAllowedServerInstances = -1;

		private readonly string _pipeName;
		private bool _isConnected;

		public NamedPipeServerStream(string pipeName)
			: this(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0)
		{
		}

		public NamedPipeServerStream(string pipeName, PipeDirection direction)
			: this(pipeName, direction, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0)
		{
		}

		public NamedPipeServerStream(string pipeName, PipeDirection direction, int maxNumberOfServerInstances)
			: this(pipeName, direction, maxNumberOfServerInstances, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0)
		{
		}

		public NamedPipeServerStream(string pipeName, PipeDirection direction, int maxNumberOfServerInstances, PipeTransmissionMode transmissionMode)
			: this(pipeName, direction, maxNumberOfServerInstances, transmissionMode, PipeOptions.None, 0, 0)
		{
		}

		public NamedPipeServerStream(string pipeName, PipeDirection direction, int maxNumberOfServerInstances, PipeTransmissionMode transmissionMode, PipeOptions options)
			: this(pipeName, direction, maxNumberOfServerInstances, transmissionMode, options, 0, 0)
		{
		}

		/// <param name="inBufferSize">Hint for the system input buffer; 0 picks a default. The larger of the two sizes is used.</param>
		/// <param name="outBufferSize">Hint for the system output buffer; 0 picks a default.</param>
		public NamedPipeServerStream(string pipeName, PipeDirection direction, int maxNumberOfServerInstances, PipeTransmissionMode transmissionMode, PipeOptions options, int inBufferSize, int outBufferSize)
			: base(direction, transmissionMode)
		{
			ValidatePipeName(pipeName);
			if (maxNumberOfServerInstances < 1 && maxNumberOfServerInstances != MaxAllowedServerInstances)
			{
				throw new ArgumentOutOfRangeException("maxNumberOfServerInstances", "The number of server instances must be at least 1, or MaxAllowedServerInstances.");
			}
			if (inBufferSize < 0) throw new ArgumentOutOfRangeException("inBufferSize", "Non-negative number required.");
			if (outBufferSize < 0) throw new ArgumentOutOfRangeException("outBufferSize", "Non-negative number required.");
			// options are accepted for source compatibility; see PipeOptions
			_ = options;

			int bufferSize = inBufferSize > outBufferSize ? inBufferSize : outBufferSize;
			int status = PipeNative.ServerCreate(pipeName, (int)direction, (int)transmissionMode, maxNumberOfServerInstances, bufferSize, out PipeHandle? handle);
			if (status != PipeStatus.Ok) throw CreateException(status, pipeName);

			_pipeName = pipeName;
			SetHandle(handle, false);
		}

		/// <summary>Waits until a client connects. The stream can be read and written afterwards.</summary>
		public void WaitForConnection()
		{
			if (IsDisposed || Handle == null) throw new ObjectDisposedException(nameof(NamedPipeServerStream));
			if (_isConnected || IsConnected) throw new InvalidOperationException("Pipe is already connected.");

			int status = PipeNative.ServerWait(Handle);
			if (status != PipeStatus.Ok) throw CreateException(status, _pipeName);
			_isConnected = true;
			SetConnected(true);
		}

		/// <summary>
		/// Like <see cref="WaitForConnection"/>: waits on this thread and returns a completed task
		/// (see AsyncIO.cs). Prefer a worker thread when the caller must not block.
		/// </summary>
		public Task WaitForConnectionAsync()
		{
			WaitForConnection();
			return Task.CompletedTask;
		}

		public Task WaitForConnectionAsync(CancellationToken cancellationToken)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			WaitForConnection();
			return Task.CompletedTask;
		}

		/// <summary>Ends the current connection so another client can connect. Call <see cref="WaitForConnection"/> again afterwards.</summary>
		public void Disconnect()
		{
			if (IsDisposed || Handle == null) throw new ObjectDisposedException(nameof(NamedPipeServerStream));
			if (!_isConnected && !IsConnected) throw new InvalidOperationException("Pipe is not connected.");

			int status = PipeNative.ServerDisconnect(Handle);
			if (status != PipeStatus.Ok) throw CreateException(status, _pipeName);
			_isConnected = false;
			SetConnected(false);
		}
	}
}
