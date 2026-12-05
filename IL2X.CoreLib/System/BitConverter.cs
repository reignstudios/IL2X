using IL2X;

namespace System
{
	/// <summary>
	/// Reinterprets floating point values as integers and back.
	/// Deviation from .NET: the conversions between primitive values and byte arrays are not implemented yet.
	/// </summary>
	public static class BitConverter
	{
		[NativeExtern(NativeTarget.C, "il2x_f64_to_bits", Header = "il2x_runtime.h")]
		public static extern long DoubleToInt64Bits(double value);

		[NativeExtern(NativeTarget.C, "il2x_f64_from_bits", Header = "il2x_runtime.h")]
		public static extern double Int64BitsToDouble(long value);

		[NativeExtern(NativeTarget.C, "il2x_f32_to_bits", Header = "il2x_runtime.h")]
		public static extern int SingleToInt32Bits(float value);

		[NativeExtern(NativeTarget.C, "il2x_f32_from_bits", Header = "il2x_runtime.h")]
		public static extern float Int32BitsToSingle(int value);
	}
}
