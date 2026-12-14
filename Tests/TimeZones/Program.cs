using System;

// System.TimeZoneInfo: the local zone and UTC. What the local zone is depends on the machine, so everything
// about it is checked against what DateTime and DateTimeOffset say about local time.

static class Program
{
	static string Try(Func<object> action)
	{
		try
		{
			return action().ToString()!;
		}
		catch (Exception e)
		{
			return e.GetType().Name;
		}
	}

	static void Utc()
	{
		Console.WriteLine("-- utc");
		TimeZoneInfo utc = TimeZoneInfo.Utc;
		var summer = new DateTime(2024, 7, 1, 12, 0, 0);
		Console.WriteLine(utc.Id + "|" + utc.StandardName + "|" + utc.DaylightName + "|" + utc.DisplayName + "|" + utc + "|" + utc.BaseUtcOffset + "|" + utc.SupportsDaylightSavingTime);
		Console.WriteLine(utc.GetUtcOffset(summer) + " " + utc.GetUtcOffset(DateTime.SpecifyKind(summer, DateTimeKind.Utc)) + " " + utc.GetUtcOffset(DateTime.SpecifyKind(summer, DateTimeKind.Local))
			+ " " + utc.GetUtcOffset(new DateTimeOffset(summer, TimeSpan.FromHours(5))) + " " + utc.IsDaylightSavingTime(summer) + " " + utc.IsDaylightSavingTime(new DateTimeOffset(summer, TimeSpan.Zero))
			+ " " + utc.IsInvalidTime(summer) + " " + utc.IsAmbiguousTime(summer));
		Console.WriteLine(object.ReferenceEquals(utc, TimeZoneInfo.Utc) + " " + utc.Equals(TimeZoneInfo.Utc) + " " + utc.Equals((object)TimeZoneInfo.Utc) + " " + utc.Equals(null) + " " + utc.Equals("UTC")
			+ " " + utc.HasSameRules(TimeZoneInfo.Utc) + " " + (utc.GetHashCode() == TimeZoneInfo.Utc.GetHashCode()) + " " + TimeZoneInfo.FindSystemTimeZoneById("UTC").Equals(utc)
			+ " " + TimeZoneInfo.TryFindSystemTimeZoneById("UTC", out TimeZoneInfo? found) + " " + (found != null && found.Id == "UTC") + " " + TimeZoneInfo.TryFindSystemTimeZoneById("No/Such_Zone", out found) + " " + (found == null)
			+ " " + Try(() => TimeZoneInfo.FindSystemTimeZoneById("No/Such_Zone")) + " " + Try(() => TimeZoneInfo.FindSystemTimeZoneById(null!)) + " " + (new TimeZoneNotFoundException("m") is Exception)
			+ " " + new TimeZoneNotFoundException("gone", new Exception("in")).InnerException!.Message);

		var utcTime = new DateTime(2024, 7, 1, 12, 0, 0, DateTimeKind.Utc);
		DateTime same = TimeZoneInfo.ConvertTime(utcTime, TimeZoneInfo.Utc);
		DateTime fromUtc = TimeZoneInfo.ConvertTimeFromUtc(summer, TimeZoneInfo.Utc);
		DateTime toUtc = TimeZoneInfo.ConvertTimeToUtc(utcTime);
		DateTimeOffset moved = TimeZoneInfo.ConvertTime(new DateTimeOffset(2024, 7, 1, 12, 0, 0, TimeSpan.FromHours(2)), TimeZoneInfo.Utc);
		Console.WriteLine(same.ToString("o") + " " + fromUtc.ToString("o") + " " + toUtc.ToString("o") + " " + moved.ToString("o") + " " + TimeZoneInfo.ConvertTime(utcTime, TimeZoneInfo.Utc, TimeZoneInfo.Utc).ToString("o")
			+ " " + TimeZoneInfo.ConvertTimeToUtc(summer, TimeZoneInfo.Utc).ToString("o"));
		Console.WriteLine(Try(() => TimeZoneInfo.ConvertTime(utcTime, null!)) + " " + Try(() => TimeZoneInfo.ConvertTime(utcTime, TimeZoneInfo.Local, TimeZoneInfo.Utc)) + " " + Try(() => TimeZoneInfo.ConvertTime(DateTime.Now, TimeZoneInfo.Utc, TimeZoneInfo.Local))
			+ " " + Try(() => TimeZoneInfo.ConvertTimeFromUtc(DateTime.Now, TimeZoneInfo.Utc)) + " " + Try(() => TimeZoneInfo.Utc.HasSameRules(null!)) + " " + Try(() => TimeZoneInfo.ConvertTime(utcTime, null!, TimeZoneInfo.Utc)));
	}

	static void Local()
	{
		Console.WriteLine("-- local");
		TimeZoneInfo local = TimeZoneInfo.Local;
		Console.WriteLine(object.ReferenceEquals(local, TimeZoneInfo.Local) + " " + local.Equals(TimeZoneInfo.Local) + " " + local.HasSameRules(TimeZoneInfo.Local) + " " + (local.Id.Length != 0) + " " + (local.StandardName.Length != 0)
			+ " " + (local.DaylightName.Length != 0) + " " + local.DisplayName.StartsWith("(UTC") + " " + (local.ToString() == local.DisplayName) + " " + (local.GetHashCode() == TimeZoneInfo.Local.GetHashCode())
			+ " " + TimeZoneInfo.FindSystemTimeZoneById(local.Id).Equals(local) + " " + (local.BaseUtcOffset.Ticks % TimeSpan.TicksPerMinute == 0) + " " + (local.BaseUtcOffset > TimeSpan.FromHours(-15) && local.BaseUtcOffset < TimeSpan.FromHours(15)));

		// the offset of the zone is the difference between the two clocks, for a time of either kind
		bool sameOffsets = true, sameConversions = true, sameSeason = true, sameOffsetsOfMoments = true, daylightIsLater = true;
		int daylight = 0, months = 0;
		for (int month = 1; month <= 12; ++month)
		{
			var utcTime = new DateTime(2024, month, 15, 12, 30, 0, DateTimeKind.Utc);
			DateTime localTime = utcTime.ToLocalTime();
			TimeSpan offset = localTime - utcTime;
			DateTime unspecified = DateTime.SpecifyKind(localTime, DateTimeKind.Unspecified);
			sameOffsets &= local.GetUtcOffset(utcTime) == offset && local.GetUtcOffset(localTime) == offset && local.GetUtcOffset(unspecified) == offset;
			sameOffsetsOfMoments &= local.GetUtcOffset(new DateTimeOffset(utcTime)) == offset && new DateTimeOffset(localTime).Offset == offset && TimeZoneInfo.ConvertTime(new DateTimeOffset(utcTime), local).Offset == offset
				&& TimeZoneInfo.ConvertTime(new DateTimeOffset(utcTime), local).UtcDateTime == utcTime;

			DateTime converted = TimeZoneInfo.ConvertTime(utcTime, local);
			DateTime fromUtc = TimeZoneInfo.ConvertTimeFromUtc(utcTime, local);
			DateTime between = TimeZoneInfo.ConvertTime(utcTime, TimeZoneInfo.Utc, local);
			DateTime back = TimeZoneInfo.ConvertTimeToUtc(localTime);
			DateTime backFromZone = TimeZoneInfo.ConvertTimeToUtc(unspecified, local);
			DateTime toUtcZone = TimeZoneInfo.ConvertTime(localTime, TimeZoneInfo.Utc);
			DateTime kept = TimeZoneInfo.ConvertTime(localTime, local);
			sameConversions &= converted == localTime && converted.Kind == DateTimeKind.Local && fromUtc == localTime && fromUtc.Kind == DateTimeKind.Local && between == localTime && between.Kind == DateTimeKind.Local
				&& back == utcTime && back.Kind == DateTimeKind.Utc && backFromZone == utcTime && backFromZone.Kind == DateTimeKind.Utc && toUtcZone == utcTime && toUtcZone.Kind == DateTimeKind.Utc
				&& kept == localTime && kept.Kind == DateTimeKind.Local && TimeZoneInfo.ConvertTime(unspecified, local) == localTime;

			bool isDaylight = local.IsDaylightSavingTime(utcTime);
			sameSeason &= isDaylight == local.IsDaylightSavingTime(localTime) && isDaylight == local.IsDaylightSavingTime(new DateTimeOffset(utcTime)) && isDaylight == localTime.IsDaylightSavingTime()
				&& !utcTime.IsDaylightSavingTime() && !local.IsInvalidTime(localTime) && !local.IsAmbiguousTime(localTime) && !local.IsInvalidTime(utcTime);
			daylightIsLater &= !isDaylight || offset > local.BaseUtcOffset;
			if (isDaylight) ++daylight;
			++months;
		}
		Console.WriteLine(sameOffsets + " " + sameOffsetsOfMoments + " " + sameConversions + " " + sameSeason + " " + daylightIsLater + " " + months + " " + (local.SupportsDaylightSavingTime == (daylight != 0)) + " " + (daylight < 12));

		DateTime now = DateTime.Now;
		DateTime utcNow = DateTime.UtcNow;
		TimeSpan nowOffset = local.GetUtcOffset(now);
		Console.WriteLine((nowOffset == local.GetUtcOffset(utcNow) || nowOffset == local.GetUtcOffset(DateTime.UtcNow)) + " " + (DateTimeOffset.Now.Offset == local.GetUtcOffset(DateTimeOffset.Now))
			+ " " + (Math.Abs((TimeZoneInfo.ConvertTimeToUtc(now) - utcNow).TotalMinutes) < 5) + " " + (local.Equals(TimeZoneInfo.Utc) == (local.Id == "UTC")) + " " + (nowOffset.Ticks % TimeSpan.TicksPerMinute == 0));
		TimeZoneInfo.ClearCachedData();
		Console.WriteLine(TimeZoneInfo.Local.GetUtcOffset(now) == nowOffset);
	}

	static void Main()
	{
		Utc();
		Local();
	}
}
