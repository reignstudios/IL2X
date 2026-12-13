using System.Threading;
using System.Threading.Tasks;

namespace System.IO.Pipes
{
	/// <summary>
	/// The client end of a named pipe: connects to a server of this machine, then reads and writes.
	/// Deviations from .NET: see <see cref="PipeStream"/>. Only the local machine is supported
	/// (serverName must be "."); connecting to a remote server is not supported.
	/// </summary>
	public sealed unsafe class NamedPipeClientStream : PipeStream
	{
		private readonly string _pipeName;

		public NamedPipeClientStream(string pipeName)
			: this(".", pipeName, PipeDirection.InOut, PipeOptions.None)
		{
		}

		public NamedPipeClientStream(string serverName, string pipeName)
			: this(serverName, pipeName, PipeDirection.InOut, PipeOptions.None)
		{
		}

		public NamedPipeClientStream(string serverName, string pipeName, PipeDirection direction)
			: this(serverName, pipeName, direction, PipeOptions.None)
		{
		}

		public NamedPipeClientStream(string serverName, string pipeName, PipeDirection direction, PipeOptions options)
			: base(direction, PipeTransmissionMode.Byte)
		{
			ValidatePipeName(pipeName);
			if (serverName == null) throw new ArgumentNullException("serverName");
			if (serverName.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "serverName");
			if (serverName != ".")
			{
				throw new PlatformNotSupportedException("Connecting to a named pipe on another machine is not supported. Use serverName \".\" for the local machine.");
			}
			_ = options;
			_pipeName = pipeName;
		}

		/// <summary>Connects to the server. Waits without a limit when the pipe is busy.</summary>
		public void Connect() => Connect(Timeout.Infinite);

		/// <summary>Connects to the server. <paramref name="timeout"/> is how long to wait in milliseconds when the pipe is busy; 0 tries once.</summary>
		public void Connect(int timeout)
		{
			if (IsDisposed) throw new ObjectDisposedException(nameof(NamedPipeClientStream));
			if (Handle != null) throw new InvalidOperationException("Pipe is already connected.");
			if (timeout < Timeout.Infinite) throw new ArgumentOutOfRangeException("timeout", "Timeout must be Timeout.Infinite or a non-negative number of milliseconds.");

			void* handle;
			int status;
			fixed (char* chars = &_pipeName.GetRawStringData())
			{
				status = PipeNative.ClientConnect(chars, _pipeName.Length, (int)Direction, timeout, &handle);
			}
			if (status != PipeStatus.Ok) throw CreateException(status, _pipeName);
			SetHandle(handle, true);
		}

		/// <summary>
		/// Like <see cref="Connect()"/>: waits on this thread and returns a completed task (see AsyncIO.cs).
		/// </summary>
		public Task ConnectAsync()
		{
			Connect();
			return Task.CompletedTask;
		}

		public Task ConnectAsync(int timeout)
		{
			Connect(timeout);
			return Task.CompletedTask;
		}

		public Task ConnectAsync(CancellationToken cancellationToken)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			Connect();
			return Task.CompletedTask;
		}

		public Task ConnectAsync(int timeout, CancellationToken cancellationToken)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			Connect(timeout);
			return Task.CompletedTask;
		}
	}
}
