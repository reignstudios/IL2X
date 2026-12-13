using System;
using System.Collections.Generic;
using System.Diagnostics;

// System.Diagnostics.Activity: traced pieces of work with their ids, nesting, times, tags and baggage.

internal static class Program
{
	private static void Main()
	{
		Ids();
		Nesting();
		RemoteParent();
		Times();
		TagsAndBaggage();
	}

	private static bool IsHex(string text, int length)
	{
		if (text.Length != length) return false;
		foreach (char c in text)
		{
			if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
		}

		return true;
	}

	private static void Ids()
	{
		Console.WriteLine("-- ids");
		ActivityTraceId none = default;
		Console.WriteLine(none.ToHexString());
		Console.WriteLine(default(ActivitySpanId).ToString());
		Console.WriteLine(none == default(ActivityTraceId));
		Console.WriteLine(default(ActivitySpanId) != default(ActivitySpanId));

		ActivityTraceId random = ActivityTraceId.CreateRandom();
		Console.WriteLine(IsHex(random.ToHexString(), 32));
		Console.WriteLine(random != ActivityTraceId.CreateRandom());
		Console.WriteLine(random == none);
		Console.WriteLine(IsHex(ActivitySpanId.CreateRandom().ToHexString(), 16));

		ActivityTraceId trace = ActivityTraceId.CreateFromString("0123456789abcdef0123456789abcdef".AsSpan());
		ActivitySpanId span = ActivitySpanId.CreateFromString("00f067aa0ba902b7".AsSpan());
		Console.WriteLine(trace + " " + span);
		Console.WriteLine(trace.Equals(ActivityTraceId.CreateFromString(trace.ToHexString().AsSpan())));
		Console.WriteLine(trace.Equals((object)span));
		Console.WriteLine(trace.GetHashCode() == ActivityTraceId.CreateFromString(trace.ToHexString().AsSpan()).GetHashCode());

		Span<byte> bytes = stackalloc byte[16];
		trace.CopyTo(bytes);
		Console.WriteLine(bytes[0] + " " + bytes[1] + " " + bytes[15]);
		Console.WriteLine(ActivityTraceId.CreateFromBytes(bytes) == trace);
		Span<byte> spanBytes = stackalloc byte[8];
		span.CopyTo(spanBytes);
		Console.WriteLine(spanBytes[1] + " " + (ActivitySpanId.CreateFromBytes(spanBytes) == span));
		Console.WriteLine(ActivitySpanId.CreateFromUtf8String("00f067aa0ba902b7"u8) == span);

		foreach (string bad in new[] { "0123", "0123456789ABCDEF0123456789abcdef", "0123456789abcdeg0123456789abcdef" })
		{
			try
			{
				ActivityTraceId.CreateFromString(bad.AsSpan());
				Console.WriteLine("accepted " + bad);
			}
			catch (ArgumentOutOfRangeException exception)
			{
				Console.WriteLine("rejected " + bad + ": " + exception.ParamName);
			}
		}
	}

	private static void Nesting()
	{
		Console.WriteLine("-- nesting");
		Console.WriteLine(Activity.Current == null);

		var outer = new Activity("outer");
		Console.WriteLine(outer.OperationName + " " + outer.DisplayName + " " + (outer.Id == null) + " " + outer.IdFormat + " " + outer.IsStopped);
		Console.WriteLine(outer.TraceId == default(ActivityTraceId));
		Activity.Current = outer;
		Console.WriteLine(Activity.Current == null);

		Console.WriteLine(ReferenceEquals(outer.Start(), outer));
		Console.WriteLine(ReferenceEquals(Activity.Current, outer));
		Console.WriteLine(outer.IdFormat + " " + (outer.Parent == null) + " " + (outer.ParentId == null) + " " + outer.Recorded);
		Console.WriteLine(IsHex(outer.TraceId.ToHexString(), 32) + " " + IsHex(outer.SpanId.ToHexString(), 16));
		Console.WriteLine(outer.Id == "00-" + outer.TraceId + "-" + outer.SpanId + "-00");
		Console.WriteLine(outer.RootId == outer.TraceId.ToHexString());
		Console.WriteLine(outer.ParentSpanId == default(ActivitySpanId));

		using (var inner = new Activity("inner"))
		{
			inner.DisplayName = "the inner one";
			inner.Start();
			Console.WriteLine(ReferenceEquals(Activity.Current, inner) + " " + ReferenceEquals(inner.Parent, outer));
			Console.WriteLine(inner.TraceId == outer.TraceId);
			Console.WriteLine(inner.SpanId != outer.SpanId);
			Console.WriteLine(inner.ParentSpanId == outer.SpanId);
			Console.WriteLine(inner.ParentId == outer.Id);
			Console.WriteLine(inner.OperationName + " / " + inner.DisplayName);
		}

		Console.WriteLine(ReferenceEquals(Activity.Current, outer));
		outer.Stop();
		Console.WriteLine(outer.IsStopped + " " + (Activity.Current == null));
		outer.Stop();
		Activity.Current = outer;
		Console.WriteLine(Activity.Current == null);
	}

	private static void RemoteParent()
	{
		Console.WriteLine("-- remote parent");
		ActivityTraceId trace = ActivityTraceId.CreateFromString("0af7651916cd43dd8448eb211c80319c".AsSpan());
		ActivitySpanId span = ActivitySpanId.CreateFromString("b7ad6b7169203331".AsSpan());

		var activity = new Activity("request").SetParentId(trace, span, ActivityTraceFlags.Recorded);
		Console.WriteLine(activity.TraceId + " " + activity.ParentSpanId + " " + activity.ParentId + " " + activity.Recorded);
		activity.TraceStateString = "vendor=1";
		activity.Start();
		Console.WriteLine(activity.TraceId == trace);
		Console.WriteLine(activity.Id == "00-0af7651916cd43dd8448eb211c80319c-" + activity.SpanId + "-01");
		Console.WriteLine(activity.Parent == null);
		Console.WriteLine(activity.TraceStateString);

		var child = new Activity("child").Start();
		Console.WriteLine((child.TraceId == trace) + " " + child.Recorded + " " + child.Id!.EndsWith("-01"));
		child.Stop();
		activity.Stop();
		Console.WriteLine(Activity.Current == null);
	}

	private static void Times()
	{
		Console.WriteLine("-- times");
		var start = new DateTime(2024, 3, 1, 12, 0, 0, DateTimeKind.Utc);
		var activity = new Activity("timed").SetStartTime(start).Start();
		Console.WriteLine(activity.StartTimeUtc.Ticks == start.Ticks);
		Console.WriteLine(activity.Duration == TimeSpan.Zero);
		activity.SetEndTime(start.AddSeconds(1.5));
		activity.Stop();
		Console.WriteLine(activity.Duration.TotalMilliseconds);

		var backwards = new Activity("backwards").SetStartTime(start).Start();
		backwards.SetEndTime(start.AddSeconds(-1));
		backwards.Stop();
		Console.WriteLine(backwards.Duration.Ticks);

		var now = new Activity("now").Start();
		now.Stop();
		Console.WriteLine(now.StartTimeUtc.Kind + " " + (now.Duration > TimeSpan.Zero) + " " + (now.StartTimeUtc.Year >= 2024));

		activity.SetStatus(ActivityStatusCode.Error, "it failed");
		Console.WriteLine(activity.Status + " " + activity.StatusDescription);
		activity.SetStatus(ActivityStatusCode.Ok, "ignored");
		Console.WriteLine(activity.Status + " " + (activity.StatusDescription == null));
	}

	private static void TagsAndBaggage()
	{
		Console.WriteLine("-- tags and baggage");
		var parent = new Activity("parent").Start();
		parent.AddBaggage("user", "ann").AddBaggage("tenant", "t1");
		var activity = new Activity("tagged").Start();
		activity.AddTag("name", "value").AddTag("count", 3).AddTag("name", "again").SetTag("flag", true).SetTag("empty", null);
		activity.SetTag("count", 4).SetTag("flag", null);

		foreach (KeyValuePair<string, string?> tag in activity.Tags) Console.WriteLine("tag " + tag.Key + "=" + tag.Value);
		foreach (KeyValuePair<string, object?> tag in activity.TagObjects) Console.WriteLine("object " + tag.Key + "=" + tag.Value);
		Console.WriteLine(activity.GetTagItem("name") + " " + activity.GetTagItem("count") + " " + (activity.GetTagItem("flag") == null));

		activity.AddBaggage("user", "bob").AddBaggage("extra", null);
		foreach (KeyValuePair<string, string?> item in activity.Baggage) Console.WriteLine("baggage " + item.Key + "=" + (item.Value ?? "null"));
		Console.WriteLine(activity.GetBaggageItem("user") + " " + activity.GetBaggageItem("tenant") + " " + (activity.GetBaggageItem("none") == null));
		activity.SetBaggage("user", "cid").SetBaggage("extra", "more");
		Console.WriteLine(activity.GetBaggageItem("user") + " " + activity.GetBaggageItem("extra") + " " + parent.GetBaggageItem("user"));

		activity.Stop();
		parent.Stop();
	}
}
