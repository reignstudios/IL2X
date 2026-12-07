using IL2X;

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

	/// <summary>The native serial port functions (il2x_serial.c).</summary>
	internal static unsafe class SerialNative
	{
		[NativeExtern(NativeTarget.C, "il2x_serial_get_port_names", Header = "il2x_serial.h")]
		internal static extern int GetPortNames(byte* buffer, int capacityBytes, int* count);

		[NativeExtern(NativeTarget.C, "il2x_serial_open", Header = "il2x_serial.h")]
		internal static extern int Open(char* name, int nameLength, int baudRate, int dataBits, int parity, int stopBits, int handshake, int readTimeoutMilliseconds, int writeTimeoutMilliseconds, bool dtrEnable, bool rtsEnable, void** port);

		[NativeExtern(NativeTarget.C, "il2x_serial_configure", Header = "il2x_serial.h")]
		internal static extern int Configure(void* port, int baudRate, int dataBits, int parity, int stopBits, int handshake, int readTimeoutMilliseconds, int writeTimeoutMilliseconds);

		[NativeExtern(NativeTarget.C, "il2x_serial_set_dtr", Header = "il2x_serial.h")]
		internal static extern int SetDtr(void* port, bool enabled);

		[NativeExtern(NativeTarget.C, "il2x_serial_set_rts", Header = "il2x_serial.h")]
		internal static extern int SetRts(void* port, bool enabled);

		[NativeExtern(NativeTarget.C, "il2x_serial_set_break", Header = "il2x_serial.h")]
		internal static extern int SetBreak(void* port, bool enabled);

		[NativeExtern(NativeTarget.C, "il2x_serial_get_modem_status", Header = "il2x_serial.h")]
		internal static extern int GetModemStatus(void* port, bool* cts, bool* dsr, bool* cd, bool* ring);

		[NativeExtern(NativeTarget.C, "il2x_serial_bytes_to_read", Header = "il2x_serial.h")]
		internal static extern int BytesToRead(void* port);

		[NativeExtern(NativeTarget.C, "il2x_serial_read", Header = "il2x_serial.h")]
		internal static extern int Read(void* port, byte* buffer, int count);

		[NativeExtern(NativeTarget.C, "il2x_serial_write", Header = "il2x_serial.h")]
		internal static extern bool Write(void* port, byte* buffer, int count);

		[NativeExtern(NativeTarget.C, "il2x_serial_discard_in", Header = "il2x_serial.h")]
		internal static extern bool DiscardIn(void* port);

		[NativeExtern(NativeTarget.C, "il2x_serial_discard_out", Header = "il2x_serial.h")]
		internal static extern bool DiscardOut(void* port);

		[NativeExtern(NativeTarget.C, "il2x_serial_flush", Header = "il2x_serial.h")]
		internal static extern bool Flush(void* port);

		[NativeExtern(NativeTarget.C, "il2x_serial_close", Header = "il2x_serial.h")]
		internal static extern void Close(void* port);
	}
}
