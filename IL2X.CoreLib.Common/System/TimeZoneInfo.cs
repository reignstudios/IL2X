using System.Diagnostics.CodeAnalysis;

namespace System
{
	/// <summary>
	/// A time zone. There are two: <see cref="Local"/>, the zone of the machine as the C library knows it, and
	/// <see cref="Utc"/>.
	///
	/// Deviations from .NET:
	/// - There is no database of time zones: FindSystemTimeZoneById finds only the ids of the two zones, and
	///   there is no GetSystemTimeZones, no custom zone, no adjustment rule and no conversion of ids.
	/// - The local zone has no name of its own: its Id is "Local" and its names are "Local Time". Its offsets
	///   are those the C library reports (see <see cref="DateTime"/>), cut off to whole minutes.
	/// - Standard time is taken to be the smaller of the offsets at the start of January and of July of the year
	///   in question, and daylight saving time any time with a larger offset.
	/// - A time that does not exist or exists twice is converted to one of the candidates instead of throwing.
	/// </summary>
	public sealed class TimeZoneInfo : IEquatable<TimeZoneInfo?>
	{
		private const long TicksPerMinute = 600000000;
		private const long TicksPerDay = 864000000000;

		private static readonly TimeZoneInfo s_utc = new TimeZoneInfo(false);
		private static readonly TimeZoneInfo s_local = new TimeZoneInfo(true);

		private readonly bool _local;

		private TimeZoneInfo(bool local)
		{
			_local = local;
		}

		public static TimeZoneInfo Local => s_local;

		public static TimeZoneInfo Utc => s_utc;

		public string Id => _local ? "Local" : "UTC";

		public string StandardName => _local ? "Local Time" : "Coordinated Universal Time";

		public string DaylightName => StandardName;

		public string DisplayName
		{
			get
			{
				if (!_local) return "(UTC) Coordinated Universal Time";

				var text = new System.Text.StringBuilder("(UTC");
				Iso8601.AppendOffset(text, (int)(BaseUtcOffset.Ticks / TicksPerMinute), true);
				return text.Append(") Local Time").ToString();
			}
		}

		/// <summary>The offset of standard time in this year.</summary>
		public TimeSpan BaseUtcOffset => _local ? new TimeSpan(StandardOffset(DateTime.UtcNow.Year)) : TimeSpan.Zero;

		/// <summary>Whether the offset of this year changes between winter and summer.</summary>
		public bool SupportsDaylightSavingTime
		{
			get
			{
				if (!_local) return false;
				int year = DateTime.UtcNow.Year;
				return OffsetAt(new DateTime(year, 1, 1).Ticks) != OffsetAt(new DateTime(year, 7, 1).Ticks);
			}
		}

		/// <summary>Local time minus UTC at a moment given in ticks of UTC, in ticks of whole minutes.</summary>
		private static long OffsetAt(long utcTicks)
		{
			long offset = DateTime.UtcOffsetTicks(utcTicks);
			return offset - offset % TicksPerMinute;
		}

		private static long StandardOffset(int year)
		{
			long january = OffsetAt(new DateTime(year, 1, 1).Ticks);
			long july = OffsetAt(new DateTime(year, 7, 1).Ticks);
			return january < july ? january : july;
		}

		/// <summary>The moment in UTC of a time that is in UTC when it says so and a time of the local zone otherwise.</summary>
		private static long UtcTicksOf(DateTime dateTime)
		{
			return dateTime.Kind == DateTimeKind.Utc ? dateTime.Ticks : DateTime.SpecifyKind(dateTime, DateTimeKind.Local).ToUniversalTime().Ticks;
		}

		/// <summary>The offset of this zone at a time, which is in UTC when it says so and a local time otherwise.</summary>
		public TimeSpan GetUtcOffset(DateTime dateTime)
		{
			return _local ? new TimeSpan(OffsetAt(UtcTicksOf(dateTime))) : TimeSpan.Zero;
		}

		public TimeSpan GetUtcOffset(DateTimeOffset dateTimeOffset)
		{
			return _local ? new TimeSpan(OffsetAt(dateTimeOffset.UtcTicks)) : TimeSpan.Zero;
		}

		public bool IsDaylightSavingTime(DateTime dateTime)
		{
			if (!_local) return false;
			long utc = UtcTicksOf(dateTime);
			return OffsetAt(utc) > StandardOffset(new DateTime(utc).Year);
		}

		public bool IsDaylightSavingTime(DateTimeOffset dateTimeOffset)
		{
			return _local && OffsetAt(dateTimeOffset.UtcTicks) > StandardOffset(dateTimeOffset.UtcDateTime.Year);
		}

		/// <summary>Whether a local time is skipped by the clock of this zone, as when the clock is set forward.</summary>
		public bool IsInvalidTime(DateTime dateTime)
		{
			if (!_local || dateTime.Kind == DateTimeKind.Utc) return false;
			long utc = UtcTicksOf(dateTime);
			return utc + DateTime.UtcOffsetTicks(utc) != dateTime.Ticks;
		}

		/// <summary>Whether a local time is shown twice by the clock of this zone, as when the clock is set back.</summary>
		public bool IsAmbiguousTime(DateTime dateTime)
		{
			if (!_local) return false;
			long local = dateTime.Kind == DateTimeKind.Utc ? dateTime.ToLocalTime().Ticks : dateTime.Ticks;
			if (local < TicksPerDay || local > DateTime.MaxValue.Ticks - TicksPerDay) return false;

			// the offsets of the day before and of the day after differ around a change of the clock; the time is
			// shown twice when it is reached with both
			long before = DateTime.UtcOffsetTicks(local - TicksPerDay);
			long after = DateTime.UtcOffsetTicks(local + TicksPerDay);
			if (before == after) return false;
			long first = local - before;
			long second = local - after;
			return first + DateTime.UtcOffsetTicks(first) == local && second + DateTime.UtcOffsetTicks(second) == local;
		}

		public bool IsAmbiguousTime(DateTimeOffset dateTimeOffset) => IsAmbiguousTime(dateTimeOffset.UtcDateTime);

		// ---- conversions ----

		/// <summary>A time, which is in UTC when it says so and a local time otherwise, as the time of another zone.</summary>
		public static DateTime ConvertTime(DateTime dateTime, TimeZoneInfo destinationTimeZone)
		{
			if (destinationTimeZone == null) throw new ArgumentNullException("destinationTimeZone");
			if (destinationTimeZone._local) return dateTime.Kind == DateTimeKind.Utc ? dateTime.ToLocalTime() : DateTime.SpecifyKind(dateTime, DateTimeKind.Local);
			return new DateTime(UtcTicksOf(dateTime), DateTimeKind.Utc);
		}

		public static DateTime ConvertTime(DateTime dateTime, TimeZoneInfo sourceTimeZone, TimeZoneInfo destinationTimeZone)
		{
			if (sourceTimeZone == null) throw new ArgumentNullException("sourceTimeZone");
			if (destinationTimeZone == null) throw new ArgumentNullException("destinationTimeZone");
			if (dateTime.Kind == DateTimeKind.Utc && sourceTimeZone._local) throw new ArgumentException("The conversion could not be completed because the supplied DateTime did not have the Kind property set correctly.  For example, when the Kind property is DateTimeKind.Local, the source time zone must be TimeZoneInfo.Local.", "sourceTimeZone");
			if (dateTime.Kind == DateTimeKind.Local && !sourceTimeZone._local) throw new ArgumentException("The conversion could not be completed because the supplied DateTime did not have the Kind property set correctly.  For example, when the Kind property is DateTimeKind.Local, the source time zone must be TimeZoneInfo.Local.", "sourceTimeZone");

			long utc = sourceTimeZone._local ? UtcTicksOf(dateTime) : dateTime.Ticks;
			var result = new DateTime(utc, DateTimeKind.Utc);
			return destinationTimeZone._local ? result.ToLocalTime() : result;
		}

		public static DateTimeOffset ConvertTime(DateTimeOffset dateTimeOffset, TimeZoneInfo destinationTimeZone)
		{
			if (destinationTimeZone == null) throw new ArgumentNullException("destinationTimeZone");
			return dateTimeOffset.ToOffset(destinationTimeZone.GetUtcOffset(dateTimeOffset));
		}

		public static DateTime ConvertTimeToUtc(DateTime dateTime) => new DateTime(UtcTicksOf(dateTime), DateTimeKind.Utc);

		public static DateTime ConvertTimeToUtc(DateTime dateTime, TimeZoneInfo sourceTimeZone) => ConvertTime(dateTime, sourceTimeZone, s_utc);

		public static DateTime ConvertTimeFromUtc(DateTime dateTime, TimeZoneInfo destinationTimeZone)
		{
			if (dateTime.Kind == DateTimeKind.Local) throw new ArgumentException("The conversion could not be completed because the supplied DateTime did not have the Kind property set correctly.  For example, when the Kind property is DateTimeKind.Local, the source time zone must be TimeZoneInfo.Local.", "sourceTimeZone");
			return ConvertTime(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc), s_utc, destinationTimeZone);
		}

		// ---- finding ----

		/// <summary>The zone of an id; only the ids of <see cref="Utc"/> and <see cref="Local"/> are known.</summary>
		public static TimeZoneInfo FindSystemTimeZoneById(string id)
		{
			if (id == null) throw new ArgumentNullException("id");
			if (!TryFindSystemTimeZoneById(id, out TimeZoneInfo? zone))
			{
				throw new TimeZoneNotFoundException("The time zone ID '" + id + "' was not found on the local computer: only 'UTC' and 'Local' are known.");
			}
			return zone;
		}

		public static bool TryFindSystemTimeZoneById(string id, [NotNullWhen(true)] out TimeZoneInfo? timeZoneInfo)
		{
			if (id == null) throw new ArgumentNullException("id");
			timeZoneInfo = string.Equals(id, "UTC", StringComparison.OrdinalIgnoreCase) ? s_utc
				: string.Equals(id, "Local", StringComparison.OrdinalIgnoreCase) ? s_local
				: null;
			return timeZoneInfo != null;
		}

		/// <summary>Does nothing: nothing about the zones is kept.</summary>
		public static void ClearCachedData()
		{
		}

		public bool HasSameRules(TimeZoneInfo other)
		{
			if (other == null) throw new ArgumentNullException("other");
			return _local == other._local;
		}

		public bool Equals([NotNullWhen(true)] TimeZoneInfo? other) => other != null && _local == other._local;

		public override bool Equals([NotNullWhen(true)] object? obj) => Equals(obj as TimeZoneInfo);

		public override int GetHashCode() => _local ? 1 : 0;

		public override string ToString() => DisplayName;
	}

	/// <summary>Thrown when a time zone is asked for by an id that is not known.</summary>
	public class TimeZoneNotFoundException : Exception
	{
		public TimeZoneNotFoundException() { }
		public TimeZoneNotFoundException(string? message) : base(message) { }
		public TimeZoneNotFoundException(string? message, Exception? innerException) : base(message, innerException) { }
	}
}
