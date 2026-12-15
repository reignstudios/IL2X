namespace System
{
	/// <summary>
	/// A type could not be loaded. IL2X links everything ahead of time, so this is only thrown where a type is
	/// asked for by a name the program has no type of (Type.GetType and Assembly.GetType with throwOnError);
	/// it is also the base class .NET gives <see cref="DllNotFoundException"/> and <see cref="EntryPointNotFoundException"/>.
	/// </summary>
	public class TypeLoadException : SystemException
	{
		private readonly string? _typeName;

		public TypeLoadException() : base("Failure has occurred while loading a type.") { }
		public TypeLoadException(string? message) : base(message) { }
		public TypeLoadException(string? message, Exception? inner) : base(message, inner) { }

		internal TypeLoadException(string? message, string? typeName) : base(message)
		{
			_typeName = typeName;
		}

		public string TypeName => _typeName ?? "";
	}

	/// <summary>A native library could not be found.</summary>
	public class DllNotFoundException : TypeLoadException
	{
		public DllNotFoundException() : base("Dll was not found.") { }
		public DllNotFoundException(string? message) : base(message) { }
		public DllNotFoundException(string? message, Exception? inner) : base(message, inner) { }
	}

	/// <summary>A function could not be found in a native library.</summary>
	public class EntryPointNotFoundException : TypeLoadException
	{
		public EntryPointNotFoundException() : base("Entry point was not found.") { }
		public EntryPointNotFoundException(string? message) : base(message) { }
		public EntryPointNotFoundException(string? message, Exception? inner) : base(message, inner) { }
	}
}

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// Base class of the exceptions that carry an error code of native code.
	/// </summary>
	public class ExternalException : SystemException
	{
		/// <summary>E_FAIL, the HRESULT of an exception that was not given one.</summary>
		internal const int E_FAIL = unchecked((int)0x80004005);

		public ExternalException() : base("External component has thrown an exception.")
		{
			HResult = E_FAIL;
		}

		public ExternalException(string? message) : base(message)
		{
			HResult = E_FAIL;
		}

		public ExternalException(string? message, Exception? inner) : base(message, inner)
		{
			HResult = E_FAIL;
		}

		public ExternalException(string? message, int errorCode) : base(message)
		{
			HResult = errorCode;
		}

		/// <summary>The HRESULT of the error; the same value as <see cref="HResult"/>.</summary>
		public virtual int ErrorCode => _hResult;

		public override unsafe string ToString()
		{
			string message = Message;
			string result = string.CreateFromUtf8(IL2X.Runtime.RuntimeNative.ObjectTypeName(this)) + " (0x" + InteropFormat.Hex8(_hResult) + ")";
			if (!string.IsNullOrEmpty(message)) result = result + ": " + message;

			Exception? inner = InnerException;
			if (inner != null) result = result + Environment.NewLine + " ---> " + inner.ToString();
			return result;
		}
	}

	/// <summary>An error a COM method returned as an HRESULT.</summary>
	public class COMException : ExternalException
	{
		public COMException() : base("Unexpected HRESULT has been returned from a call to a COM component.") { }
		public COMException(string? message) : base(message) { }
		public COMException(string? message, Exception? inner) : base(message, inner) { }
		public COMException(string? message, int errorCode) : base(message, errorCode) { }
	}

	/// <summary>
	/// A structured exception of the operating system. The runtime does not turn such errors into
	/// exceptions (they end the program); the type exists for code that names it.
	/// </summary>
	public class SEHException : ExternalException
	{
		public SEHException() : base("External component has thrown an exception.") { }
		public SEHException(string? message) : base(message) { }
		public SEHException(string? message, Exception? inner) : base(message, inner) { }

		/// <summary>Whether execution could continue where the exception happened: never.</summary>
		public virtual bool CanResume() => false;
	}

	/// <summary>A value could not be converted for native code.</summary>
	public class MarshalDirectiveException : SystemException
	{
		public MarshalDirectiveException() : base("Marshaling directives are invalid.") { }
		public MarshalDirectiveException(string? message) : base(message) { }
		public MarshalDirectiveException(string? message, Exception? inner) : base(message, inner) { }
	}

	/// <summary>Number formatting the interop types need; the number types do not format hexadecimal yet.</summary>
	internal static class InteropFormat
	{
		/// <summary>All 8 hexadecimal digits of a value, upper case.</summary>
		internal static string Hex8(int value)
		{
			char[] digits = new char[8];
			uint rest = (uint)value;
			for (int i = 7; i >= 0; --i)
			{
				digits[i] = HexDigit(rest & 0xF, true);
				rest >>= 4;
			}
			return new string(digits);
		}

		/// <summary>The hexadecimal digits of a value without leading zeroes, lower case.</summary>
		internal static string Hex(int value)
		{
			char[] digits = new char[8];
			uint rest = (uint)value;
			int start = 8;
			do
			{
				digits[--start] = HexDigit(rest & 0xF, false);
				rest >>= 4;
			}
			while (rest != 0);
			return new string(digits, start, 8 - start);
		}

		private static char HexDigit(uint digit, bool upperCase)
		{
			if (digit < 10) return (char)('0' + digit);
			return (char)((upperCase ? 'A' : 'a') + (digit - 10));
		}
	}
}
