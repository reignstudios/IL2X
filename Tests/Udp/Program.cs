using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// Datagrams (UdpClient and Socket with SocketType.Dgram) on the loopback address, the socket options of
// multicast, and the network interfaces of the machine as far as every machine has the same.
internal static class Program
{
	private static int Main()
	{
		try
		{
			Clients();
			ClientsAsync().GetAwaiter().GetResult();
			Connected();
			Sockets();
			SocketsAsync().GetAwaiter().GetResult();
			Options();
			Multicast();
			IPv6();
			Interfaces();
		}
		catch (Exception e)
		{
			Console.WriteLine("FAILED: " + e);
			return 1;
		}
		return 0;
	}

	private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);
	private static string Text(byte[] bytes) => Encoding.UTF8.GetString(bytes);
	private static string Text(byte[] bytes, int count) => Encoding.UTF8.GetString(bytes, 0, count);
	private static int PortOf(Socket socket) => ((IPEndPoint)socket.LocalEndPoint!).Port;

	/// <summary>Waits until a datagram is there; they take a moment even on the loopback address.</summary>
	private static bool WaitReadable(Socket socket) => socket.Poll(5000000, SelectMode.SelectRead);

	private static void Clients()
	{
		Console.WriteLine("-- clients");
		using var server = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		using var client = new UdpClient();
		int port = PortOf(server.Client);
		Console.WriteLine("server bound: " + server.Client.IsBound + ", address " + ((IPEndPoint)server.Client.LocalEndPoint!).Address + ", port set: " + (port != 0));
		Console.WriteLine("client bound: " + client.Client.IsBound + ", local null: " + (client.Client.LocalEndPoint == null));
		Console.WriteLine("types: " + server.Client.SocketType + " " + server.Client.ProtocolType + " " + server.Client.AddressFamily);

		byte[] hello = Bytes("hello datagram");
		Console.WriteLine("sent: " + client.Send(hello, hello.Length, new IPEndPoint(IPAddress.Loopback, port)));
		Console.WriteLine("client bound: " + client.Client.IsBound + ", local " + ((IPEndPoint)client.Client.LocalEndPoint!).Address);

		Console.WriteLine("readable: " + WaitReadable(server.Client) + ", available: " + server.Available + ", " + server.Client.Available);
		IPEndPoint? remote = null;
		byte[] received = server.Receive(ref remote);
		Console.WriteLine("received: '" + Text(received) + "' from " + remote!.Address + ", client port: " + (remote.Port == PortOf(client.Client)));
		Console.WriteLine("available: " + server.Available);

		// the answer goes to where the datagram came from
		byte[] answer = Bytes("answer");
		Console.WriteLine("sent: " + server.Send(answer, answer.Length, remote));
		IPEndPoint? from = new IPEndPoint(IPAddress.Any, 0);
		Console.WriteLine("received: '" + Text(client.Receive(ref from)) + "' from " + from!.Address + ", server port: " + (from.Port == port));

		// datagrams keep their borders and their order on the loopback address
		for (int i = 0; i < 3; i++)
		{
			byte[] part = Bytes("part " + i);
			client.Send(part, part.Length, new IPEndPoint(IPAddress.Loopback, port));
		}
		for (int i = 0; i < 3; i++) Console.WriteLine("received: '" + Text(server.Receive(ref remote)) + "'");

		// an empty datagram is a datagram
		Console.WriteLine("sent: " + client.Send(new byte[0], 0, new IPEndPoint(IPAddress.Loopback, port)));
		Console.WriteLine("received: " + server.Receive(ref remote).Length + " bytes");

		// the span overloads and a host name
		Console.WriteLine("sent: " + client.Send(new ReadOnlySpan<byte>(hello, 6, 8), new IPEndPoint(IPAddress.Loopback, port)));
		Console.WriteLine("received: '" + Text(server.Receive(ref remote)) + "'");
		Console.WriteLine("sent: " + client.Send(hello, 5, "127.0.0.1", port));
		Console.WriteLine("received: '" + Text(server.Receive(ref remote)) + "'");

		try
		{
			client.Send(hello, hello.Length);
			Console.WriteLine("no exception");
		}
		catch (Exception e)
		{
			Console.WriteLine("send without a destination: " + e.GetType().Name);
		}

		server.Close();
		try
		{
			server.Receive(ref remote);
			Console.WriteLine("no exception");
		}
		catch (Exception e)
		{
			Console.WriteLine("receive after close: " + e.GetType().Name);
		}
	}

	private static async Task ClientsAsync()
	{
		Console.WriteLine("-- clients async");
		using var server = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		using var client = new UdpClient(0);
		int port = PortOf(server.Client);
		var target = new IPEndPoint(IPAddress.Loopback, port);
		Console.WriteLine("client local: " + ((IPEndPoint)client.Client.LocalEndPoint!).Address + ", port set: " + (PortOf(client.Client) != 0));

		// a receive that starts before the datagram is sent
		Task<UdpReceiveResult> pending = server.ReceiveAsync();
		Console.WriteLine("pending completed: " + pending.IsCompleted);
		byte[] first = Bytes("first async");
		Console.WriteLine("sent: " + await client.SendAsync(first, first.Length, target));
		UdpReceiveResult result = await pending;
		Console.WriteLine("received: '" + Text(result.Buffer) + "' from " + result.RemoteEndPoint.Address + ", client port: " + (result.RemoteEndPoint.Port == PortOf(client.Client)));

		Console.WriteLine("sent: " + await server.SendAsync(new ReadOnlyMemory<byte>(Bytes("second async")), result.RemoteEndPoint));
		result = await client.ReceiveAsync(CancellationToken.None);
		Console.WriteLine("received: '" + Text(result.Buffer) + "', server port: " + (result.RemoteEndPoint.Port == port));

		Console.WriteLine("sent: " + await client.SendAsync(first, 5, "localhost", port));
		result = await server.ReceiveAsync();
		Console.WriteLine("received: '" + Text(result.Buffer) + "'");

		// several datagrams, read one after the other
		for (int i = 0; i < 20; i++) await client.SendAsync(Bytes("number " + i), ("number " + i).Length, target);
		var texts = new List<string>();
		for (int i = 0; i < 20; i++) texts.Add(Text((await server.ReceiveAsync()).Buffer));
		Console.WriteLine("received " + texts.Count + ": " + texts[0] + " .. " + texts[19]);

		// a receive that is given up
		using var cancel = new CancellationTokenSource();
		ValueTask<UdpReceiveResult> waiting = server.ReceiveAsync(cancel.Token);
		cancel.Cancel();
		try
		{
			await waiting;
			Console.WriteLine("no exception");
		}
		catch (OperationCanceledException)
		{
			Console.WriteLine("canceled");
		}

		// the socket still works after that
		await client.SendAsync(first, first.Length, target);
		Console.WriteLine("received: '" + Text((await server.ReceiveAsync()).Buffer) + "'");

		// the two ways of waiting on one socket
		await client.SendAsync(first, 5, target);
		IPEndPoint? remote = null;
		Console.WriteLine("received: '" + Text(server.Receive(ref remote)) + "'");
	}

	private static void Connected()
	{
		Console.WriteLine("-- connected");
		using var server = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		using var other = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		using var client = new UdpClient();
		int port = PortOf(server.Client);

		client.Connect(IPAddress.Loopback, port);
		Console.WriteLine("connected: " + client.Client.Connected + ", remote port: " + (((IPEndPoint)client.Client.RemoteEndPoint!).Port == port) + ", local " + ((IPEndPoint)client.Client.LocalEndPoint!).Address);

		byte[] data = Bytes("to the peer");
		Console.WriteLine("sent: " + client.Send(data, data.Length));
		IPEndPoint? remote = null;
		Console.WriteLine("received: '" + Text(server.Receive(ref remote)) + "'");

		try
		{
			client.Send(data, data.Length, new IPEndPoint(IPAddress.Loopback, port));
			Console.WriteLine("no exception");
		}
		catch (Exception e)
		{
			Console.WriteLine("send with a destination: " + e.GetType().Name);
		}

		// only the peer is heard: the datagram of the other socket does not arrive, the one of the peer does
		int clientPort = PortOf(client.Client);
		other.Send(data, 3, new IPEndPoint(IPAddress.Loopback, clientPort));
		server.Send(data, 6, new IPEndPoint(IPAddress.Loopback, clientPort));
		Console.WriteLine("received: '" + Text(client.Receive(ref remote)) + "', from the peer: " + (remote!.Port == port));
		Console.WriteLine("more: " + client.Client.Poll(200000, SelectMode.SelectRead));

		// the host name constructor connects
		using var named = new UdpClient("127.0.0.1", port);
		Console.WriteLine("sent: " + named.Send(data, 2));
		Console.WriteLine("received: '" + Text(server.Receive(ref remote)) + "'");
	}

	private static void Sockets()
	{
		Console.WriteLine("-- sockets");
		using var server = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
		using var client = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
		server.Bind(new IPEndPoint(IPAddress.Loopback, 0));
		var target = new IPEndPoint(IPAddress.Loopback, PortOf(server));

		byte[] buffer = new byte[64];
		EndPoint remote = new IPEndPoint(IPAddress.Any, 0);
		try
		{
			client.ReceiveFrom(buffer, ref remote);
			Console.WriteLine("no exception");
		}
		catch (Exception e)
		{
			Console.WriteLine("receive before bind: " + e.GetType().Name);
		}

		byte[] data = Bytes("0123456789");
		Console.WriteLine("sent: " + client.SendTo(data, target));
		int count = server.ReceiveFrom(buffer, ref remote);
		Console.WriteLine("received: " + count + " '" + Text(buffer, count) + "' from " + ((IPEndPoint)remote).Address + " (" + remote.GetType().Name + "), client port: " + (((IPEndPoint)remote).Port == PortOf(client)));

		Console.WriteLine("sent: " + client.SendTo(data, 2, 5, SocketFlags.None, target));
		count = server.ReceiveFrom(buffer, 10, 20, SocketFlags.None, ref remote);
		Console.WriteLine("received: " + count + " '" + Encoding.UTF8.GetString(buffer, 10, count) + "'");

		Console.WriteLine("sent: " + client.SendTo(new ReadOnlySpan<byte>(data, 7, 3), SocketFlags.None, target));
		count = server.ReceiveFrom(new Span<byte>(buffer), ref remote);
		Console.WriteLine("received: " + count + " '" + Text(buffer, count) + "'");

		// a datagram that is longer than the buffer
		client.SendTo(data, target);
		try
		{
			count = server.ReceiveFrom(buffer, 4, SocketFlags.None, ref remote);
			Console.WriteLine("received: " + count);
		}
		catch (SocketException e)
		{
			Console.WriteLine("too long: " + e.SocketErrorCode);
		}

		// the rest of it is gone
		client.SendTo(data, 3, SocketFlags.None, target);
		count = server.ReceiveFrom(buffer, ref remote);
		Console.WriteLine("received: " + count + " '" + Text(buffer, count) + "'");

		// nothing there on a socket that does not wait
		server.Blocking = false;
		try
		{
			server.ReceiveFrom(buffer, ref remote);
			Console.WriteLine("no exception");
		}
		catch (SocketException e)
		{
			Console.WriteLine("nothing there: " + e.SocketErrorCode);
		}
		server.Blocking = true;

		// a time limit
		server.ReceiveTimeout = 100;
		try
		{
			server.ReceiveFrom(buffer, ref remote);
			Console.WriteLine("no exception");
		}
		catch (SocketException e)
		{
			Console.WriteLine("time limit: " + e.SocketErrorCode);
		}
	}

	private static async Task SocketsAsync()
	{
		Console.WriteLine("-- sockets async");
		using var server = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
		using var client = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
		server.Bind(new IPEndPoint(IPAddress.Loopback, 0));
		var target = new IPEndPoint(IPAddress.Loopback, PortOf(server));
		byte[] buffer = new byte[64];

		ValueTask<SocketReceiveFromResult> pending = server.ReceiveFromAsync(new Memory<byte>(buffer), SocketFlags.None, new IPEndPoint(IPAddress.Any, 0));
		Console.WriteLine("sent: " + await client.SendToAsync(new ReadOnlyMemory<byte>(Bytes("memory")), SocketFlags.None, target));
		SocketReceiveFromResult result = await pending;
		Console.WriteLine("received: " + result.ReceivedBytes + " '" + Text(buffer, result.ReceivedBytes) + "' from " + ((IPEndPoint)result.RemoteEndPoint).Address + ", client port: " + (((IPEndPoint)result.RemoteEndPoint).Port == PortOf(client)));

		Console.WriteLine("sent: " + await server.SendToAsync(new ArraySegment<byte>(Bytes("segment")), SocketFlags.None, result.RemoteEndPoint));
		client.Blocking = true;
		result = await client.ReceiveFromAsync(new ArraySegment<byte>(buffer, 8, 32), SocketFlags.None, new IPEndPoint(IPAddress.Any, 0));
		Console.WriteLine("received: " + result.ReceivedBytes + " '" + Encoding.UTF8.GetString(buffer, 8, result.ReceivedBytes) + "'");

		Console.WriteLine("sent: " + await client.SendToAsync(Bytes("short"), target));
		result = await server.ReceiveFromAsync(buffer, new IPEndPoint(IPAddress.Any, 0));
		Console.WriteLine("received: " + result.ReceivedBytes + " '" + Text(buffer, result.ReceivedBytes) + "'");
	}

	private static void Options()
	{
		Console.WriteLine("-- options");
		using var client = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		Socket socket = client.Client;

		client.Ttl = 42;
		Console.WriteLine("ttl: " + client.Ttl + ", " + socket.Ttl + ", " + (int)socket.GetSocketOption(SocketOptionLevel.IP, SocketOptionName.IpTimeToLive)!);
		Console.WriteLine("broadcast: " + client.EnableBroadcast);
		client.EnableBroadcast = true;
		Console.WriteLine("broadcast: " + client.EnableBroadcast + ", " + socket.EnableBroadcast);
		Console.WriteLine("multicast loopback: " + client.MulticastLoopback);
		client.MulticastLoopback = false;
		Console.WriteLine("multicast loopback: " + client.MulticastLoopback + ", " + socket.MulticastLoopback);
		client.MulticastLoopback = true;
		socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastTimeToLive, 3);
		Console.WriteLine("multicast ttl: " + (int)socket.GetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastTimeToLive)!);
		Console.WriteLine("dont fragment: " + client.DontFragment);
		client.DontFragment = true;
		Console.WriteLine("dont fragment: " + client.DontFragment + ", " + socket.DontFragment);
		socket.ReceiveBufferSize = 32768;
		// Linux keeps twice what it is asked for, for its own bookkeeping, and that is what it reports (as in .NET there)
		Console.WriteLine("receive buffer: " + (socket.ReceiveBufferSize == (OperatingSystem.IsLinux() ? 65536 : 32768)));
		Console.WriteLine("ipv6: " + Socket.OSSupportsIPv6 + ", ipv4: " + Socket.OSSupportsIPv4);

		// what Open.NAT does to say where the datagrams of a search leave the machine
		socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastInterface, IPAddress.Loopback.GetAddressBytes());
		Console.WriteLine("multicast interface set");
		Console.WriteLine("order: " + IPAddress.HostToNetworkOrder(0x01020304).ToString("X8") + " " + IPAddress.NetworkToHostOrder((short)0x0102).ToString("X4")
			+ " " + IPAddress.HostToNetworkOrder(0x0102030405060708L).ToString("X16"));

		try
		{
			socket.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.AddMembership, new byte[3]);
			Console.WriteLine("no exception");
		}
		catch (Exception e)
		{
			Console.WriteLine("membership of 3 bytes: " + e.GetType().Name);
		}
	}

	private static void Multicast()
	{
		Console.WriteLine("-- multicast");
		IPAddress group = IPAddress.Parse("239.77.12.9");

		// a group on the loopback interface: who is in it hears what is sent to it
		// Windows gives what is sent to a group to a socket that is bound to one address of the machine;
		// Linux and macOS give it only to a socket that is bound to every address
		using var listener = new UdpClient(new IPEndPoint(OperatingSystem.IsWindows() ? IPAddress.Loopback : IPAddress.Any, 0));
		using var sender = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
		int port = PortOf(listener.Client);
		listener.JoinMulticastGroup(group, IPAddress.Loopback);
		Console.WriteLine("joined");

		sender.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastInterface, IPAddress.Loopback.GetAddressBytes());
		sender.Ttl = 1;
		byte[] data = Bytes("to the group");
		Console.WriteLine("sent: " + sender.Send(data, data.Length, new IPEndPoint(group, port)));
		if (WaitReadable(listener.Client))
		{
			IPEndPoint? remote = null;
			Console.WriteLine("received: '" + Text(listener.Receive(ref remote)) + "' from " + remote!.Address + ", sender port: " + (remote.Port == PortOf(sender.Client)));
		}
		else Console.WriteLine("nothing received");

		// Windows leaves the group whatever interface it was joined on; Linux and macOS want the interface named again
		if (OperatingSystem.IsWindows()) listener.DropMulticastGroup(group);
		else listener.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.DropMembership, new MulticastOption(group, IPAddress.Loopback));
		Console.WriteLine("dropped");
		sender.Send(data, data.Length, new IPEndPoint(group, port));
		Console.WriteLine("more: " + listener.Client.Poll(200000, SelectMode.SelectRead));

		// the same with the options
		var membership = new MulticastOption(group, IPAddress.Loopback);
		Console.WriteLine("option: " + membership.Group + " " + membership.LocalAddress + " " + membership.InterfaceIndex);
		listener.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.AddMembership, membership);
		sender.Send(data, 6, new IPEndPoint(group, port));
		Console.WriteLine("readable: " + WaitReadable(listener.Client));
		listener.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.DropMembership, membership);

		try
		{
			listener.DropMulticastGroup(group);
			Console.WriteLine("no exception");
		}
		catch (SocketException e)
		{
			Console.WriteLine("dropped twice: " + e.SocketErrorCode);
		}

		try
		{
			listener.JoinMulticastGroup(IPAddress.Parse("10.1.2.3"), IPAddress.Loopback);
			Console.WriteLine("no exception");
		}
		catch (SocketException e)
		{
			Console.WriteLine("not a group: " + e.SocketErrorCode);
		}
	}

	private static void IPv6()
	{
		Console.WriteLine("-- ipv6");
		if (!Socket.OSSupportsIPv6)
		{
			Console.WriteLine("not supported");
			return;
		}

		using var server = new UdpClient(new IPEndPoint(IPAddress.IPv6Loopback, 0));
		using var client = new UdpClient(AddressFamily.InterNetworkV6);
		int port = PortOf(server.Client);
		Console.WriteLine("family: " + server.Client.AddressFamily + ", address " + ((IPEndPoint)server.Client.LocalEndPoint!).Address);

		byte[] data = Bytes("six");
		Console.WriteLine("sent: " + client.Send(data, data.Length, new IPEndPoint(IPAddress.IPv6Loopback, port)));
		IPEndPoint? remote = null;
		Console.WriteLine("received: '" + Text(server.Receive(ref remote)) + "' from " + remote!.Address + " " + remote.AddressFamily + ", client port: " + (remote.Port == PortOf(client.Client)));

		// what Open.NAT does for an IPv6 search: the number of the interface as bytes
		client.Client.SetSocketOption(SocketOptionLevel.IPv6, SocketOptionName.MulticastInterface, BitConverter.GetBytes((int)IPAddress.IPv6Loopback.ScopeId));
		Console.WriteLine("multicast interface set");
		client.Ttl = 9;
		Console.WriteLine("hops: " + client.Ttl);
	}

	private static void Interfaces()
	{
		Console.WriteLine("-- interfaces");
		NetworkInterface[] all = NetworkInterface.GetAllNetworkInterfaces();
		Console.WriteLine("some: " + (all.Length > 0));

		bool named = true;
		bool families = true;
		bool prefixes = true;
		NetworkInterface? loopback = null;
		foreach (NetworkInterface candidate in all)
		{
			if (candidate.Id.Length == 0 || candidate.Name.Length == 0 || candidate.Description.Length == 0) named = false;
			IPInterfaceProperties properties = candidate.GetIPProperties();
			foreach (UnicastIPAddressInformation address in properties.UnicastAddresses)
			{
				bool v4 = address.Address.AddressFamily == AddressFamily.InterNetwork;
				if (!v4 && address.Address.AddressFamily != AddressFamily.InterNetworkV6) families = false;
				if (address.PrefixLength < 0 || address.PrefixLength > (v4 ? 32 : 128)) prefixes = false;
				if (address.Address.Equals(IPAddress.Loopback)) loopback = candidate;
			}
			foreach (IPAddress server in properties.DnsAddresses)
			{
				if (server.AddressFamily != AddressFamily.InterNetwork && server.AddressFamily != AddressFamily.InterNetworkV6) families = false;
			}
			foreach (GatewayIPAddressInformation gateway in properties.GatewayAddresses)
			{
				if (gateway.Address.AddressFamily != AddressFamily.InterNetwork && gateway.Address.AddressFamily != AddressFamily.InterNetworkV6) families = false;
			}
		}
		Console.WriteLine("named: " + named + ", families: " + families + ", prefixes: " + prefixes);

		if (loopback == null)
		{
			Console.WriteLine("no loopback interface");
			return;
		}
		// Linux does not say whether its loopback interface is up and gives it a hardware address of six zero bytes (as .NET shows there)
		string status = loopback.OperationalStatus.ToString();
		string hardware = loopback.GetPhysicalAddress().ToString();
		if (OperatingSystem.IsLinux())
		{
			if (status == "Unknown") status = "Up";
			if (hardware == "000000000000") hardware = "";
		}
		Console.WriteLine("loopback: " + loopback.NetworkInterfaceType + ", " + status + ", IPv4: " + loopback.Supports(NetworkInterfaceComponent.IPv4)
			+ ", hardware address: '" + hardware + "'");
		IPInterfaceProperties loopbackProperties = loopback.GetIPProperties();
		foreach (UnicastIPAddressInformation address in loopbackProperties.UnicastAddresses)
		{
			if (!address.Address.Equals(IPAddress.Loopback)) continue;
			Console.WriteLine("address: " + address.Address + ", mask " + address.IPv4Mask + ", prefix " + address.PrefixLength);
		}
		Console.WriteLine("index: " + (loopbackProperties.GetIPv4Properties().Index == NetworkInterface.LoopbackInterfaceIndex) + ", gateways: " + loopbackProperties.GatewayAddresses.Count);

		// the way Open.NAT asks: with the methods of System.Linq
		List<IPAddress> addresses = all
			.Where(candidate => candidate.OperationalStatus == OperationalStatus.Up || candidate.OperationalStatus == OperationalStatus.Unknown)
			.SelectMany(candidate => candidate.GetIPProperties().UnicastAddresses.Select(address => address.Address))
			.Where(address => address.AddressFamily == AddressFamily.InterNetwork)
			.ToList();
		Console.WriteLine("up has loopback: " + addresses.Contains(IPAddress.Loopback));
		IEnumerable<IPAddress> servers = all.SelectMany(candidate => (IEnumerable<IPAddress>)candidate.GetIPProperties().DnsAddresses);
		IEnumerable<IPAddress> gateways = all.SelectMany(candidate => candidate.GetIPProperties().GatewayAddresses.Select(gateway => gateway.Address));
		Console.WriteLine("counted: " + (servers.Count() >= 0) + " " + (gateways.Count() >= 0));

		PhysicalAddress parsed = PhysicalAddress.Parse("00-1A-2B-3C-4D-5E");
		Console.WriteLine("physical: " + parsed + ", " + parsed.GetAddressBytes().Length + " bytes, equal: " + parsed.Equals(new PhysicalAddress(new byte[] { 0, 0x1A, 0x2B, 0x3C, 0x4D, 0x5E }))
			+ ", none: '" + PhysicalAddress.None + "'");
	}
}
