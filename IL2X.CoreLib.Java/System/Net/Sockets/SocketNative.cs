using System.Collections.Generic;
using System.Threading;
using IL2X.Java.Lang;
using IL2X.Java.Net;
using IL2X.Runtime;

// The sockets of the Java target: the functions the classes of System.Net.Sockets call, under the names the
// C library has for the functions of its runtime (il2x_socket.c), written over the channels of java.nio.
//
// How it works:
// - A socket is a channel of Java: a SocketChannel for a connection, a ServerSocketChannel for a socket that
//   listens, a DatagramChannel for datagrams. A stream socket begins as a SocketChannel; Bind replaces it with
//   a ServerSocketChannel (Java has no socket that is bound first and listens later), and a Connect of a bound
//   socket replaces that with a SocketChannel bound to the same address.
// - Every channel is one that does not wait. A call of a socket that waits (the default) waits here, with a
//   selector, until the channel is ready, and tries again. That is what gives Poll, Select, the time limits
//   and the end of a wait when the socket is closed, none of which a waiting channel of Java has.
// - What Java throws is caught here and returned as a value of SocketError, as the functions of C return it.
//
// What differs from a socket of the system is in SPEC.md ("Programs of the Java target").

namespace System.Net.Sockets
{
	/// <summary>An address with a port, as the functions of <see cref="SocketNative"/> take and return it.</summary>
	internal struct SocketAddressNative
	{
		internal IPAddress? Address;
		internal int Port;

		internal static SocketAddressNative Create(IPAddress address, int port)
		{
			SocketAddressNative native = default;
			native.Address = address;
			native.Port = port;
			return native;
		}

		internal static IPAddress ToAddress(SocketAddressNative native) => native.Address ?? IPAddress.Any;

		internal static IPEndPoint ToEndPoint(SocketAddressNative native) => new IPEndPoint(ToAddress(native), native.Port);
	}

	/// <summary>A socket of the Java target: its channel and what the channel does not keep.</summary>
	internal sealed class SocketHandle
	{
		private static int s_lastId;

		/// <summary>A number of the socket, for <see cref="Socket.Handle"/>.</summary>
		internal readonly int Id = Interlocked.Increment(ref s_lastId);

		internal readonly int Family;
		internal readonly bool Datagram;

		/// <summary>A SocketChannel, a ServerSocketChannel (<see cref="Listens"/>) or a DatagramChannel.</summary>
		internal SelectableChannel? Channel;
		internal bool Listens;
		internal volatile bool Closed;

		/// <summary>Whether the calls of the socket wait.</summary>
		internal volatile bool Blocking = true;

		/// <summary>A connection is being made; <see cref="ConnectError"/> is how the last one ended until it is asked for.</summary>
		internal volatile bool Connecting;
		internal int ConnectError;

		/// <summary>Milliseconds, 0 for no limit.</summary>
		internal int ReceiveTimeout;
		internal int SendTimeout;

		/// <summary>A socket for IPv6 that does not talk to IPv4 addresses. A channel of Java always does: the socket refuses them itself.</summary>
		internal bool V6Only;

		/// <summary>The options the program set, three numbers each (level, name, value): a channel that replaces this one gets them again.</summary>
		internal List<int>? Options;

		/// <summary>
		/// A connection a listener for IPv6 alone has taken already, to see whether it is one for it (see
		/// <see cref="SocketNative.Screen"/>); null when there is none.
		/// </summary>
		internal SocketChannel? Taken;

		/// <summary>Shutdown ended the sending: a channel of Java calls itself closed when it is written to after that.</summary>
		internal bool SendEnded;

		/// <summary>A datagram that was read to see whether one is there or how long it is: -1 when there is none.</summary>
		internal byte[]? Pending;
		internal int PendingLength = -1;
		internal JavaSocketAddress? PendingFrom;

		internal List<SocketMembership>? Memberships;
		internal JavaNetworkInterface? MulticastInterface;

		/// <summary>The selectors that wait for the socket right now: closing it ends their waits.</summary>
		internal List<Selector>? Waiters;

		internal SocketHandle(int family, bool datagram)
		{
			Family = family;
			Datagram = datagram;
		}
	}

	/// <summary>A multicast group a datagram socket has joined.</summary>
	internal sealed class SocketMembership
	{
		internal readonly IPAddress Group;
		internal readonly int InterfaceIndex;
		internal readonly MembershipKey Key;

		internal SocketMembership(IPAddress group, int interfaceIndex, MembershipKey key)
		{
			Group = group;
			InterfaceIndex = interfaceIndex;
			Key = key;
		}
	}

	/// <summary>
	/// The functions behind sockets. Every function that can fail returns 0 or a value of <see cref="SocketError"/>.
	/// </summary>
	internal static class SocketNative
	{
		/// <summary>The handle of a socket that is closed, or was never created.</summary>
		internal const SocketHandle? InvalidHandle = null;

		private const int IPv4 = (int)AddressFamily.InterNetwork;
		private const int IPv6 = (int)AddressFamily.InterNetworkV6;

		// what a wait is for; the numbers of il2x_socket_select
		private const int Read = 1;
		private const int Write = 2;
		private const int Failed = 4;

		/// <summary>The longest datagram the internet protocol has.</summary>
		private const int DatagramCapacity = 65536;

		private static readonly byte[] s_empty = new byte[0];

		// ---- what Java throws ----

		/// <summary>The error a failure of Java stands for; <paramref name="fallback"/> when Java does not say more than that something failed.</summary>
		private static int ErrorOf(JavaRuntimeException exception, SocketError fallback)
		{
			object thrown = exception.Thrown;
			string message = exception.JavaMessage;

			if (thrown is ConnectException) return (int)(message.Contains("timed out") ? SocketError.TimedOut : SocketError.ConnectionRefused);
			if (thrown is BindException)
			{
				if (message.Contains("in use")) return (int)SocketError.AddressAlreadyInUse;
				if (message.Contains("ermission")) return (int)SocketError.AccessDenied;
				return (int)SocketError.AddressNotAvailable;
			}
			if (thrown is NoRouteToHostException) return (int)SocketError.HostUnreachable;
			if (thrown is PortUnreachableException) return (int)SocketError.ConnectionReset;
			if (thrown is UnknownHostException) return (int)SocketError.HostNotFound;
			if (thrown is SocketTimeoutException) return (int)SocketError.TimedOut;
			if (thrown is ClosedChannelException) return (int)SocketError.OperationAborted;
			if (thrown is NotYetConnectedException) return (int)SocketError.NotConnected;
			if (thrown is AlreadyConnectedException) return (int)SocketError.IsConnected;
			if (thrown is ConnectionPendingException) return (int)SocketError.AlreadyInProgress;
			if (thrown is UnresolvedAddressException || thrown is UnsupportedAddressTypeException) return (int)SocketError.AddressFamilyNotSupported;
			if (thrown is AlreadyBoundException || thrown is NotYetBoundException || thrown is IllegalArgumentException || thrown is IllegalStateException) return (int)SocketError.InvalidArgument;

			// the texts Java has for the errors of the system; a text of the system itself is in its language and tells nothing here
			if (message.Contains("reset") || message.Contains("forcibly closed") || message.Contains("Broken pipe")) return (int)SocketError.ConnectionReset;
			if (message.Contains("abort")) return (int)SocketError.ConnectionAborted;
			if (message.Contains("refused")) return (int)SocketError.ConnectionRefused;
			if (message.Contains("timed out")) return (int)SocketError.TimedOut;
			if (message.Contains("Network is unreachable")) return (int)SocketError.NetworkUnreachable;
			if (message.Contains("No route to host")) return (int)SocketError.HostUnreachable;
			if (message.Contains("in use")) return (int)SocketError.AddressAlreadyInUse;
			if (message.Contains("Cannot assign")) return (int)SocketError.AddressNotAvailable;
			if (message.Contains("ermission denied")) return (int)SocketError.AccessDenied;
			if (message.Contains("too long") || message.Contains("larger than")) return (int)SocketError.MessageSize;
			if (message.Contains("Address family")) return (int)SocketError.AddressFamilyNotSupported;
			if (message.Contains("not connected")) return (int)SocketError.NotConnected;
			return (int)fallback;
		}

		// ---- addresses ----

		private static InetAddress ToJava(IPAddress address)
		{
			byte[] bytes = address.GetAddressBytes();
			if (bytes.Length == 16)
			{
				long scope = address.ScopeId;
				if (scope != 0) return Inet6Address.GetByAddress(null, bytes, (int)scope);
			}
			return InetAddress.GetByAddress(bytes);
		}

		private static JavaSocketAddress ToJava(SocketAddressNative address)
		{
			return InetSocketAddress.Create(ToJava(SocketAddressNative.ToAddress(address)), address.Port);
		}

		/// <summary>An address of Java as .NET knows it.</summary>
		internal static IPAddress FromJava(InetAddress address)
		{
			byte[] bytes = address.GetAddress();
			if (bytes.Length == 16 && address is Inet6Address six) return new IPAddress(bytes, (long)(uint)six.GetScopeId());
			return new IPAddress(bytes);
		}

		/// <summary>
		/// An address a channel reports, in the family of its socket. Java shows an IPv4 address as one where a
		/// socket for IPv6 of the system shows it in its IPv6 form, and the address of all interfaces in its
		/// IPv6 form where the socket is one for IPv4.
		/// </summary>
		private static SocketAddressNative FromJava(SocketHandle handle, JavaSocketAddress? address)
		{
			var inet = (InetSocketAddress)address!;
			IPAddress result = FromJava(inet.GetAddress());
			if (handle.Family == IPv6 && result.AddressFamily == AddressFamily.InterNetwork) result = result.MapToIPv6();
			else if (handle.Family == IPv4 && result.AddressFamily == AddressFamily.InterNetworkV6)
			{
				result = result.IsIPv4MappedToIPv6 ? result.MapToIPv4() : IPAddress.Any;
			}
			return SocketAddressNative.Create(result, inet.GetPort());
		}

		/// <summary>Whether a socket can use an address: 0 or the error.</summary>
		private static int Check(SocketHandle handle, SocketAddressNative address)
		{
			IPAddress target = SocketAddressNative.ToAddress(address);
			if ((int)target.AddressFamily != handle.Family) return (int)SocketError.AddressFamilyNotSupported;
			if (handle.V6Only && target.IsIPv4MappedToIPv6) return (int)SocketError.NetworkUnreachable;
			return 0;
		}

		/// <summary>Whether the other side of a connection is of the other version of the protocol than the socket is for.</summary>
		private static bool IsForeign(SocketHandle handle, JavaSocketAddress? remote)
		{
			if (remote == null) return false;
			int length = ((InetSocketAddress)remote).GetAddress().GetAddress().Length;
			if (handle.Family == IPv4) return length == 16;
			return handle.V6Only && length == 4;
		}

		// ---- creating and closing ----

		private static int s_hasIPv6; // 0 not known yet, 1 yes, 2 no

		private static bool HasIPv6()
		{
			if (s_hasIPv6 == 0)
			{
				bool has;
				try
				{
					DatagramChannel.Open(ProtocolFamily.IPv6).Close();
					has = true;
				}
				catch (JavaRuntimeException)
				{
					has = false;
				}
				catch (NotSupportedException)
				{
					has = false;
				}
				s_hasIPv6 = has ? 1 : 2;
			}
			return s_hasIPv6 == 1;
		}

		private static ProtocolFamily FamilyOf(SocketHandle handle) => handle.Family == IPv6 ? ProtocolFamily.IPv6 : ProtocolFamily.IPv4;

		/// <summary>A new channel for a connection, with the options the program has set so far.</summary>
		private static SocketChannel OpenStream(SocketHandle handle)
		{
			SocketChannel channel = SocketChannel.Open(FamilyOf(handle));
			channel.ConfigureBlocking(false);
			Replay(handle, channel);
			return channel;
		}

		internal static int Create(int family, int type, int protocol, out SocketHandle? socket)
		{
			socket = null;
			if (family != IPv4 && family != IPv6) return (int)SocketError.AddressFamilyNotSupported;

			bool datagram;
			if (type == (int)SocketType.Stream)
			{
				if (protocol != (int)ProtocolType.Tcp && protocol != 0) return (int)SocketError.ProtocolNotSupported;
				datagram = false;
			}
			else if (type == (int)SocketType.Dgram)
			{
				if (protocol != (int)ProtocolType.Udp && protocol != 0) return (int)SocketError.ProtocolNotSupported;
				datagram = true;
			}
			else return (int)SocketError.SocketNotSupported;

			if (family == IPv6 && !HasIPv6()) return (int)SocketError.AddressFamilyNotSupported;

			var handle = new SocketHandle(family, datagram);
			handle.V6Only = family == IPv6;
			try
			{
				if (datagram)
				{
					DatagramChannel channel = DatagramChannel.Open(FamilyOf(handle));
					channel.ConfigureBlocking(false);
					handle.Channel = channel;
				}
				else handle.Channel = OpenStream(handle);
			}
			catch (JavaRuntimeException exception)
			{
				return ErrorOf(exception, SocketError.SocketError);
			}
			catch (NotSupportedException)
			{
				return (int)SocketError.AddressFamilyNotSupported;
			}
			socket = handle;
			return 0;
		}

		internal static int Close(SocketHandle? socket)
		{
			if (socket == null) return 0;

			Selector[]? waiters = null;
			SelectableChannel? channel;
			SocketChannel? taken;
			lock (socket)
			{
				if (socket.Closed) return 0;
				socket.Closed = true;
				channel = socket.Channel;
				taken = socket.Taken;
				socket.Taken = null;
				if (socket.Waiters != null && socket.Waiters.Count != 0) waiters = socket.Waiters.ToArray();
			}

			try
			{
				if (channel != null) channel.Close();
				if (taken != null) taken.Close();
			}
			catch (JavaRuntimeException)
			{
			}

			// a thread that waits for the socket would not notice: Java ends no wait of a selector for a channel that is closed
			if (waiters != null)
			{
				for (int i = 0; i < waiters.Length; ++i) waiters[i].Wakeup();

				// And Java gives the socket back to the system only when the last selector that waited for it
				// has forgotten it, which the waiting thread does when its wait ends (RemoveWaiter). Until
				// then a listener still takes connections: a program that closed one and connected to its
				// port at once got a connection that was then reset, and not the refusal. So the close is
				// over when those waits are, as it is for the program on the other targets.
				long started = Environment.TickCount64;
				lock (socket)
				{
					while (socket.Waiters != null && socket.Waiters.Count != 0)
					{
						long left = CloseWaitsFor - (Environment.TickCount64 - started);
						if (left <= 0) break;
						Monitor.Wait(socket, (int)left);
					}
				}
			}
			return 0;
		}

		/// <summary>How long a close waits for the threads that wait for the socket, in milliseconds. They are woken, so this is a limit for a thread that does not come back.</summary>
		private const int CloseWaitsFor = 2000;

		// ---- waiting ----

		private static readonly object s_selectorLock = new object();
		private static Selector[] s_selectors = new Selector[4];
		private static int s_selectorCount;

		/// <summary>A selector no one waits with. They are kept: one costs a connection of the program with itself on some systems.</summary>
		private static Selector TakeSelector()
		{
			lock (s_selectorLock)
			{
				if (s_selectorCount != 0)
				{
					Selector kept = s_selectors[--s_selectorCount];
					s_selectors[s_selectorCount] = null!;
					return kept;
				}
			}
			return Selector.Open();
		}

		private static void GiveBack(Selector selector)
		{
			try
			{
				// forgets the keys that were cancelled, and with them the channels
				selector.SelectNow();
			}
			catch (JavaRuntimeException)
			{
				try
				{
					selector.Close();
				}
				catch (JavaRuntimeException)
				{
				}
				return;
			}

			lock (s_selectorLock)
			{
				if (s_selectorCount == s_selectors.Length) Array.Resize(ref s_selectors, s_selectorCount * 2);
				s_selectors[s_selectorCount++] = selector;
			}
		}

		/// <summary>What a selector is asked to wait for; 0 when the socket cannot become ready for it as it is.</summary>
		private static int OperationsFor(SocketHandle handle, int wanted)
		{
			SelectableChannel? channel = handle.Channel;
			if (handle.Datagram) return ((wanted & Read) != 0 ? SelectionKey.Read : 0) | ((wanted & Write) != 0 ? SelectionKey.Write : 0);
			if (handle.Listens) return (wanted & Read) != 0 ? SelectionKey.Accept : 0;
			if (handle.Connecting) return (wanted & (Write | Failed)) != 0 ? SelectionKey.Connect : 0;

			// a socket that is not connected is ready for nothing; some systems say of it that the other side has gone
			if (!(channel is SocketChannel stream) || !stream.IsConnected()) return 0;
			return ((wanted & Read) != 0 ? SelectionKey.Read : 0) | ((wanted & Write) != 0 ? SelectionKey.Write : 0);
		}

		/// <summary>Finds out how a connection that was being made has ended, when it has.</summary>
		private static void Settle(SocketHandle handle)
		{
			lock (handle)
			{
				if (!handle.Connecting || !(handle.Channel is SocketChannel stream)) return;
				try
				{
					if (!stream.FinishConnect()) return;
					handle.ConnectError = 0;
				}
				catch (JavaRuntimeException exception)
				{
					handle.ConnectError = ErrorOf(exception, SocketError.ConnectionRefused);
					Reopen(handle);
				}
				handle.Connecting = false;
			}
		}

		/// <summary>
		/// A connection that could not be made closes the channel of Java. The socket gets a new one, so that
		/// the program can try another address with it, as it can in .NET.
		/// </summary>
		private static void Reopen(SocketHandle handle)
		{
			try
			{
				if (handle.Channel != null) handle.Channel.Close();
			}
			catch (JavaRuntimeException)
			{
			}
			handle.Connecting = false;
			if (handle.Closed) return;
			try
			{
				handle.Channel = OpenStream(handle);
			}
			catch (JavaRuntimeException)
			{
			}
		}

		private static void AddWaiter(SocketHandle handle, Selector selector)
		{
			lock (handle)
			{
				handle.Waiters ??= new List<Selector>();
				handle.Waiters.Add(selector);
			}
		}

		private static void RemoveWaiter(SocketHandle handle, Selector selector)
		{
			lock (handle)
			{
				if (handle.Waiters != null) handle.Waiters.Remove(selector);
				if (handle.Closed) Monitor.PulseAll(handle);
			}
		}

		/// <summary>What is known of a socket without asking the system: a datagram that was read already, a connection that failed.</summary>
		private static int KnownReady(SocketHandle handle, int wanted)
		{
			int found = 0;
			if ((wanted & Read) != 0 && (handle.PendingLength >= 0 || handle.Taken != null)) found |= Read;
			if (handle.ConnectError != 0 && !handle.Connecting) found |= wanted & (Write | Failed);
			return found;
		}

		/// <summary>
		/// Waits until one of the sockets is ready for what <paramref name="events"/> asks of it, for at most the
		/// given time (negative: without a limit). <paramref name="events"/> receives what each is ready for.
		/// Returns 0 or the error: Interrupted when one of the sockets was closed meanwhile.
		/// </summary>
		private static int Wait(SocketHandle?[] sockets, int[] events, int count, int milliseconds, out int ready)
		{
			ready = 0;
			int[] wanted = new int[count];
			for (int i = 0; i < count; ++i)
			{
				SocketHandle? handle = sockets[i];
				if (handle == null || handle.Closed) return (int)SocketError.NotSocket;
				wanted[i] = events[i];
				events[i] = KnownReady(handle, wanted[i]);
				if (events[i] != 0) ++ready;
			}

			// with something ready already, the others are only looked at
			if (ready != 0) milliseconds = 0;

			Selector selector;
			try
			{
				selector = TakeSelector();
			}
			catch (JavaRuntimeException exception)
			{
				return ErrorOf(exception, SocketError.TooManyOpenSockets);
			}

			var keys = new SelectionKey?[count];
			int[] first = new int[count]; // the first place a socket has in the list: a selector has one key for each channel
			int error = 0;
			try
			{
				for (int i = 0; i < count; ++i)
				{
					SocketHandle handle = sockets[i]!;
					first[i] = i;
					for (int j = 0; j < i; ++j)
					{
						if (sockets[j] == handle)
						{
							first[i] = j;
							break;
						}
					}
					if (first[i] != i) continue;

					int all = wanted[i];
					for (int j = i + 1; j < count; ++j)
					{
						if (sockets[j] == handle) all |= wanted[j];
					}

					AddWaiter(handle, selector);
					int operations = OperationsFor(handle, all);
					if (operations != 0) keys[i] = handle.Channel!.Register(selector, operations);
				}

				long started = Environment.TickCount64;
				int remaining = milliseconds;
				while (true)
				{
					if (remaining == 0) selector.SelectNow();
					else selector.Select(remaining < 0 ? 0 : remaining);

					bool closed = false;
					for (int i = 0; i < count; ++i)
					{
						SocketHandle handle = sockets[i]!;
						if (handle.Closed)
						{
							closed = true;
							continue;
						}

						SelectionKey? key = keys[first[i]];
						int operations = 0;
						if (key != null)
						{
							try
							{
								operations = key.ReadyOperations();
							}
							catch (JavaRuntimeException)
							{
								closed = true;
								continue;
							}
						}

						// a listener for IPv6 alone has a connection only when one of IPv6 waits
						if ((operations & SelectionKey.Accept) != 0 && handle.V6Only && !Screen(handle)) operations &= ~SelectionKey.Accept;

						int found = events[i];
						if ((operations & (SelectionKey.Read | SelectionKey.Accept)) != 0) found |= wanted[i] & Read;
						if ((operations & SelectionKey.Write) != 0) found |= wanted[i] & Write;
						if ((operations & SelectionKey.Connect) != 0)
						{
							Settle(handle);
							if (!handle.Connecting)
							{
								// made, or not: some systems call a socket whose connection failed ready to send, others not
								found |= wanted[i] & Write;
								if (handle.ConnectError != 0) found |= wanted[i] & Failed;
							}
						}
						found |= KnownReady(handle, wanted[i]);
						if (found != 0 && events[i] == 0) ++ready;
						events[i] = found;
					}

					if (ready != 0 || milliseconds == 0) break;
					if (closed)
					{
						error = (int)SocketError.Interrupted;
						break;
					}

					// the wait ended for nothing: another thread woke the selector up for a socket it waited for before
					if (milliseconds > 0)
					{
						long passed = Environment.TickCount64 - started;
						if (passed >= milliseconds) break;
						remaining = (int)(milliseconds - passed);
					}
				}
			}
			catch (JavaRuntimeException exception)
			{
				error = ErrorOf(exception, SocketError.NotSocket);
			}
			finally
			{
				for (int i = 0; i < count; ++i)
				{
					SelectionKey? key = keys[i];
					if (key != null) key.Cancel();
				}

				// the selector forgets the keys, and Java closes a channel that was closed meanwhile, before
				// the close of the socket is told that this wait is over
				try
				{
					selector.SelectNow();
				}
				catch (JavaRuntimeException)
				{
				}
				for (int i = 0; i < count; ++i)
				{
					if (first[i] == i && sockets[i] != null) RemoveWaiter(sockets[i]!, selector);
				}
				GiveBack(selector);
			}
			return error;
		}

		/// <summary>Waits for one socket. Returns 0 when it is ready, TimedOut when the time is over, or the error.</summary>
		private static int WaitOne(SocketHandle handle, int wanted, int milliseconds)
		{
			var sockets = new SocketHandle?[1];
			int[] events = new int[1];
			sockets[0] = handle;
			events[0] = wanted;
			int error = Wait(sockets, events, 1, milliseconds, out int ready);

			// the socket was closed meanwhile: of a connection .NET says that it was aborted
			if (error == (int)SocketError.Interrupted && !handle.Datagram && !handle.Listens) return (int)SocketError.ConnectionAborted;
			if (error != 0) return error;
			return ready != 0 ? 0 : (int)SocketError.TimedOut;
		}

		private static int Limit(int timeout) => timeout <= 0 ? -1 : timeout;

		internal static int Poll(SocketHandle socket, int microseconds, int mode, out bool ready)
		{
			ready = false;
			int wanted = mode == (int)SelectMode.SelectRead ? Read : mode == (int)SelectMode.SelectWrite ? Write : Failed;
			int milliseconds = microseconds < 0 ? -1 : microseconds == 0 ? 0 : (microseconds + 999) / 1000;
			int error = WaitOne(socket, wanted, milliseconds);
			if (error == (int)SocketError.TimedOut) return 0;
			if (error != 0) return error;
			ready = true;
			return 0;
		}

		/// <summary>Waits for several sockets; events holds what to wait for (1 read, 2 write, 4 an error) and receives what is ready.</summary>
		internal static int Select(SocketHandle?[] sockets, int[] events, int count, int milliseconds, out int ready)
		{
			return Wait(sockets, events, count, milliseconds, out ready);
		}

		internal static int SetBlocking(SocketHandle socket, bool blocking)
		{
			if (socket.Closed) return (int)SocketError.NotSocket;
			socket.Blocking = blocking;
			return 0;
		}

		// ---- servers ----

		internal static int Bind(SocketHandle socket, SocketAddressNative address)
		{
			int error = Check(socket, address);
			if (error != 0) return error == (int)SocketError.NetworkUnreachable ? (int)SocketError.AddressNotAvailable : error;

			lock (socket)
			{
				if (socket.Closed) return (int)SocketError.NotSocket;
				try
				{
					JavaSocketAddress local = ToJava(address);
					if (socket.Datagram)
					{
						((DatagramChannel)socket.Channel!).Bind(local);
						return 0;
					}

					if (socket.Listens || socket.Connecting || !(socket.Channel is SocketChannel stream) || stream.IsConnected()) return (int)SocketError.InvalidArgument;

					// Java has no socket that is bound and may still become either: a socket that takes connections is one from here on
					ServerSocketChannel server = ServerSocketChannel.Open(FamilyOf(socket));
					try
					{
						server.ConfigureBlocking(false);
						Replay(socket, server);
						server.Bind(local, int.MaxValue);
					}
					catch (JavaRuntimeException)
					{
						server.Close();
						throw;
					}
					stream.Close();
					socket.Channel = server;
					socket.Listens = true;
					return 0;
				}
				catch (JavaRuntimeException exception)
				{
					return ErrorOf(exception, SocketError.AddressNotAvailable);
				}
			}
		}

		internal static int Listen(SocketHandle socket, int backlog)
		{
			_ = backlog;
			if (socket.Closed) return (int)SocketError.NotSocket;
			if (socket.Datagram) return (int)SocketError.OperationNotSupported;
			return socket.Listens ? 0 : (int)SocketError.InvalidArgument;
		}

		/// <summary>
		/// Whether a listener for IPv6 alone has a connection for the program. A channel of Java for IPv6 takes
		/// both versions of the protocol, and Java has no option that says otherwise, so the connections of
		/// IPv4 are taken and closed here, and the first one of IPv6 is kept for Accept.
		/// </summary>
		private static bool Screen(SocketHandle socket)
		{
			lock (socket)
			{
				if (socket.Taken != null) return true;
				if (socket.Closed || !(socket.Channel is ServerSocketChannel server)) return false;
				try
				{
					while (true)
					{
						SocketChannel? channel = server.Accept();
						if (channel == null) return false;
						if (IsForeign(socket, channel.GetRemoteAddress()))
						{
							channel.Close();
							continue;
						}
						socket.Taken = channel;
						return true;
					}
				}
				catch (JavaRuntimeException)
				{
					// Accept says what is wrong
					return true;
				}
			}
		}

		internal static int Accept(SocketHandle socket, out SocketHandle? accepted, out SocketAddressNative remote)
		{
			accepted = null;
			remote = default;
			while (true)
			{
				if (socket.Closed) return (int)SocketError.NotSocket;
				if (!(socket.Channel is ServerSocketChannel server)) return (int)SocketError.InvalidArgument;

				SocketChannel? channel;
				try
				{
					lock (socket)
					{
						channel = socket.Taken;
						socket.Taken = null;
					}
					if (channel == null) channel = server.Accept();
					if (channel != null)
					{
						JavaSocketAddress? from = channel.GetRemoteAddress();
						if (IsForeign(socket, from))
						{
							// a channel of Java takes both versions of the protocol; a socket for one of them does not
							channel.Close();
							continue;
						}

						channel.ConfigureBlocking(false);
						var handle = new SocketHandle(socket.Family, false);
						handle.Channel = channel;
						handle.V6Only = socket.V6Only;
						remote = FromJava(handle, from);
						accepted = handle;
						return 0;
					}
				}
				catch (JavaRuntimeException exception)
				{
					return socket.Closed ? (int)SocketError.Interrupted : ErrorOf(exception, SocketError.ConnectionAborted);
				}

				if (!socket.Blocking) return (int)SocketError.WouldBlock;
				int error = WaitOne(socket, Read, -1);
				if (error != 0) return error;
			}
		}

		// ---- clients ----

		internal static int Connect(SocketHandle socket, SocketAddressNative address)
		{
			int error = Check(socket, address);
			if (error != 0) return error;

			lock (socket)
			{
				if (socket.Closed) return (int)SocketError.NotSocket;
				try
				{
					JavaSocketAddress remote = ToJava(address);
					if (socket.Datagram)
					{
						// the datagrams go to this address from now on, and only what comes from it is received
						var datagram = (DatagramChannel)socket.Channel!;
						if (datagram.IsConnected()) datagram.Disconnect();
						datagram.Connect(remote);
						return 0;
					}

					if (socket.Connecting) return (int)SocketError.AlreadyInProgress;
					if (socket.Channel is ServerSocketChannel server)
					{
						// a socket that was bound: the connection is made from that address
						JavaSocketAddress? local = server.GetLocalAddress();
						server.Close();
						socket.Listens = false;
						SocketChannel bound = OpenStream(socket);
						socket.Channel = bound;
						bound.Bind(local);
					}

					var stream = (SocketChannel)socket.Channel!;
					socket.ConnectError = 0;
					if (stream.Connect(remote)) return 0;
					socket.Connecting = true;
				}
				catch (JavaRuntimeException exception)
				{
					error = ErrorOf(exception, SocketError.ConnectionRefused);
					if (!socket.Datagram && error != (int)SocketError.IsConnected) Reopen(socket);
					return error;
				}
			}

			if (!socket.Blocking) return (int)SocketError.WouldBlock;
			while (socket.Connecting)
			{
				error = WaitOne(socket, Write, -1);
				if (error != 0) return error;
			}
			lock (socket)
			{
				error = socket.ConnectError;
				socket.ConnectError = 0;
			}
			return error;
		}

		// ---- data ----

		internal static int Send(SocketHandle socket, ReadOnlySpan<byte> buffer, out int sent)
		{
			sent = 0;
			byte[] array = buffer._array ?? s_empty;
			int offset = buffer._start;
			int count = buffer.Length;

			while (true)
			{
				if (socket.Closed) return (int)SocketError.NotSocket;
				try
				{
					if (socket.Channel is DatagramChannel datagram)
					{
						// one datagram, to the address the socket is connected to
						int written = datagram.Write(ByteBuffer.Wrap(array, offset, count));
						if (written != 0 || count == 0)
						{
							sent = written;
							return 0;
						}
					}
					else if (socket.Channel is SocketChannel stream)
					{
						if (socket.SendEnded) return (int)SocketError.Shutdown;
						if (count != 0) sent += stream.Write(ByteBuffer.Wrap(array, offset + sent, count - sent));
						else if (!stream.IsConnected()) return (int)SocketError.NotConnected;
						if (sent == count) return 0;
					}
					else return (int)SocketError.NotConnected;
				}
				catch (JavaRuntimeException exception)
				{
					return ErrorOf(exception, SocketError.ConnectionReset);
				}

				// a socket that waits sends all of the bytes, one that does not what the system took
				if (!socket.Blocking) return sent != 0 ? 0 : (int)SocketError.WouldBlock;
				int error = WaitOne(socket, Write, Limit(socket.SendTimeout));
				if (error != 0) return error;
			}
		}

		internal static int Receive(SocketHandle socket, Span<byte> buffer, out int received)
		{
			if (socket.Datagram) return ReceiveFrom(socket, buffer, out received, out _);

			received = 0;
			byte[] array = buffer._array ?? s_empty;
			int offset = buffer._start;
			int count = buffer.Length;

			while (true)
			{
				if (socket.Closed) return (int)SocketError.NotSocket;
				if (!(socket.Channel is SocketChannel stream)) return (int)SocketError.NotConnected;
				try
				{
					if (count == 0) return stream.IsConnected() ? 0 : (int)SocketError.NotConnected;
					int read = stream.Read(ByteBuffer.Wrap(array, offset, count));
					if (read != 0)
					{
						// -1: the other side has closed the connection
						received = read < 0 ? 0 : read;
						return 0;
					}
				}
				catch (JavaRuntimeException exception)
				{
					return ErrorOf(exception, SocketError.ConnectionReset);
				}

				if (!socket.Blocking) return (int)SocketError.WouldBlock;
				int error = WaitOne(socket, Read, Limit(socket.ReceiveTimeout));
				if (error != 0) return error;
			}
		}

		internal static int SendTo(SocketHandle socket, ReadOnlySpan<byte> buffer, SocketAddressNative address, out int sent)
		{
			if (!socket.Datagram) return Send(socket, buffer, out sent);

			sent = 0;
			int error = Check(socket, address);
			if (error != 0) return error;

			byte[] array = buffer._array ?? s_empty;
			int offset = buffer._start;
			int count = buffer.Length;
			if (count >= DatagramCapacity) return (int)SocketError.MessageSize;

			while (true)
			{
				if (socket.Closed) return (int)SocketError.NotSocket;
				try
				{
					int written = ((DatagramChannel)socket.Channel!).Send(ByteBuffer.Wrap(array, offset, count), ToJava(address));
					if (written != 0 || count == 0)
					{
						sent = written;
						return 0;
					}
				}
				catch (JavaRuntimeException exception)
				{
					return ErrorOf(exception, SocketError.NetworkUnreachable);
				}

				if (!socket.Blocking) return (int)SocketError.WouldBlock;
				error = WaitOne(socket, Write, Limit(socket.SendTimeout));
				if (error != 0) return error;
			}
		}

		/// <summary>
		/// Reads the next datagram into the buffer of the socket, when there is one and none is kept there.
		/// A channel of Java does not say how long a datagram is and loses what the buffer of a read does not
		/// hold without a word, so every datagram is read whole first. Called with the lock of the socket.
		/// </summary>
		private static int Fill(SocketHandle socket)
		{
			if (socket.PendingLength >= 0) return 0;
			socket.Pending ??= new byte[DatagramCapacity];
			try
			{
				ByteBuffer buffer = ByteBuffer.Wrap(socket.Pending, 0, DatagramCapacity);
				JavaSocketAddress? from = ((DatagramChannel)socket.Channel!).Receive(buffer);
				if (from != null)
				{
					socket.PendingFrom = from;
					socket.PendingLength = buffer.Position();
				}
				return 0;
			}
			catch (JavaRuntimeException exception)
			{
				return ErrorOf(exception, SocketError.ConnectionReset);
			}
		}

		internal static int ReceiveFrom(SocketHandle socket, Span<byte> buffer, out int received, out SocketAddressNative remote)
		{
			received = 0;
			remote = default;
			if (!socket.Datagram)
			{
				int error = Receive(socket, buffer, out received);
				if (error == 0) RemoteAddress(socket, out remote);
				return error;
			}

			byte[] array = buffer._array ?? s_empty;
			int offset = buffer._start;
			int count = buffer.Length;

			while (true)
			{
				lock (socket)
				{
					if (socket.Closed) return (int)SocketError.NotSocket;
					int error = Fill(socket);
					if (error != 0) return error;

					int length = socket.PendingLength;
					if (length >= 0)
					{
						int copied = length < count ? length : count;
						Array.Copy(socket.Pending!, 0, array, offset, copied);
						remote = FromJava(socket, socket.PendingFrom);
						socket.PendingLength = -1;
						socket.PendingFrom = null;
						received = copied;

						// the rest of a datagram that is longer than the buffer is lost, which is an error as on Windows
						return length > count ? (int)SocketError.MessageSize : 0;
					}
				}

				if (!socket.Blocking) return (int)SocketError.WouldBlock;
				int waited = WaitOne(socket, Read, Limit(socket.ReceiveTimeout));
				if (waited != 0) return waited;
			}
		}

		internal static int Available(SocketHandle socket, out int available)
		{
			available = 0;
			lock (socket)
			{
				if (socket.Closed) return (int)SocketError.NotSocket;
				if (socket.Datagram)
				{
					// the length of the next datagram
					int error = Fill(socket);
					if (error != 0) return error;
					if (socket.PendingLength > 0) available = socket.PendingLength;
					return 0;
				}

				if (!(socket.Channel is SocketChannel stream) || !stream.IsConnected()) return 0;
				try
				{
					available = stream.Socket().GetInputStream().Available();
					return 0;
				}
				catch (JavaRuntimeException)
				{
					// the socket does not receive any more
					return 0;
				}
			}
		}

		internal static int Shutdown(SocketHandle socket, int how)
		{
			if (socket.Closed) return (int)SocketError.NotSocket;
			if (socket.Datagram) return 0;
			if (!(socket.Channel is SocketChannel stream) || !stream.IsConnected()) return (int)SocketError.NotConnected;
			try
			{
				if (how == (int)SocketShutdown.Receive || how == (int)SocketShutdown.Both) stream.ShutdownInput();
				if (how == (int)SocketShutdown.Send || how == (int)SocketShutdown.Both)
				{
					stream.ShutdownOutput();
					socket.SendEnded = true;
				}
				return 0;
			}
			catch (JavaRuntimeException exception)
			{
				return ErrorOf(exception, SocketError.NotConnected);
			}
		}

		internal static int LocalAddress(SocketHandle socket, out SocketAddressNative address)
		{
			address = default;
			if (socket.Closed) return (int)SocketError.NotSocket;
			try
			{
				JavaSocketAddress? local;
				SelectableChannel? channel = socket.Channel;
				if (channel is SocketChannel stream) local = stream.GetLocalAddress();
				else if (channel is ServerSocketChannel server) local = server.GetLocalAddress();
				else local = ((DatagramChannel)channel!).GetLocalAddress();
				if (local == null) return (int)SocketError.InvalidArgument;
				address = FromJava(socket, local);
				return 0;
			}
			catch (JavaRuntimeException exception)
			{
				return ErrorOf(exception, SocketError.InvalidArgument);
			}
		}

		internal static int RemoteAddress(SocketHandle socket, out SocketAddressNative address)
		{
			address = default;
			if (socket.Closed) return (int)SocketError.NotSocket;
			try
			{
				JavaSocketAddress? remote = null;
				SelectableChannel? channel = socket.Channel;
				if (channel is SocketChannel stream) remote = stream.GetRemoteAddress();
				else if (channel is DatagramChannel datagram) remote = datagram.GetRemoteAddress();
				if (remote == null) return (int)SocketError.NotConnected;
				address = FromJava(socket, remote);
				return 0;
			}
			catch (JavaRuntimeException exception)
			{
				return ErrorOf(exception, SocketError.NotConnected);
			}
		}

		// ---- options ----

		private const int LevelSocket = (int)SocketOptionLevel.Socket;
		private const int LevelIP = (int)SocketOptionLevel.IP;
		private const int LevelIPv6 = (int)SocketOptionLevel.IPv6;
		private const int LevelTcp = (int)SocketOptionLevel.Tcp;

		// what Apply says besides 0 and an error
		private const int Kept = -2; // no option of Java: the socket keeps the value and gives it back

		private static bool IsBoolean(int level, int name)
		{
			if (level == LevelSocket) return name == (int)SocketOptionName.ReuseAddress || name == (int)SocketOptionName.KeepAlive || name == (int)SocketOptionName.Broadcast;
			if (level == LevelTcp) return name == (int)SocketOptionName.NoDelay;
			return name == (int)SocketOptionName.MulticastLoopback;
		}

		/// <summary>The option of Java for an option of .NET; null when Java has none.</summary>
		private static SocketOption? OptionOf(SocketHandle socket, int level, int name, out int error)
		{
			error = 0;
			if (level == LevelSocket)
			{
				switch (name)
				{
					case (int)SocketOptionName.ReuseAddress: return SocketOptions.ReuseAddress;
					case (int)SocketOptionName.KeepAlive: return SocketOptions.KeepAlive;
					case (int)SocketOptionName.Broadcast: return SocketOptions.Broadcast;
					case (int)SocketOptionName.SendBuffer: return SocketOptions.SendBuffer;
					case (int)SocketOptionName.ReceiveBuffer: return SocketOptions.ReceiveBuffer;
					case (int)SocketOptionName.ExclusiveAddressUse:
					case (int)SocketOptionName.DontRoute:
						return null;
				}
			}
			else if (level == LevelTcp)
			{
				if (name == (int)SocketOptionName.NoDelay && !socket.Datagram) return SocketOptions.NoDelay;
			}
			else if (level == LevelIP || level == LevelIPv6)
			{
				if (level == LevelIPv6 && socket.Family != IPv6)
				{
					error = (int)SocketError.ProtocolOption;
					return null;
				}
				switch (name)
				{
					// Java has no option for how many routers a packet passes, and none against splitting a datagram
					case (int)SocketOptionName.IpTimeToLive:
					case (int)SocketOptionName.DontFragment:
						return null;
					case (int)SocketOptionName.MulticastTimeToLive: return SocketOptions.MulticastTimeToLive;
					case (int)SocketOptionName.MulticastLoopback: return SocketOptions.MulticastLoopback;
					case (int)SocketOptionName.IPv6Only:
						if (level == LevelIPv6) return null;
						break;
				}
			}
			error = (int)SocketError.ProtocolOption;
			return null;
		}

		private static void SetJava(SelectableChannel channel, SocketOption option, object value)
		{
			if (channel is SocketChannel stream) stream.SetOption(option, value);
			else if (channel is ServerSocketChannel server) server.SetOption(option, value);
			else ((DatagramChannel)channel).SetOption(option, value);
		}

		private static object GetJava(SelectableChannel channel, SocketOption option)
		{
			if (channel is SocketChannel stream) return stream.GetOption(option);
			if (channel is ServerSocketChannel server) return server.GetOption(option);
			return ((DatagramChannel)channel).GetOption(option);
		}

		/// <summary>Sets an option of a channel. Returns 0, <see cref="Kept"/> when the channel has no such option, or the error.</summary>
		private static int Apply(SocketHandle socket, SelectableChannel channel, int level, int name, int value)
		{
			SocketOption? option = OptionOf(socket, level, name, out int error);
			if (error != 0) return error;
			if (option == null) return Kept;
			try
			{
				object boxed = IsBoolean(level, name) ? JavaBoolean.ValueOf(value != 0) : JavaInteger.ValueOf(value);
				SetJava(channel, option, boxed);
				return 0;
			}
			catch (NotSupportedException)
			{
				// not an option of this kind of channel: one that replaces it may have it
				return Kept;
			}
			catch (JavaRuntimeException exception)
			{
				return ErrorOf(exception, SocketError.InvalidArgument);
			}
		}

		/// <summary>Gives a channel that replaces the one of a socket the options the program has set.</summary>
		private static void Replay(SocketHandle socket, SelectableChannel channel)
		{
			List<int>? options = socket.Options;
			if (options == null) return;
			for (int i = 0; i + 2 < options.Count; i += 3) Apply(socket, channel, options[i], options[i + 1], options[i + 2]);
		}

		private static void Remember(SocketHandle socket, int level, int name, int value)
		{
			List<int> options = socket.Options ??= new List<int>();
			for (int i = 0; i + 2 < options.Count; i += 3)
			{
				if (options[i] == level && options[i + 1] == name)
				{
					options[i + 2] = value;
					return;
				}
			}
			options.Add(level);
			options.Add(name);
			options.Add(value);
		}

		private static bool Remembered(SocketHandle socket, int level, int name, out int value)
		{
			value = 0;
			List<int>? options = socket.Options;
			if (options == null) return false;
			for (int i = 0; i + 2 < options.Count; i += 3)
			{
				if (options[i] == level && options[i + 1] == name)
				{
					value = options[i + 2];
					return true;
				}
			}
			return false;
		}

		internal static int SetOption(SocketHandle socket, int level, int name, int value)
		{
			lock (socket)
			{
				if (socket.Closed) return (int)SocketError.NotSocket;
				if (level == LevelSocket)
				{
					if (name == (int)SocketOptionName.ReceiveTimeout)
					{
						socket.ReceiveTimeout = value;
						return 0;
					}
					if (name == (int)SocketOptionName.SendTimeout)
					{
						socket.SendTimeout = value;
						return 0;
					}
				}
				if ((level == LevelIP || level == LevelIPv6) && name == (int)SocketOptionName.MulticastInterface)
				{
					// of IPv6: the number of the interface, 0 for the one the system picks
					if (level != LevelIPv6 || socket.Family != IPv6 || !socket.Datagram) return (int)SocketError.ProtocolOption;
					if (value == 0) return 0;
					return SetMulticastInterface(socket, JavaNetworkInterface.GetByIndex(value));
				}

				int error = Apply(socket, socket.Channel!, level, name, value);
				if (error != 0 && error != Kept) return error;
				if (level == LevelIPv6 && name == (int)SocketOptionName.IPv6Only) socket.V6Only = value != 0;
				Remember(socket, level, name, value);
				return 0;
			}
		}

		internal static int GetOption(SocketHandle socket, int level, int name, out int value)
		{
			value = 0;
			if (level == LevelSocket && name == (int)SocketOptionName.Error)
			{
				// how the connection that was being made has ended; asking takes the answer away, as the system does
				Settle(socket);
				lock (socket)
				{
					if (socket.Closed) return (int)SocketError.NotSocket;
					value = socket.ConnectError;
					socket.ConnectError = 0;
				}
				return 0;
			}

			lock (socket)
			{
				if (socket.Closed) return (int)SocketError.NotSocket;
				if (level == LevelSocket)
				{
					switch (name)
					{
						case (int)SocketOptionName.ReceiveTimeout: value = socket.ReceiveTimeout; return 0;
						case (int)SocketOptionName.SendTimeout: value = socket.SendTimeout; return 0;
						case (int)SocketOptionName.Type: value = (int)(socket.Datagram ? SocketType.Dgram : SocketType.Stream); return 0;
					}
				}
				if (level == LevelIPv6 && name == (int)SocketOptionName.IPv6Only && socket.Family == IPv6)
				{
					value = socket.V6Only ? 1 : 0;
					return 0;
				}

				SocketOption? option = OptionOf(socket, level, name, out int error);
				if (error != 0) return error;
				if (option != null)
				{
					try
					{
						object found = GetJava(socket.Channel!, option);
						if (found is JavaBoolean flag) value = flag.BooleanValue() ? 1 : 0;
						else value = ((JavaInteger)found).IntValue();

						// Linux keeps twice the size it is asked for and reports that; Java halves what the
						// system says there, and a program of .NET reads the number of the system
						if (level == LevelSocket && (name == (int)SocketOptionName.ReceiveBuffer || name == (int)SocketOptionName.SendBuffer) && OperatingSystem.IsLinux() && value <= int.MaxValue / 2) value *= 2;
						return 0;
					}
					catch (NotSupportedException)
					{
					}
					catch (JavaRuntimeException exception)
					{
						return ErrorOf(exception, SocketError.InvalidArgument);
					}
				}

				// what the program set, or what a new socket of the system has
				if (Remembered(socket, level, name, out value)) return 0;
				if (name == (int)SocketOptionName.IpTimeToLive && (level == LevelIP || level == LevelIPv6)) value = OperatingSystem.IsWindows() ? 128 : 64;
				else if (name == (int)SocketOptionName.MulticastLoopback && level != LevelSocket && level != LevelTcp) value = 1;
				else if (name == (int)SocketOptionName.MulticastTimeToLive && level != LevelSocket && level != LevelTcp) value = 1;
				return 0;
			}
		}

		// ---- multicast ----

		private static bool IsZero(byte[]? bytes, int count)
		{
			if (bytes == null) return true;
			for (int i = 0; i < count && i < bytes.Length; ++i)
			{
				if (bytes[i] != 0) return false;
			}
			return true;
		}

		private static int SetMulticastInterface(SocketHandle socket, JavaNetworkInterface? chosen)
		{
			if (chosen == null) return (int)SocketError.AddressNotAvailable;
			try
			{
				((DatagramChannel)socket.Channel!).SetOption(SocketOptions.MulticastInterface, chosen);
				socket.MulticastInterface = chosen;
				return 0;
			}
			catch (NotSupportedException)
			{
				return (int)SocketError.ProtocolOption;
			}
			catch (JavaRuntimeException exception)
			{
				return ErrorOf(exception, SocketError.AddressNotAvailable);
			}
		}

		/// <summary>The interface of the multicast datagrams of an IPv4 socket: the 4 bytes of its address. All zero is the one the system picks.</summary>
		internal static int SetMulticastInterface(SocketHandle socket, byte[] address)
		{
			lock (socket)
			{
				if (socket.Closed) return (int)SocketError.NotSocket;
				if (!socket.Datagram) return (int)SocketError.ProtocolOption;
				if (address.Length < 4) return (int)SocketError.InvalidArgument;
				if (IsZero(address, 4)) return 0;
				try
				{
					byte[] bytes = new byte[4];
					Array.Copy(address, 0, bytes, 0, 4);
					return SetMulticastInterface(socket, JavaNetworkInterface.GetByInetAddress(InetAddress.GetByAddress(bytes)));
				}
				catch (JavaRuntimeException exception)
				{
					return ErrorOf(exception, SocketError.AddressNotAvailable);
				}
			}
		}

		/// <summary>
		/// The interface a group is joined on when the program names none: the one it chose for its multicast
		/// datagrams, or the first that is up, takes multicast and is not the loopback interface. The system
		/// would take the one its routes name, which Java does not tell.
		/// </summary>
		private static JavaNetworkInterface? DefaultInterface(SocketHandle socket)
		{
			if (socket.MulticastInterface != null) return socket.MulticastInterface;

			IL2X.Java.Util.Enumeration? all = JavaNetworkInterface.GetNetworkInterfaces();
			JavaNetworkInterface? loopback = null;
			while (all != null && all.HasMoreElements())
			{
				var candidate = (JavaNetworkInterface)all.NextElement();
				if (!candidate.IsUp() || !candidate.SupportsMulticast()) continue;
				if (candidate.IsLoopback())
				{
					loopback ??= candidate;
					continue;
				}

				IL2X.Java.Util.JavaList addresses = candidate.GetInterfaceAddresses();
				int count = addresses.Size();
				for (int i = 0; i < count; ++i)
				{
					InetAddress? address = ((InterfaceAddress)addresses.Get(i)).GetAddress();
					if (address != null && address.GetAddress().Length == (socket.Family == IPv6 ? 16 : 4)) return candidate;
				}
			}
			return loopback;
		}

		/// <summary>Joins or leaves a multicast group, on the interface with an address (IPv4, 4 bytes or null) or an index.</summary>
		internal static int SetMembership(SocketHandle socket, SocketAddressNative group, byte[]? interfaceAddress, uint interfaceIndex, bool join)
		{
			IPAddress address = SocketAddressNative.ToAddress(group);
			byte[] groupBytes = address.GetAddressBytes();
			bool multicast = groupBytes.Length == 4 ? (groupBytes[0] & 0xF0) == 0xE0 : groupBytes[0] == 0xFF;

			lock (socket)
			{
				if (socket.Closed) return (int)SocketError.NotSocket;
				if (!socket.Datagram) return (int)SocketError.ProtocolOption;
				if (!multicast) return (int)SocketError.AddressNotAvailable;
				try
				{
					JavaNetworkInterface? chosen = null;
					if (!IsZero(interfaceAddress, 4))
					{
						byte[] bytes = new byte[4];
						Array.Copy(interfaceAddress!, 0, bytes, 0, 4);
						chosen = JavaNetworkInterface.GetByInetAddress(InetAddress.GetByAddress(bytes));
						if (chosen == null) return (int)SocketError.AddressNotAvailable;
					}
					else if (interfaceIndex != 0)
					{
						chosen = JavaNetworkInterface.GetByIndex((int)interfaceIndex);
						if (chosen == null) return (int)SocketError.AddressNotAvailable;
					}

					List<SocketMembership> memberships = socket.Memberships ??= new List<SocketMembership>();
					if (!join)
					{
						// without an interface: whichever the group was joined on
						for (int i = 0; i < memberships.Count; ++i)
						{
							SocketMembership membership = memberships[i];
							if (!membership.Group.Equals(address)) continue;
							if (chosen != null && chosen.GetIndex() != membership.InterfaceIndex) continue;
							membership.Key.Drop();
							memberships.RemoveAt(i);
							return 0;
						}
						return (int)SocketError.AddressNotAvailable;
					}

					chosen ??= DefaultInterface(socket);
					if (chosen == null) return (int)SocketError.NetworkUnreachable;
					int index = chosen.GetIndex();
					for (int i = 0; i < memberships.Count; ++i)
					{
						if (memberships[i].Group.Equals(address) && memberships[i].InterfaceIndex == index) return (int)SocketError.AddressAlreadyInUse;
					}
					MembershipKey key = ((DatagramChannel)socket.Channel!).Join(ToJava(address), chosen);
					memberships.Add(new SocketMembership(address, index, key));
					return 0;
				}
				catch (NotSupportedException)
				{
					return (int)SocketError.OperationNotSupported;
				}
				catch (JavaRuntimeException exception)
				{
					return ErrorOf(exception, SocketError.AddressNotAvailable);
				}
			}
		}

		// ---- names ----

		/// <summary>The addresses of a host, from the resolver of the system.</summary>
		internal static int Resolve(string host, out IPAddress[] addresses)
		{
			try
			{
				InetAddress[] found = InetAddress.GetAllByName(host);
				addresses = new IPAddress[found.Length];
				for (int i = 0; i < found.Length; ++i) addresses[i] = FromJava(found[i]);
				return 0;
			}
			catch (JavaRuntimeException exception)
			{
				addresses = new IPAddress[0];
				return ErrorOf(exception, SocketError.HostNotFound);
			}
		}

		/// <summary>The name of this machine.</summary>
		internal static int HostName(out string name)
		{
			try
			{
				name = InetAddress.GetLocalHost().GetHostName();
				return 0;
			}
			catch (JavaRuntimeException)
			{
				// a machine whose own name has no address: the name the system has in its environment
				name = JavaProperties.Variable("COMPUTERNAME") ?? JavaProperties.Variable("HOSTNAME") ?? "localhost";
				return 0;
			}
		}
	}
}
