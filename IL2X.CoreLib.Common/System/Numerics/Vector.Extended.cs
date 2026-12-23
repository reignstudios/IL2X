using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;

#pragma warning disable CS8500 // pointers to generic types: vectors only hold primitive values

namespace System.Numerics
{
	// The methods of Vector that are the methods of VectorN.Extended.cs of the vector classes: each is the one of Vector256
	// in a build where Vector<T> has 256 bits and the one of Vector128 in all others. What those say about deviations from
	// .NET holds here too.
	public static unsafe partial class Vector
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> AddSaturate<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.AddSaturate(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.AddSaturate(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool All<T>(Vector<T> vector, T value)
		{
			if (Vector<byte>.Count == 32) return Vector256.All(vector.AsVector256(), value);
			return Vector128.All(vector.AsVector128(), value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AllWhereAllBitsSet<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.AllWhereAllBitsSet(vector.AsVector256());
			return Vector128.AllWhereAllBitsSet(vector.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool Any<T>(Vector<T> vector, T value)
		{
			if (Vector<byte>.Count == 32) return Vector256.Any(vector.AsVector256(), value);
			return Vector128.Any(vector.AsVector128(), value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool AnyWhereAllBitsSet<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.AnyWhereAllBitsSet(vector.AsVector256());
			return Vector128.AnyWhereAllBitsSet(vector.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> ClampNative<T>(Vector<T> value, Vector<T> min, Vector<T> max)
		{
			if (Vector<byte>.Count == 32) return Vector256.ClampNative(value.AsVector256(), min.AsVector256(), max.AsVector256()).AsVector();
			return Vector128.ClampNative(value.AsVector128(), min.AsVector128(), max.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> ConcatLowerLower<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConcatLowerLower(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.ConcatLowerLower(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> ConcatLowerUpper<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConcatLowerUpper(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.ConcatLowerUpper(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> ConcatUpperLower<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConcatUpperLower(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.ConcatUpperLower(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> ConcatUpperUpper<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConcatUpperUpper(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.ConcatUpperUpper(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<long> ConvertToInt64Native(Vector<double> value)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToInt64Native(value.AsVector256()).AsVector();
			return Vector128.ConvertToInt64Native(value.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<uint> ConvertToUInt32Native(Vector<float> value)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToUInt32Native(value.AsVector256()).AsVector();
			return Vector128.ConvertToUInt32Native(value.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ulong> ConvertToUInt64Native(Vector<double> value)
		{
			if (Vector<byte>.Count == 32) return Vector256.ConvertToUInt64Native(value.AsVector256()).AsVector();
			return Vector128.ConvertToUInt64Native(value.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> CopySign<T>(Vector<T> value, Vector<T> sign)
		{
			if (Vector<byte>.Count == 32) return Vector256.CopySign(value.AsVector256(), sign.AsVector256()).AsVector();
			return Vector128.CopySign(value.AsVector128(), sign.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Cos(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Cos(vector.AsVector256()).AsVector();
			return Vector128.Cos(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Cos(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Cos(vector.AsVector256()).AsVector();
			return Vector128.Cos(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int Count<T>(Vector<T> vector, T value)
		{
			if (Vector<byte>.Count == 32) return Vector256.Count(vector.AsVector256(), value);
			return Vector128.Count(vector.AsVector128(), value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int CountWhereAllBitsSet<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.CountWhereAllBitsSet(vector.AsVector256());
			return Vector128.CountWhereAllBitsSet(vector.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> CreateAlternatingSequence<T>(T even, T odd)
		{
			if (Vector<byte>.Count == 32) return Vector256.CreateAlternatingSequence(even, odd).AsVector();
			return Vector128.CreateAlternatingSequence(even, odd).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> CreateGeometricSequence<T>(T initial, T multiplier)
		{
			if (Vector<byte>.Count == 32) return Vector256.CreateGeometricSequence(initial, multiplier).AsVector();
			return Vector128.CreateGeometricSequence(initial, multiplier).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> CreateHarmonicSequence<T>(T start, T step)
		{
			if (Vector<byte>.Count == 32) return Vector256.CreateHarmonicSequence(start, step).AsVector();
			return Vector128.CreateHarmonicSequence(start, step).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> CreateScalar<T>(T value)
		{
			if (Vector<byte>.Count == 32) return Vector256.CreateScalar(value).AsVector();
			return Vector128.CreateScalar(value).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> CreateScalarUnsafe<T>(T value)
		{
			if (Vector<byte>.Count == 32) return Vector256.CreateScalarUnsafe(value).AsVector();
			return Vector128.CreateScalarUnsafe(value).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> DegreesToRadians(Vector<double> degrees)
		{
			if (Vector<byte>.Count == 32) return Vector256.DegreesToRadians(degrees.AsVector256()).AsVector();
			return Vector128.DegreesToRadians(degrees.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> DegreesToRadians(Vector<float> degrees)
		{
			if (Vector<byte>.Count == 32) return Vector256.DegreesToRadians(degrees.AsVector256()).AsVector();
			return Vector128.DegreesToRadians(degrees.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Exp(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Exp(vector.AsVector256()).AsVector();
			return Vector128.Exp(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Exp(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Exp(vector.AsVector256()).AsVector();
			return Vector128.Exp(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> FusedMultiplyAdd(Vector<double> left, Vector<double> right, Vector<double> addend)
		{
			if (Vector<byte>.Count == 32) return Vector256.FusedMultiplyAdd(left.AsVector256(), right.AsVector256(), addend.AsVector256()).AsVector();
			return Vector128.FusedMultiplyAdd(left.AsVector128(), right.AsVector128(), addend.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> FusedMultiplyAdd(Vector<float> left, Vector<float> right, Vector<float> addend)
		{
			if (Vector<byte>.Count == 32) return Vector256.FusedMultiplyAdd(left.AsVector256(), right.AsVector256(), addend.AsVector256()).AsVector();
			return Vector128.FusedMultiplyAdd(left.AsVector128(), right.AsVector128(), addend.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Hypot(Vector<double> x, Vector<double> y)
		{
			if (Vector<byte>.Count == 32) return Vector256.Hypot(x.AsVector256(), y.AsVector256()).AsVector();
			return Vector128.Hypot(x.AsVector128(), y.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Hypot(Vector<float> x, Vector<float> y)
		{
			if (Vector<byte>.Count == 32) return Vector256.Hypot(x.AsVector256(), y.AsVector256()).AsVector();
			return Vector128.Hypot(x.AsVector128(), y.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOf<T>(Vector<T> vector, T value)
		{
			if (Vector<byte>.Count == 32) return Vector256.IndexOf(vector.AsVector256(), value);
			return Vector128.IndexOf(vector.AsVector128(), value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int IndexOfWhereAllBitsSet<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IndexOfWhereAllBitsSet(vector.AsVector256());
			return Vector128.IndexOfWhereAllBitsSet(vector.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsEvenInteger<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IsEvenInteger(vector.AsVector256()).AsVector();
			return Vector128.IsEvenInteger(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsFinite<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IsFinite(vector.AsVector256()).AsVector();
			return Vector128.IsFinite(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsInfinity<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IsInfinity(vector.AsVector256()).AsVector();
			return Vector128.IsInfinity(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsInteger<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IsInteger(vector.AsVector256()).AsVector();
			return Vector128.IsInteger(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsNegativeInfinity<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IsNegativeInfinity(vector.AsVector256()).AsVector();
			return Vector128.IsNegativeInfinity(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsNormal<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IsNormal(vector.AsVector256()).AsVector();
			return Vector128.IsNormal(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsOddInteger<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IsOddInteger(vector.AsVector256()).AsVector();
			return Vector128.IsOddInteger(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsPositive<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IsPositive(vector.AsVector256()).AsVector();
			return Vector128.IsPositive(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsPositiveInfinity<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IsPositiveInfinity(vector.AsVector256()).AsVector();
			return Vector128.IsPositiveInfinity(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsSubnormal<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IsSubnormal(vector.AsVector256()).AsVector();
			return Vector128.IsSubnormal(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> IsZero<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.IsZero(vector.AsVector256()).AsVector();
			return Vector128.IsZero(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOf<T>(Vector<T> vector, T value)
		{
			if (Vector<byte>.Count == 32) return Vector256.LastIndexOf(vector.AsVector256(), value);
			return Vector128.LastIndexOf(vector.AsVector128(), value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static int LastIndexOfWhereAllBitsSet<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.LastIndexOfWhereAllBitsSet(vector.AsVector256());
			return Vector128.LastIndexOfWhereAllBitsSet(vector.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Lerp(Vector<double> x, Vector<double> y, Vector<double> amount)
		{
			if (Vector<byte>.Count == 32) return Vector256.Lerp(x.AsVector256(), y.AsVector256(), amount.AsVector256()).AsVector();
			return Vector128.Lerp(x.AsVector128(), y.AsVector128(), amount.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Lerp(Vector<float> x, Vector<float> y, Vector<float> amount)
		{
			if (Vector<byte>.Count == 32) return Vector256.Lerp(x.AsVector256(), y.AsVector256(), amount.AsVector256()).AsVector();
			return Vector128.Lerp(x.AsVector128(), y.AsVector128(), amount.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Log(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Log(vector.AsVector256()).AsVector();
			return Vector128.Log(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Log(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Log(vector.AsVector256()).AsVector();
			return Vector128.Log(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Log2(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Log2(vector.AsVector256()).AsVector();
			return Vector128.Log2(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Log2(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Log2(vector.AsVector256()).AsVector();
			return Vector128.Log2(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> MaxMagnitude<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.MaxMagnitude(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.MaxMagnitude(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> MaxMagnitudeNumber<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.MaxMagnitudeNumber(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.MaxMagnitudeNumber(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> MaxNumber<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.MaxNumber(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.MaxNumber(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> MinMagnitude<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.MinMagnitude(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.MinMagnitude(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> MinMagnitudeNumber<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.MinMagnitudeNumber(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.MinMagnitudeNumber(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> MinNumber<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.MinNumber(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.MinNumber(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> MultiplyAddEstimate(Vector<double> left, Vector<double> right, Vector<double> addend)
		{
			if (Vector<byte>.Count == 32) return Vector256.MultiplyAddEstimate(left.AsVector256(), right.AsVector256(), addend.AsVector256()).AsVector();
			return Vector128.MultiplyAddEstimate(left.AsVector128(), right.AsVector128(), addend.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> MultiplyAddEstimate(Vector<float> left, Vector<float> right, Vector<float> addend)
		{
			if (Vector<byte>.Count == 32) return Vector256.MultiplyAddEstimate(left.AsVector256(), right.AsVector256(), addend.AsVector256()).AsVector();
			return Vector128.MultiplyAddEstimate(left.AsVector128(), right.AsVector128(), addend.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> NarrowWithSaturation(Vector<double> low, Vector<double> high)
		{
			if (Vector<byte>.Count == 32) return Vector256.NarrowWithSaturation(low.AsVector256(), high.AsVector256()).AsVector();
			return Vector128.NarrowWithSaturation(low.AsVector128(), high.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<sbyte> NarrowWithSaturation(Vector<short> low, Vector<short> high)
		{
			if (Vector<byte>.Count == 32) return Vector256.NarrowWithSaturation(low.AsVector256(), high.AsVector256()).AsVector();
			return Vector128.NarrowWithSaturation(low.AsVector128(), high.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<short> NarrowWithSaturation(Vector<int> low, Vector<int> high)
		{
			if (Vector<byte>.Count == 32) return Vector256.NarrowWithSaturation(low.AsVector256(), high.AsVector256()).AsVector();
			return Vector128.NarrowWithSaturation(low.AsVector128(), high.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<int> NarrowWithSaturation(Vector<long> low, Vector<long> high)
		{
			if (Vector<byte>.Count == 32) return Vector256.NarrowWithSaturation(low.AsVector256(), high.AsVector256()).AsVector();
			return Vector128.NarrowWithSaturation(low.AsVector128(), high.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<byte> NarrowWithSaturation(Vector<ushort> low, Vector<ushort> high)
		{
			if (Vector<byte>.Count == 32) return Vector256.NarrowWithSaturation(low.AsVector256(), high.AsVector256()).AsVector();
			return Vector128.NarrowWithSaturation(low.AsVector128(), high.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<ushort> NarrowWithSaturation(Vector<uint> low, Vector<uint> high)
		{
			if (Vector<byte>.Count == 32) return Vector256.NarrowWithSaturation(low.AsVector256(), high.AsVector256()).AsVector();
			return Vector128.NarrowWithSaturation(low.AsVector128(), high.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<uint> NarrowWithSaturation(Vector<ulong> low, Vector<ulong> high)
		{
			if (Vector<byte>.Count == 32) return Vector256.NarrowWithSaturation(low.AsVector256(), high.AsVector256()).AsVector();
			return Vector128.NarrowWithSaturation(low.AsVector128(), high.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool None<T>(Vector<T> vector, T value)
		{
			if (Vector<byte>.Count == 32) return Vector256.None(vector.AsVector256(), value);
			return Vector128.None(vector.AsVector128(), value);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool NoneWhereAllBitsSet<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.NoneWhereAllBitsSet(vector.AsVector256());
			return Vector128.NoneWhereAllBitsSet(vector.AsVector128());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> RadiansToDegrees(Vector<double> radians)
		{
			if (Vector<byte>.Count == 32) return Vector256.RadiansToDegrees(radians.AsVector256()).AsVector();
			return Vector128.RadiansToDegrees(radians.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> RadiansToDegrees(Vector<float> radians)
		{
			if (Vector<byte>.Count == 32) return Vector256.RadiansToDegrees(radians.AsVector256()).AsVector();
			return Vector128.RadiansToDegrees(radians.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> Reverse<T>(Vector<T> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Reverse(vector.AsVector256()).AsVector();
			return Vector128.Reverse(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Round(Vector<double> vector, MidpointRounding mode)
		{
			if (Vector<byte>.Count == 32) return Vector256.Round(vector.AsVector256(), mode).AsVector();
			return Vector128.Round(vector.AsVector128(), mode).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Round(Vector<float> vector, MidpointRounding mode)
		{
			if (Vector<byte>.Count == 32) return Vector256.Round(vector.AsVector256(), mode).AsVector();
			return Vector128.Round(vector.AsVector128(), mode).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<double> Sin(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Sin(vector.AsVector256()).AsVector();
			return Vector128.Sin(vector.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<float> Sin(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) return Vector256.Sin(vector.AsVector256()).AsVector();
			return Vector128.Sin(vector.AsVector128()).AsVector();
		}

		public static (Vector<double> Sin, Vector<double> Cos) SinCos(Vector<double> vector)
		{
			if (Vector<byte>.Count == 32) { var result = Vector256.SinCos(vector.AsVector256()); return (result.Sin.AsVector(), result.Cos.AsVector()); }
			var result128 = Vector128.SinCos(vector.AsVector128());
			return (result128.Sin.AsVector(), result128.Cos.AsVector());
		}

		public static (Vector<float> Sin, Vector<float> Cos) SinCos(Vector<float> vector)
		{
			if (Vector<byte>.Count == 32) { var result = Vector256.SinCos(vector.AsVector256()); return (result.Sin.AsVector(), result.Cos.AsVector()); }
			var result128 = Vector128.SinCos(vector.AsVector128());
			return (result128.Sin.AsVector(), result128.Cos.AsVector());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> SubtractSaturate<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.SubtractSaturate(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.SubtractSaturate(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static (Vector<T> Even, Vector<T> Odd) Unzip<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) { var result = Vector256.Unzip(left.AsVector256(), right.AsVector256()); return (result.Even.AsVector(), result.Odd.AsVector()); }
			var result128 = Vector128.Unzip(left.AsVector128(), right.AsVector128());
			return (result128.Even.AsVector(), result128.Odd.AsVector());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> UnzipEven<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.UnzipEven(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.UnzipEven(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> UnzipOdd<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.UnzipOdd(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.UnzipOdd(left.AsVector128(), right.AsVector128()).AsVector();
		}

		public static (Vector<T> Lower, Vector<T> Upper) Zip<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) { var result = Vector256.Zip(left.AsVector256(), right.AsVector256()); return (result.Lower.AsVector(), result.Upper.AsVector()); }
			var result128 = Vector128.Zip(left.AsVector128(), right.AsVector128());
			return (result128.Lower.AsVector(), result128.Upper.AsVector());
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> ZipLower<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.ZipLower(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.ZipLower(left.AsVector128(), right.AsVector128()).AsVector();
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<T> ZipUpper<T>(Vector<T> left, Vector<T> right)
		{
			if (Vector<byte>.Count == 32) return Vector256.ZipUpper(left.AsVector256(), right.AsVector256()).AsVector();
			return Vector128.ZipUpper(left.AsVector128(), right.AsVector128()).AsVector();
		}
	}
}
