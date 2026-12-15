using System.Runtime.InteropServices;

namespace System.ComponentModel
{
	/// <summary>
	/// An error code of the operating system as an exception.
	///
	/// Deviations from .NET:
	/// - The message of an error code is not looked up in the system: it is "Unknown error (0x...)" with the
	///   code in hexadecimal, which is what .NET uses for codes the system has no text for.
	/// - The constructor without arguments takes the error from <see cref="Marshal.GetLastPInvokeError"/>,
	///   which is one value for the whole program here.
	/// </summary>
	public class Win32Exception : ExternalException
	{
		public Win32Exception() : this(Marshal.GetLastPInvokeError()) { }

		public Win32Exception(int error) : this(error, GetErrorMessage(error)) { }

		public Win32Exception(int error, string? message) : base(message)
		{
			NativeErrorCode = error;
		}

		public Win32Exception(string? message) : this(Marshal.GetLastPInvokeError(), message) { }

		public Win32Exception(string? message, Exception? innerException) : base(message, innerException)
		{
			NativeErrorCode = Marshal.GetLastPInvokeError();
		}

		/// <summary>The error code of the operating system.</summary>
		public int NativeErrorCode { get; }

		private static string GetErrorMessage(int error) => "Unknown error (0x" + InteropFormat.Hex(error) + ")";

		public override unsafe string ToString()
		{
			// like .NET: the type, the error code and HRESULT, then the message
			string message = Message;
			string result = string.CreateFromUtf8(IL2X.Runtime.RuntimeNative.ObjectTypeName(this)) + " (" + NativeErrorCode.ToString();
			if (NativeErrorCode != _hResult) result = result + ", 0x" + InteropFormat.Hex8(_hResult);
			result += ")";
			if (!string.IsNullOrEmpty(message)) result = result + ": " + message;

			Exception? inner = InnerException;
			if (inner != null) result = result + Environment.NewLine + " ---> " + inner.ToString();
			return result;
		}
	}
}
