using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using IL2X;

// The network interfaces of the machine, over il2x_netif.h.
//
// Intentional differences from .NET:
// - GetAllNetworkInterfaces reads everything about every interface at once; the objects it returns are a
//   picture of that moment (.NET asks the system again for some properties).
// - Only what il2x_netif.h knows is there: the addresses of an interface with their prefix lengths, the
//   servers of the domain name system, the gateways, kind, state, speed, hardware address and the longest
//   packet. Multicast and anycast addresses, the servers of DHCP and WINS and the lifetimes of addresses are
//   not read: those collections are empty and the properties of an address that need them throw
//   PlatformNotSupportedException, as they do in .NET on systems that do not know them.
// - Statistics (GetIPStatistics, GetIPv4Statistics), IPGlobalProperties, Ping and the events of
//   NetworkChange are not implemented.
// - Outside of Windows the name, id and description of an interface are all its name, as in .NET. What the
//   system does not tell (see il2x_netif.h) is NetworkInterfaceType.Unknown, a speed of -1, an empty
//   hardware address and no gateways, where .NET throws or reads more files.
// - On a platform without network interfaces GetAllNetworkInterfaces throws PlatformNotSupportedException.
namespace System.Net.NetworkInformation
{
	public enum OperationalStatus
	{
		Up = 1,
		Down,
		Testing,
		Unknown,
		Dormant,
		NotPresent,
		LowerLayerDown
	}

	public enum NetworkInterfaceType
	{
		Unknown = 1,
		Ethernet = 6,
		TokenRing = 9,
		Fddi = 15,
		BasicIsdn = 20,
		PrimaryIsdn = 21,
		Ppp = 23,
		Loopback = 24,
		Ethernet3Megabit = 26,
		Slip = 28,
		Atm = 37,
		GenericModem = 48,
		FastEthernetT = 62,
		Isdn = 63,
		FastEthernetFx = 69,
		Wireless80211 = 71,
		AsymmetricDsl = 94,
		RateAdaptDsl = 95,
		SymmetricDsl = 96,
		VeryHighSpeedDsl = 97,
		IPOverAtm = 114,
		GigabitEthernet = 117,
		Tunnel = 131,
		MultiRateSymmetricDsl = 143,
		HighPerformanceSerialBus = 144,
		Wman = 237,
		Wwanpp = 243,
		Wwanpp2 = 244
	}

	public enum NetworkInterfaceComponent
	{
		IPv4,
		IPv6
	}

	public class NetworkInformationException : Win32Exception
	{
		public NetworkInformationException() { }

		public NetworkInformationException(int errorCode) : base(errorCode) { }

		public override int ErrorCode => NativeErrorCode;
	}

	/// <summary>il2x_netif_info of il2x_netif.h; the hardware address in two fields because the core library avoids fixed size buffers.</summary>
	[StructLayout(LayoutKind.Sequential)]
	internal struct NetworkInterfaceInfo
	{
		internal int Index;
		internal int Index6;
		internal int Type;
		internal int Status;
		internal int Flags;
		internal int Mtu;
		internal long Speed;
		internal int PhysicalLength;
		internal uint Physical0;
		internal uint Physical1;
		internal int UnicastCount;
		internal int DnsCount;
		internal int GatewayCount;
	}

	internal static unsafe class NetworkInterfaceNative
	{
		internal const int ErrorNotSupported = -1;
		internal const int ErrorMemory = -2;

		internal const int FlagMulticast = 1;
		internal const int FlagReceiveOnly = 2;
		internal const int FlagIPv4 = 4;
		internal const int FlagIPv6 = 8;

		internal const int TextId = 0;
		internal const int TextName = 1;
		internal const int TextDescription = 2;
		internal const int TextDnsSuffix = 3;

		internal const int AddressUnicast = 0;
		internal const int AddressDns = 1;
		internal const int AddressGateway = 2;

		[NativeExtern(NativeTarget.C, "il2x_netif_open", Header = "il2x_netif.h")]
		internal static extern int Open(nint* list, int* count);

		[NativeExtern(NativeTarget.C, "il2x_netif_close", Header = "il2x_netif.h")]
		internal static extern void Close(nint list);

		[NativeExtern(NativeTarget.C, "il2x_netif_get", Header = "il2x_netif.h")]
		internal static extern int Get(nint list, int number, NetworkInterfaceInfo* info);

		[NativeExtern(NativeTarget.C, "il2x_netif_text", Header = "il2x_netif.h")]
		internal static extern int Text(nint list, int number, int kind, char* buffer, int capacity);

		[NativeExtern(NativeTarget.C, "il2x_netif_address", Header = "il2x_netif.h")]
		internal static extern int Address(nint list, int number, int kind, int which, SocketAddressNative* address, int* prefixLength);

		internal static Exception Failure(int error)
		{
			if (error == ErrorNotSupported) return new PlatformNotSupportedException("This platform has no network interfaces.");
			if (error == ErrorMemory) return new OutOfMemoryException();
			return new NetworkInformationException(error);
		}
	}

	/// <summary>The hardware address of a network interface.</summary>
	public class PhysicalAddress
	{
		public static readonly PhysicalAddress None = new PhysicalAddress(new byte[0]);

		private readonly byte[] _address;

		public PhysicalAddress(byte[] address)
		{
			_address = address;
		}

		public byte[] GetAddressBytes() => (byte[])_address.Clone();

		public override bool Equals(object? comparand)
		{
			if (comparand is not PhysicalAddress other || other._address.Length != _address.Length) return false;
			for (int i = 0; i < _address.Length; i++)
			{
				if (_address[i] != other._address[i]) return false;
			}
			return true;
		}

		public override int GetHashCode()
		{
			int hash = 0;
			for (int i = 0; i < _address.Length; i++) hash = (hash << 5) - hash + _address[i];
			return hash;
		}

		/// <summary>The bytes as hexadecimal digits in capitals, nothing between them.</summary>
		public override string ToString()
		{
			char[] text = new char[_address.Length * 2];
			for (int i = 0; i < _address.Length; i++)
			{
				text[i * 2] = Digit(_address[i] >> 4);
				text[i * 2 + 1] = Digit(_address[i] & 15);
			}
			return new string(text);
		}

		private static char Digit(int value) => (char)(value < 10 ? '0' + value : 'A' + value - 10);

		public static PhysicalAddress Parse(string? address)
		{
			if (address == null) return None;
			if (!TryParse(address, out PhysicalAddress? result)) throw new FormatException("An invalid physical address was specified.");
			return result!;
		}

		/// <summary>Reads digits in pairs, with nothing, '-' or ':' between the pairs.</summary>
		public static bool TryParse(string? address, out PhysicalAddress? value)
		{
			value = null;
			if (address == null)
			{
				value = None;
				return true;
			}

			List<byte> bytes = new List<byte>();
			int position = 0;
			while (position < address.Length)
			{
				if (bytes.Count != 0 && (address[position] == '-' || address[position] == ':')) position++;
				if (position + 1 >= address.Length) return false;
				int high = Value(address[position]);
				int low = Value(address[position + 1]);
				if (high < 0 || low < 0) return false;
				bytes.Add((byte)(high << 4 | low));
				position += 2;
			}
			value = new PhysicalAddress(bytes.ToArray());
			return true;
		}

		private static int Value(char digit)
		{
			if (digit >= '0' && digit <= '9') return digit - '0';
			if (digit >= 'A' && digit <= 'F') return digit - 'A' + 10;
			if (digit >= 'a' && digit <= 'f') return digit - 'a' + 10;
			return -1;
		}
	}

	public abstract class IPAddressInformation
	{
		public abstract IPAddress Address { get; }
		public abstract bool IsDnsEligible { get; }
		public abstract bool IsTransient { get; }
	}

	public abstract class UnicastIPAddressInformation : IPAddressInformation
	{
		public abstract long AddressPreferredLifetime { get; }
		public abstract long AddressValidLifetime { get; }
		public abstract long DhcpLeaseLifetime { get; }
		public abstract IPAddress IPv4Mask { get; }
		public virtual int PrefixLength => throw new NotImplementedException();
	}

	public abstract class GatewayIPAddressInformation
	{
		public abstract IPAddress Address { get; }
	}

	internal sealed class NativeUnicastAddress : UnicastIPAddressInformation
	{
		private readonly IPAddress _address;
		private readonly int _prefixLength;

		internal NativeUnicastAddress(IPAddress address, int prefixLength)
		{
			_address = address;
			_prefixLength = prefixLength;
		}

		public override IPAddress Address => _address;
		public override int PrefixLength => _prefixLength;

		/// <summary>The mask of an IPv4 address; 0.0.0.0 for an IPv6 address, as in .NET.</summary>
		public override IPAddress IPv4Mask
		{
			get
			{
				if (_address.AddressFamily != AddressFamily.InterNetwork || _prefixLength <= 0) return IPAddress.Any;
				uint mask = _prefixLength >= 32 ? 0xFFFFFFFFu : ~(0xFFFFFFFFu >> _prefixLength);
				return new IPAddress(new byte[] { (byte)(mask >> 24), (byte)(mask >> 16), (byte)(mask >> 8), (byte)mask });
			}
		}

		// Not read from the system (see the top of the file).
		public override bool IsDnsEligible => throw new PlatformNotSupportedException();
		public override bool IsTransient => throw new PlatformNotSupportedException();
		public override long AddressPreferredLifetime => throw new PlatformNotSupportedException();
		public override long AddressValidLifetime => throw new PlatformNotSupportedException();
		public override long DhcpLeaseLifetime => throw new PlatformNotSupportedException();
	}

	internal sealed class NativeGatewayAddress : GatewayIPAddressInformation
	{
		private readonly IPAddress _address;

		internal NativeGatewayAddress(IPAddress address)
		{
			_address = address;
		}

		public override IPAddress Address => _address;
	}

	/// <summary>A list of addresses that cannot be changed.</summary>
	public class IPAddressCollection : ICollection<IPAddress>
	{
		private readonly List<IPAddress> _items;

		protected internal IPAddressCollection()
		{
			_items = new List<IPAddress>();
		}

		internal IPAddressCollection(List<IPAddress> items)
		{
			_items = items;
		}

		public virtual int Count => _items.Count;
		public virtual bool IsReadOnly => true;
		public virtual IPAddress this[int index] => _items[index];

		public virtual bool Contains(IPAddress address) => _items.Contains(address);
		public virtual void CopyTo(IPAddress[] array, int offset) => _items.CopyTo(array, offset);
		public virtual IEnumerator<IPAddress> GetEnumerator() => _items.GetEnumerator();
		IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();

		public virtual void Add(IPAddress address) => throw new NotSupportedException("Collection is read-only.");
		public virtual bool Remove(IPAddress address) => throw new NotSupportedException("Collection is read-only.");
		public virtual void Clear() => throw new NotSupportedException("Collection is read-only.");
	}

	public class IPAddressInformationCollection : ICollection<IPAddressInformation>
	{
		private readonly List<IPAddressInformation> _items = new List<IPAddressInformation>();

		internal IPAddressInformationCollection() { }

		public virtual int Count => _items.Count;
		public virtual bool IsReadOnly => true;
		public virtual IPAddressInformation this[int index] => _items[index];

		public virtual bool Contains(IPAddressInformation address) => _items.Contains(address);
		public virtual void CopyTo(IPAddressInformation[] array, int offset) => _items.CopyTo(array, offset);
		public virtual IEnumerator<IPAddressInformation> GetEnumerator() => _items.GetEnumerator();
		IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();

		public virtual void Add(IPAddressInformation address) => throw new NotSupportedException("Collection is read-only.");
		public virtual bool Remove(IPAddressInformation address) => throw new NotSupportedException("Collection is read-only.");
		public virtual void Clear() => throw new NotSupportedException("Collection is read-only.");
	}

	public class UnicastIPAddressInformationCollection : ICollection<UnicastIPAddressInformation>
	{
		private readonly List<UnicastIPAddressInformation> _items;

		protected internal UnicastIPAddressInformationCollection()
		{
			_items = new List<UnicastIPAddressInformation>();
		}

		internal UnicastIPAddressInformationCollection(List<UnicastIPAddressInformation> items)
		{
			_items = items;
		}

		public virtual int Count => _items.Count;
		public virtual bool IsReadOnly => true;
		public virtual UnicastIPAddressInformation this[int index] => _items[index];

		public virtual bool Contains(UnicastIPAddressInformation address) => _items.Contains(address);
		public virtual void CopyTo(UnicastIPAddressInformation[] array, int offset) => _items.CopyTo(array, offset);
		public virtual IEnumerator<UnicastIPAddressInformation> GetEnumerator() => _items.GetEnumerator();
		IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();

		public virtual void Add(UnicastIPAddressInformation address) => throw new NotSupportedException("Collection is read-only.");
		public virtual bool Remove(UnicastIPAddressInformation address) => throw new NotSupportedException("Collection is read-only.");
		public virtual void Clear() => throw new NotSupportedException("Collection is read-only.");
	}

	public class GatewayIPAddressInformationCollection : ICollection<GatewayIPAddressInformation>
	{
		private readonly List<GatewayIPAddressInformation> _items;

		protected internal GatewayIPAddressInformationCollection()
		{
			_items = new List<GatewayIPAddressInformation>();
		}

		internal GatewayIPAddressInformationCollection(List<GatewayIPAddressInformation> items)
		{
			_items = items;
		}

		public virtual int Count => _items.Count;
		public virtual bool IsReadOnly => true;
		public virtual GatewayIPAddressInformation this[int index] => _items[index];

		public virtual bool Contains(GatewayIPAddressInformation address) => _items.Contains(address);
		public virtual void CopyTo(GatewayIPAddressInformation[] array, int offset) => _items.CopyTo(array, offset);
		public virtual IEnumerator<GatewayIPAddressInformation> GetEnumerator() => _items.GetEnumerator();
		IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();

		public virtual void Add(GatewayIPAddressInformation address) => throw new NotSupportedException("Collection is read-only.");
		public virtual bool Remove(GatewayIPAddressInformation address) => throw new NotSupportedException("Collection is read-only.");
		public virtual void Clear() => throw new NotSupportedException("Collection is read-only.");
	}

	public abstract class IPv4InterfaceProperties
	{
		public abstract int Index { get; }
		public abstract int Mtu { get; }
		public abstract bool IsAutomaticPrivateAddressingActive { get; }
		public abstract bool IsAutomaticPrivateAddressingEnabled { get; }
		public abstract bool IsDhcpEnabled { get; }
		public abstract bool IsForwardingEnabled { get; }
		public abstract bool UsesWins { get; }
	}

	public abstract class IPv6InterfaceProperties
	{
		public abstract int Index { get; }
		public abstract int Mtu { get; }

		public virtual long GetScopeId(ScopeLevel scopeLevel) => throw new NotImplementedException();
	}

	public enum ScopeLevel
	{
		None = 0,
		Interface = 1,
		Link = 2,
		Subnet = 3,
		Admin = 4,
		Site = 5,
		Organization = 8,
		Global = 14
	}

	internal sealed class NativeIPv4Properties : IPv4InterfaceProperties
	{
		private readonly int _index;
		private readonly int _mtu;

		internal NativeIPv4Properties(int index, int mtu)
		{
			_index = index;
			_mtu = mtu;
		}

		public override int Index => _index;
		public override int Mtu => _mtu;

		// Not read from the system (see the top of the file).
		public override bool IsAutomaticPrivateAddressingActive => throw new PlatformNotSupportedException();
		public override bool IsAutomaticPrivateAddressingEnabled => throw new PlatformNotSupportedException();
		public override bool IsDhcpEnabled => throw new PlatformNotSupportedException();
		public override bool IsForwardingEnabled => throw new PlatformNotSupportedException();
		public override bool UsesWins => throw new PlatformNotSupportedException();
	}

	internal sealed class NativeIPv6Properties : IPv6InterfaceProperties
	{
		private readonly int _index;
		private readonly int _mtu;

		internal NativeIPv6Properties(int index, int mtu)
		{
			_index = index;
			_mtu = mtu;
		}

		public override int Index => _index;
		public override int Mtu => _mtu;

		public override long GetScopeId(ScopeLevel scopeLevel) => throw new PlatformNotSupportedException();
	}

	/// <summary>What is known about the internet protocol on a network interface.</summary>
	public abstract class IPInterfaceProperties
	{
		public abstract bool IsDnsEnabled { get; }
		public abstract string DnsSuffix { get; }
		public abstract bool IsDynamicDnsEnabled { get; }
		public abstract UnicastIPAddressInformationCollection UnicastAddresses { get; }
		public abstract IPAddressInformationCollection AnycastAddresses { get; }
		public abstract IPAddressCollection DnsAddresses { get; }
		public abstract GatewayIPAddressInformationCollection GatewayAddresses { get; }
		public abstract IPAddressCollection DhcpServerAddresses { get; }
		public abstract IPAddressCollection WinsServersAddresses { get; }

		public abstract IPv4InterfaceProperties GetIPv4Properties();
		public abstract IPv6InterfaceProperties GetIPv6Properties();
	}

	internal sealed class NativeIPInterfaceProperties : IPInterfaceProperties
	{
		private readonly string _dnsSuffix;
		private readonly UnicastIPAddressInformationCollection _unicast;
		private readonly IPAddressCollection _dns;
		private readonly GatewayIPAddressInformationCollection _gateways;
		private readonly IPv4InterfaceProperties? _v4;
		private readonly IPv6InterfaceProperties? _v6;

		internal NativeIPInterfaceProperties(string dnsSuffix, List<UnicastIPAddressInformation> unicast, List<IPAddress> dns, List<GatewayIPAddressInformation> gateways,
			IPv4InterfaceProperties? v4, IPv6InterfaceProperties? v6)
		{
			_dnsSuffix = dnsSuffix;
			_unicast = new UnicastIPAddressInformationCollection(unicast);
			_dns = new IPAddressCollection(dns);
			_gateways = new GatewayIPAddressInformationCollection(gateways);
			_v4 = v4;
			_v6 = v6;
		}

		public override string DnsSuffix => _dnsSuffix;
		public override UnicastIPAddressInformationCollection UnicastAddresses => _unicast;
		public override IPAddressCollection DnsAddresses => _dns;
		public override GatewayIPAddressInformationCollection GatewayAddresses => _gateways;

		// Not read from the system (see the top of the file).
		public override IPAddressInformationCollection AnycastAddresses => new IPAddressInformationCollection();
		public override IPAddressCollection DhcpServerAddresses => new IPAddressCollection(new List<IPAddress>());
		public override IPAddressCollection WinsServersAddresses => new IPAddressCollection(new List<IPAddress>());
		public override bool IsDnsEnabled => throw new PlatformNotSupportedException();
		public override bool IsDynamicDnsEnabled => throw new PlatformNotSupportedException();

		public override IPv4InterfaceProperties GetIPv4Properties()
		{
			if (_v4 == null) throw new NetworkInformationException(10047);
			return _v4;
		}

		public override IPv6InterfaceProperties GetIPv6Properties()
		{
			if (_v6 == null) throw new NetworkInformationException(10047);
			return _v6;
		}
	}

	/// <summary>A network interface of this machine.</summary>
	public abstract class NetworkInterface
	{
		public virtual string Id => throw new NotImplementedException();
		public virtual string Name => throw new NotImplementedException();
		public virtual string Description => throw new NotImplementedException();
		public virtual OperationalStatus OperationalStatus => throw new NotImplementedException();
		public virtual long Speed => throw new NotImplementedException();
		public virtual bool IsReceiveOnly => throw new NotImplementedException();
		public virtual bool SupportsMulticast => throw new NotImplementedException();
		public virtual NetworkInterfaceType NetworkInterfaceType => throw new NotImplementedException();

		public virtual IPInterfaceProperties GetIPProperties() => throw new NotImplementedException();
		public virtual PhysicalAddress GetPhysicalAddress() => throw new NotImplementedException();
		public virtual bool Supports(NetworkInterfaceComponent networkInterfaceComponent) => throw new NotImplementedException();

		/// <summary>The interfaces of this machine as they are now; an empty array when it has none.</summary>
		public static unsafe NetworkInterface[] GetAllNetworkInterfaces()
		{
			nint list;
			int count;
			int error = NetworkInterfaceNative.Open(&list, &count);
			if (error != 0) throw NetworkInterfaceNative.Failure(error);

			try
			{
				NetworkInterface[] result = new NetworkInterface[count];
				for (int i = 0; i < count; i++) result[i] = NativeNetworkInterface.Read(list, i);
				return result;
			}
			finally
			{
				NetworkInterfaceNative.Close(list);
			}
		}

		/// <summary>Whether an interface that is not a loopback or a tunnel is up.</summary>
		public static bool GetIsNetworkAvailable()
		{
			NetworkInterface[] interfaces;
			try
			{
				interfaces = GetAllNetworkInterfaces();
			}
			catch (NetworkInformationException)
			{
				return false;
			}

			for (int i = 0; i < interfaces.Length; i++)
			{
				NetworkInterface candidate = interfaces[i];
				if (candidate.OperationalStatus != OperationalStatus.Up) continue;
				if (candidate.NetworkInterfaceType == NetworkInterfaceType.Loopback || candidate.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
				return true;
			}
			return false;
		}

		public static int LoopbackInterfaceIndex => LoopbackIndex(false);
		public static int IPv6LoopbackInterfaceIndex => LoopbackIndex(true);

		private static int LoopbackIndex(bool v6)
		{
			NetworkInterface[] interfaces = GetAllNetworkInterfaces();
			for (int i = 0; i < interfaces.Length; i++)
			{
				if (interfaces[i] is not NativeNetworkInterface candidate || candidate.NetworkInterfaceType != NetworkInterfaceType.Loopback) continue;
				int index = v6 ? candidate.Index6 : candidate.Index;
				if (index != 0) return index;
			}
			throw new NetworkInformationException(10047);
		}
	}

	internal sealed unsafe class NativeNetworkInterface : NetworkInterface
	{
		private const int TextCapacity = 512;

		private readonly string _id;
		private readonly string _name;
		private readonly string _description;
		private readonly NetworkInterfaceInfo _info;
		private readonly PhysicalAddress _physical;
		private readonly IPInterfaceProperties _properties;

		private NativeNetworkInterface(string id, string name, string description, NetworkInterfaceInfo info, PhysicalAddress physical, IPInterfaceProperties properties)
		{
			_id = id;
			_name = name;
			_description = description;
			_info = info;
			_physical = physical;
			_properties = properties;
		}

		internal int Index => _info.Index;
		internal int Index6 => _info.Index6;

		public override string Id => _id;
		public override string Name => _name;
		public override string Description => _description;
		public override OperationalStatus OperationalStatus => (OperationalStatus)_info.Status;
		public override long Speed => _info.Speed;
		public override bool IsReceiveOnly => (_info.Flags & NetworkInterfaceNative.FlagReceiveOnly) != 0;
		public override bool SupportsMulticast => (_info.Flags & NetworkInterfaceNative.FlagMulticast) != 0;
		public override NetworkInterfaceType NetworkInterfaceType => (NetworkInterfaceType)_info.Type;

		public override IPInterfaceProperties GetIPProperties() => _properties;
		public override PhysicalAddress GetPhysicalAddress() => _physical;

		public override bool Supports(NetworkInterfaceComponent networkInterfaceComponent)
		{
			int flag = networkInterfaceComponent == NetworkInterfaceComponent.IPv6 ? NetworkInterfaceNative.FlagIPv6 : NetworkInterfaceNative.FlagIPv4;
			return (_info.Flags & flag) != 0;
		}

		internal static NativeNetworkInterface Read(nint list, int number)
		{
			NetworkInterfaceInfo info;
			int error = NetworkInterfaceNative.Get(list, number, &info);
			if (error != 0) throw NetworkInterfaceNative.Failure(error);

			string id = ReadText(list, number, NetworkInterfaceNative.TextId);
			string name = ReadText(list, number, NetworkInterfaceNative.TextName);
			string description = ReadText(list, number, NetworkInterfaceNative.TextDescription);
			string dnsSuffix = ReadText(list, number, NetworkInterfaceNative.TextDnsSuffix);

			int physicalLength = info.PhysicalLength < 0 ? 0 : info.PhysicalLength > 8 ? 8 : info.PhysicalLength;
			byte[] physical = new byte[physicalLength];
			byte* physicalBytes = (byte*)&info.Physical0;
			for (int i = 0; i < physicalLength; i++) physical[i] = physicalBytes[i];

			List<UnicastIPAddressInformation> unicast = new List<UnicastIPAddressInformation>();
			List<IPAddress> dns = new List<IPAddress>();
			List<GatewayIPAddressInformation> gateways = new List<GatewayIPAddressInformation>();
			SocketAddressNative address;
			int prefixLength;

			// an address of a family this library does not know is left out
			for (int i = 0; i < info.UnicastCount; i++)
			{
				if (NetworkInterfaceNative.Address(list, number, NetworkInterfaceNative.AddressUnicast, i, &address, &prefixLength) != 0) continue;
				unicast.Add(new NativeUnicastAddress(SocketAddressNative.ToAddress(&address), prefixLength));
			}
			for (int i = 0; i < info.DnsCount; i++)
			{
				if (NetworkInterfaceNative.Address(list, number, NetworkInterfaceNative.AddressDns, i, &address, &prefixLength) != 0) continue;

				// without the scope id the system gives for them, as in .NET
				address.Scope = 0;
				dns.Add(SocketAddressNative.ToAddress(&address));
			}
			for (int i = 0; i < info.GatewayCount; i++)
			{
				if (NetworkInterfaceNative.Address(list, number, NetworkInterfaceNative.AddressGateway, i, &address, &prefixLength) != 0) continue;
				gateways.Add(new NativeGatewayAddress(SocketAddressNative.ToAddress(&address)));
			}

			IPv4InterfaceProperties? v4 = (info.Flags & NetworkInterfaceNative.FlagIPv4) != 0 ? new NativeIPv4Properties(info.Index, info.Mtu) : null;
			IPv6InterfaceProperties? v6 = (info.Flags & NetworkInterfaceNative.FlagIPv6) != 0 ? new NativeIPv6Properties(info.Index6, info.Mtu) : null;
			NativeIPInterfaceProperties properties = new NativeIPInterfaceProperties(dnsSuffix, unicast, dns, gateways, v4, v6);

			return new NativeNetworkInterface(id, name, description, info, physical.Length == 0 ? PhysicalAddress.None : new PhysicalAddress(physical), properties);
		}

		private static string ReadText(nint list, int number, int kind)
		{
			char* buffer = stackalloc char[TextCapacity];
			int length = NetworkInterfaceNative.Text(list, number, kind, buffer, TextCapacity);
			return length <= 0 ? string.Empty : new string(buffer, 0, length);
		}
	}
}
