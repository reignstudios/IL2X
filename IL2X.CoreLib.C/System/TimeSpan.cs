namespace System
{
	/// <summary>
	/// A length of time, counted in ticks of 100 nanoseconds.
	///
	/// Deviations from .NET: ToString has the standard formats ("c", "g" and "G", always with the invariant
	/// culture) but no custom ones, and there are no Parse methods.
	/// </summary>
	public readonly struct TimeSpan : IEquatable<TimeSpan>, IComparable<TimeSpan>, IFormattable, ISpanFormattable
	{
		public const long TicksPerMicrosecond = 10;
		public const long TicksPerMillisecond = 10000;
		public const long TicksPerSecond = 10000000;
		public const long TicksPerMinute = 600000000;
		public const long TicksPerHour = 36000000000;
		public const long TicksPerDay = 864000000000;

		public static readonly TimeSpan Zero = new TimeSpan(0);
		public static readonly TimeSpan MaxValue = new TimeSpan(long.MaxValue);
		public static readonly TimeSpan MinValue = new TimeSpan(long.MinValue);

		private readonly long _ticks;

		public TimeSpan(long ticks)
		{
			_ticks = ticks;
		}

		public TimeSpan(int hours, int minutes, int seconds) : this(0, hours, minutes, seconds, 0)
		{
		}

		public TimeSpan(int days, int hours, int minutes, int seconds) : this(days, hours, minutes, seconds, 0)
		{
		}

		public TimeSpan(int days, int hours, int minutes, int seconds, int milliseconds)
		{
			// the sum cannot overflow 64 bits: each term is below 2^31 * 864000000000 / 4
			long totalMilliseconds = ((long)days * 3600 * 24 + (long)hours * 3600 + (long)minutes * 60 + seconds) * 1000 + milliseconds;
			if (totalMilliseconds > long.MaxValue / TicksPerMillisecond || totalMilliseconds < long.MinValue / TicksPerMillisecond)
			{
				throw new ArgumentOutOfRangeException(null, "TimeSpan overflowed because the duration is too long.");
			}
			_ticks = totalMilliseconds * TicksPerMillisecond;
		}

		public long Ticks => _ticks;

		public int Days => (int)(_ticks / TicksPerDay);
		public int Hours => (int)(_ticks / TicksPerHour % 24);
		public int Minutes => (int)(_ticks / TicksPerMinute % 60);
		public int Seconds => (int)(_ticks / TicksPerSecond % 60);
		public int Milliseconds => (int)(_ticks / TicksPerMillisecond % 1000);
		public int Microseconds => (int)(_ticks / TicksPerMicrosecond % 1000);
		public int Nanoseconds => (int)(_ticks % TicksPerMicrosecond * 100);

		public double TotalDays => (double)_ticks / TicksPerDay;
		public double TotalHours => (double)_ticks / TicksPerHour;
		public double TotalMinutes => (double)_ticks / TicksPerMinute;
		public double TotalSeconds => (double)_ticks / TicksPerSecond;
		public double TotalMicroseconds => (double)_ticks / TicksPerMicrosecond;
		public double TotalNanoseconds => (double)_ticks * 100.0;

		public double TotalMilliseconds
		{
			get
			{
				// like .NET: the two ends of the range are not exactly representable
				double milliseconds = (double)_ticks / TicksPerMillisecond;
				if (milliseconds > 922337203685477.0) return 922337203685477.0;
				if (milliseconds < -922337203685477.0) return -922337203685477.0;
				return milliseconds;
			}
		}

		public static TimeSpan FromTicks(long value) => new TimeSpan(value);
		public static TimeSpan FromDays(double value) => Interval(value, TicksPerDay);
		public static TimeSpan FromHours(double value) => Interval(value, TicksPerHour);
		public static TimeSpan FromMinutes(double value) => Interval(value, TicksPerMinute);
		public static TimeSpan FromSeconds(double value) => Interval(value, TicksPerSecond);
		public static TimeSpan FromMilliseconds(double value) => Interval(value, TicksPerMillisecond);
		public static TimeSpan FromMicroseconds(double value) => Interval(value, TicksPerMicrosecond);

		// The overloads for whole numbers (.NET 9), which are exact; the C# compiler prefers them for integers.
		public static TimeSpan FromDays(int days) => FromUnits(days, 0, 0, 0, 0, 0);
		public static TimeSpan FromDays(int days, int hours = 0, long minutes = 0, long seconds = 0, long milliseconds = 0, long microseconds = 0) => FromUnits(days, hours, minutes, seconds, milliseconds, microseconds);
		public static TimeSpan FromHours(int hours) => FromUnits(0, hours, 0, 0, 0, 0);
		public static TimeSpan FromHours(int hours, long minutes = 0, long seconds = 0, long milliseconds = 0, long microseconds = 0) => FromUnits(0, hours, minutes, seconds, milliseconds, microseconds);
		public static TimeSpan FromMinutes(long minutes) => FromUnits(0, 0, minutes, 0, 0, 0);
		public static TimeSpan FromMinutes(long minutes, long seconds = 0, long milliseconds = 0, long microseconds = 0) => FromUnits(0, 0, minutes, seconds, milliseconds, microseconds);
		public static TimeSpan FromSeconds(long seconds) => FromUnits(0, 0, 0, seconds, 0, 0);
		public static TimeSpan FromSeconds(long seconds, long milliseconds = 0, long microseconds = 0) => FromUnits(0, 0, 0, seconds, milliseconds, microseconds);
		public static TimeSpan FromMilliseconds(long milliseconds, long microseconds = 0) => FromUnits(0, 0, 0, 0, milliseconds, microseconds);
		public static TimeSpan FromMicroseconds(long microseconds) => FromUnits(0, 0, 0, 0, 0, microseconds);

		private static TimeSpan FromUnits(long days, long hours, long minutes, long seconds, long milliseconds, long microseconds)
		{
			try
			{
				long ticks = checked(days * TicksPerDay + hours * TicksPerHour + minutes * TicksPerMinute + seconds * TicksPerSecond
					+ milliseconds * TicksPerMillisecond + microseconds * TicksPerMicrosecond);
				return new TimeSpan(ticks);
			}
			catch (OverflowException)
			{
				throw new ArgumentOutOfRangeException(null, "TimeSpan overflowed because the duration is too long.");
			}
		}

		private static TimeSpan Interval(double value, double scale)
		{
			if (double.IsNaN(value)) throw new ArgumentException("TimeSpan does not accept floating point Not-a-Number values.");

			double ticks = value * scale;
			if (ticks > long.MaxValue || ticks < long.MinValue) throw new OverflowException("TimeSpan overflowed because the duration is too long.");
			if (ticks == long.MaxValue) return MaxValue;
			return new TimeSpan((long)ticks);
		}

		public TimeSpan Add(TimeSpan ts)
		{
			long result = _ticks + ts._ticks;
			// the signs of both operands are the same and the sign of the result is another one
			if (((_ticks ^ result) & (ts._ticks ^ result)) < 0) throw new OverflowException("TimeSpan overflowed because the duration is too long.");
			return new TimeSpan(result);
		}

		public TimeSpan Subtract(TimeSpan ts)
		{
			long result = _ticks - ts._ticks;
			if (((_ticks ^ ts._ticks) & (_ticks ^ result)) < 0) throw new OverflowException("TimeSpan overflowed because the duration is too long.");
			return new TimeSpan(result);
		}

		public TimeSpan Negate()
		{
			if (_ticks == long.MinValue) throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
			return new TimeSpan(-_ticks);
		}

		public TimeSpan Duration()
		{
			if (_ticks == long.MinValue) throw new OverflowException("The duration cannot be returned for TimeSpan.MinValue because the absolute value of TimeSpan.MinValue exceeds the value of TimeSpan.MaxValue.");
			return new TimeSpan(_ticks >= 0 ? _ticks : -_ticks);
		}

		public static TimeSpan operator +(TimeSpan t1, TimeSpan t2) => t1.Add(t2);
		public static TimeSpan operator -(TimeSpan t1, TimeSpan t2) => t1.Subtract(t2);
		public static TimeSpan operator -(TimeSpan t) => t.Negate();
		public static TimeSpan operator +(TimeSpan t) => t;

		public TimeSpan Multiply(double factor) => this * factor;
		public TimeSpan Divide(double divisor) => this / divisor;
		public double Divide(TimeSpan ts) => this / ts;

		public static TimeSpan operator *(TimeSpan timeSpan, double factor)
		{
			if (double.IsNaN(factor)) throw new ArgumentException("TimeSpan does not accept floating point Not-a-Number values.", "factor");

			// rounded to the nearest tick, like .NET
			return FromRoundedTicks(Math.Round(timeSpan._ticks * factor));
		}

		public static TimeSpan operator *(double factor, TimeSpan timeSpan) => timeSpan * factor;

		public static TimeSpan operator /(TimeSpan timeSpan, double divisor)
		{
			if (double.IsNaN(divisor)) throw new ArgumentException("TimeSpan does not accept floating point Not-a-Number values.", "divisor");
			return FromRoundedTicks(Math.Round(timeSpan._ticks / divisor));
		}

		public static double operator /(TimeSpan t1, TimeSpan t2) => t1._ticks / (double)t2._ticks;

		private static TimeSpan FromRoundedTicks(double ticks)
		{
			if (ticks > long.MaxValue || ticks < long.MinValue || double.IsNaN(ticks)) throw new OverflowException("TimeSpan overflowed because the duration is too long.");
			if (ticks == long.MaxValue) return MaxValue;
			return new TimeSpan((long)ticks);
		}

		public static bool operator ==(TimeSpan t1, TimeSpan t2) => t1._ticks == t2._ticks;
		public static bool operator !=(TimeSpan t1, TimeSpan t2) => t1._ticks != t2._ticks;
		public static bool operator <(TimeSpan t1, TimeSpan t2) => t1._ticks < t2._ticks;
		public static bool operator <=(TimeSpan t1, TimeSpan t2) => t1._ticks <= t2._ticks;
		public static bool operator >(TimeSpan t1, TimeSpan t2) => t1._ticks > t2._ticks;
		public static bool operator >=(TimeSpan t1, TimeSpan t2) => t1._ticks >= t2._ticks;

		public static int Compare(TimeSpan t1, TimeSpan t2) => t1._ticks > t2._ticks ? 1 : (t1._ticks < t2._ticks ? -1 : 0);
		public int CompareTo(TimeSpan other) => Compare(this, other);

		public int CompareTo(object? value)
		{
			if (value == null) return 1;
			if (value is TimeSpan other) return Compare(this, other);
			throw new ArgumentException("Object must be of type TimeSpan.", "value");
		}

		public bool Equals(TimeSpan other) => _ticks == other._ticks;
		public static bool Equals(TimeSpan t1, TimeSpan t2) => t1._ticks == t2._ticks;
		public override bool Equals(object? obj) => obj is TimeSpan other && _ticks == other._ticks;
		public override int GetHashCode() => (int)_ticks ^ (int)(_ticks >> 32);

		/// <summary>[-][d.]hh:mm:ss[.fffffff], the constant format of .NET.</summary>
		public override string ToString()
		{
			char[] buffer = new char[32];
			int position = buffer.Length;

			// the digits are produced from the negated value: unlike its absolute value that one always exists
			long ticks = _ticks > 0 ? -_ticks : _ticks;
			long days = ticks / TicksPerDay;
			long rest = ticks % TicksPerDay;

			int fraction = (int)-(rest % TicksPerSecond);
			int seconds = (int)-(rest / TicksPerSecond);

			if (fraction != 0)
			{
				for (int i = 0; i != 7; ++i)
				{
					buffer[--position] = (char)('0' + fraction % 10);
					fraction /= 10;
				}
				buffer[--position] = '.';
			}

			WriteTwoDigits(buffer, ref position, seconds % 60);
			buffer[--position] = ':';
			WriteTwoDigits(buffer, ref position, seconds / 60 % 60);
			buffer[--position] = ':';
			WriteTwoDigits(buffer, ref position, seconds / 3600);

			if (days != 0)
			{
				buffer[--position] = '.';
				do
				{
					buffer[--position] = (char)('0' - (int)(days % 10));
					days /= 10;
				}
				while (days != 0);
			}

			if (_ticks < 0) buffer[--position] = '-';
			return new string(buffer, position, buffer.Length - position);
		}

		public string ToString(string? format) => ToString(format, null);

		/// <summary>
		/// "c", "t" and "T": the constant format, see ToString(). "g": [-][d:]h:mm:ss[.FFFFFFF], the short general
		/// format. "G": [-]d:hh:mm:ss.fffffff, the long general format. The provider is ignored.
		/// </summary>
		public string ToString(string? format, IFormatProvider? formatProvider)
		{
			if (string.IsNullOrEmpty(format)) return ToString();
			if (format.Length != 1) throw new FormatException("Input string was not in a correct format.");

			char specifier = format[0];
			if (specifier == 'c' || specifier == 't' || specifier == 'T') return ToString();
			if (specifier != 'g' && specifier != 'G') throw new FormatException("Input string was not in a correct format.");

			bool full = specifier == 'G';
			char[] buffer = new char[40];
			int position = buffer.Length;

			long ticks = _ticks > 0 ? -_ticks : _ticks;
			long days = ticks / TicksPerDay;
			long rest = ticks % TicksPerDay;

			int fraction = (int)-(rest % TicksPerSecond);
			int seconds = (int)-(rest / TicksPerSecond);

			if (full || fraction != 0)
			{
				// the short format leaves out the zeros at the end
				bool significant = full;
				for (int i = 0; i != 7; ++i)
				{
					int digit = fraction % 10;
					fraction /= 10;
					if (digit != 0) significant = true;
					if (significant) buffer[--position] = (char)('0' + digit);
				}
				buffer[--position] = '.';
			}

			WriteTwoDigits(buffer, ref position, seconds % 60);
			buffer[--position] = ':';
			WriteTwoDigits(buffer, ref position, seconds / 60 % 60);
			buffer[--position] = ':';

			int hours = seconds / 3600;
			if (full || hours >= 10) WriteTwoDigits(buffer, ref position, hours);
			else buffer[--position] = (char)('0' + hours);

			if (full || days != 0)
			{
				buffer[--position] = ':';
				do
				{
					buffer[--position] = (char)('0' - (int)(days % 10));
					days /= 10;
				}
				while (days != 0);
			}

			if (_ticks < 0) buffer[--position] = '-';
			return new string(buffer, position, buffer.Length - position);
		}

		public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format = default, IFormatProvider? formatProvider = null)
		{
			return Number.TryCopyTo(ToString(format.IsEmpty ? null : new string(format), formatProvider), destination, out charsWritten);
		}

		private static void WriteTwoDigits(char[] buffer, ref int position, int value)
		{
			buffer[--position] = (char)('0' + value % 10);
			buffer[--position] = (char)('0' + value / 10);
		}
	}
}
