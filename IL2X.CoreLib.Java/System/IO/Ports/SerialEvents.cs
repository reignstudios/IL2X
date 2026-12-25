namespace System.IO.Ports
{
	public class SerialDataReceivedEventArgs : EventArgs
	{
		internal SerialDataReceivedEventArgs(SerialData eventType) => EventType = eventType;
		public SerialData EventType { get; }
	}

	public class SerialErrorReceivedEventArgs : EventArgs
	{
		internal SerialErrorReceivedEventArgs(SerialError eventType) => EventType = eventType;
		public SerialError EventType { get; }
	}

	public class SerialPinChangedEventArgs : EventArgs
	{
		internal SerialPinChangedEventArgs(SerialPinChange eventType) => EventType = eventType;
		public SerialPinChange EventType { get; }
	}

	public delegate void SerialDataReceivedEventHandler(object sender, SerialDataReceivedEventArgs e);
	public delegate void SerialErrorReceivedEventHandler(object sender, SerialErrorReceivedEventArgs e);
	public delegate void SerialPinChangedEventHandler(object sender, SerialPinChangedEventArgs e);
}
