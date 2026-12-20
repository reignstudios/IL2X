using System.Runtime.CompilerServices;

namespace System
{
	/// <summary>
	/// Combines the hash codes of several values into one, with xxHash32 like .NET.
	///
	/// Deviations from .NET:
	/// - .NET starts from a seed that is random per process, so its results change from run to run. Here the
	///   seed is fixed: results are the same in every run of a program. They must still not be stored or
	///   relied on, since the hash codes of the values themselves may change with the runtime.
	/// - Add(T, IEqualityComparer&lt;T&gt;) is missing.
	/// </summary>
	public struct HashCode
	{
		private const uint Seed = 0x2F0B4A47;

		private const uint Prime1 = 2654435761U;
		private const uint Prime2 = 2246822519U;
		private const uint Prime3 = 3266489917U;
		private const uint Prime4 = 668265263U;
		private const uint Prime5 = 374761393U;

		private uint _v1, _v2, _v3, _v4;
		private uint _queue1, _queue2, _queue3;
		private uint _length;

		public static int Combine<T1>(T1 value1)
		{
			// Without the mixing a value would hash to itself: bad for tables that use the lower bits when
			// the caller's own hash codes are numbers that count up.
			uint hc1 = (uint)(value1 == null ? 0 : value1.GetHashCode());

			uint hash = MixEmptyState();
			hash += 4;

			hash = QueueRound(hash, hc1);

			hash = MixFinal(hash);
			return (int)hash;
		}

		public static int Combine<T1, T2>(T1 value1, T2 value2)
		{
			uint hc1 = (uint)(value1 == null ? 0 : value1.GetHashCode());
			uint hc2 = (uint)(value2 == null ? 0 : value2.GetHashCode());

			uint hash = MixEmptyState();
			hash += 8;

			hash = QueueRound(hash, hc1);
			hash = QueueRound(hash, hc2);

			hash = MixFinal(hash);
			return (int)hash;
		}

		public static int Combine<T1, T2, T3>(T1 value1, T2 value2, T3 value3)
		{
			uint hc1 = (uint)(value1 == null ? 0 : value1.GetHashCode());
			uint hc2 = (uint)(value2 == null ? 0 : value2.GetHashCode());
			uint hc3 = (uint)(value3 == null ? 0 : value3.GetHashCode());

			uint hash = MixEmptyState();
			hash += 12;

			hash = QueueRound(hash, hc1);
			hash = QueueRound(hash, hc2);
			hash = QueueRound(hash, hc3);

			hash = MixFinal(hash);
			return (int)hash;
		}

		public static int Combine<T1, T2, T3, T4>(T1 value1, T2 value2, T3 value3, T4 value4)
		{
			uint hc1 = (uint)(value1 == null ? 0 : value1.GetHashCode());
			uint hc2 = (uint)(value2 == null ? 0 : value2.GetHashCode());
			uint hc3 = (uint)(value3 == null ? 0 : value3.GetHashCode());
			uint hc4 = (uint)(value4 == null ? 0 : value4.GetHashCode());

			Initialize(out uint v1, out uint v2, out uint v3, out uint v4);

			v1 = Round(v1, hc1);
			v2 = Round(v2, hc2);
			v3 = Round(v3, hc3);
			v4 = Round(v4, hc4);

			uint hash = MixState(v1, v2, v3, v4);
			hash += 16;

			hash = MixFinal(hash);
			return (int)hash;
		}

		public static int Combine<T1, T2, T3, T4, T5>(T1 value1, T2 value2, T3 value3, T4 value4, T5 value5)
		{
			uint hc1 = (uint)(value1 == null ? 0 : value1.GetHashCode());
			uint hc2 = (uint)(value2 == null ? 0 : value2.GetHashCode());
			uint hc3 = (uint)(value3 == null ? 0 : value3.GetHashCode());
			uint hc4 = (uint)(value4 == null ? 0 : value4.GetHashCode());
			uint hc5 = (uint)(value5 == null ? 0 : value5.GetHashCode());

			Initialize(out uint v1, out uint v2, out uint v3, out uint v4);

			v1 = Round(v1, hc1);
			v2 = Round(v2, hc2);
			v3 = Round(v3, hc3);
			v4 = Round(v4, hc4);

			uint hash = MixState(v1, v2, v3, v4);
			hash += 20;

			hash = QueueRound(hash, hc5);

			hash = MixFinal(hash);
			return (int)hash;
		}

		public static int Combine<T1, T2, T3, T4, T5, T6>(T1 value1, T2 value2, T3 value3, T4 value4, T5 value5, T6 value6)
		{
			uint hc1 = (uint)(value1 == null ? 0 : value1.GetHashCode());
			uint hc2 = (uint)(value2 == null ? 0 : value2.GetHashCode());
			uint hc3 = (uint)(value3 == null ? 0 : value3.GetHashCode());
			uint hc4 = (uint)(value4 == null ? 0 : value4.GetHashCode());
			uint hc5 = (uint)(value5 == null ? 0 : value5.GetHashCode());
			uint hc6 = (uint)(value6 == null ? 0 : value6.GetHashCode());

			Initialize(out uint v1, out uint v2, out uint v3, out uint v4);

			v1 = Round(v1, hc1);
			v2 = Round(v2, hc2);
			v3 = Round(v3, hc3);
			v4 = Round(v4, hc4);

			uint hash = MixState(v1, v2, v3, v4);
			hash += 24;

			hash = QueueRound(hash, hc5);
			hash = QueueRound(hash, hc6);

			hash = MixFinal(hash);
			return (int)hash;
		}

		public static int Combine<T1, T2, T3, T4, T5, T6, T7>(T1 value1, T2 value2, T3 value3, T4 value4, T5 value5, T6 value6, T7 value7)
		{
			uint hc1 = (uint)(value1 == null ? 0 : value1.GetHashCode());
			uint hc2 = (uint)(value2 == null ? 0 : value2.GetHashCode());
			uint hc3 = (uint)(value3 == null ? 0 : value3.GetHashCode());
			uint hc4 = (uint)(value4 == null ? 0 : value4.GetHashCode());
			uint hc5 = (uint)(value5 == null ? 0 : value5.GetHashCode());
			uint hc6 = (uint)(value6 == null ? 0 : value6.GetHashCode());
			uint hc7 = (uint)(value7 == null ? 0 : value7.GetHashCode());

			Initialize(out uint v1, out uint v2, out uint v3, out uint v4);

			v1 = Round(v1, hc1);
			v2 = Round(v2, hc2);
			v3 = Round(v3, hc3);
			v4 = Round(v4, hc4);

			uint hash = MixState(v1, v2, v3, v4);
			hash += 28;

			hash = QueueRound(hash, hc5);
			hash = QueueRound(hash, hc6);
			hash = QueueRound(hash, hc7);

			hash = MixFinal(hash);
			return (int)hash;
		}

		public static int Combine<T1, T2, T3, T4, T5, T6, T7, T8>(T1 value1, T2 value2, T3 value3, T4 value4, T5 value5, T6 value6, T7 value7, T8 value8)
		{
			uint hc1 = (uint)(value1 == null ? 0 : value1.GetHashCode());
			uint hc2 = (uint)(value2 == null ? 0 : value2.GetHashCode());
			uint hc3 = (uint)(value3 == null ? 0 : value3.GetHashCode());
			uint hc4 = (uint)(value4 == null ? 0 : value4.GetHashCode());
			uint hc5 = (uint)(value5 == null ? 0 : value5.GetHashCode());
			uint hc6 = (uint)(value6 == null ? 0 : value6.GetHashCode());
			uint hc7 = (uint)(value7 == null ? 0 : value7.GetHashCode());
			uint hc8 = (uint)(value8 == null ? 0 : value8.GetHashCode());

			Initialize(out uint v1, out uint v2, out uint v3, out uint v4);

			v1 = Round(v1, hc1);
			v2 = Round(v2, hc2);
			v3 = Round(v3, hc3);
			v4 = Round(v4, hc4);

			v1 = Round(v1, hc5);
			v2 = Round(v2, hc6);
			v3 = Round(v3, hc7);
			v4 = Round(v4, hc8);

			uint hash = MixState(v1, v2, v3, v4);
			hash += 32;

			hash = MixFinal(hash);
			return (int)hash;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static void Initialize(out uint v1, out uint v2, out uint v3, out uint v4)
		{
			// constants, so the C# compiler has to be told that they are meant to wrap around
			v1 = unchecked(Seed + Prime1 + Prime2);
			v2 = unchecked(Seed + Prime2);
			v3 = Seed;
			v4 = unchecked(Seed - Prime1);
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static uint RotateLeft(uint value, int offset) => (value << offset) | (value >> (32 - offset));

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static uint Round(uint hash, uint input) => RotateLeft(hash + input * Prime2, 13) * Prime1;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static uint QueueRound(uint hash, uint queuedValue) => RotateLeft(hash + queuedValue * Prime3, 17) * Prime4;

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static uint MixState(uint v1, uint v2, uint v3, uint v4)
		{
			return RotateLeft(v1, 1) + RotateLeft(v2, 7) + RotateLeft(v3, 12) + RotateLeft(v4, 18);
		}

		private static uint MixEmptyState() => unchecked(Seed + Prime5);

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		private static uint MixFinal(uint hash)
		{
			hash ^= hash >> 15;
			hash *= Prime2;
			hash ^= hash >> 13;
			hash *= Prime3;
			hash ^= hash >> 16;
			return hash;
		}

		/// <summary>Adds the hash code of a value (0 for null).</summary>
		public void Add<T>(T value)
		{
			Add(value == null ? 0 : value.GetHashCode());
		}

		/// <summary>
		/// Adds a span of bytes. Like .NET this does not guarantee the same result as adding the same
		/// bytes one by one.
		/// </summary>
		public void AddBytes(ReadOnlySpan<byte> value)
		{
			if (value.Length < (sizeof(int) * 4))
			{
				goto Small;
			}

			if (_length == 0)
			{
				Initialize(out _v1, out _v2, out _v3, out _v4);
			}
			else
			{
				switch (_length % 4)
				{
					case 1:
						Add(BitConverter.ToInt32(value));
						value = value.Slice(sizeof(int));
						goto case 2;
					case 2:
						Add(BitConverter.ToInt32(value));
						value = value.Slice(sizeof(int));
						goto case 3;
					case 3:
						Add(BitConverter.ToInt32(value));
						value = value.Slice(sizeof(int));
						break;
				}
			}

			while (value.Length >= sizeof(int) * 4)
			{
				_v1 = Round(_v1, BitConverter.ToUInt32(value));
				_v2 = Round(_v2, BitConverter.ToUInt32(value.Slice(sizeof(int) * 1)));
				_v3 = Round(_v3, BitConverter.ToUInt32(value.Slice(sizeof(int) * 2)));
				_v4 = Round(_v4, BitConverter.ToUInt32(value.Slice(sizeof(int) * 3)));
				_length += 4;
				value = value.Slice(sizeof(int) * 4);
			}

		Small:
			while (value.Length >= sizeof(int))
			{
				Add(BitConverter.ToInt32(value));
				value = value.Slice(sizeof(int));
			}

			for (int i = 0; i != value.Length; ++i) Add((int)value[i]);
		}

		private void Add(int value)
		{
			// The state is the four accumulators of xxHash32 and a queue of up to three values that do not
			// fill a group of four yet. The position in the queue is the number of values so far modulo four.
			uint val = (uint)value;

			uint previousLength = _length++;
			uint position = previousLength % 4;

			if (position == 0)
			{
				_queue1 = val;
			}
			else if (position == 1)
			{
				_queue2 = val;
			}
			else if (position == 2)
			{
				_queue3 = val;
			}
			else
			{
				if (previousLength == 3) Initialize(out _v1, out _v2, out _v3, out _v4);

				_v1 = Round(_v1, _queue1);
				_v2 = Round(_v2, _queue2);
				_v3 = Round(_v3, _queue3);
				_v4 = Round(_v4, val);
			}
		}

		/// <summary>The hash code of everything added so far. May be called more than once and does not change the state.</summary>
		public readonly int ToHashCode()
		{
			uint length = _length;
			uint position = length % 4;

			// the accumulators are only in use once four values have been added
			uint hash = length < 4 ? MixEmptyState() : MixState(_v1, _v2, _v3, _v4);

			// xxHash32 counts bytes, each value is four of them
			hash += length * 4;

			if (position > 0)
			{
				hash = QueueRound(hash, _queue1);
				if (position > 1)
				{
					hash = QueueRound(hash, _queue2);
					if (position > 2) hash = QueueRound(hash, _queue3);
				}
			}

			hash = MixFinal(hash);
			return (int)hash;
		}

#pragma warning disable CS0809 // obsolete member overrides a member that is not obsolete: like in .NET

		/// <summary>Not supported: a HashCode is not a value to hash. Use <see cref="ToHashCode"/>.</summary>
		[Obsolete("HashCode is a mutable struct and should not be compared with other HashCodes. Use ToHashCode to retrieve the computed hash code.", error: true)]
		public override int GetHashCode() => throw new NotSupportedException("HashCode is a mutable struct and should not be compared with other HashCodes. Use ToHashCode to retrieve the computed hash code.");

		/// <summary>Not supported: a HashCode is not a value to compare.</summary>
		[Obsolete("HashCode is a mutable struct and should not be compared with other HashCodes.", error: true)]
		public override bool Equals(object? obj) => throw new NotSupportedException("HashCode is a mutable struct and should not be compared with other HashCodes.");

#pragma warning restore CS0809
	}
}
