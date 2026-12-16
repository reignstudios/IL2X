using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

// System.Diagnostics.ActivitySource and ActivityListener: activities that are only made when a listener wants
// them, how much of them a listener asks for, what a listener is told, and the contexts, events and links of
// an activity.

internal static class Program
{
	private static readonly List<string> s_log = new List<string>();

	private static void Main()
	{
		NoListener();
		Listening();
		Sampling();
		Parents();
		Contexts();
		EventsAndLinks();
		Exceptions();
		TagsCollection();
		TagLists();
		PlainActivities();
	}

	private static void Flush()
	{
		foreach (string line in s_log) Console.WriteLine("  " + line);
		s_log.Clear();
	}

	private static string Show(Activity? activity)
	{
		if (activity == null) return "null";

		return activity.OperationName + " [" + activity.Kind + "] source '" + activity.Source.Name + "' all data " + activity.IsAllDataRequested + " recorded " + activity.Recorded +
			" parent " + (activity.Parent?.OperationName ?? "none");
	}

	private static string Tags(IEnumerable<KeyValuePair<string, object?>>? tags)
	{
		if (tags == null) return "null";

		var text = new StringBuilder();
		foreach (KeyValuePair<string, object?> tag in tags)
		{
			if (text.Length != 0) text.Append(", ");
			text.Append(tag.Key).Append('=').Append(tag.Value ?? "null");
		}

		return "{" + text + "}";
	}

	private static ActivityListener Listener(string name, string source, ActivitySamplingResult result)
	{
		return new ActivityListener
		{
			ShouldListenTo = candidate => candidate.Name == source,
			Sample = (ref ActivityCreationOptions<ActivityContext> options) => result,
			ActivityStarted = activity => s_log.Add(name + " started " + activity.OperationName + ", current " + (Activity.Current?.OperationName ?? "none")),
			ActivityStopped = activity => s_log.Add(name + " stopped " + activity.OperationName + ", current " + (Activity.Current?.OperationName ?? "none") + ", stopped " + activity.IsStopped),
		};
	}

	private static void NoListener()
	{
		Console.WriteLine("-- no listener");
		using var source = new ActivitySource("Test.Quiet", "1.2");
		Console.WriteLine(source.Name + " " + source.Version + " " + source.HasListeners() + " " + Tags(source.Tags));
		Console.WriteLine(Show(source.StartActivity("work")));
		Console.WriteLine(Show(source.CreateActivity("work", ActivityKind.Client)));
		Console.WriteLine(Activity.Current == null);

		var plain = new ActivitySource("Test.Plain");
		Console.WriteLine("'" + plain.Version + "' " + (plain.Tags == null));
		plain.Dispose();

		var tagged = new ActivitySource("Test.Tagged", "3", new[] { new KeyValuePair<string, object?>("zone", "west"), new KeyValuePair<string, object?>("area", 7) });
		Console.WriteLine(Tags(tagged.Tags));
		tagged.Dispose();

		var options = new ActivitySource(new ActivitySourceOptions("Test.Options") { Version = "9", TelemetrySchemaUrl = "https://example.org/schema" });
		Console.WriteLine(options.Name + " " + options.Version + " " + options.TelemetrySchemaUrl);
		options.Dispose();

		try
		{
			new ActivitySource((string)null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("ArgumentNullException " + exception.ParamName);
		}
	}

	private static void Listening()
	{
		Console.WriteLine("-- listening");
		using var source = new ActivitySource("Test.Loud");
		using var other = new ActivitySource("Test.Other");

		// a listener that was added before the source existed and one that is added after
		var early = Listener("early", "Test.Late", ActivitySamplingResult.AllData);
		ActivitySource.AddActivityListener(early);
		using var late = new ActivitySource("Test.Late");
		Console.WriteLine(source.HasListeners() + " " + late.HasListeners());

		var listener = Listener("first", "Test.Loud", ActivitySamplingResult.AllData);
		ActivitySource.AddActivityListener(listener);
		ActivitySource.AddActivityListener(listener);
		Console.WriteLine(source.HasListeners() + " " + other.HasListeners());

		using (Activity? outer = source.StartActivity("outer", ActivityKind.Server))
		{
			Console.WriteLine(Show(outer));
			Console.WriteLine(ReferenceEquals(Activity.Current, outer) + " " + (outer!.Id != null) + " " + outer.IdFormat);
			using (Activity? inner = source.StartActivity("inner"))
			{
				Console.WriteLine(Show(inner));
				Console.WriteLine((inner!.TraceId == outer.TraceId) + " " + (inner.ParentSpanId == outer.SpanId) + " " + (inner.SpanId != outer.SpanId));
				Console.WriteLine(Show(other.StartActivity("unheard")));
				using (Activity? third = late.StartActivity("late"))
				{
					Console.WriteLine(Show(third));
				}
			}

			Console.WriteLine(ReferenceEquals(Activity.Current, outer));
		}

		Console.WriteLine(Activity.Current == null);
		Flush();

		// created, then started by the program
		Activity? created = source.CreateActivity("created", ActivityKind.Producer);
		Console.WriteLine(Show(created) + " id " + (created!.Id == null ? "none" : "set") + " current " + (Activity.Current == null ? "none" : "set"));
		created.Start();
		Console.WriteLine((created.Id != null) + " " + ReferenceEquals(Activity.Current, created));
		created.Stop();
		Flush();

		// the name of the calling method is the default name
		using (Activity? named = source.StartActivity())
		{
			Console.WriteLine(named!.OperationName + " " + named.Kind);
		}

		using (Activity? named = source.StartActivity(ActivityKind.Consumer))
		{
			Console.WriteLine(named!.OperationName + " " + named.Kind);
		}

		s_log.Clear();

		// two listeners on one source; a disposed listener hears no more
		var second = Listener("second", "Test.Loud", ActivitySamplingResult.PropagationData);
		ActivitySource.AddActivityListener(second);
		source.StartActivity("both")!.Dispose();
		Flush();
		listener.Dispose();
		source.StartActivity("one")!.Dispose();
		Flush();
		second.Dispose();
		Console.WriteLine(source.HasListeners() + " " + Show(source.StartActivity("none")));

		// a disposed source makes nothing
		var again = Listener("again", "Test.Loud", ActivitySamplingResult.AllData);
		ActivitySource.AddActivityListener(again);
		Console.WriteLine(source.HasListeners());
		source.Dispose();
		Console.WriteLine(source.HasListeners() + " " + Show(source.StartActivity("gone")));
		again.Dispose();
		early.Dispose();

		// a listener without ShouldListenTo hears nothing
		using var deaf = new ActivityListener { Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllData };
		ActivitySource.AddActivityListener(deaf);
		Console.WriteLine(other.HasListeners());

		try
		{
			ActivitySource.AddActivityListener(null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("ArgumentNullException " + exception.ParamName);
		}
	}

	private static void Sampling()
	{
		Console.WriteLine("-- sampling");
		using var source = new ActivitySource("Test.Sampled");

		foreach (ActivitySamplingResult result in new[] { ActivitySamplingResult.None, ActivitySamplingResult.PropagationData, ActivitySamplingResult.AllData, ActivitySamplingResult.AllDataAndRecorded })
		{
			using var listener = new ActivityListener
			{
				ShouldListenTo = candidate => candidate.Name == "Test.Sampled",
				Sample = (ref ActivityCreationOptions<ActivityContext> options) => result,
			};
			ActivitySource.AddActivityListener(listener);
			using Activity? activity = source.StartActivity("sampled");
			Console.WriteLine(result + ": " + Show(activity) + (activity == null ? "" : " flags " + activity.ActivityTraceFlags + " id ends " + activity.Id!.Substring(activity.Id.Length - 3)));
		}

		// the highest answer of several listeners counts
		using var low = new ActivityListener { ShouldListenTo = candidate => candidate.Name == "Test.Sampled", Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.PropagationData };
		using var high = new ActivityListener { ShouldListenTo = candidate => candidate.Name == "Test.Sampled", Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllDataAndRecorded };
		using var silent = new ActivityListener { ShouldListenTo = candidate => candidate.Name == "Test.Sampled" };
		ActivitySource.AddActivityListener(low);
		ActivitySource.AddActivityListener(high);
		ActivitySource.AddActivityListener(silent);
		using (Activity? activity = source.StartActivity("highest"))
		{
			Console.WriteLine(Show(activity));
		}

		low.Dispose();
		high.Dispose();

		// a listener that does not sample asks for nothing
		Console.WriteLine(source.HasListeners() + " " + Show(source.StartActivity("unsampled")));
		silent.Dispose();

		// what the listener sees, and what it adds
		using var curious = new ActivityListener
		{
			ShouldListenTo = candidate => candidate.Name == "Test.Sampled",
			Sample = (ref ActivityCreationOptions<ActivityContext> options) =>
			{
				ActivityTraceId first = options.TraceId;
				s_log.Add("asked: " + options.Name + " [" + options.Kind + "] source " + options.Source.Name + " tags " + Tags(options.Tags) + " links " + (options.Links == null ? "null" : "set") +
					" parent " + (options.Parent == default ? "none" : "set") + " trace id " + (first != default) + " same again " + (first == options.TraceId) + " state " + (options.TraceState ?? "null"));
				options.SamplingTags.Add("sampler", "curious");
				options.SamplingTags["rate"] = 4;
				options = options with { TraceState = "k=v" };
				return ActivitySamplingResult.AllData;
			},
		};
		ActivitySource.AddActivityListener(curious);
		ActivityTraceId seen;
		using (Activity? activity = source.StartActivity("described", ActivityKind.Client, default(ActivityContext), new[] { new KeyValuePair<string, object?>("given", true) }))
		{
			Flush();
			Console.WriteLine(Show(activity) + " tags " + Tags(activity!.TagObjects) + " state " + activity.TraceStateString);
			seen = activity.TraceId;
			using (Activity? child = source.StartActivity("child"))
			{
				Flush();
				Console.WriteLine((child!.TraceId == seen) + " " + Tags(child.TagObjects));
			}
		}
	}

	private static void Parents()
	{
		Console.WriteLine("-- parents");
		using var source = new ActivitySource("Test.Parents");
		using var listener = new ActivityListener
		{
			ShouldListenTo = candidate => candidate.Name == "Test.Parents",
			Sample = (ref ActivityCreationOptions<ActivityContext> options) =>
			{
				s_log.Add("context: " + options.Name + " " + options.Parent.TraceId + " " + options.Parent.SpanId + " remote " + options.Parent.IsRemote + " state " + (options.TraceState ?? "null"));
				return ActivitySamplingResult.AllDataAndRecorded;
			},
		};
		ActivitySource.AddActivityListener(listener);

		var traceId = ActivityTraceId.CreateFromString("0af7651916cd43dd8448eb211c80319c".AsSpan());
		var spanId = ActivitySpanId.CreateFromString("b7ad6b7169203331".AsSpan());
		var context = new ActivityContext(traceId, spanId, ActivityTraceFlags.None, "vendor=1", true);

		using (Activity? activity = source.StartActivity("remote child", ActivityKind.Server, context))
		{
			Flush();
			Console.WriteLine(Show(activity));
			Console.WriteLine(activity!.TraceId + " " + activity.ParentSpanId + " " + activity.HasRemoteParent + " " + activity.TraceStateString + " " + activity.ParentId);
			Console.WriteLine(activity.Id!.StartsWith("00-0af7651916cd43dd8448eb211c80319c-") + " " + activity.Id.EndsWith("-01") + " " + activity.RootId);
		}

		// the parent as text
		using (Activity? activity = source.StartActivity("text child", ActivityKind.Consumer, "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01"))
		{
			Flush();
			Console.WriteLine(Show(activity));
			Console.WriteLine(activity!.TraceId + " " + activity.ParentSpanId + " " + activity.HasRemoteParent + " " + activity.ParentId);
		}

		// a listener that takes the id as text
		using var byId = new ActivityListener
		{
			ShouldListenTo = candidate => candidate.Name == "Test.Parents",
			SampleUsingParentId = (ref ActivityCreationOptions<string> options) =>
			{
				s_log.Add("id: " + options.Name + " " + options.Parent + " trace " + options.TraceId);
				return ActivitySamplingResult.PropagationData;
			},
		};
		ActivitySource.AddActivityListener(byId);
		using (Activity? activity = source.StartActivity("both asked", ActivityKind.Internal, "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00"))
		{
			Flush();
			Console.WriteLine(Show(activity) + " " + activity!.ParentSpanId);
		}

		// started with a time, tags and links, not under the current activity
		using (Activity? current = source.StartActivity("current"))
		{
			s_log.Clear();
			var start = new DateTimeOffset(2024, 5, 6, 7, 8, 9, TimeSpan.FromHours(2));
			var links = new[] { new ActivityLink(context), new ActivityLink(new ActivityContext(traceId, spanId, ActivityTraceFlags.Recorded), new ActivityTagsCollection { { "why", "follows" } }) };
			using (Activity? activity = source.StartActivity("timed", ActivityKind.Producer, context, new[] { new KeyValuePair<string, object?>("a", 1), new KeyValuePair<string, object?>("b", null) }, links, start))
			{
				Console.WriteLine(Show(activity));
				Console.WriteLine(activity!.StartTimeUtc.ToString("yyyy-MM-dd HH:mm:ss") + " " + activity.StartTimeUtc.Kind + " " + Tags(activity.TagObjects));
				foreach (ActivityLink link in activity.Links) Console.WriteLine("link " + link.Context.SpanId + " " + link.Context.TraceFlags + " " + link.Context.IsRemote + " " + Tags(link.Tags));
			}

			Console.WriteLine(ReferenceEquals(Activity.Current, current));
		}

		s_log.Clear();
	}

	private static void Contexts()
	{
		Console.WriteLine("-- contexts");
		Console.WriteLine(ActivityContext.TryParse("00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01", "a=b", out ActivityContext context));
		Console.WriteLine(context.TraceId + " " + context.SpanId + " " + context.TraceFlags + " " + context.TraceState + " " + context.IsRemote);
		Console.WriteLine(ActivityContext.TryParse("00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-00", null, true, out ActivityContext remote) + " " + remote.IsRemote + " " + remote.TraceFlags + " " + (remote.TraceState == null));

		string[] wrong =
		{
			"", "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331", "ff-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01", "00-0AF7651916CD43DD8448EB211C80319C-b7ad6b7169203331-01",
			"00-00000000000000000000000000000000-b7ad6b7169203331-01", "00-0af7651916cd43dd8448eb211c80319c-0000000000000000-01", "00_0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01",
			"00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-0g", "01-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01",
		};
		var results = new StringBuilder();
		foreach (string text in wrong) results.Append(ActivityContext.TryParse(text, null, out _) ? 'T' : 'F');
		Console.WriteLine(results + " " + ActivityContext.TryParse(null, null, out _));

		ActivityContext parsed = ActivityContext.Parse("00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01", "a=b");
		Console.WriteLine((parsed == context) + " " + parsed.Equals(context) + " " + (parsed != remote) + " " + (parsed.GetHashCode() == context.GetHashCode()) + " " + (default(ActivityContext) == new ActivityContext()));
		try
		{
			ActivityContext.Parse("nothing", null);
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine(exception.GetType().Name);
		}

		try
		{
			ActivityContext.Parse(null!, null);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("ArgumentNullException " + exception.ParamName);
		}

		var activity = new Activity("with context");
		activity.SetParentId(context.TraceId, context.SpanId, ActivityTraceFlags.Recorded);
		activity.TraceStateString = "s=t";
		activity.Start();
		ActivityContext own = activity.Context;
		Console.WriteLine((own.TraceId == context.TraceId) + " " + (own.SpanId == activity.SpanId) + " " + own.TraceFlags + " " + own.TraceState + " " + own.IsRemote);
		activity.Stop();
	}

	private static void EventsAndLinks()
	{
		Console.WriteLine("-- events and links");
		var activity = new Activity("eventful");
		Console.WriteLine(Count(activity.Events) + " " + Count(activity.Links));

		var time = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.Zero);
		activity.AddEvent(new ActivityEvent("first", time)).AddEvent(new ActivityEvent("second", time.AddSeconds(1), new ActivityTagsCollection { { "n", 2 }, { "s", "two" } }));
		activity.AddEvent(new ActivityEvent(null!, time));
		foreach (ActivityEvent e in activity.Events) Console.WriteLine("event '" + e.Name + "' " + e.Timestamp.ToString("HH:mm:ss") + " " + Tags(e.Tags));

		DateTimeOffset before = DateTimeOffset.UtcNow;
		var now = new ActivityEvent("now");
		var alsoNow = new ActivityEvent("also now", default);
		Console.WriteLine((now.Timestamp >= before) + " " + (alsoNow.Timestamp >= before) + " " + (now.Timestamp.Offset == TimeSpan.Zero) + " " + default(ActivityEvent).Name);

		var context = new ActivityContext(ActivityTraceId.CreateFromString("0af7651916cd43dd8448eb211c80319c".AsSpan()), ActivitySpanId.CreateFromString("b7ad6b7169203331".AsSpan()), ActivityTraceFlags.None);
		var tags = new ActivityTagsCollection { { "k", "v" } };
		var link = new ActivityLink(context, tags);
		activity.AddLink(link).AddLink(new ActivityLink(context));
		tags.Add("added", "later");
		foreach (ActivityLink item in activity.Links) Console.WriteLine("link " + item.Context.TraceId + " " + Tags(item.Tags));
		Console.WriteLine(Tags(new ActivityLink(context, new ActivityTagsCollection()).Tags) + " " + (new ActivityLink(context) == new ActivityLink(context)) + " " + (new ActivityLink(context).GetHashCode() == new ActivityLink(context).GetHashCode()));
		Console.WriteLine((link == new ActivityLink(context, tags)) + " " + (link == new ActivityLink(context)) + " " + link.Equals((object)new ActivityLink(context, tags)) + " " + (link != default));
		Console.WriteLine(activity.Kind + " '" + activity.Source.Name + "' " + activity.HasRemoteParent + " " + ReferenceEquals(activity.Source, new Activity("x").Source));
	}

	private static int Count<T>(IEnumerable<T> items)
	{
		int count = 0;
		foreach (T item in items) ++count;
		return count;
	}

	private static void Exceptions()
	{
		Console.WriteLine("-- exceptions");
		using var source = new ActivitySource("Test.Exceptions");
		using var listener = new ActivityListener
		{
			ShouldListenTo = candidate => candidate.Name == "Test.Exceptions",
			Sample = (ref ActivityCreationOptions<ActivityContext> options) => ActivitySamplingResult.AllData,
			ExceptionRecorder = (Activity activity, Exception exception, ref TagList tags) =>
			{
				s_log.Add("recorder: " + activity.OperationName + " " + exception.GetType().Name + " " + tags.Count);
				tags.Add("seen.by", "listener");
				if (exception is FormatException) tags.Add("exception.message", "replaced");
			},
		};
		ActivitySource.AddActivityListener(listener);

		var time = new DateTimeOffset(2024, 1, 2, 3, 4, 5, TimeSpan.Zero);
		using Activity? failing = source.StartActivity("failing");
		failing!.AddException(new InvalidOperationException("went wrong"), new TagList { { "extra", 1 } }, time);
		failing.AddException(new FormatException("bad text"));
		Flush();
		foreach (ActivityEvent e in failing.Events)
		{
			var text = new StringBuilder();
			foreach (KeyValuePair<string, object?> tag in e.Tags)
			{
				// the text of the exception with its stack is not the same everywhere
				text.Append(' ').Append(tag.Key).Append('=').Append(tag.Key == "exception.stacktrace" ? ((string)tag.Value!).StartsWith("System.").ToString() : tag.Value);
			}

			Console.WriteLine("event " + e.Name + (e.Timestamp == time ? " at the time given" : " now") + ":" + text);
		}

		try
		{
			failing.AddException(null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("ArgumentNullException " + exception.ParamName);
		}
	}

	private static void TagsCollection()
	{
		Console.WriteLine("-- tags collection");
		var tags = new ActivityTagsCollection();
		tags.Add("one", 1);
		tags.Add(new KeyValuePair<string, object?>("two", "2"));
		tags["three"] = 3.5;
		tags["one"] = 11;
		tags["none"] = null;
		Console.WriteLine(tags.Count + " " + Tags(tags) + " " + tags["one"] + " " + (tags["missing"] == null) + " " + tags.IsReadOnly);
		Console.WriteLine(tags.ContainsKey("two") + " " + tags.ContainsKey("none") + " " + tags.Contains(new KeyValuePair<string, object?>("two", "2")) + " " + tags.Contains(new KeyValuePair<string, object?>("two", "3")) +
			" " + tags.TryGetValue("three", out object? three) + " " + three + " " + tags.TryGetValue("four", out object? four) + " " + (four == null));
		Console.WriteLine(string.Join(",", tags.Keys) + " | " + string.Join(",", tags.Values));

		try
		{
			tags.Add("one", 0);
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}

		try
		{
			tags.Add(null!, 0);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("ArgumentNullException " + exception.ParamName);
		}

		tags["two"] = null;
		Console.WriteLine(tags.Remove("one") + " " + tags.Remove("one") + " " + tags.Remove(new KeyValuePair<string, object?>("three", 3.5)) + " " + tags.Count);
		tags.Add("kept", null);
		Console.WriteLine(Tags(tags) + " " + tags.ContainsKey("kept"));

		var copy = new ActivityTagsCollection(new[] { new KeyValuePair<string, object?>("a", 1), new KeyValuePair<string, object?>("b", 2), new KeyValuePair<string, object?>("a", 3), new KeyValuePair<string, object?>("c", null) });
		var array = new KeyValuePair<string, object?>[4];
		copy.CopyTo(array, 1);
		Console.WriteLine(Tags(copy) + " " + (array[0].Key == null) + " " + array[1].Key + array[2].Key);
		ActivityTagsCollection.Enumerator enumerator = copy.GetEnumerator();
		Console.WriteLine(enumerator.MoveNext() + " " + enumerator.Current.Key + " " + enumerator.MoveNext() + " " + enumerator.MoveNext());
		copy.Clear();
		Console.WriteLine(copy.Count);
	}

	private static void TagLists()
	{
		Console.WriteLine("-- tag lists");
		var list = new TagList();
		Console.WriteLine(list.Count + " " + list.IsReadOnly);
		for (int i = 0; i < 8; ++i) list.Add("k" + i, i);
		Console.WriteLine(list.Count + " " + Tags(list));
		list.Insert(2, new KeyValuePair<string, object?>("in", "serted"));
		list.Add(new KeyValuePair<string, object?>("last", null));
		Console.WriteLine(list.Count + " " + Tags(list));
		list.RemoveAt(0);
		Console.WriteLine(list.Remove(new KeyValuePair<string, object?>("k7", 7)) + " " + list.Remove(new KeyValuePair<string, object?>("k7", 7)) + " " + list.Contains(new KeyValuePair<string, object?>("last", null)) +
			" " + list.IndexOf(new KeyValuePair<string, object?>("k3", 3)) + " " + list.IndexOf(new KeyValuePair<string, object?>("k3", 4)) + " " + list.Count);
		list[1] = new KeyValuePair<string, object?>("set", true);
		Console.WriteLine(list[0].Key + " " + list[1].Key + " " + list[list.Count - 1].Key);

		var array = new KeyValuePair<string, object?>[10];
		list.CopyTo(array, 2);
		Console.WriteLine((array[1].Key == null) + " " + array[2].Key + " " + array[9].Key);
		var span = new KeyValuePair<string, object?>[8];
		list.CopyTo(span.AsSpan());
		Console.WriteLine(span[7].Key);

		try
		{
			_ = list[8];
		}
		catch (ArgumentOutOfRangeException exception)
		{
			Console.WriteLine("ArgumentOutOfRangeException " + exception.ParamName);
		}

		try
		{
			list.CopyTo(new KeyValuePair<string, object?>[3].AsSpan());
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine(exception.GetType().Name);
		}

		// a copy is a list of its own
		TagList copy = list;
		copy.Add("only in the copy", 1);
		copy[0] = new KeyValuePair<string, object?>("changed", 0);
		Console.WriteLine(list.Count + " " + copy.Count + " " + copy[copy.Count - 1].Key);

		// short lists live in the struct, so a copy does not share them
		var small = new TagList { { "a", 1 }, { "b", 2 } };
		TagList smallCopy = small;
		smallCopy[0] = new KeyValuePair<string, object?>("z", 26);
		smallCopy.Add("c", 3);
		Console.WriteLine(Tags(small) + " " + Tags(smallCopy));

		var filled = new TagList(new KeyValuePair<string, object?>("x", 1), new KeyValuePair<string, object?>("y", 2));
		var many = new KeyValuePair<string, object?>[12];
		for (int i = 0; i < many.Length; ++i) many[i] = new KeyValuePair<string, object?>("m" + i, i);
		var large = new TagList(many);
		large.Add("m12", 12);
		Console.WriteLine(Tags(filled) + " " + large.Count + " " + large[11].Key + " " + large[12].Key);

		int count = 0;
		foreach (KeyValuePair<string, object?> tag in large) count += (int)tag.Value!;
		Console.WriteLine(count);
		small.Clear();
		Console.WriteLine(small.Count + " " + Tags(small));
	}

	private static void PlainActivities()
	{
		Console.WriteLine("-- activities the program makes itself");

		// their source has an empty name; a listener to it hears them
		using var listener = Listener("plain", "", ActivitySamplingResult.AllData);
		ActivitySource.AddActivityListener(listener);
		var outer = new Activity("made by hand");
		outer.Start();
		var inner = new Activity("nested").Start();
		inner.Stop();
		outer.Stop();
		outer.Stop();
		Flush();
		Console.WriteLine(Show(inner) + " | " + (Activity.Current == null));
	}
}
