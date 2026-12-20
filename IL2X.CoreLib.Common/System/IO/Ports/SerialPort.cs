using System.Text;
using System.Threading;

namespace System.IO.Ports
{
	/// <summary>
	/// A serial port (RS-232 and the device files that look like one).
	/// Deviations from .NET:
	/// - There is no <c>Component</c> base type: the port is <see cref="IDisposable"/> only.
	/// - <see cref="DataReceived"/>, <see cref="ErrorReceived"/> and <see cref="PinChanged"/> can be
	///   subscribed to but are never raised: there is no background watcher thread.
	/// - <see cref="DiscardNull"/> and <see cref="ParityReplace"/> are stored and not applied by the
	///   native layer yet.
	/// - Mark/Space parity and 1.5 stop bits exist only where the platform supports them (Windows);
	///   on POSIX opening with those settings fails.
	/// - <see cref="BytesToWrite"/> is always 0: the OS queue length is not reported.
	/// - A port that is not disposed is not closed when the program ends: the class has no finalizer.
	/// </summary>
	public unsafe class SerialPort : IDisposable
	{
		public const int InfiniteTimeout = -1;

		private void* _handle;
		private SerialStream? _baseStream;
		private bool _disposed;
		private bool _isOpen;

		private string _portName = "COM1";
		private int _baudRate = 9600;
		private int _dataBits = 8;
		private Parity _parity = Parity.None;
		private StopBits _stopBits = StopBits.One;
		private Handshake _handshake = Handshake.None;
		private int _readTimeout = InfiniteTimeout;
		private int _writeTimeout = InfiniteTimeout;
		private int _readBufferSize = 4096;
		private int _writeBufferSize = 2048;
		private bool _dtrEnable;
		private bool _rtsEnable;
		private bool _breakState;
		private bool _discardNull;
		private byte _parityReplace = 63;
		private string _newLine = "\n";
		private Encoding _encoding = Encoding.ASCII;

		public SerialPort()
		{
		}

		public SerialPort(string portName) : this()
		{
			PortName = portName;
		}

		public SerialPort(string portName, int baudRate) : this(portName)
		{
			BaudRate = baudRate;
		}

		public SerialPort(string portName, int baudRate, Parity parity) : this(portName, baudRate)
		{
			Parity = parity;
		}

		public SerialPort(string portName, int baudRate, Parity parity, int dataBits) : this(portName, baudRate, parity)
		{
			DataBits = dataBits;
		}

		public SerialPort(string portName, int baudRate, Parity parity, int dataBits, StopBits stopBits)
			: this(portName, baudRate, parity, dataBits)
		{
			StopBits = stopBits;
		}

		/// <summary>Never raised (see the type remark).</summary>
		public event SerialDataReceivedEventHandler? DataReceived;

		/// <summary>Never raised (see the type remark).</summary>
		public event SerialErrorReceivedEventHandler? ErrorReceived;

		/// <summary>Never raised (see the type remark).</summary>
		public event SerialPinChangedEventHandler? PinChanged;

		public bool IsOpen => _isOpen;

		public string PortName
		{
			get => _portName;
			set
			{
				if (value == null) throw new ArgumentNullException("PortName");
				if (value.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "PortName");
				if (_isOpen) throw new InvalidOperationException("The port is open.");
				_portName = value;
			}
		}

		public int BaudRate
		{
			get => _baudRate;
			set
			{
				if (value <= 0) throw new ArgumentOutOfRangeException("BaudRate", "BaudRate must be greater than zero.");
				_baudRate = value;
				if (_isOpen) Reconfigure();
			}
		}

		public int DataBits
		{
			get => _dataBits;
			set
			{
				if (value < 5 || value > 8) throw new ArgumentOutOfRangeException("DataBits", "DataBits must be between 5 and 8.");
				_dataBits = value;
				if (_isOpen) Reconfigure();
			}
		}

		public Parity Parity
		{
			get => _parity;
			set
			{
				if (value < Parity.None || value > Parity.Space) throw new ArgumentOutOfRangeException("Parity", "Enum value was out of legal range.");
				_parity = value;
				if (_isOpen) Reconfigure();
			}
		}

		public StopBits StopBits
		{
			get => _stopBits;
			set
			{
				if (value < StopBits.One || value > StopBits.OnePointFive) throw new ArgumentOutOfRangeException("StopBits", "Enum value was out of legal range.");
				_stopBits = value;
				if (_isOpen) Reconfigure();
			}
		}

		public Handshake Handshake
		{
			get => _handshake;
			set
			{
				if (value < Handshake.None || value > Handshake.RequestToSendXOnXOff) throw new ArgumentOutOfRangeException("Handshake", "Enum value was out of legal range.");
				_handshake = value;
				if (_isOpen) Reconfigure();
			}
		}

		public int ReadTimeout
		{
			get => _readTimeout;
			set
			{
				if (value < 0 && value != InfiniteTimeout) throw new ArgumentOutOfRangeException("ReadTimeout");
				_readTimeout = value;
				if (_isOpen) Reconfigure();
			}
		}

		public int WriteTimeout
		{
			get => _writeTimeout;
			set
			{
				if (value < 0 && value != InfiniteTimeout) throw new ArgumentOutOfRangeException("WriteTimeout");
				_writeTimeout = value;
				if (_isOpen) Reconfigure();
			}
		}

		public int ReadBufferSize
		{
			get => _readBufferSize;
			set
			{
				if (value <= 0) throw new ArgumentOutOfRangeException("ReadBufferSize");
				if (_isOpen) throw new InvalidOperationException("The port is open.");
				_readBufferSize = value;
			}
		}

		public int WriteBufferSize
		{
			get => _writeBufferSize;
			set
			{
				if (value <= 0) throw new ArgumentOutOfRangeException("WriteBufferSize");
				if (_isOpen) throw new InvalidOperationException("The port is open.");
				_writeBufferSize = value;
			}
		}

		public bool DtrEnable
		{
			get => _dtrEnable;
			set
			{
				_dtrEnable = value;
				if (_isOpen)
				{
					int status = SerialNative.SetDtr(_handle, value);
					if (status != SerialStatus.Ok) throw CreateException(status, _portName);
				}
			}
		}

		public bool RtsEnable
		{
			get => _rtsEnable;
			set
			{
				if (_handshake == Handshake.RequestToSend || _handshake == Handshake.RequestToSendXOnXOff)
				{
					throw new InvalidOperationException("RtsEnable cannot be set when Handshake uses RequestToSend.");
				}
				_rtsEnable = value;
				if (_isOpen)
				{
					int status = SerialNative.SetRts(_handle, value);
					if (status != SerialStatus.Ok) throw CreateException(status, _portName);
				}
			}
		}

		public bool BreakState
		{
			get => _breakState;
			set
			{
				if (!_isOpen) throw new InvalidOperationException("The port is closed.");
				int status = SerialNative.SetBreak(_handle, value);
				if (status != SerialStatus.Ok) throw CreateException(status, _portName);
				_breakState = value;
			}
		}

		public bool DiscardNull
		{
			get => _discardNull;
			set => _discardNull = value;
		}

		public byte ParityReplace
		{
			get => _parityReplace;
			set => _parityReplace = value;
		}

		public string NewLine
		{
			get => _newLine;
			set
			{
				if (value == null) throw new ArgumentNullException("NewLine");
				if (value.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "NewLine");
				_newLine = value;
			}
		}

		public Encoding Encoding
		{
			get => _encoding;
			set => _encoding = value ?? throw new ArgumentNullException("Encoding");
		}

		public int BytesToRead
		{
			get
			{
				ThrowIfNotOpen();
				int count = SerialNative.BytesToRead(_handle);
				if (count < 0) throw new IOException("The serial port could not be read.");
				return count;
			}
		}

		/// <summary>Deviation from .NET: always 0.</summary>
		public int BytesToWrite
		{
			get
			{
				ThrowIfNotOpen();
				return 0;
			}
		}

		public bool CtsHolding => GetModem(0);
		public bool DsrHolding => GetModem(1);
		public bool CDHolding => GetModem(2);

		public Stream BaseStream
		{
			get
			{
				ThrowIfNotOpen();
				return _baseStream!;
			}
		}

		private bool GetModem(int which)
		{
			ThrowIfNotOpen();
			bool cts, dsr, cd, ring;
			int status = SerialNative.GetModemStatus(_handle, &cts, &dsr, &cd, &ring);
			if (status != SerialStatus.Ok) throw CreateException(status, _portName);
			if (which == 0) return cts;
			if (which == 1) return dsr;
			return cd;
		}

		/// <summary>The serial ports of this machine (for example "COM1", or "/dev/ttyUSB0" on POSIX).</summary>
		public static string[] GetPortNames()
		{
			int count;
			int status = SerialNative.GetPortNames(null, 0, &count);
			if (status == SerialStatus.Unsupported) return Array.Empty<string>();
			if (count < 0) throw new IOException("The serial ports could not be listed.");

			if (count == 0)
			{
				// confirm with a tiny buffer that listing works
				byte[] emptyProbe = new byte[4];
				fixed (byte* bytes = emptyProbe)
				{
					status = SerialNative.GetPortNames(bytes, emptyProbe.Length, &count);
				}
				if (status == SerialStatus.Ok || (status == SerialStatus.Error && count == 0)) return Array.Empty<string>();
				if (status == SerialStatus.Unsupported) return Array.Empty<string>();
			}

			// each name is at most a short path; start with room for count * ~64 chars
			int capacity = count <= 0 ? 256 : count * 128;
			for (int attempt = 0; attempt != 8; ++attempt)
			{
				byte[] buffer = new byte[capacity];
				fixed (byte* bytes = buffer)
				{
					status = SerialNative.GetPortNames(bytes, buffer.Length, &count);
				}
				if (status == SerialStatus.Ok)
				{
					return DecodePortNames(buffer, count);
				}
				if (status == SerialStatus.Unsupported) return Array.Empty<string>();
				if (status != SerialStatus.Error) throw CreateException(status, null);
				capacity *= 2;
			}
			throw new IOException("The serial ports could not be listed.");
		}

		private static string[] DecodePortNames(byte[] buffer, int count)
		{
			var names = new string[count];
			int offset = 0;
			for (int i = 0; i != count; ++i)
			{
				if (offset + 4 > buffer.Length) throw new IOException("The serial ports could not be listed.");
				int length = buffer[offset] | (buffer[offset + 1] << 8) | (buffer[offset + 2] << 16) | (buffer[offset + 3] << 24);
				offset += 4;
				if (length < 0 || offset + length * 2 > buffer.Length) throw new IOException("The serial ports could not be listed.");
				names[i] = Encoding.Unicode.GetString(buffer, offset, length * 2);
				offset += length * 2;
			}
			return names;
		}

		public void Open()
		{
			ThrowIfDisposed();
			if (_isOpen) throw new InvalidOperationException("The port is already open.");

			void* handle;
			int status;
			fixed (char* chars = &_portName.GetRawStringData())
			{
				status = SerialNative.Open(
					chars, _portName.Length,
					_baudRate, _dataBits, (int)_parity, (int)_stopBits, (int)_handshake,
					_readTimeout, _writeTimeout,
					_dtrEnable, _rtsEnable,
					&handle);
			}

			if (status != SerialStatus.Ok) throw CreateOpenException(status, _portName);

			_handle = handle;
			_isOpen = true;
			_baseStream = new SerialStream(this);
		}

		public void Close() => Dispose();

		public void DiscardInBuffer()
		{
			ThrowIfNotOpen();
			if (!SerialNative.DiscardIn(_handle)) throw new IOException("The serial port input buffer could not be discarded.");
		}

		public void DiscardOutBuffer()
		{
			ThrowIfNotOpen();
			if (!SerialNative.DiscardOut(_handle)) throw new IOException("The serial port output buffer could not be discarded.");
		}

		public int Read(byte[] buffer, int offset, int count)
		{
			ValidateBuffer(buffer, offset, count);
			ThrowIfNotOpen();
			if (count == 0) return 0;

			int read;
			fixed (byte* bytes = &buffer[offset])
			{
				read = SerialNative.Read(_handle, bytes, count);
			}
			if (read < 0) throw new IOException("The serial port could not be read.");
			if (read == 0 && _readTimeout >= 0) throw new TimeoutException();
			return read;
		}

		public int ReadByte()
		{
			byte[] one = new byte[1];
			if (Read(one, 0, 1) == 0) return -1;
			return one[0];
		}

		public string ReadExisting()
		{
			ThrowIfNotOpen();
			int available = BytesToRead;
			if (available == 0) return string.Empty;
			byte[] buffer = new byte[available];
			int read = Read(buffer, 0, buffer.Length);
			return _encoding.GetString(buffer, 0, read);
		}

		public string ReadLine() => ReadTo(_newLine);

		public string ReadTo(string value)
		{
			if (value == null) throw new ArgumentNullException("value");
			if (value.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "value");
			ThrowIfNotOpen();

			var text = new StringBuilder();
			for (;;)
			{
				int b = ReadByte();
				if (b < 0) throw new EndOfStreamException();
				text.Append(_encoding.GetChars(new byte[] { (byte)b }));
				if (EndsWith(text, value))
				{
					text.Length -= value.Length;
					return text.ToString();
				}
			}
		}

		private static bool EndsWith(StringBuilder text, string value)
		{
			if (text.Length < value.Length) return false;
			for (int i = 0; i != value.Length; ++i)
			{
				if (text[text.Length - value.Length + i] != value[i]) return false;
			}
			return true;
		}

		public void Write(byte[] buffer, int offset, int count)
		{
			ValidateBuffer(buffer, offset, count);
			ThrowIfNotOpen();
			if (count == 0) return;

			bool ok;
			fixed (byte* bytes = &buffer[offset])
			{
				ok = SerialNative.Write(_handle, bytes, count);
			}
			if (!ok) throw new IOException("The serial port could not be written.");
		}

		public void Write(string text)
		{
			if (text == null) throw new ArgumentNullException("text");
			byte[] bytes = _encoding.GetBytes(text);
			Write(bytes, 0, bytes.Length);
		}

		public void WriteLine(string text) => Write((text ?? throw new ArgumentNullException("text")) + _newLine);

		private void Reconfigure()
		{
			int status = SerialNative.Configure(_handle, _baudRate, _dataBits, (int)_parity, (int)_stopBits, (int)_handshake, _readTimeout, _writeTimeout);
			if (status != SerialStatus.Ok) throw CreateException(status, _portName);
		}

		private static void ValidateBuffer(byte[] buffer, int offset, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (offset < 0) throw new ArgumentOutOfRangeException("offset", "Non-negative number required.");
			if ((uint)count > buffer.Length - offset)
			{
				throw new ArgumentOutOfRangeException("count", "Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			}
		}

		private void ThrowIfDisposed()
		{
			if (_disposed) throw new ObjectDisposedException(nameof(SerialPort));
		}

		private void ThrowIfNotOpen()
		{
			ThrowIfDisposed();
			if (!_isOpen) throw new InvalidOperationException("The port is closed.");
		}

		public void Dispose()
		{
			if (_disposed) return;
			_disposed = true;

			_baseStream?.Detach();
			_baseStream = null;

			if (_handle != null)
			{
				SerialNative.Close(_handle);
				_handle = null;
			}
			_isOpen = false;

			// keep events from holding the port (they are never raised anyway)
			DataReceived = null;
			ErrorReceived = null;
			PinChanged = null;
		}

		internal void ThrowIfClosedForStream() => ThrowIfNotOpen();

		internal int ReadForStream(byte* buffer, int count)
		{
			int read = SerialNative.Read(_handle, buffer, count);
			if (read < 0) throw new IOException("The serial port could not be read.");
			if (read == 0 && _readTimeout >= 0) throw new TimeoutException();
			return read;
		}

		internal void WriteForStream(byte* buffer, int count)
		{
			if (!SerialNative.Write(_handle, buffer, count)) throw new IOException("The serial port could not be written.");
		}

		internal void FlushForStream()
		{
			if (!SerialNative.Flush(_handle)) throw new IOException("The serial port could not be flushed.");
		}

		private static bool LooksLikeComPort(string portName)
		{
			if (portName.Length < 4) return false;
			if ((portName[0] != 'C' && portName[0] != 'c') || (portName[1] != 'O' && portName[1] != 'o') || (portName[2] != 'M' && portName[2] != 'm')) return false;
			for (int i = 3; i != portName.Length; ++i)
			{
				if (portName[i] < '0' || portName[i] > '9') return false;
			}
			return portName.Length > 3;
		}

		private static Exception CreateOpenException(int status, string portName)
		{
			if (status == SerialStatus.NotFound)
			{
				if (LooksLikeComPort(portName))
				{
					return new FileNotFoundException("Could not find port '" + portName + "'.", portName);
				}
				return new ArgumentException("The given port name (" + portName + ") does not resolve to a valid serial port. (Parameter 'portName')", "portName");
			}
			return CreateException(status, portName);
		}

		internal static Exception CreateException(int status, string? portName)
		{
			string name = string.IsNullOrEmpty(portName) ? "serial port" : portName!;
			switch (status)
			{
				case SerialStatus.NotFound:
					return new FileNotFoundException("Could not find port '" + name + "'.", name);
				case SerialStatus.AccessDenied:
					return new UnauthorizedAccessException("Access to the port '" + name + "' is denied.");
				case SerialStatus.Timeout:
					return new TimeoutException();
				case SerialStatus.Unsupported:
					return new PlatformNotSupportedException("Serial ports are not supported on this platform.");
				case SerialStatus.Invalid:
					return new ArgumentException("The serial port settings are not valid on this platform.");
				default:
					return new IOException("The port '" + name + "' could not be accessed.");
			}
		}
	}

	/// <summary>The open serial port as a stream (what <see cref="SerialPort.BaseStream"/> returns).</summary>
	internal sealed unsafe class SerialStream : Stream
	{
		private SerialPort? _port;

		internal SerialStream(SerialPort port) => _port = port;

		internal void Detach() => _port = null;

		private SerialPort Port => _port ?? throw new ObjectDisposedException(nameof(SerialStream));

		public override bool CanRead => _port != null;
		public override bool CanWrite => _port != null;
		public override bool CanSeek => false;
		public override bool CanTimeout => true;

		public override int ReadTimeout
		{
			get => Port.ReadTimeout;
			set => Port.ReadTimeout = value;
		}

		public override int WriteTimeout
		{
			get => Port.WriteTimeout;
			set => Port.WriteTimeout = value;
		}

		public override long Length => throw new NotSupportedException();
		public override long Position
		{
			get => throw new NotSupportedException();
			set => throw new NotSupportedException();
		}

		public override void Flush()
		{
			Port.ThrowIfClosedForStream();
			Port.FlushForStream();
		}

		public override int Read(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			Port.ThrowIfClosedForStream();
			if (count == 0) return 0;
			fixed (byte* bytes = &buffer[offset]) return Port.ReadForStream(bytes, count);
		}

		public override void Write(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			Port.ThrowIfClosedForStream();
			if (count == 0) return;
			fixed (byte* bytes = &buffer[offset]) Port.WriteForStream(bytes, count);
		}

		public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
		public override void SetLength(long value) => throw new NotSupportedException();

		protected override void Dispose(bool disposing)
		{
			// disposing the stream does not close the SerialPort (like .NET)
			base.Dispose(disposing);
		}
	}
}
