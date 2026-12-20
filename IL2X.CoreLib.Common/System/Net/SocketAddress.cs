using System.Net.Sockets;

namespace System.Net
{
	/// <summary>
	/// The bytes of a socket address the way <see cref="EndPoint.Serialize"/> stores them (Windows sockaddr
	/// layout: family, port, address). Used by LiteNetLib and similar libraries.
	/// </summary>
	public unsafe class SocketAddress
	{
		internal const int IPv4AddressSize = 16;
		internal const int IPv6AddressSize = 28;

		private readonly byte[] _buffer;
		private int _size;

		public SocketAddress(AddressFamily family) : this(family, SizeFor(family))
		{
		}

		public SocketAddress(AddressFamily family, int size)
		{
			if (size < 2) throw new ArgumentOutOfRangeException("size");
			_buffer = new byte[size];
			_size = size;
			WriteFamily(family);
		}

		internal SocketAddress(byte[] buffer, int size)
		{
			_buffer = buffer;
			_size = size;
		}

		public AddressFamily Family
		{
			get
			{
				int family = _buffer[0] | (_buffer[1] << 8);
				return (AddressFamily)family;
			}
		}

		public int Size
		{
			get => _size;
			set
			{
				if (value < 0 || value > _buffer.Length) throw new ArgumentOutOfRangeException("value");
				_size = value;
			}
		}

		public byte this[int offset]
		{
			get
			{
				if ((uint)offset >= (uint)_size) throw new IndexOutOfRangeException();
				return _buffer[offset];
			}
			set
			{
				if ((uint)offset >= (uint)_size) throw new IndexOutOfRangeException();
				_buffer[offset] = value;
			}
		}

		public bool Equals(SocketAddress? comparand)
		{
			if (comparand == null || comparand._size != _size) return false;
			for (int i = 0; i != _size; ++i)
			{
				if (_buffer[i] != comparand._buffer[i]) return false;
			}
			return true;
		}

		public override bool Equals(object? comparand) => Equals(comparand as SocketAddress);

		public override int GetHashCode()
		{
			int hash = _size;
			for (int i = 0; i != _size; ++i) hash = (hash * 31) + _buffer[i];
			return hash;
		}

		public override string ToString()
		{
			return Family.ToString() + ":" + _size.ToString();
		}

		internal byte[] RawBuffer => _buffer;

		internal static int SizeFor(AddressFamily family)
		{
			if (family == AddressFamily.InterNetwork) return IPv4AddressSize;
			if (family == AddressFamily.InterNetworkV6) return IPv6AddressSize;
			return IPv4AddressSize;
		}

		private void WriteFamily(AddressFamily family)
		{
			int value = (int)family;
			_buffer[0] = (byte)value;
			_buffer[1] = (byte)(value >> 8);
		}

		internal void WritePort(int port)
		{
			_buffer[2] = (byte)(port >> 8);
			_buffer[3] = (byte)port;
		}

		internal int ReadPort() => (_buffer[2] << 8) | _buffer[3];

		internal void WriteIPv4(IPAddress address)
		{
			byte[] bytes = address.GetAddressBytes();
			if (bytes.Length != 4) throw new ArgumentException("The address is not IPv4.", "address");
			System.Buffer.BlockCopy(bytes, 0, _buffer, 4, 4);
		}

		internal void WriteIPv6(IPAddress address)
		{
			byte[] bytes = address.GetAddressBytes();
			if (bytes.Length != 16) throw new ArgumentException("The address is not IPv6.", "address");
			// flow info stays 0
			System.Buffer.BlockCopy(bytes, 0, _buffer, 8, 16);
			uint scope = (uint)address.ScopeId;
			_buffer[24] = (byte)scope;
			_buffer[25] = (byte)(scope >> 8);
			_buffer[26] = (byte)(scope >> 16);
			_buffer[27] = (byte)(scope >> 24);
		}

		internal IPAddress ReadAddress()
		{
			AddressFamily family = Family;
			if (family == AddressFamily.InterNetwork)
			{
				long ipv4 = (uint)(_buffer[4] | (_buffer[5] << 8) | (_buffer[6] << 16) | (_buffer[7] << 24));
				return new IPAddress(ipv4);
			}
			if (family == AddressFamily.InterNetworkV6)
			{
				var bytes = new byte[16];
				System.Buffer.BlockCopy(_buffer, 8, bytes, 0, 16);
				long scope = (uint)(_buffer[24] | (_buffer[25] << 8) | (_buffer[26] << 16) | (_buffer[27] << 24));
				return new IPAddress(bytes, scope);
			}
			throw new SocketException(SocketError.AddressFamilyNotSupported);
		}

		internal SocketAddressNative ToNative()
		{
			IPAddress address = ReadAddress();
			return SocketAddressNative.Create(address, ReadPort());
		}

		internal void CopyFromNative(SocketAddressNative native)
		{
			IPEndPoint endPoint = SocketAddressNative.ToEndPoint(&native);
			AddressFamily family = endPoint.AddressFamily;
			WriteFamily(family);
			WritePort(endPoint.Port);
			if (family == AddressFamily.InterNetwork)
			{
				_size = IPv4AddressSize;
				WriteIPv4(endPoint.Address);
			}
			else
			{
				_size = IPv6AddressSize;
				if (_buffer.Length < IPv6AddressSize) throw new InvalidOperationException("The SocketAddress buffer is too small for IPv6.");
				WriteIPv6(endPoint.Address);
			}
		}
	}
}
