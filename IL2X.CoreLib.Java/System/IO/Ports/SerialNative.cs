using System.Collections.Generic;
using System.Text;
using IL2X.Java.IO;
using IL2X.Java.Lang;
using IL2X.Runtime;

// The serial ports of the Java target: the functions the class SerialPort calls, under the names the C
// library has for the functions of its runtime (il2x_serial.c).
//
// Java has nothing for a serial port: no way to set its speed and its lines, and none to read it with a time
// limit. So a port can be named, looked for and listed here, and not opened: Open says that the port is not
// there, or that the target cannot open it (PlatformNotSupportedException). The functions for an open port
// are here for the day they get something behind them (a call of the system, when the target has such
// calls); until then no port is open and none of them is reached.

namespace System.IO.Ports
{
	internal static class SerialStatus
	{
		internal const int Ok = 0;
		internal const int NotFound = 1;
		internal const int AccessDenied = 2;
		internal const int Error = 3;
		internal const int Unsupported = 4;
		internal const int Timeout = 5;
		internal const int Invalid = 6;
	}

	/// <summary>An open port. There is none so far: see the top of the file.</summary>
	internal sealed class SerialHandle
	{
		private SerialHandle() { }
	}

	internal static class SerialNative
	{
		/// <summary>
		/// The serial ports of the machine. On Windows they are the names the registry lists
		/// (HKLM\HARDWARE\DEVICEMAP\SERIALCOMM, which .NET reads too), asked of the reg program of the system,
		/// since Java cannot read the registry. Elsewhere they are the device files of /dev that are serial
		/// ports by their names, the ones the C library lists.
		/// </summary>
		internal static string[] GetPortNames()
		{
			var names = new List<string>();
			try
			{
				if (OperatingSystem.IsWindows()) AddOfRegistry(names);
				else AddOfDevices(names);
			}
			catch (JavaRuntimeException)
			{
				// what cannot be asked is not listed
			}
			return names.ToArray();
		}

		private static readonly string[] s_devices = { "ttyS", "ttyUSB", "ttyACM", "ttyAMA", "tty.usb", "cu.", "rfcomm" };

		private static void AddOfDevices(List<string> names)
		{
			string[]? entries = JavaFile.Create("/dev").List();
			if (entries == null) return;
			for (int i = 0; i < entries.Length; ++i)
			{
				string entry = entries[i];
				for (int j = 0; j < s_devices.Length; ++j)
				{
					if (entry.StartsWith(s_devices[j], StringComparison.Ordinal))
					{
						names.Add("/dev/" + entry);
						break;
					}
				}
			}
		}

		private static void AddOfRegistry(List<string> names)
		{
			string[] command = { "reg.exe", "query", "HKLM\\HARDWARE\\DEVICEMAP\\SERIALCOMM" };
			JavaProcessBuilder builder = JavaProcessBuilder.Create(command);
			builder.RedirectErrorStream(true);
			JavaProcess process = builder.Start();

			// the lines of values are "    \Device\Serial0    REG_SZ    COM1"; reg writes them in the code page of
			// the console, and the name of a port is ASCII
			InputStream output = process.GetInputStream();
			var line = new StringBuilder();
			while (true)
			{
				int next = output.Read();
				if (next < 0 || next == '\n')
				{
					string text = line.ToString().Trim();
					line.Clear();
					int at = text.IndexOf("REG_SZ", StringComparison.Ordinal);
					if (at >= 0)
					{
						string name = text.Substring(at + 6).Trim();
						if (name.Length != 0 && !names.Contains(name)) names.Add(name);
					}
					if (next < 0) break;
				}
				else if (next != '\r')
				{
					line.Append((char)next);
				}
			}
			process.WaitFor();
		}

		private static bool Exists(string name)
		{
			if (!OperatingSystem.IsWindows()) return JavaFile.Create(name).Exists();

			// a port is not looked for by opening it: that would move its lines
			string[] names = GetPortNames();
			for (int i = 0; i < names.Length; ++i)
			{
				if (string.Equals(names[i], name, StringComparison.OrdinalIgnoreCase)) return true;
			}
			return false;
		}

		internal static int Open(string name, int baudRate, int dataBits, int parity, int stopBits, int handshake, int readTimeoutMilliseconds, int writeTimeoutMilliseconds, bool dtrEnable, bool rtsEnable, out SerialHandle? port)
		{
			port = null;
			return Exists(name) ? SerialStatus.Unsupported : SerialStatus.NotFound;
		}

		internal static int Configure(SerialHandle? port, int baudRate, int dataBits, int parity, int stopBits, int handshake, int readTimeoutMilliseconds, int writeTimeoutMilliseconds) => SerialStatus.Unsupported;

		internal static int SetDtr(SerialHandle? port, bool enabled) => SerialStatus.Unsupported;

		internal static int SetRts(SerialHandle? port, bool enabled) => SerialStatus.Unsupported;

		internal static int SetBreak(SerialHandle? port, bool enabled) => SerialStatus.Unsupported;

		internal static int GetModemStatus(SerialHandle? port, out bool cts, out bool dsr, out bool cd, out bool ring)
		{
			cts = false;
			dsr = false;
			cd = false;
			ring = false;
			return SerialStatus.Unsupported;
		}

		internal static int BytesToRead(SerialHandle? port) => -1;

		/// <summary>The number of bytes read, 0 when the time was over, -1 on failure.</summary>
		internal static int Read(SerialHandle? port, Span<byte> buffer) => -1;

		internal static bool Write(SerialHandle? port, ReadOnlySpan<byte> buffer) => false;

		internal static bool DiscardIn(SerialHandle? port) => false;

		internal static bool DiscardOut(SerialHandle? port) => false;

		internal static bool Flush(SerialHandle? port) => false;

		internal static void Close(SerialHandle? port)
		{
		}
	}
}
