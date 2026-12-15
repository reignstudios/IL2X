namespace System.IO.Pipes
{
	/// <summary>Which way data may flow through a pipe.</summary>
	public enum PipeDirection
	{
		/// <summary>This side only reads.</summary>
		In = 1,

		/// <summary>This side only writes.</summary>
		Out = 2,

		/// <summary>This side reads and writes.</summary>
		InOut = 3
	}

	/// <summary>How the bytes of a pipe are grouped.</summary>
	public enum PipeTransmissionMode
	{
		/// <summary>A stream of bytes: reads and writes need not match in size.</summary>
		Byte = 0,

		/// <summary>
		/// Messages: each write is one message. Deviation from .NET: only Windows supports this;
		/// on POSIX systems creating a pipe in message mode fails.
		/// </summary>
		Message = 1
	}

	/// <summary>Options for opening a named pipe.</summary>
	[Flags]
	public enum PipeOptions
	{
		None = 0,

		/// <summary>Deviation from .NET: accepted and ignored; a write is handed to the system when it is made.</summary>
		WriteThrough = 1,

		/// <summary>
		/// Deviation from .NET: accepted and ignored. The asynchronous operations of a pipe are the
		/// synchronous ones (see AsyncIO.cs); <see cref="PipeStream.IsAsync"/> is always false.
		/// </summary>
		Asynchronous = 4,

		/// <summary>Deviation from .NET: accepted and ignored; access control is whatever the platform defaults to.</summary>
		CurrentUserOnly = 0x20000000
	}
}
