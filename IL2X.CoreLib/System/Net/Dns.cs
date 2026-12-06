using System.Net.Sockets;

namespace System.Net
{
	/// <summary>What <see cref="Dns.GetHostEntry(string)"/> finds out about a host.</summary>
	public class IPHostEntry
	{
		public string HostName { get; set; } = "";
		public string[] Aliases { get; set; } = new string[0];
		public IPAddress[] AddressList { get; set; } = new IPAddress[0];
	}

	/// <summary>
	/// Looks up the addresses of host names with the resolver of the operating system (il2x_socket.c).
	///
	/// Deviations from .NET:
	/// - The asynchronous lookups run the synchronous ones on the thread pool (see SocketAsync.cs), and
	///   there are no Begin... methods.
	/// - There is no lookup of the name of an address: GetHostEntry returns the name it was given.
	/// - Host names are ASCII text; names with other characters are not converted and not found.
	/// - At most 64 addresses of a host are returned.
	/// </summary>
	public static unsafe partial class Dns
	{
		private const int MaxAddresses = 64;
		private const int MaxHostNameLength = 255;

		/// <summary>The name of this machine.</summary>
		public static string GetHostName()
		{
			byte* buffer = stackalloc byte[MaxHostNameLength + 1];
			int error = SocketNative.HostName(buffer, MaxHostNameLength + 1);
			if (error != 0) throw new SocketException(error);

			int length = 0;
			while (length < MaxHostNameLength && buffer[length] != 0) ++length;
			char* chars = stackalloc char[MaxHostNameLength];
			for (int i = 0; i < length; ++i) chars[i] = (char)buffer[i];
			return new string(chars, 0, length);
		}

		/// <summary>
		/// The addresses of a host. The text of an address is that address, without a lookup; an empty
		/// name stands for this machine.
		/// </summary>
		public static IPAddress[] GetHostAddresses(string hostNameOrAddress)
		{
			if (hostNameOrAddress == null) throw new ArgumentNullException("hostNameOrAddress");

			IPAddress? literal;
			if (IPAddress.TryParse(hostNameOrAddress, out literal)) return new IPAddress[] { literal! };

			string name = hostNameOrAddress.Length == 0 ? GetHostName() : hostNameOrAddress;
			if (name.Length > MaxHostNameLength) throw new ArgumentOutOfRangeException("hostNameOrAddress");

			byte* host = stackalloc byte[MaxHostNameLength + 1];
			for (int i = 0; i < name.Length; ++i)
			{
				char c = name[i];
				if (c == 0 || c > 0x7F) throw new SocketException(SocketError.HostNotFound);
				host[i] = (byte)c;
			}
			host[name.Length] = 0;

			SocketAddressNative* addresses = stackalloc SocketAddressNative[MaxAddresses];
			int count = 0;
			int error = SocketNative.Resolve(host, addresses, MaxAddresses, &count);
			if (error != 0) throw new SocketException(error);
			if (count == 0) throw new SocketException(SocketError.NoData);

			// resolvers can list an address more than once
			var result = new IPAddress[count];
			int unique = 0;
			for (int i = 0; i < count; ++i)
			{
				IPAddress address = SocketAddressNative.ToAddress(&addresses[i]);
				bool known = false;
				for (int j = 0; j < unique; ++j)
				{
					if (result[j].Equals(address))
					{
						known = true;
						break;
					}
				}
				if (!known) result[unique++] = address;
			}
			if (unique != count) Array.Resize(ref result, unique);
			return result;
		}

		public static IPHostEntry GetHostEntry(string hostNameOrAddress)
		{
			IPAddress[] addresses = GetHostAddresses(hostNameOrAddress);
			return new IPHostEntry
			{
				HostName = hostNameOrAddress.Length == 0 ? GetHostName() : hostNameOrAddress,
				AddressList = addresses
			};
		}

		public static IPHostEntry GetHostEntry(IPAddress address)
		{
			if (address == null) throw new ArgumentNullException("address");
			return new IPHostEntry { HostName = address.ToString(), AddressList = new IPAddress[] { address } };
		}
	}
}
