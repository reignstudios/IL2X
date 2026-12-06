using System.Net.Sockets;
using System.Text;

namespace System.Net
{
	/// <summary>
	/// An address of the internet protocol: 4 bytes (IPv4) or 16 bytes with a scope (IPv6).
	///
	/// Deviations from .NET:
	/// - The scope of an IPv6 address in text has to be a number ("fe80::1%4"); .NET also looks up the names
	///   of network interfaces on systems that name scopes that way.
	/// - The static addresses (Any, Loopback, ...) are ordinary objects; .NET makes theirs read only.
	/// </summary>
	public unsafe class IPAddress
	{
		public static readonly IPAddress Any = new IPAddress(new byte[] { 0, 0, 0, 0 });
		public static readonly IPAddress Loopback = new IPAddress(new byte[] { 127, 0, 0, 1 });
		public static readonly IPAddress Broadcast = new IPAddress(new byte[] { 255, 255, 255, 255 });
		public static readonly IPAddress None = Broadcast;

		public static readonly IPAddress IPv6Any = new IPAddress(new byte[16], 0);
		public static readonly IPAddress IPv6Loopback = new IPAddress(new byte[] { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1 }, 0);
		public static readonly IPAddress IPv6None = IPv6Any;

		private const int IPv4Length = 4;
		private const int IPv6Length = 16;
		private const string InvalidAddress = "An invalid IP address was specified.";

		/// <summary>The address in network order: 4 or 16 bytes.</summary>
		private readonly byte[] _bytes;
		private uint _scopeId;
		private string? _text;

		/// <summary>An IPv4 address from its bytes in network order, the first byte in the lowest 8 bits.</summary>
		public IPAddress(long newAddress)
		{
			if (newAddress < 0 || newAddress > 0x00000000FFFFFFFFL) throw new ArgumentOutOfRangeException("newAddress");
			_bytes = new byte[] { (byte)newAddress, (byte)(newAddress >> 8), (byte)(newAddress >> 16), (byte)(newAddress >> 24) };
		}

		/// <summary>An address from its bytes in network order: 4 of them for IPv4, 16 for IPv6.</summary>
		public IPAddress(byte[] address)
		{
			if (address == null) throw new ArgumentNullException("address");
			if (address.Length != IPv4Length && address.Length != IPv6Length) throw new ArgumentException(InvalidAddress, "address");
			_bytes = (byte[])address.Clone();
		}

		public IPAddress(byte[] address, long scopeid)
		{
			if (address == null) throw new ArgumentNullException("address");
			if (address.Length != IPv6Length) throw new ArgumentException(InvalidAddress, "address");
			if (scopeid < 0 || scopeid > 0x00000000FFFFFFFFL) throw new ArgumentOutOfRangeException("scopeid");
			_bytes = (byte[])address.Clone();
			_scopeId = (uint)scopeid;
		}

		public IPAddress(ReadOnlySpan<byte> address)
		{
			if (address.Length != IPv4Length && address.Length != IPv6Length) throw new ArgumentException(InvalidAddress, "address");
			_bytes = address.ToArray();
		}

		public IPAddress(ReadOnlySpan<byte> address, long scopeid)
		{
			if (address.Length != IPv6Length) throw new ArgumentException(InvalidAddress, "address");
			if (scopeid < 0 || scopeid > 0x00000000FFFFFFFFL) throw new ArgumentOutOfRangeException("scopeid");
			_bytes = address.ToArray();
			_scopeId = (uint)scopeid;
		}

		internal IPAddress(byte* bytes, int count, uint scopeId)
		{
			_bytes = new byte[count];
			for (int i = 0; i < count; ++i) _bytes[i] = bytes[i];
			_scopeId = scopeId;
		}

		public AddressFamily AddressFamily => _bytes.Length == IPv4Length ? AddressFamily.InterNetwork : AddressFamily.InterNetworkV6;

		private bool IsIPv4 => _bytes.Length == IPv4Length;

		/// <summary>The scope of an IPv6 address: the number of the network interface a link local address belongs to.</summary>
		public long ScopeId
		{
			get
			{
				if (IsIPv4) throw new SocketException(SocketError.OperationNotSupported);
				return _scopeId;
			}
			set
			{
				if (IsIPv4) throw new SocketException(SocketError.OperationNotSupported);
				if (value < 0 || value > 0x00000000FFFFFFFFL) throw new ArgumentOutOfRangeException("value");
				_scopeId = (uint)value;
				_text = null;
			}
		}

		/// <summary>An IPv4 address as a number, see the constructor that takes one.</summary>
		[Obsolete("IPAddress.Address is address family dependent and has been deprecated. Use IPAddress.Equals to perform comparisons instead.")]
		public long Address
		{
			get
			{
				if (!IsIPv4) throw new SocketException(SocketError.OperationNotSupported);
				return (long)((uint)_bytes[0] | ((uint)_bytes[1] << 8) | ((uint)_bytes[2] << 16) | ((uint)_bytes[3] << 24));
			}
		}

		public bool IsIPv6Multicast => !IsIPv4 && _bytes[0] == 0xFF;
		public bool IsIPv6LinkLocal => !IsIPv4 && _bytes[0] == 0xFE && (_bytes[1] & 0xC0) == 0x80;
		public bool IsIPv6SiteLocal => !IsIPv4 && _bytes[0] == 0xFE && (_bytes[1] & 0xC0) == 0xC0;
		public bool IsIPv6Teredo => !IsIPv4 && _bytes[0] == 0x20 && _bytes[1] == 0x01 && _bytes[2] == 0 && _bytes[3] == 0;
		public bool IsIPv6UniqueLocal => !IsIPv4 && (_bytes[0] & 0xFE) == 0xFC;

		/// <summary>Whether this is an IPv6 address that stands for an IPv4 address (::ffff:a.b.c.d).</summary>
		public bool IsIPv4MappedToIPv6
		{
			get
			{
				if (IsIPv4) return false;
				for (int i = 0; i < 10; ++i)
				{
					if (_bytes[i] != 0) return false;
				}
				return _bytes[10] == 0xFF && _bytes[11] == 0xFF;
			}
		}

		public byte[] GetAddressBytes() => (byte[])_bytes.Clone();

		public bool TryWriteBytes(Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < _bytes.Length)
			{
				bytesWritten = 0;
				return false;
			}
			for (int i = 0; i < _bytes.Length; ++i) destination[i] = _bytes[i];
			bytesWritten = _bytes.Length;
			return true;
		}

		/// <summary>Writes the 4 or 16 bytes of the address.</summary>
		internal void WriteBytes(byte* destination)
		{
			for (int i = 0; i < _bytes.Length; ++i) destination[i] = _bytes[i];
		}

		public IPAddress MapToIPv6()
		{
			if (!IsIPv4) return this;
			byte[] bytes = new byte[IPv6Length];
			bytes[10] = 0xFF;
			bytes[11] = 0xFF;
			for (int i = 0; i < IPv4Length; ++i) bytes[12 + i] = _bytes[i];
			return new IPAddress(bytes, 0);
		}

		/// <summary>The last four bytes of an IPv6 address as an IPv4 address; what they mean is up to the caller.</summary>
		public IPAddress MapToIPv4()
		{
			if (IsIPv4) return this;
			return new IPAddress(new byte[] { _bytes[12], _bytes[13], _bytes[14], _bytes[15] });
		}

		public static bool IsLoopback(IPAddress address)
		{
			if (address == null) throw new ArgumentNullException("address");
			if (address.IsIPv4) return address._bytes[0] == 127;
			if (address.IsIPv4MappedToIPv6) return address._bytes[12] == 127;
			for (int i = 0; i < 15; ++i)
			{
				if (address._bytes[i] != 0) return false;
			}
			return address._bytes[15] == 1;
		}

		public override bool Equals(object? comparand)
		{
			IPAddress? other = comparand as IPAddress;
			if (other == null || other._bytes.Length != _bytes.Length) return false;
			for (int i = 0; i < _bytes.Length; ++i)
			{
				if (_bytes[i] != other._bytes[i]) return false;
			}
			return IsIPv4 || _scopeId == other._scopeId;
		}

		public override int GetHashCode()
		{
			int hash = (int)_scopeId;
			for (int i = 0; i < _bytes.Length; ++i) hash = unchecked(hash * 31 + _bytes[i]);
			return hash;
		}

		// ---- byte order ----

		public static long HostToNetworkOrder(long host)
		{
			if (!BitConverter.IsLittleEndian) return host;
			ulong value = (ulong)host;
			value = ((value & 0x00000000FFFFFFFFUL) << 32) | ((value & 0xFFFFFFFF00000000UL) >> 32);
			value = ((value & 0x0000FFFF0000FFFFUL) << 16) | ((value & 0xFFFF0000FFFF0000UL) >> 16);
			value = ((value & 0x00FF00FF00FF00FFUL) << 8) | ((value & 0xFF00FF00FF00FF00UL) >> 8);
			return (long)value;
		}

		public static int HostToNetworkOrder(int host)
		{
			if (!BitConverter.IsLittleEndian) return host;
			uint value = (uint)host;
			return (int)((value << 24) | ((value & 0x0000FF00U) << 8) | ((value & 0x00FF0000U) >> 8) | (value >> 24));
		}

		public static short HostToNetworkOrder(short host)
		{
			if (!BitConverter.IsLittleEndian) return host;
			ushort value = (ushort)host;
			return (short)(ushort)((value << 8) | (value >> 8));
		}

		public static long NetworkToHostOrder(long network) => HostToNetworkOrder(network);
		public static int NetworkToHostOrder(int network) => HostToNetworkOrder(network);
		public static short NetworkToHostOrder(short network) => HostToNetworkOrder(network);

		// ---- text ----

		public override string ToString()
		{
			string? text = _text;
			if (text == null)
			{
				var builder = new StringBuilder(IsIPv4 ? 15 : 48);
				if (IsIPv4) AppendIPv4(builder, _bytes, 0);
				else AppendIPv6(builder);
				text = builder.ToString();
				_text = text;
			}
			return text;
		}

		public bool TryFormat(Span<char> destination, out int charsWritten)
		{
			string text = ToString();
			if (destination.Length < text.Length)
			{
				charsWritten = 0;
				return false;
			}
			for (int i = 0; i < text.Length; ++i) destination[i] = text[i];
			charsWritten = text.Length;
			return true;
		}

		private static void AppendIPv4(StringBuilder builder, byte[] bytes, int start)
		{
			for (int i = 0; i < IPv4Length; ++i)
			{
				if (i != 0) builder.Append('.');
				builder.Append((int)bytes[start + i]);
			}
		}

		/// <summary>The form of RFC 5952: lower case, no leading zeros, the longest run of zero groups left out.</summary>
		private void AppendIPv6(StringBuilder builder)
		{
			int* groups = stackalloc int[8];
			for (int i = 0; i < 8; ++i) groups[i] = (_bytes[2 * i] << 8) | _bytes[2 * i + 1];

			// addresses that carry an IPv4 address end with it in its usual form
			bool embedded = false;
			if (groups[0] == 0 && groups[1] == 0 && groups[2] == 0 && groups[3] == 0 && groups[6] != 0)
			{
				// mapped and compatible addresses, and those of SIIT
				embedded = (groups[4] == 0 && (groups[5] == 0 || groups[5] == 0xFFFF)) || (groups[4] == 0xFFFF && groups[5] == 0);
			}
			if (groups[4] == 0 && groups[5] == 0x5EFE) embedded = true; // ISATAP
			int count = embedded ? 6 : 8;

			// the first of the longest runs of zeros, when it has more than one group
			int zeroStart = -1;
			int zeroLength = 1;
			for (int i = 0; i < count; ++i)
			{
				if (groups[i] != 0) continue;
				int end = i;
				while (end < count && groups[end] == 0) ++end;
				if (end - i > zeroLength)
				{
					zeroStart = i;
					zeroLength = end - i;
				}
				i = end;
			}

			bool needsColon = false;
			for (int i = 0; i < count; ++i)
			{
				if (i == zeroStart)
				{
					builder.Append(':').Append(':');
					needsColon = false;
					i += zeroLength - 1;
					continue;
				}
				if (needsColon) builder.Append(':');
				needsColon = true;
				AppendHex(builder, groups[i]);
			}

			if (embedded)
			{
				if (needsColon) builder.Append(':');
				AppendIPv4(builder, _bytes, 12);
			}
			if (_scopeId != 0) builder.Append('%').Append(_scopeId.ToString());
		}

		private static void AppendHex(StringBuilder builder, int value)
		{
			bool started = false;
			for (int shift = 12; shift >= 0; shift -= 4)
			{
				int digit = (value >> shift) & 0xF;
				if (digit == 0 && !started && shift != 0) continue;
				started = true;
				builder.Append((char)(digit < 10 ? '0' + digit : 'a' + digit - 10));
			}
		}

		// ---- parsing ----

		public static IPAddress Parse(string ipString)
		{
			if (ipString == null) throw new ArgumentNullException("ipString");
			return Parse(ipString.AsSpan());
		}

		public static IPAddress Parse(ReadOnlySpan<char> ipSpan)
		{
			IPAddress? address;
			if (!TryParse(ipSpan, out address)) throw new FormatException(InvalidAddress);
			return address!;
		}

		public static bool TryParse(string? ipString, out IPAddress? address)
		{
			if (ipString == null)
			{
				address = null;
				return false;
			}
			return TryParse(ipString.AsSpan(), out address);
		}

		public static bool TryParse(ReadOnlySpan<char> ipSpan, out IPAddress? address)
		{
			address = null;

			// a colon is what only IPv6 addresses have
			bool isIPv6 = false;
			for (int i = 0; i < ipSpan.Length; ++i)
			{
				if (ipSpan[i] == ':')
				{
					isIPv6 = true;
					break;
				}
			}

			if (isIPv6)
			{
				byte[] bytes = new byte[IPv6Length];
				uint scope;
				if (!TryParseIPv6(ipSpan, bytes, out scope)) return false;
				address = new IPAddress(bytes, scope);
				return true;
			}

			long value;
			if (!TryParseIPv4(ipSpan, false, out value)) return false;

			// the first byte of the address is the highest of the number
			address = new IPAddress(new byte[] { (byte)(value >> 24), (byte)(value >> 16), (byte)(value >> 8), (byte)value });
			return true;
		}

		/// <summary>
		/// An IPv4 address of one to four numbers separated by dots, where the last number fills the bytes
		/// the ones before it leave: "127.0.0.1", "127.1", "2130706433". Unless strict, numbers are also read
		/// as hexadecimal ("0x7f") and octal ("0177") ones, like every system does.
		/// </summary>
		private static bool TryParseIPv4(ReadOnlySpan<char> text, bool strict, out long address)
		{
			address = 0;
			long* parts = stackalloc long[4];
			int partCount = 0;
			int position = 0;

			while (true)
			{
				if (partCount == 4 || position >= text.Length) return false;

				int numberBase = 10;
				bool anyDigit = false;
				if (!strict && text[position] == '0')
				{
					numberBase = 8;
					anyDigit = true;
					++position;
					if (position < text.Length && (text[position] == 'x' || text[position] == 'X'))
					{
						numberBase = 16;
						anyDigit = false;
						++position;
					}
				}

				long value = 0;
				while (position < text.Length && text[position] != '.')
				{
					int digit = HexDigit(text[position]);
					if (digit < 0 || digit >= numberBase) return false;
					value = value * numberBase + digit;
					if (value > 0xFFFFFFFFL) return false;
					anyDigit = true;
					++position;
				}
				if (!anyDigit) return false;
				parts[partCount++] = value;

				if (position >= text.Length) break;
				++position; // the dot, after which another number has to follow
			}

			if (strict && partCount != 4) return false;

			// every number but the last one is one byte
			long limit = 0xFFFFFFFFL;
			for (int i = 0; i < partCount - 1; ++i)
			{
				if (parts[i] > 0xFF) return false;
				address |= parts[i] << (24 - 8 * i);
				limit >>= 8;
			}
			if (parts[partCount - 1] > limit) return false;
			address |= parts[partCount - 1];
			return true;
		}

		private static int HexDigit(char c)
		{
			if (c >= '0' && c <= '9') return c - '0';
			if (c >= 'a' && c <= 'f') return c - 'a' + 10;
			if (c >= 'A' && c <= 'F') return c - 'A' + 10;
			return -1;
		}

		/// <summary>
		/// An IPv6 address: groups of up to four hexadecimal digits separated by colons, "::" for one run of
		/// zero groups, optionally an IPv4 address for the last two groups, a scope ("%4"), and square
		/// brackets around all of it, which a port may follow ("[::1]:80"; the port is not part of the result).
		/// </summary>
		private static bool TryParseIPv6(ReadOnlySpan<char> text, byte[] bytes, out uint scope)
		{
			scope = 0;
			int start = 0;
			int end = text.Length;

			if (end != 0 && text[0] == '[')
			{
				int close = -1;
				for (int i = 1; i < end; ++i)
				{
					if (text[i] == ']')
					{
						close = i;
						break;
					}
				}
				if (close < 0) return false;

				// nothing after the bracket, or a port
				if (close + 1 < end)
				{
					if (text[close + 1] != ':' || close + 2 >= end) return false;
					int port = 0;
					for (int i = close + 2; i < end; ++i)
					{
						if (text[i] < '0' || text[i] > '9') return false;
						port = port * 10 + (text[i] - '0');
						if (port > 0xFFFF) return false;
					}
				}
				start = 1;
				end = close;
			}

			// the scope
			for (int i = start; i < end; ++i)
			{
				if (text[i] != '%') continue;
				if (i + 1 >= end) return false;
				ulong value = 0;
				for (int j = i + 1; j < end; ++j)
				{
					if (text[j] < '0' || text[j] > '9') return false;
					value = value * 10 + (ulong)(text[j] - '0');
					if (value > 0xFFFFFFFFUL) return false;
				}
				scope = (uint)value;
				end = i;
				break;
			}

			int* groups = stackalloc int[8];
			int groupCount = 0;
			int compressAt = -1; // the number of groups in front of "::"
			int position = start;

			if (end - start < 2) return false;
			if (text[position] == ':')
			{
				// only "::" can start with a colon
				if (text[position + 1] != ':') return false;
				compressAt = 0;
				position += 2;
			}

			while (position < end)
			{
				if (groupCount == 8) return false;

				// one group: hexadecimal digits up to a colon, or an IPv4 address up to the end
				int groupStart = position;
				int value = 0;
				bool isIPv4 = false;
				while (position < end && text[position] != ':')
				{
					if (text[position] == '.')
					{
						isIPv4 = true;
						break;
					}
					int digit = HexDigit(text[position]);
					if (digit < 0 || position - groupStart == 4) return false;
					value = (value << 4) | digit;
					++position;
				}

				if (isIPv4)
				{
					long address;
					if (groupCount > 6 || !TryParseIPv4(text.Slice(groupStart, end - groupStart), true, out address)) return false;
					groups[groupCount++] = (int)(address >> 16);
					groups[groupCount++] = (int)(address & 0xFFFF);
					position = end;
					break;
				}

				if (position == groupStart) return false; // an empty group
				groups[groupCount++] = value;

				if (position < end)
				{
					++position; // the colon
					if (position < end && text[position] == ':')
					{
						if (compressAt >= 0) return false; // a second "::"
						compressAt = groupCount;
						++position;
					}
					else if (position == end)
					{
						return false; // a single colon at the end
					}
				}
			}

			if (compressAt < 0)
			{
				if (groupCount != 8) return false;
			}
			else if (groupCount == 8)
			{
				return false; // "::" stands for at least one group
			}

			// the groups in front of "::" keep their place, the ones after it move to the end
			int missing = 8 - groupCount;
			for (int i = 0; i < 8; ++i)
			{
				int value;
				if (compressAt < 0 || i < compressAt) value = groups[i];
				else if (i < compressAt + missing) value = 0;
				else value = groups[i - missing];
				bytes[2 * i] = (byte)(value >> 8);
				bytes[2 * i + 1] = (byte)value;
			}
			return true;
		}
	}
}
