using System.Net.Sockets;

namespace System.Net
{
	/// <summary>
	/// A network address. <see cref="IPEndPoint"/> is the only kind of end point sockets work with.
	/// </summary>
	public abstract class EndPoint
	{
		public virtual AddressFamily AddressFamily => throw new NotImplementedException();

		/// <summary>The socket address of this end point.</summary>
		public virtual SocketAddress Serialize() => throw new NotImplementedException();

		/// <summary>An end point of the same kind for a serialized address.</summary>
		public virtual EndPoint Create(SocketAddress socketAddress) => throw new NotImplementedException();
	}

	/// <summary>An address of the internet protocol with a port.</summary>
	public class IPEndPoint : EndPoint
	{
		public const int MinPort = 0x00000000;
		public const int MaxPort = 0x0000FFFF;

		private IPAddress _address;
		private int _port;

		/// <summary>An end point of an IPv4 address given as a number, see <see cref="IPAddress(long)"/>.</summary>
		public IPEndPoint(long address, int port)
		{
			if (port < MinPort || port > MaxPort) throw new ArgumentOutOfRangeException("port");
			_address = new IPAddress(address);
			_port = port;
		}

		public IPEndPoint(IPAddress address, int port)
		{
			if (address == null) throw new ArgumentNullException("address");
			if (port < MinPort || port > MaxPort) throw new ArgumentOutOfRangeException("port");
			_address = address;
			_port = port;
		}

		public override AddressFamily AddressFamily => _address.AddressFamily;

		public IPAddress Address
		{
			get => _address;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				_address = value;
			}
		}

		public int Port
		{
			get => _port;
			set
			{
				if (value < MinPort || value > MaxPort) throw new ArgumentOutOfRangeException("value");
				_port = value;
			}
		}

		public override SocketAddress Serialize()
		{
			var address = new SocketAddress(AddressFamily);
			address.WritePort(_port);
			if (AddressFamily == AddressFamily.InterNetwork) address.WriteIPv4(_address);
			else address.WriteIPv6(_address);
			return address;
		}

		public override EndPoint Create(SocketAddress socketAddress)
		{
			if (socketAddress == null) throw new ArgumentNullException("socketAddress");
			return new IPEndPoint(socketAddress.ReadAddress(), socketAddress.ReadPort());
		}

		/// <summary>"address:port"; IPv6 addresses are put in square brackets.</summary>
		public override string ToString()
		{
			string address = _address.ToString();
			if (_address.AddressFamily == AddressFamily.InterNetworkV6) address = "[" + address + "]";
			return address + ":" + _port.ToString();
		}

		public override bool Equals(object? comparand)
		{
			IPEndPoint? other = comparand as IPEndPoint;
			return other != null && other._address.Equals(_address) && other._port == _port;
		}

		public override int GetHashCode() => _address.GetHashCode() ^ _port;

		public static IPEndPoint Parse(string s)
		{
			if (s == null) throw new ArgumentNullException("s");
			return Parse(s.AsSpan());
		}

		public static IPEndPoint Parse(ReadOnlySpan<char> s)
		{
			IPEndPoint? result;
			if (!TryParse(s, out result)) throw new FormatException("An invalid IPEndPoint was specified.");
			return result!;
		}

		public static bool TryParse(string s, out IPEndPoint? result)
		{
			if (s == null)
			{
				result = null;
				return false;
			}
			return TryParse(s.AsSpan(), out result);
		}

		/// <summary>An address, optionally followed by a colon and a port; an IPv6 address with a port is in square brackets.</summary>
		public static bool TryParse(ReadOnlySpan<char> s, out IPEndPoint? result)
		{
			result = null;

			// the last colon starts the port, unless it belongs to an IPv6 address without brackets
			int addressLength = s.Length;
			int lastColon = -1;
			for (int i = s.Length - 1; i >= 0; --i)
			{
				if (s[i] == ':')
				{
					lastColon = i;
					break;
				}
			}
			if (lastColon > 0)
			{
				if (s[lastColon - 1] == ']')
				{
					addressLength = lastColon;
				}
				else
				{
					bool otherColon = false;
					for (int i = 0; i < lastColon; ++i)
					{
						if (s[i] == ':')
						{
							otherColon = true;
							break;
						}
					}
					if (!otherColon) addressLength = lastColon;
				}
			}

			IPAddress? address;
			if (!IPAddress.TryParse(s.Slice(0, addressLength), out address)) return false;

			int port = 0;
			if (addressLength != s.Length)
			{
				if (addressLength + 1 == s.Length) return false;
				for (int i = addressLength + 1; i < s.Length; ++i)
				{
					if (s[i] < '0' || s[i] > '9') return false;
					port = port * 10 + (s[i] - '0');
					if (port > MaxPort) return false;
				}
			}

			result = new IPEndPoint(address!, port);
			return true;
		}
	}
}
