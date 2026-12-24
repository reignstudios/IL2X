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
}
