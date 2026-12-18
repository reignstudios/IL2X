namespace System.Net.Sockets
{
	/// <summary>
	/// The addressing scheme of a socket. The values are those of .NET (and of Winsock); il2x_socket.c
	/// translates them for other systems. Sockets can be created for InterNetwork and InterNetworkV6.
	/// </summary>
	public enum AddressFamily
	{
		Unknown = -1,
		Unspecified = 0,
		Unix = 1,
		InterNetwork = 2,
		InterNetworkV6 = 23
	}

	/// <summary>Sockets can be created for Stream (TCP) and Dgram (UDP).</summary>
	public enum SocketType
	{
		Unknown = -1,
		Stream = 1,
		Dgram = 2,
		Raw = 3,
		Rdm = 4,
		Seqpacket = 5
	}

	public enum ProtocolType
	{
		Unknown = -1,
		Unspecified = 0,
		IP = 0,
		Icmp = 1,
		Tcp = 6,
		Udp = 17,
		IPv6 = 41,
		IcmpV6 = 58
	}

	public enum SocketShutdown
	{
		Receive = 0,
		Send = 1,
		Both = 2
	}

	public enum SelectMode
	{
		SelectRead = 0,
		SelectWrite = 1,
		SelectError = 2
	}

	/// <summary>Deviation from .NET: only None is supported; the functions that take flags reject every other value.</summary>
	[Flags]
	public enum SocketFlags
	{
		None = 0,
		OutOfBand = 1,
		Peek = 2,
		DontRoute = 4,
		Truncated = 0x100,
		ControlDataTruncated = 0x200,
		Broadcast = 0x400,
		Multicast = 0x800,
		Partial = 0x8000
	}

	public enum SocketOptionLevel
	{
		IP = 0,
		Tcp = 6,
		Udp = 17,
		IPv6 = 41,
		Socket = 0xFFFF
	}

	/// <summary>
	/// The options il2x_socket.c knows on every system; names of different levels share numbers.
	/// Any other option is a SocketException with SocketError.ProtocolOption.
	/// </summary>
	public enum SocketOptionName
	{
		// SocketOptionLevel.Socket
		ReuseAddress = 0x0004,
		DontRoute = 0x0010,
		KeepAlive = 0x0008,
		Broadcast = 0x0020,
		SendBuffer = 0x1001,
		ReceiveBuffer = 0x1002,
		SendTimeout = 0x1005,
		ReceiveTimeout = 0x1006,
		Error = 0x1007,
		Type = 0x1008,
		ExclusiveAddressUse = ~ReuseAddress,

		// SocketOptionLevel.Tcp
		NoDelay = 1,

		// SocketOptionLevel.IP and, but for the last one, SocketOptionLevel.IPv6
		IpTimeToLive = 4,
		MulticastInterface = 9,
		MulticastTimeToLive = 10,
		MulticastLoopback = 11,
		AddMembership = 12,
		DropMembership = 13,
		DontFragment = 14,

		// SocketOptionLevel.IPv6
		IPv6Only = 27
	}

	/// <summary>The error codes of sockets. The values are those of .NET, which are the error codes of Winsock.</summary>
	public enum SocketError
	{
		SocketError = -1,
		Success = 0,
		OperationAborted = 995,
		IOPending = 997,
		Interrupted = 10004,
		AccessDenied = 10013,
		Fault = 10014,
		InvalidArgument = 10022,
		TooManyOpenSockets = 10024,
		WouldBlock = 10035,
		InProgress = 10036,
		AlreadyInProgress = 10037,
		NotSocket = 10038,
		DestinationAddressRequired = 10039,
		MessageSize = 10040,
		ProtocolType = 10041,
		ProtocolOption = 10042,
		ProtocolNotSupported = 10043,
		SocketNotSupported = 10044,
		OperationNotSupported = 10045,
		ProtocolFamilyNotSupported = 10046,
		AddressFamilyNotSupported = 10047,
		AddressAlreadyInUse = 10048,
		AddressNotAvailable = 10049,
		NetworkDown = 10050,
		NetworkUnreachable = 10051,
		NetworkReset = 10052,
		ConnectionAborted = 10053,
		ConnectionReset = 10054,
		NoBufferSpaceAvailable = 10055,
		IsConnected = 10056,
		NotConnected = 10057,
		Shutdown = 10058,
		TimedOut = 10060,
		ConnectionRefused = 10061,
		HostDown = 10064,
		HostUnreachable = 10065,
		ProcessLimit = 10067,
		SystemNotReady = 10091,
		VersionNotSupported = 10092,
		NotInitialized = 10093,
		Disconnecting = 10101,
		TypeNotFound = 10109,
		HostNotFound = 11001,
		TryAgain = 11002,
		NoRecovery = 11003,
		NoData = 11004
	}
}
