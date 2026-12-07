namespace System.IO.Ports
{
	/// <summary>Parity for each byte on the wire.</summary>
	public enum Parity
	{
		None = 0,
		Odd = 1,
		Even = 2,
		/// <summary>Deviation from .NET: not available on POSIX termios; opening with Mark fails there.</summary>
		Mark = 3,
		/// <summary>Deviation from .NET: not available on POSIX termios; opening with Space fails there.</summary>
		Space = 4
	}

	/// <summary>Stop bits after each byte.</summary>
	public enum StopBits
	{
		/// <summary>Not used: setting StopBits to None throws, like in .NET.</summary>
		None = 0,
		One = 1,
		Two = 2,
		/// <summary>Deviation from .NET: not available on POSIX termios; opening with OnePointFive fails there.</summary>
		OnePointFive = 3
	}

	/// <summary>Flow control between the two ends of the link.</summary>
	public enum Handshake
	{
		None = 0,
		XOnXOff = 1,
		RequestToSend = 2,
		RequestToSendXOnXOff = 3
	}

	/// <summary>Why <see cref="SerialPort.DataReceived"/> was raised.</summary>
	public enum SerialData
	{
		Chars = 1,
		Eof = 2
	}

	/// <summary>Why <see cref="SerialPort.ErrorReceived"/> was raised.</summary>
	public enum SerialError
	{
		RXOver = 1,
		Overrun = 2,
		RXParity = 4,
		Frame = 8,
		TXFull = 256
	}

	/// <summary>Why <see cref="SerialPort.PinChanged"/> was raised.</summary>
	public enum SerialPinChange
	{
		CtsChanged = 8,
		DsrChanged = 16,
		CDChanged = 32,
		Break = 64,
		Ring = 256
	}
}
