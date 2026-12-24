using System.Runtime.InteropServices;

namespace System.ComponentModel
{
	/// <summary>
	/// An error code of the operating system as an exception.
	///
	/// Deviations from .NET:
	/// - The message of an error code is not looked up in the system: it is "Unknown error (0x...)" with the
	///   code in hexadecimal, which is what .NET uses for codes the system has no text for.
	/// - A program of the Java target calls no function of the system, so there is no last error of one:
	///   the constructors that take it from there in .NET have the error code 0.
	/// </summary>
	public class Win32Exception : ExternalException
	{
		public Win32Exception() : this(0) { }

		public Win32Exception(int error) : this(error, GetErrorMessage(error)) { }

		public Win32Exception(int error, string? message) : base(message)
		{
			NativeErrorCode = error;
		}

		public Win32Exception(string? message) : this(0, message) { }

		public Win32Exception(string? message, Exception? innerException) : base(message, innerException)
		{
			NativeErrorCode = 0;
		}

		/// <summary>The error code of the operating system.</summary>
		public int NativeErrorCode { get; }

		private static string GetErrorMessage(int error) => "Unknown error (0x" + InteropFormat.Hex(error) + ")";

		public override string ToString()
		{
			// like .NET: the type, the error code and HRESULT, then the message
			string message = Message;
			string result = GetType().ToString() + " (" + NativeErrorCode.ToString();
			int hResult = HResult;
			if (NativeErrorCode != hResult) result = result + ", 0x" + InteropFormat.Hex8(hResult);
			result += ")";
			if (!string.IsNullOrEmpty(message)) result = result + ": " + message;

			Exception? inner = InnerException;
			if (inner != null) result = result + Environment.NewLine + " ---> " + inner.ToString();
			return result;
		}
	}
}
