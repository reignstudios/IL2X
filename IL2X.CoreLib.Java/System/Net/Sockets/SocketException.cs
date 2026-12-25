using System.ComponentModel;

namespace System.Net.Sockets
{
	/// <summary>
	/// An error of a socket.
	///
	/// Deviations from .NET:
	/// - <see cref="Win32Exception.NativeErrorCode"/> and <see cref="ErrorCode"/> are the value of
	///   <see cref="SocketErrorCode"/> on every system. .NET has the error number of the operating system
	///   there, which is the same number on Windows only.
	/// - The message is a short English text that is the same on every system, not the text of the
	///   operating system.
	/// - The constructor without arguments makes an exception for SocketError.SocketError: there is no
	///   "last error" of the calling thread to take.
	/// </summary>
	public class SocketException : Win32Exception
	{
		public SocketException() : this((int)SocketError.SocketError) { }

		public SocketException(int errorCode) : base(errorCode, GetMessage((SocketError)errorCode)) { }

		public SocketException(int errorCode, string? message) : base(errorCode, message) { }

		internal SocketException(SocketError error) : this((int)error) { }

		public SocketError SocketErrorCode => (SocketError)NativeErrorCode;

		public override int ErrorCode => NativeErrorCode;

		private static string GetMessage(SocketError error)
		{
			switch (error)
			{
				case SocketError.Success: return "The operation completed successfully";
				case SocketError.OperationAborted: return "Operation canceled";
				case SocketError.Interrupted: return "Interrupted system call";
				case SocketError.AccessDenied: return "Permission denied";
				case SocketError.Fault: return "Bad address";
				case SocketError.InvalidArgument: return "Invalid argument";
				case SocketError.TooManyOpenSockets: return "Too many open files";
				case SocketError.WouldBlock: return "Resource temporarily unavailable";
				case SocketError.InProgress: return "Operation now in progress";
				case SocketError.AlreadyInProgress: return "Operation already in progress";
				case SocketError.NotSocket: return "Socket operation on non-socket";
				case SocketError.DestinationAddressRequired: return "Destination address required";
				case SocketError.MessageSize: return "Message too long";
				case SocketError.ProtocolType: return "Protocol wrong type for socket";
				case SocketError.ProtocolOption: return "Protocol not available";
				case SocketError.ProtocolNotSupported: return "Protocol not supported";
				case SocketError.SocketNotSupported: return "Socket type not supported";
				case SocketError.OperationNotSupported: return "Operation not supported";
				case SocketError.ProtocolFamilyNotSupported: return "Protocol family not supported";
				case SocketError.AddressFamilyNotSupported: return "Address family not supported by protocol";
				case SocketError.AddressAlreadyInUse: return "Address already in use";
				case SocketError.AddressNotAvailable: return "Cannot assign requested address";
				case SocketError.NetworkDown: return "Network is down";
				case SocketError.NetworkUnreachable: return "Network is unreachable";
				case SocketError.NetworkReset: return "Network dropped connection on reset";
				case SocketError.ConnectionAborted: return "Software caused connection abort";
				case SocketError.ConnectionReset: return "Connection reset by peer";
				case SocketError.NoBufferSpaceAvailable: return "No buffer space available";
				case SocketError.IsConnected: return "Transport endpoint is already connected";
				case SocketError.NotConnected: return "Transport endpoint is not connected";
				case SocketError.Shutdown: return "Cannot send after transport endpoint shutdown";
				case SocketError.TimedOut: return "Connection timed out";
				case SocketError.ConnectionRefused: return "Connection refused";
				case SocketError.HostDown: return "Host is down";
				case SocketError.HostUnreachable: return "No route to host";
				case SocketError.HostNotFound: return "Name or service not known";
				case SocketError.TryAgain: return "Temporary failure in name resolution";
				case SocketError.NoRecovery: return "Non-recoverable failure in name resolution";
				case SocketError.NoData: return "No address associated with hostname";
				default: return "Unknown socket error";
			}
		}
	}
}
