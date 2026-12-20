using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

// Asynchronous operations of sockets: operations that wait without a thread.
//
// How it works: an operation is tried at once. When it would have to wait, it is put in the queue of its
// socket (one queue for what waits for data or connections, one for what waits to send or to be connected),
// and one thread for all sockets, the engine, waits with il2x_socket_select until a socket with queued
// operations is ready. The engine then performs the operations and completes their tasks; the code that
// awaits them goes on on the thread pool.
//
// For that the socket of the system stops waiting by itself when its first asynchronous operation starts.
// The calls of the socket that wait (Receive, Send, Accept, Connect) then wait themselves, see Socket.cs.
//
// Deviations from .NET:
// - No SocketAsyncEventArgs, no Begin/End methods, no datagram operations, and SocketFlags other than None
//   are not supported.
// - Operations of one socket that wait are performed in the order in which they were started, receiving and
//   sending apart from each other, like in .NET.
// - A receive with an empty buffer completes at once instead of waiting for data.

namespace System.Net.Sockets
{
	/// <summary>An asynchronous operation of a socket that could not be completed at once.</summary>
	internal abstract class SocketOperation
	{
		internal readonly Socket Socket;

		// the queue of the socket; guarded by the lock of the engine
		internal SocketOperation? Next;
		internal bool Queued;

		internal CancellationToken Token;
		internal CancellationTokenRegistration Registration;

		// how the operation ended: 0 or a SocketError
		protected int Error;

		protected SocketOperation(Socket socket)
		{
			Socket = socket;
		}

		/// <summary>
		/// Tries the operation without waiting. Returns false when it has to wait (longer). Called with the
		/// lock of the engine held.
		/// </summary>
		internal abstract bool TryPerform(nint handle);

		/// <summary>Completes the task with what TryPerform found. Called without locks.</summary>
		internal abstract void Complete();

		/// <summary>Ends the task of an operation that is not performed: it was cancelled, or its socket closed.</summary>
		internal abstract void Fail(Exception exception);
	}

	internal abstract class SocketOperation<TResult> : SocketOperation
	{
		// the code that awaits never runs on the thread that completes the operation: that is the engine,
		// the thread that cancels or the one that closes the socket
		internal readonly Task<TResult> Promise = new Task<TResult>(TaskCreationOptions.RunContinuationsAsynchronously, null);

		protected TResult? Result;

		protected SocketOperation(Socket socket) : base(socket)
		{
		}

		internal override void Complete()
		{
			if (Error != 0) Promise.TrySetException(Socket.Failure(Error));
			else Promise.TrySetResult(Result!);
			Registration.Dispose();
		}

		internal override void Fail(Exception exception)
		{
			Promise.TrySetFromException(exception);
		}
	}

	internal sealed unsafe class ReceiveOperation : SocketOperation<int>
	{
		private readonly Memory<byte> _buffer;

		internal ReceiveOperation(Socket socket, Memory<byte> buffer) : base(socket)
		{
			_buffer = buffer;
		}

		internal override bool TryPerform(nint handle)
		{
			int received = 0;
			int error;
			fixed (byte* start = _buffer.Span)
			{
				error = SocketNative.Receive(handle, start, _buffer.Length, &received);
			}
			if (error == (int)SocketError.WouldBlock) return false;

			Error = error;
			Result = received;
			return true;
		}
	}

	internal sealed unsafe class SendOperation : SocketOperation<int>
	{
		private readonly ReadOnlyMemory<byte> _buffer;
		private int _sent;

		internal SendOperation(Socket socket, ReadOnlyMemory<byte> buffer) : base(socket)
		{
			_buffer = buffer;
		}

		internal override bool TryPerform(nint handle)
		{
			// all of the bytes are sent, in as many pieces as the system takes them
			int sent = 0;
			int error;
			fixed (byte* start = _buffer.Span)
			{
				error = SocketNative.Send(handle, start + _sent, _buffer.Length - _sent, &sent);
			}
			_sent += sent;
			if (error == (int)SocketError.WouldBlock || (error == 0 && _sent < _buffer.Length)) return false;

			Error = error;
			Result = _sent;
			return true;
		}
	}

	internal sealed unsafe class AcceptOperation : SocketOperation<Socket>
	{
		internal AcceptOperation(Socket socket) : base(socket)
		{
		}

		internal override bool TryPerform(nint handle)
		{
			nint accepted = SocketNative.InvalidHandle;
			SocketAddressNative remote = default;
			int error = SocketNative.Accept(handle, &accepted, &remote);
			if (error == (int)SocketError.WouldBlock) return false;

			Error = error;
			if (error == 0) Result = Socket.CreateAccepted(accepted, &remote);
			return true;
		}
	}

	internal sealed unsafe class ConnectOperation : SocketOperation<VoidTaskResult>
	{
		private SocketAddressNative _address;
		private bool _started;

		internal ConnectOperation(Socket socket, SocketAddressNative address) : base(socket)
		{
			_address = address;
		}

		internal override bool TryPerform(nint handle)
		{
			int error;
			if (!_started)
			{
				_started = true;
				fixed (SocketAddressNative* address = &_address)
				{
					error = SocketNative.Connect(handle, address);
				}
				if (error == (int)SocketError.WouldBlock) return false;
			}
			else
			{
				// the socket can be written to or has an error: the connection was made or could not be
				int pending = 0;
				error = SocketNative.GetOption(handle, (int)SocketOptionLevel.Socket, (int)SocketOptionName.Error, &pending);
				if (error == 0) error = pending;
			}

			Error = error;
			if (error == 0) Socket.SetConnected();
			return true;
		}
	}

	/// <summary>
	/// The thread that waits for the sockets with asynchronous operations that could not be completed at once,
	/// and what it works with. See the top of this file.
	/// </summary>
	internal static unsafe class SocketAsyncEngine
	{
		private const int Read = 1;
		private const int Write = 2;
		private const int Failed = 4;

		// how long the engine waits at a time when it cannot be woken up
		private const int PollMilliseconds = 5;

		private static readonly object s_lock = new object();
		private static readonly Action<object?> s_cancel = Cancel;

		// the sockets with queued operations; a socket knows its place (Socket.EngineIndex)
		private static Socket[] s_sockets = new Socket[16];
		private static int s_count;

		private static bool s_started;
		private static bool s_selecting; // the engine waits for sockets right now
		private static bool s_wakeSent;  // a byte that wakes the engine up is on its way

		// A connection of this program with itself: a byte sent on one end ends the wait of the engine,
		// which waits for the other end along with the sockets. Without it (a system without the loopback
		// address) the engine looks for new work every few milliseconds instead.
		private static Socket? s_wakeReader;
		private static Socket? s_wakeWriter;

		internal static object Lock => s_lock;

		/// <summary>
		/// Starts an operation: performs it when that is possible at once and its socket has no operations
		/// of the kind waiting, and hands it to the engine otherwise.
		/// </summary>
		internal static Task<TResult> Start<TResult>(SocketOperation<TResult> operation, bool write, CancellationToken cancellationToken)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<TResult>(cancellationToken);

			Socket socket = operation.Socket;
			bool done;
			lock (s_lock)
			{
				nint handle = socket.PrepareAsync();
				done = (write ? socket.WriteOperations : socket.ReadOperations) == null && operation.TryPerform(handle);
				if (!done) Enqueue(socket, operation, write);
			}

			if (done)
			{
				operation.Complete();
				return operation.Promise;
			}

			Wake();
			if (cancellationToken.CanBeCanceled)
			{
				operation.Token = cancellationToken;
				operation.Registration = cancellationToken.UnsafeRegister(s_cancel, operation);

				// completed before the registration was in place: nothing takes it back otherwise
				if (operation.Promise.IsCompleted) operation.Registration.Dispose();
			}
			return operation.Promise;
		}

		private static void Enqueue(Socket socket, SocketOperation operation, bool write)
		{
			operation.Queued = true;
			operation.Next = null;

			SocketOperation? last = write ? socket.WriteOperations : socket.ReadOperations;
			if (last == null)
			{
				if (write) socket.WriteOperations = operation;
				else socket.ReadOperations = operation;
			}
			else
			{
				while (last.Next != null) last = last.Next;
				last.Next = operation;
			}

			if (socket.EngineIndex < 0)
			{
				if (s_count == s_sockets.Length) Array.Resize(ref s_sockets, s_count * 2);
				socket.EngineIndex = s_count;
				s_sockets[s_count++] = socket;
			}
		}

		/// <summary>Takes an operation out of the queue of its socket. Returns false when it is not queued any more.</summary>
		private static bool Remove(SocketOperation operation)
		{
			if (!operation.Queued) return false;

			Socket socket = operation.Socket;
			if (!Unlink(ref socket.ReadOperations, operation)) Unlink(ref socket.WriteOperations, operation);
			operation.Queued = false;
			operation.Next = null;
			Forget(socket);
			return true;
		}

		private static bool Unlink(ref SocketOperation? first, SocketOperation operation)
		{
			if (first == operation)
			{
				first = operation.Next;
				return true;
			}
			for (SocketOperation? current = first; current != null; current = current.Next)
			{
				if (current.Next == operation)
				{
					current.Next = operation.Next;
					return true;
				}
			}
			return false;
		}

		/// <summary>Takes a socket without queued operations out of the list of the engine.</summary>
		private static void Forget(Socket socket)
		{
			int index = socket.EngineIndex;
			if (index < 0 || socket.ReadOperations != null || socket.WriteOperations != null) return;

			Socket last = s_sockets[--s_count];
			s_sockets[index] = last;
			last.EngineIndex = index;
			s_sockets[s_count] = null!;
			socket.EngineIndex = -1;
		}

		private static void Cancel(object? state)
		{
			var operation = (SocketOperation)state!;
			bool removed;
			lock (s_lock) removed = Remove(operation);
			if (removed) operation.Fail(new OperationCanceledException("The operation was canceled.", operation.Token));
		}

		/// <summary>
		/// Ends the operations of a socket that is being closed: their tasks fail with OperationAborted, like
		/// in .NET. Called before the socket of the system is closed.
		/// </summary>
		internal static void Abandon(Socket socket)
		{
			SocketOperation? reads;
			SocketOperation? writes;
			lock (s_lock)
			{
				reads = socket.ReadOperations;
				writes = socket.WriteOperations;
				socket.ReadOperations = null;
				socket.WriteOperations = null;
				for (SocketOperation? operation = reads; operation != null; operation = operation.Next) operation.Queued = false;
				for (SocketOperation? operation = writes; operation != null; operation = operation.Next) operation.Queued = false;
				Forget(socket);
			}
			if (reads == null && writes == null) return;

			// the engine may wait for the socket right now: it starts over without it
			Wake();
			FailAll(reads);
			FailAll(writes);
		}

		private static void FailAll(SocketOperation? operation)
		{
			while (operation != null)
			{
				SocketOperation? next = operation.Next;
				operation.Next = null;
				operation.Registration.Dispose();
				operation.Fail(new SocketException(SocketError.OperationAborted));
				operation = next;
			}
		}

		/// <summary>Has the engine look at the sockets again; starts it the first time.</summary>
		private static void Wake()
		{
			Socket? writer;
			lock (s_lock)
			{
				if (!s_started)
				{
					s_started = true;
					CreateWakeConnection();

					var thread = new Thread(Run);
					thread.IsBackground = true;
					thread.Name = "Sockets";
					thread.Start();
				}

				// the engine sleeps while there is nothing to wait for
				Monitor.Pulse(s_lock);

				writer = s_wakeWriter;
				if (!s_selecting || s_wakeSent || writer == null) return;
				s_wakeSent = true;
			}

			// one byte at a time is on its way: sending it never has to wait
			byte value = 1;
			int sent = 0;
			SocketNative.Send(writer.Handle, &value, 1, &sent);
		}

		private static void CreateWakeConnection()
		{
			Socket? listener = null;
			Socket? writer = null;
			Socket? reader = null;
			try
			{
				listener = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
				listener.Bind(new IPEndPoint(IPAddress.Loopback, 0));
				listener.Listen(1);

				writer = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
				writer.Connect(listener.LocalEndPoint!);
				reader = listener.Accept();

				// only the connection made here will do: any program of the machine can connect to the port
				var from = (IPEndPoint)reader.RemoteEndPoint!;
				var local = (IPEndPoint)writer.LocalEndPoint!;
				if (from.Port != local.Port || !from.Address.Equals(local.Address)) throw new SocketException(SocketError.ConnectionRefused);

				writer.NoDelay = true;
				int error = SocketNative.SetBlocking(reader.Handle, false);
				if (error != 0) throw new SocketException(error);

				s_wakeReader = reader;
				s_wakeWriter = writer;
			}
			catch (SocketException)
			{
				if (writer != null) writer.Dispose();
				if (reader != null) reader.Dispose();
			}
			finally
			{
				if (listener != null) listener.Dispose();
			}
		}

		private static void Run()
		{
			// what completes on this thread is never continued on it
			Thread.CurrentThread.ContinuationDepth = AwaitContinuation.NeverInline;

			var sockets = new Socket?[16];
			var handles = new nint[16];
			var events = new int[16];
			var completed = new List<SocketOperation>();

			while (true)
			{
				int count;
				bool wake;
				lock (s_lock)
				{
					while (s_count == 0) Monitor.Wait(s_lock);

					count = s_count;
					if (sockets.Length < count + 1)
					{
						sockets = new Socket?[count * 2];
						handles = new nint[count * 2];
						events = new int[count * 2];
					}
					for (int i = 0; i != count; ++i)
					{
						Socket socket = s_sockets[i];
						sockets[i] = socket;
						handles[i] = socket.Handle;
						events[i] = (socket.ReadOperations != null ? Read : 0) | (socket.WriteOperations != null ? Write : 0);
					}

					Socket? reader = s_wakeReader;
					wake = reader != null;
					if (wake)
					{
						handles[count] = reader!.Handle;
						events[count] = Read;
					}
					s_selecting = true;
				}

				int ready = 0;
				int error;
				fixed (nint* firstHandle = &handles[0])
				fixed (int* firstEvent = &events[0])
				{
					error = SocketNative.Select(firstHandle, firstEvent, wake ? count + 1 : count, wake ? -1 : PollMilliseconds, &ready);
				}

				lock (s_lock)
				{
					s_selecting = false;
					if (error == 0 && ready != 0)
					{
						if (wake && events[count] != 0) ReceiveWake(handles[count]);

						for (int i = 0; i != count; ++i)
						{
							int found = events[i];
							if (found == 0) continue;

							// operations that were cancelled or abandoned meanwhile are not in the queues any more
							Socket socket = sockets[i]!;
							if ((found & (Read | Failed)) != 0) Perform(socket, ref socket.ReadOperations, completed);
							if ((found & (Write | Failed)) != 0) Perform(socket, ref socket.WriteOperations, completed);
							Forget(socket);
						}
					}
				}
				for (int i = 0; i != count; ++i) sockets[i] = null;

				// A socket was closed while it was waited for, or the system is out of something: the next
				// round is without the socket, or a little later.
				if (error != 0)
				{
					AbandonClosed();
					Thread.Sleep(1);
				}

				for (int i = 0; i != completed.Count; ++i) completed[i].Complete();
				completed.Clear();
			}
		}

		/// <summary>Ends the operations of sockets that are closed, should any be left: closing a socket ends them itself.</summary>
		private static void AbandonClosed()
		{
			while (true)
			{
				Socket? closed = null;
				lock (s_lock)
				{
					for (int i = 0; i != s_count; ++i)
					{
						if (s_sockets[i].IsClosed)
						{
							closed = s_sockets[i];
							break;
						}
					}
				}
				if (closed == null) return;
				Abandon(closed);
			}
		}

		private static void ReceiveWake(nint handle)
		{
			byte* buffer = stackalloc byte[16];
			int received;
			do
			{
				received = 0;
			}
			while (SocketNative.Receive(handle, buffer, 16, &received) == 0 && received == 16);
			s_wakeSent = false;
		}

		/// <summary>Performs the operations of a queue, in their order, until one has to wait.</summary>
		private static void Perform(Socket socket, ref SocketOperation? first, List<SocketOperation> completed)
		{
			if (socket.IsClosed) return;

			nint handle = socket.Handle;
			SocketOperation? operation = first;
			while (operation != null && operation.TryPerform(handle))
			{
				SocketOperation? next = operation.Next;
				operation.Queued = false;
				operation.Next = null;
				completed.Add(operation);
				operation = next;
			}
			first = operation;
		}
	}

	public partial class Socket
	{
		// ---- for the engine; guarded by its lock ----

		internal SocketOperation? ReadOperations;
		internal SocketOperation? WriteOperations;
		internal int EngineIndex = -1;

		internal bool IsClosed => _closed != 0;

		/// <summary>
		/// Gets the socket ready for an asynchronous operation: from now on the socket of the system does not
		/// wait, and closing the socket tells the engine. Returns the handle. Called with the lock of the
		/// engine held.
		/// </summary>
		internal nint PrepareAsync()
		{
			// before the look at whether the socket is closed: Dispose marks the socket as closed and then
			// looks at this field, so one of the two sees the other
			if (Volatile.Read(ref s_abandon) == null) Interlocked.CompareExchange(ref s_abandon, new Action<Socket>(SocketAsyncEngine.Abandon), null);

			nint handle = OpenHandle();
			if (!_nativeNonBlocking)
			{
				int error = SocketNative.SetBlocking(handle, false);
				if (error != 0) throw Failure(error);
				_nativeNonBlocking = true;
			}
			return handle;
		}

		/// <summary>The socket of a connection that an asynchronous Accept took.</summary>
		internal unsafe Socket CreateAccepted(nint handle, SocketAddressNative* remote)
		{
			// where the socket of a connection takes after the one that listens, it would not wait either
			SocketNative.SetBlocking(handle, true);
			return new Socket(handle, this, SocketAddressNative.ToEndPoint(remote));
		}

		internal void SetConnected()
		{
			_isConnected = true;
			_isBound = true;
			_remoteEndPoint = null;
		}

		// ---- servers ----

		/// <summary>A task for the socket of the next connection.</summary>
		public Task<Socket> AcceptAsync() => AcceptAsyncCore(CancellationToken.None);

		public ValueTask<Socket> AcceptAsync(CancellationToken cancellationToken) => new ValueTask<Socket>(AcceptAsyncCore(cancellationToken));

		private Task<Socket> AcceptAsyncCore(CancellationToken cancellationToken)
		{
			OpenHandle();
			if (!_isBound) throw new InvalidOperationException("You must call the Bind method before performing this operation.");
			if (!_isListening) throw new InvalidOperationException("You must call the Listen method before performing this operation.");
			return SocketAsyncEngine.Start(new AcceptOperation(this), false, cancellationToken);
		}

		// ---- clients ----

		public Task ConnectAsync(EndPoint remoteEP) => ConnectAsyncCore(remoteEP, CancellationToken.None);

		public ValueTask ConnectAsync(EndPoint remoteEP, CancellationToken cancellationToken) => new ValueTask(ConnectAsyncCore(remoteEP, cancellationToken));

		public Task ConnectAsync(IPAddress address, int port) => ConnectAsyncCore(ToEndPoint(address, port), CancellationToken.None);

		public ValueTask ConnectAsync(IPAddress address, int port, CancellationToken cancellationToken) => new ValueTask(ConnectAsyncCore(ToEndPoint(address, port), cancellationToken));

		public Task ConnectAsync(IPAddress[] addresses, int port) => ConnectAsyncCore(addresses, port, CancellationToken.None);

		public ValueTask ConnectAsync(IPAddress[] addresses, int port, CancellationToken cancellationToken) => new ValueTask(ConnectAsyncCore(addresses, port, cancellationToken));

		/// <summary>Connects to the first address of the host that takes the connection.</summary>
		public Task ConnectAsync(string host, int port) => ConnectAsyncCore(host, port, CancellationToken.None);

		public ValueTask ConnectAsync(string host, int port, CancellationToken cancellationToken) => new ValueTask(ConnectAsyncCore(host, port, cancellationToken));

		private static IPEndPoint ToEndPoint(IPAddress address, int port)
		{
			if (address == null) throw new ArgumentNullException("address");
			return new IPEndPoint(address, port);
		}

		private Task ConnectAsyncCore(EndPoint remoteEP, CancellationToken cancellationToken)
		{
			OpenHandle();
			if (remoteEP == null) throw new ArgumentNullException("remoteEP");
			if (_isDisconnected) throw new InvalidOperationException("Once the socket has been disconnected, it cannot be connected again.");
			if (_isListening) throw new InvalidOperationException("You may not perform this operation after calling the Listen method.");
			if (_isConnected) throw new SocketException(SocketError.IsConnected);

			return SocketAsyncEngine.Start(new ConnectOperation(this, ToNative(remoteEP, "remoteEP")), true, cancellationToken);
		}

		private Task ConnectAsyncCore(IPAddress[] addresses, int port, CancellationToken cancellationToken)
		{
			if (addresses == null) throw new ArgumentNullException("addresses");
			if (addresses.Length == 0) throw new ArgumentException("The number of specified IP addresses has to be greater than 0.", "addresses");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");
			return ConnectToFirstAsync(addresses, port, cancellationToken);
		}

		private Task ConnectAsyncCore(string host, int port, CancellationToken cancellationToken)
		{
			if (host == null) throw new ArgumentNullException("host");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");

			IPAddress? address;
			if (IPAddress.TryParse(host, out address)) return ConnectAsyncCore(new IPEndPoint(address!, port), cancellationToken);
			return ConnectToHostAsync(host, port, cancellationToken);
		}

		private async Task ConnectToHostAsync(string host, int port, CancellationToken cancellationToken)
		{
			IPAddress[] addresses = await Dns.GetHostAddressesAsync(host, cancellationToken).ConfigureAwait(false);
			await ConnectToFirstAsync(addresses, port, cancellationToken).ConfigureAwait(false);
		}

		private async Task ConnectToFirstAsync(IPAddress[] addresses, int port, CancellationToken cancellationToken)
		{
			SocketException? last = null;
			bool dualMode = _addressFamily == AddressFamily.InterNetworkV6 && DualMode;
			for (int i = 0; i < addresses.Length; ++i)
			{
				IPAddress address = addresses[i];
				if (address.AddressFamily != _addressFamily && !(dualMode && address.AddressFamily == AddressFamily.InterNetwork)) continue;
				try
				{
					await ConnectAsyncCore(new IPEndPoint(address, port), cancellationToken).ConfigureAwait(false);
					return;
				}
				catch (SocketException exception)
				{
					last = exception;
				}
			}
			throw last ?? new SocketException(SocketError.AddressFamilyNotSupported);
		}

		// ---- data ----

		/// <summary>A task for the number of bytes received: at least one, and 0 when the other side has closed the connection.</summary>
		public Task<int> ReceiveAsync(ArraySegment<byte> buffer) => ReceiveAsync(buffer, SocketFlags.None);

		public Task<int> ReceiveAsync(ArraySegment<byte> buffer, SocketFlags socketFlags)
		{
			if (buffer.Array == null) throw new ArgumentNullException("buffer.Array");
			CheckFlags(socketFlags);
			OpenHandle();
			return SocketAsyncEngine.Start(new ReceiveOperation(this, buffer), false, CancellationToken.None);
		}

		public ValueTask<int> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) => ReceiveAsync(buffer, SocketFlags.None, cancellationToken);

		public ValueTask<int> ReceiveAsync(Memory<byte> buffer, SocketFlags socketFlags, CancellationToken cancellationToken = default)
		{
			CheckFlags(socketFlags);
			OpenHandle();
			Task<int> task = SocketAsyncEngine.Start(new ReceiveOperation(this, buffer), false, cancellationToken);
			return task.IsCompletedSuccessfully ? new ValueTask<int>(task.Result) : new ValueTask<int>(task);
		}

		/// <summary>A task for the number of bytes sent, which is all of them.</summary>
		public Task<int> SendAsync(ArraySegment<byte> buffer) => SendAsync(buffer, SocketFlags.None);

		public Task<int> SendAsync(ArraySegment<byte> buffer, SocketFlags socketFlags)
		{
			if (buffer.Array == null) throw new ArgumentNullException("buffer.Array");
			CheckFlags(socketFlags);
			OpenHandle();
			return SocketAsyncEngine.Start(new SendOperation(this, buffer), true, CancellationToken.None);
		}

		public ValueTask<int> SendAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) => SendAsync(buffer, SocketFlags.None, cancellationToken);

		public ValueTask<int> SendAsync(ReadOnlyMemory<byte> buffer, SocketFlags socketFlags, CancellationToken cancellationToken = default)
		{
			CheckFlags(socketFlags);
			OpenHandle();
			Task<int> task = SocketAsyncEngine.Start(new SendOperation(this, buffer), true, cancellationToken);
			return task.IsCompletedSuccessfully ? new ValueTask<int>(task.Result) : new ValueTask<int>(task);
		}
	}

	public partial class NetworkStream
	{
		/// <summary>A task for the number of bytes read: 0 when the other side has closed the connection. Waits without a thread.</summary>
		public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			ValidateBufferArguments(buffer, offset, count);
			return ReadAsyncCore(new Memory<byte>(buffer, offset, count), cancellationToken);
		}

		public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
		{
			return new ValueTask<int>(ReadAsyncCore(buffer, cancellationToken));
		}

		private Task<int> ReadAsyncCore(Memory<byte> buffer, CancellationToken cancellationToken)
		{
			ThrowIfDisposed();
			if (!_readable) throw new InvalidOperationException("The stream does not support reading.");
			return ReceiveAsync(buffer, cancellationToken);
		}

		private async Task<int> ReceiveAsync(Memory<byte> buffer, CancellationToken cancellationToken)
		{
			try
			{
				return await _socket.ReceiveAsync(buffer, SocketFlags.None, cancellationToken).ConfigureAwait(false);
			}
			catch (SocketException exception)
			{
				throw new IOException("Unable to read data from the transport connection: " + exception.Message + ".", exception);
			}
		}

		/// <summary>A task that completes when all of the bytes are sent.</summary>
		public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			ValidateBufferArguments(buffer, offset, count);
			return WriteAsyncCore(new ReadOnlyMemory<byte>(buffer, offset, count), cancellationToken);
		}

		public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
		{
			return new ValueTask(WriteAsyncCore(buffer, cancellationToken));
		}

		private Task WriteAsyncCore(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken)
		{
			ThrowIfDisposed();
			if (!_writeable) throw new InvalidOperationException("The stream does not support writing.");
			return SendAsync(buffer, cancellationToken);
		}

		private async Task SendAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken)
		{
			try
			{
				await _socket.SendAsync(buffer, SocketFlags.None, cancellationToken).ConfigureAwait(false);
			}
			catch (SocketException exception)
			{
				throw new IOException("Unable to write data to the transport connection: " + exception.Message + ".", exception);
			}
		}

		/// <summary>Does nothing: written data is handed to the socket at once.</summary>
		public override Task FlushAsync(CancellationToken cancellationToken)
		{
			return cancellationToken.IsCancellationRequested ? Task.FromCanceled(cancellationToken) : Task.CompletedTask;
		}
	}

	public partial class TcpListener
	{
		/// <summary>A task for the socket of the next connection.</summary>
		public Task<Socket> AcceptSocketAsync() => AcceptSocketAsync(CancellationToken.None).AsTask();

		public ValueTask<Socket> AcceptSocketAsync(CancellationToken cancellationToken)
		{
			if (!_active) throw new InvalidOperationException("Not listening. You must call the Start() method before calling this method.");
			return _serverSocket!.AcceptAsync(cancellationToken);
		}

		/// <summary>A task for the next connection.</summary>
		public Task<TcpClient> AcceptTcpClientAsync() => AcceptTcpClientAsync(CancellationToken.None).AsTask();

		public ValueTask<TcpClient> AcceptTcpClientAsync(CancellationToken cancellationToken)
		{
			if (!_active) throw new InvalidOperationException("Not listening. You must call the Start() method before calling this method.");
			return new ValueTask<TcpClient>(AcceptClientAsync(_serverSocket!, cancellationToken));
		}

		private static async Task<TcpClient> AcceptClientAsync(Socket server, CancellationToken cancellationToken)
		{
			return new TcpClient(await server.AcceptAsync(cancellationToken).ConfigureAwait(false));
		}
	}

	public partial class TcpClient
	{
		public Task ConnectAsync(IPEndPoint remoteEP) => ConnectAsync(remoteEP, CancellationToken.None).AsTask();

		public ValueTask ConnectAsync(IPEndPoint remoteEP, CancellationToken cancellationToken)
		{
			ThrowIfDisposed();
			if (remoteEP == null) throw new ArgumentNullException("remoteEP");
			return new ValueTask(ConnectAsyncCore(new IPAddress[] { remoteEP.Address }, remoteEP.Port, true, cancellationToken));
		}

		public Task ConnectAsync(IPAddress address, int port) => ConnectAsync(address, port, CancellationToken.None).AsTask();

		public ValueTask ConnectAsync(IPAddress address, int port, CancellationToken cancellationToken)
		{
			ThrowIfDisposed();
			if (address == null) throw new ArgumentNullException("address");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");
			return new ValueTask(ConnectAsyncCore(new IPAddress[] { address }, port, true, cancellationToken));
		}

		public Task ConnectAsync(IPAddress[] addresses, int port) => ConnectAsync(addresses, port, CancellationToken.None).AsTask();

		public ValueTask ConnectAsync(IPAddress[] addresses, int port, CancellationToken cancellationToken)
		{
			ThrowIfDisposed();
			if (addresses == null) throw new ArgumentNullException("ipAddresses");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");
			if (_active) throw new SocketException(SocketError.IsConnected);
			return new ValueTask(ConnectAsyncCore(addresses, port, false, cancellationToken));
		}

		/// <summary>Connects to the first address of the host that takes the connection.</summary>
		public Task ConnectAsync(string host, int port) => ConnectAsync(host, port, CancellationToken.None).AsTask();

		public ValueTask ConnectAsync(string host, int port, CancellationToken cancellationToken)
		{
			ThrowIfDisposed();
			if (host == null) throw new ArgumentNullException("hostname");
			if (port < IPEndPoint.MinPort || port > IPEndPoint.MaxPort) throw new ArgumentOutOfRangeException("port");
			if (_active) throw new SocketException(SocketError.IsConnected);
			return new ValueTask(ConnectToHostAsync(host, port, cancellationToken));
		}

		private async Task ConnectToHostAsync(string host, int port, CancellationToken cancellationToken)
		{
			IPAddress? literal;
			IPAddress[] addresses = IPAddress.TryParse(host, out literal)
				? new IPAddress[] { literal! }
				: await Dns.GetHostAddressesAsync(host, cancellationToken).ConfigureAwait(false);
			await ConnectAsyncCore(addresses, port, false, cancellationToken).ConfigureAwait(false);
		}

		/// <param name="single">One address that was given as such: it is not left out for its family.</param>
		private async Task ConnectAsyncCore(IPAddress[] addresses, int port, bool single, CancellationToken cancellationToken)
		{
			// with a socket: only the addresses it can reach
			if (_clientSocket != null || single)
			{
				if (_clientSocket == null)
				{
					_clientSocket = CreateSocket(_family);
					_family = _clientSocket.AddressFamily;
				}
				if (single) await _clientSocket.ConnectAsync(new IPEndPoint(addresses[0], port), cancellationToken).ConfigureAwait(false);
				else await _clientSocket.ConnectAsync(addresses, port, cancellationToken).ConfigureAwait(false);
				_active = true;
				return;
			}

			// without one: a socket of its own for every address, kept when the connection is made
			SocketException? last = null;
			for (int i = 0; i < addresses.Length; ++i)
			{
				IPAddress address = addresses[i];
				if (_family != AddressFamily.Unknown && address.AddressFamily != _family) continue;

				Socket? socket = null;
				try
				{
					socket = CreateSocket(_family);
					await socket.ConnectAsync(new IPEndPoint(address, port), cancellationToken).ConfigureAwait(false);
					_clientSocket = socket;
					_family = socket.AddressFamily;
					_active = true;
					return;
				}
				catch (SocketException exception)
				{
					last = exception;
					if (socket != null) socket.Close();
				}
			}
			throw last ?? new SocketException(SocketError.NotConnected);
		}
	}
}

namespace System.Net
{
	public static partial class Dns
	{
		// Deviation from .NET on some systems: the lookups themselves have no asynchronous form here. They
		// run on the thread pool, where one that takes long holds a thread of the pool.

		public static Task<IPAddress[]> GetHostAddressesAsync(string hostNameOrAddress)
		{
			if (hostNameOrAddress == null) throw new ArgumentNullException("hostNameOrAddress");
			return Task.Run(() => GetHostAddresses(hostNameOrAddress));
		}

		public static Task<IPAddress[]> GetHostAddressesAsync(string hostNameOrAddress, CancellationToken cancellationToken)
		{
			if (hostNameOrAddress == null) throw new ArgumentNullException("hostNameOrAddress");
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<IPAddress[]>(cancellationToken);
			return Task.Run(() => GetHostAddresses(hostNameOrAddress)).WaitAsync(cancellationToken);
		}

		public static Task<IPHostEntry> GetHostEntryAsync(string hostNameOrAddress)
		{
			if (hostNameOrAddress == null) throw new ArgumentNullException("hostNameOrAddress");
			return Task.Run(() => GetHostEntry(hostNameOrAddress));
		}

		public static Task<IPHostEntry> GetHostEntryAsync(string hostNameOrAddress, CancellationToken cancellationToken)
		{
			if (hostNameOrAddress == null) throw new ArgumentNullException("hostNameOrAddress");
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<IPHostEntry>(cancellationToken);
			return Task.Run(() => GetHostEntry(hostNameOrAddress)).WaitAsync(cancellationToken);
		}
	}
}
