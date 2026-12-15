using System.Runtime.CompilerServices;

namespace System.Runtime.InteropServices.Marshalling
{
	// What generated code gives native code in place of an exception that a managed method threw: a method
	// that native code calls cannot throw, so the code the .NET SDK writes around it catches the exception
	// and returns one of these.

	/// <summary>
	/// The exception as its HRESULT (<see cref="Marshal.GetHRForException"/>), for methods that return one.
	/// Deviation from .NET: T is not constrained to the number types (the core library has no generic math
	/// interfaces); the result is what T.CreateTruncating gives for the integer types, float and double.
	/// </summary>
	[CustomMarshaller(typeof(Exception), MarshalMode.UnmanagedToManagedOut, typeof(ExceptionAsHResultMarshaller<>))]
	public static unsafe class ExceptionAsHResultMarshaller<T> where T : unmanaged
	{
		public static T ConvertToUnmanaged(Exception e)
		{
			int code = Marshal.GetHRForException(e);

			if (typeof(T) == typeof(float))
			{
				float single = code;
				return Unsafe.As<float, T>(ref single);
			}
			if (typeof(T) == typeof(double))
			{
				double number = code;
				return Unsafe.As<double, T>(ref number);
			}

			// the integer types: the low bytes of the code, or the code with its sign in a wider type
			switch (sizeof(T))
			{
				case 1:
					byte one = (byte)code;
					return Unsafe.As<byte, T>(ref one);
				case 2:
					short two = (short)code;
					return Unsafe.As<short, T>(ref two);
				case 4:
					return Unsafe.As<int, T>(ref code);
				case 8:
					long eight = code;
					return Unsafe.As<long, T>(ref eight);
				default:
					throw new NotSupportedException("ExceptionAsHResultMarshaller: '" + typeof(T).FullName + "' is not a number type.");
			}
		}
	}

	/// <summary>The exception as the default value of T, for methods whose result says nothing about failure.</summary>
	[CustomMarshaller(typeof(Exception), MarshalMode.UnmanagedToManagedOut, typeof(ExceptionAsDefaultMarshaller<>))]
	public static class ExceptionAsDefaultMarshaller<T> where T : unmanaged
	{
		public static T ConvertToUnmanaged(Exception e) => default;
	}

	/// <summary>
	/// The exception as "not a number", for methods that return a floating point number.
	/// Deviation from .NET: T is not constrained to the floating point types; it is float or double.
	/// </summary>
	[CustomMarshaller(typeof(Exception), MarshalMode.UnmanagedToManagedOut, typeof(ExceptionAsNaNMarshaller<>))]
	public static class ExceptionAsNaNMarshaller<T> where T : unmanaged
	{
		public static T ConvertToUnmanaged(Exception e)
		{
			if (typeof(T) == typeof(float))
			{
				float single = float.NaN;
				return Unsafe.As<float, T>(ref single);
			}
			if (typeof(T) == typeof(double))
			{
				double number = double.NaN;
				return Unsafe.As<double, T>(ref number);
			}
			throw new NotSupportedException("ExceptionAsNaNMarshaller: '" + typeof(T).FullName + "' is not a floating point type.");
		}
	}

	/// <summary>The exception is dropped, for methods that return nothing.</summary>
	[CustomMarshaller(typeof(Exception), MarshalMode.UnmanagedToManagedOut, typeof(ExceptionAsVoidMarshaller))]
	public static class ExceptionAsVoidMarshaller
	{
		public static void ConvertToUnmanaged(Exception e)
		{
		}
	}
}
