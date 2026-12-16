using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Text;

// System.Diagnostics.Metrics: meters and their instruments, and a MeterListener that is told of instruments,
// enables some of them and takes their measurements.

internal static class Program
{
	private static readonly List<string> s_log = new List<string>();

	private static void Main()
	{
		NoListener();
		Publishing();
		Measurements();
		Observables();
		EnablingAndDisabling();
		DisposingMeters();
		DisposingListeners();
		NumberTypes();
		OwnInstruments();
		Factories();
	}

	private static void Flush()
	{
		foreach (string line in s_log) Console.WriteLine("  " + line);
		s_log.Clear();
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

	private static string Tags(ReadOnlySpan<KeyValuePair<string, object?>> tags)
	{
		var text = new StringBuilder();
		foreach (KeyValuePair<string, object?> tag in tags)
		{
			if (text.Length != 0) text.Append(", ");
			text.Append(tag.Key).Append('=').Append(tag.Value ?? "null");
		}

		return "{" + text + "}";
	}

	private static string Show(Instrument instrument) =>
		instrument.GetType().Name.Replace("`1", "") + " " + instrument.Meter.Name + "/" + instrument.Name + " unit " + (instrument.Unit ?? "null") + " description " + (instrument.Description ?? "null") +
		" tags " + Tags(instrument.Tags) + " enabled " + instrument.Enabled + " observable " + instrument.IsObservable;

	private static KeyValuePair<string, object?> Tag(string key, object? value) => new KeyValuePair<string, object?>(key, value);

	// a listener that enables the instruments of one meter and writes down what it gets
	private static MeterListener Listener(string name, string meter)
	{
		var listener = new MeterListener();
		listener.InstrumentPublished = (instrument, self) =>
		{
			// .NET has meters of its own
			if (!instrument.Meter.Name.StartsWith("Test.")) return;

			s_log.Add(name + " published " + instrument.Meter.Name + "/" + instrument.Name + " same listener " + ReferenceEquals(self, listener));
			if (instrument.Meter.Name == meter) self.EnableMeasurementEvents(instrument, name + "'s " + instrument.Name);
		};
		listener.MeasurementsCompleted = (instrument, state) => s_log.Add(name + " completed " + instrument.Name + " state " + (state ?? "null"));
		listener.SetMeasurementEventCallback<int>((instrument, measurement, tags, state) => s_log.Add(name + " int " + instrument.Name + " " + measurement + " " + Tags(tags) + " state " + (state ?? "null")));
		listener.SetMeasurementEventCallback<double>((instrument, measurement, tags, state) => s_log.Add(name + " double " + instrument.Name + " " + measurement.ToString("0.###") + " " + Tags(tags) + " state " + (state ?? "null")));
		listener.SetMeasurementEventCallback<long>((instrument, measurement, tags, state) => s_log.Add(name + " long " + instrument.Name + " " + measurement + " " + Tags(tags) + " state " + (state ?? "null")));
		return listener;
	}

	private static void NoListener()
	{
		Console.WriteLine("-- no listener");
		using var meter = new Meter("Test.Quiet");
		Console.WriteLine(meter.Name + " " + (meter.Version ?? "null") + " " + Tags(meter.Tags) + " " + (meter.Scope == null));

		Counter<int> counter = meter.CreateCounter<int>("requests", "{request}", "Requests so far");
		Histogram<double> histogram = meter.CreateHistogram<double>("duration", "ms");
		UpDownCounter<long> upDown = meter.CreateUpDownCounter<long>("queued");
		Gauge<float> gauge = meter.CreateGauge<float>("level");
		Console.WriteLine(Show(counter));
		Console.WriteLine(Show(histogram));
		Console.WriteLine(Show(upDown));
		Console.WriteLine(Show(gauge));

		// reporting without a listener does nothing
		counter.Add(1);
		counter.Add(2, Tag("a", 1));
		histogram.Record(1.5, Tag("a", 1), Tag("b", 2));
		upDown.Add(-3, Tag("a", 1), Tag("b", 2), Tag("c", 3));
		gauge.Record(0.5f, new TagList { { "a", 1 } });
		Console.WriteLine(counter.Enabled || histogram.Enabled || upDown.Enabled || gauge.Enabled);

		var scope = new object();
		using var described = new Meter("Test.Described", "2.1", new[] { Tag("zone", "west"), Tag("area", 7) }, scope);
		Console.WriteLine(described.Name + " " + described.Version + " " + Tags(described.Tags) + " " + ReferenceEquals(described.Scope, scope));
		using var versioned = new Meter("Test.Versioned", "1.0");
		Console.WriteLine(versioned.Version + " " + Tags(versioned.Tags));
		using var fromOptions = new Meter(new MeterOptions("Test.Options") { Version = "4", Tags = new[] { Tag("k", "v") }, Scope = scope, TelemetrySchemaUrl = "https://example.org/schema" });
		Console.WriteLine(fromOptions.Name + " " + fromOptions.Version + " " + Tags(fromOptions.Tags) + " " + ReferenceEquals(fromOptions.Scope, scope) + " " + fromOptions.TelemetrySchemaUrl);

		// the same instrument comes back for the same name, unit, description and tags
		Console.WriteLine(ReferenceEquals(counter, meter.CreateCounter<int>("requests", "{request}", "Requests so far")) + " " + ReferenceEquals(counter, meter.CreateCounter<int>("requests")) + " " +
			ReferenceEquals(counter, (object)meter.CreateCounter<long>("requests", "{request}", "Requests so far")) + " " + ReferenceEquals(histogram, meter.CreateHistogram<double>("duration", "ms")));
		Counter<int> tagged = meter.CreateCounter<int>("tagged", null, null, new[] { Tag("y", 2), Tag("x", 1) });
		Console.WriteLine(Tags(tagged.Tags) + " " + ReferenceEquals(tagged, meter.CreateCounter<int>("tagged", null, null, new[] { Tag("x", 1), Tag("y", 2) })) + " " +
			ReferenceEquals(tagged, meter.CreateCounter<int>("tagged", null, null, new[] { Tag("x", 1), Tag("y", 3) })));

		try
		{
			new Meter((string)null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("ArgumentNullException " + exception.ParamName);
		}

		try
		{
			meter.CreateCounter<uint>("unsigned");
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}
	}

	private static void Publishing()
	{
		Console.WriteLine("-- publishing");
		using var meter = new Meter("Test.Published");
		Counter<int> before = meter.CreateCounter<int>("before");

		// a started listener is told of the instruments that exist, and of those made later
		using var listener = Listener("first", "Test.Published");
		Console.WriteLine(before.Enabled);
		listener.Start();
		Flush();
		Console.WriteLine(before.Enabled);
		Counter<int> after = meter.CreateCounter<int>("after");
		Flush();
		Console.WriteLine(after.Enabled);

		// neither the same instrument asked for again nor starting again publishes again
		meter.CreateCounter<int>("after");
		Flush();
		listener.Start();
		Flush();

		using var other = new Meter("Test.NotWanted");
		Counter<int> unwanted = other.CreateCounter<int>("unwanted");
		Flush();
		Console.WriteLine(unwanted.Enabled);
		unwanted.Add(5);
		before.Add(6);
		Flush();
	}

	private static void Measurements()
	{
		Console.WriteLine("-- measurements");
		using var meter = new Meter("Test.Measured");
		using var listener = Listener("m", "Test.Measured");
		listener.Start();

		Counter<int> counter = meter.CreateCounter<int>("counter");
		Histogram<double> histogram = meter.CreateHistogram<double>("histogram");
		UpDownCounter<long> upDown = meter.CreateUpDownCounter<long>("updown");
		Gauge<int> gauge = meter.CreateGauge<int>("gauge");
		s_log.Clear();

		counter.Add(1);
		counter.Add(2, Tag("one", 1));
		counter.Add(3, Tag("one", 1), Tag("two", "2"));
		counter.Add(4, Tag("one", 1), Tag("two", "2"), Tag("three", null));
		counter.Add(5, Tag("one", 1), Tag("two", "2"), Tag("three", 3.5), Tag("four", true));
		counter.Add(6, new[] { Tag("array", 1) });
		counter.Add(7, new ReadOnlySpan<KeyValuePair<string, object?>>(new[] { Tag("span", 1), Tag("span", 2) }));
		counter.Add(8, new TagList { { "list", 1 }, { "more", 2 } });
		var many = new TagList();
		for (int i = 0; i < 10; ++i) many.Add("t" + i, i);
		counter.Add(9, in many);
		Flush();

		histogram.Record(0.25);
		histogram.Record(1.5, Tag("one", 1));
		histogram.Record(2.75, Tag("one", 1), Tag("two", 2));
		histogram.Record(3, Tag("one", 1), Tag("two", 2), Tag("three", 3));
		histogram.Record(4.125, new TagList { { "list", 1 } });
		Flush();

		upDown.Add(10);
		upDown.Add(-4, Tag("why", "left"));
		upDown.Add(long.MaxValue, new[] { Tag("big", true) });
		gauge.Record(42);
		gauge.Record(-1, Tag("one", 1), Tag("two", 2));
		Flush();

		// two listeners both get a measurement, each with its own state
		using var second = Listener("n", "Test.Measured");
		second.Start();
		s_log.Clear();
		counter.Add(100, Tag("to", "both"));
		Flush();

		// no callback for the type: nothing arrives, nothing fails
		Counter<short> shorts = meter.CreateCounter<short>("shorts");
		s_log.Clear();
		Console.WriteLine(shorts.Enabled);
		shorts.Add(1);
		second.SetMeasurementEventCallback<int>(null);
		counter.Add(101);
		Flush();
	}

	private static void Observables()
	{
		Console.WriteLine("-- observable instruments");
		using var meter = new Meter("Test.Observed");
		int total = 10;
		ObservableCounter<int> counter = meter.CreateObservableCounter("total", () => total, "{item}", "Items so far");
		ObservableGauge<double> gauge = meter.CreateObservableGauge("temperature", () => new Measurement<double>(21.5, Tag("room", "hall")));
		ObservableUpDownCounter<long> upDown = meter.CreateObservableUpDownCounter("sizes", () => (IEnumerable<Measurement<long>>)new[]
		{
			new Measurement<long>(3, Tag("queue", "a")), new Measurement<long>(5, Tag("queue", "b"), Tag("slow", true)),
		});
		ObservableGauge<int> tagged = meter.CreateObservableGauge("tagged", () => 1, null, null, new[] { Tag("b", 2), Tag("a", 1) });
		ObservableCounter<int> failing = meter.CreateObservableCounter<int>("failing", new Func<int>(() => throw new InvalidOperationException("cannot count")));
		Console.WriteLine(Show(counter));
		Console.WriteLine(Show(gauge));
		Console.WriteLine(Show(upDown));
		Console.WriteLine(Show(tagged));

		// observable instruments are not cached
		Console.WriteLine(ReferenceEquals(counter, meter.CreateObservableCounter("total", () => total, "{item}", "Items so far")));

		using var listener = new MeterListener();
		listener.InstrumentPublished = (instrument, self) =>
		{
			if (instrument.Meter.Name == "Test.Observed" && instrument.Name != "failing") self.EnableMeasurementEvents(instrument, instrument.Name.ToUpperInvariant());
		};
		listener.SetMeasurementEventCallback<int>((instrument, measurement, tags, state) => s_log.Add("int " + instrument.Name + " " + measurement + " " + Tags(tags) + " state " + state));
		listener.SetMeasurementEventCallback<double>((instrument, measurement, tags, state) => s_log.Add("double " + instrument.Name + " " + measurement + " " + Tags(tags) + " state " + state));
		listener.SetMeasurementEventCallback<long>((instrument, measurement, tags, state) => s_log.Add("long " + instrument.Name + " " + measurement + " " + Tags(tags) + " state " + state));
		listener.Start();
		Console.WriteLine(counter.Enabled + " " + failing.Enabled + " " + s_log.Count);

		listener.RecordObservableInstruments();
		Flush();
		total = 25;
		listener.RecordObservableInstruments();
		Flush();

		// what a callback throws comes out at the end, after the others were asked
		listener.EnableMeasurementEvents(failing);
		try
		{
			listener.RecordObservableInstruments();
		}
		catch (AggregateException exception)
		{
			Console.WriteLine("AggregateException " + exception.InnerExceptions.Count + " " + exception.InnerExceptions[0].GetType().Name + " " + exception.InnerExceptions[0].Message);
		}

		Console.WriteLine(s_log.Count);
		s_log.Clear();

		var measurement = new Measurement<int>(7, new[] { Tag("a", 1) });
		var plain = new Measurement<int>(8);
		var fromList = new Measurement<int>(9, new TagList { { "l", 1 }, { "m", 2 } });
		var fromEnumerable = new Measurement<int>(10, (IEnumerable<KeyValuePair<string, object?>>)new List<KeyValuePair<string, object?>> { Tag("e", 1) });
		Console.WriteLine(measurement.Value + " " + Tags(measurement.Tags) + " " + plain.Value + " " + Tags(plain.Tags) + " " + Tags(fromList.Tags) + " " + Tags(fromEnumerable.Tags) + " " +
			default(Measurement<int>).Tags.Length + " " + new Measurement<int>(1, (IEnumerable<KeyValuePair<string, object?>>?)null).Tags.Length);
	}

	private static void EnablingAndDisabling()
	{
		Console.WriteLine("-- enabling and disabling");
		using var meter = new Meter("Test.Enabled");
		Counter<int> counter = meter.CreateCounter<int>("counter");

		using var listener = new MeterListener();
		listener.MeasurementsCompleted = (instrument, state) => s_log.Add("completed " + (instrument?.Name ?? "no instrument") + " state " + (state ?? "null"));
		listener.SetMeasurementEventCallback<int>((instrument, measurement, tags, state) => s_log.Add("int " + measurement + " state " + (state ?? "null")));

		// enabling needs no Start
		listener.EnableMeasurementEvents(counter, "first");
		Console.WriteLine(counter.Enabled);
		counter.Add(1);
		Flush();

		// enabling again replaces the state, and the first one is completed
		listener.EnableMeasurementEvents(counter, "second");
		Flush();
		counter.Add(2);
		Flush();
		listener.EnableMeasurementEvents(counter);
		Flush();
		counter.Add(3);
		Flush();

		Console.WriteLine(listener.DisableMeasurementEvents(counter) ?? "null");
		Flush();
		Console.WriteLine(counter.Enabled);
		counter.Add(4);
		Console.WriteLine(s_log.Count + " " + (listener.DisableMeasurementEvents(counter) ?? "null") + " " + s_log.Count + " " + (listener.DisableMeasurementEvents(null!) ?? "null"));

		listener.EnableMeasurementEvents(counter, "third");
		Console.WriteLine(listener.DisableMeasurementEvents(counter));
		Flush();
		listener.EnableMeasurementEvents(null!, "nothing");
		Flush();
	}

	private static void DisposingMeters()
	{
		Console.WriteLine("-- disposing a meter");
		var meter = new Meter("Test.Disposed");
		Counter<int> counter = meter.CreateCounter<int>("counter");
		Histogram<double> histogram = meter.CreateHistogram<double>("histogram");
		using var listener = Listener("d", "Test.Disposed");
		listener.Start();
		s_log.Clear();

		meter.Dispose();
		Flush();
		Console.WriteLine(counter.Enabled + " " + histogram.Enabled);
		counter.Add(1);
		meter.Dispose();
		Console.WriteLine(s_log.Count);

		// a disposed meter still makes instruments, but nobody hears of them
		Counter<int> late = meter.CreateCounter<int>("late");
		Console.WriteLine(s_log.Count + " " + late.Enabled + " " + ReferenceEquals(late, meter.CreateCounter<int>("late")));
		listener.EnableMeasurementEvents(late, "too late");
		Flush();
		Console.WriteLine(late.Enabled);

		// and a listener that starts later is not told of them
		using var after = Listener("after", "Test.Disposed");
		after.Start();
		Console.WriteLine(s_log.FindAll(line => line.Contains("Test.Disposed")).Count);
		s_log.Clear();
	}

	private static void DisposingListeners()
	{
		Console.WriteLine("-- disposing a listener");
		using var meter = new Meter("Test.Listened");
		Counter<int> first = meter.CreateCounter<int>("first");
		Counter<int> second = meter.CreateCounter<int>("second");
		var listener = Listener("gone", "Test.Listened");
		listener.Start();
		s_log.Clear();

		listener.Dispose();
		Flush();
		Console.WriteLine(first.Enabled + " " + second.Enabled);
		listener.Dispose();
		first.Add(1);
		meter.CreateCounter<int>("third");
		Console.WriteLine(s_log.Count);

		// a disposed listener enables and starts nothing
		listener.EnableMeasurementEvents(first, "again");
		Flush();
		listener.Start();
		Console.WriteLine(first.Enabled + " " + s_log.Count);
	}

	private static void NumberTypes()
	{
		Console.WriteLine("-- the types of numbers");
		using var meter = new Meter("Test.Types");
		using var listener = new MeterListener();
		listener.InstrumentPublished = (instrument, self) =>
		{
			if (instrument.Meter.Name == "Test.Types") self.EnableMeasurementEvents(instrument);
		};
		listener.SetMeasurementEventCallback<byte>((instrument, measurement, tags, state) => s_log.Add("byte " + measurement));
		listener.SetMeasurementEventCallback<short>((instrument, measurement, tags, state) => s_log.Add("short " + measurement));
		listener.SetMeasurementEventCallback<int>((instrument, measurement, tags, state) => s_log.Add("int " + measurement));
		listener.SetMeasurementEventCallback<long>((instrument, measurement, tags, state) => s_log.Add("long " + measurement));
		listener.SetMeasurementEventCallback<float>((instrument, measurement, tags, state) => s_log.Add("float " + measurement));
		listener.SetMeasurementEventCallback<double>((instrument, measurement, tags, state) => s_log.Add("double " + measurement));
		listener.SetMeasurementEventCallback<decimal>((instrument, measurement, tags, state) => s_log.Add("decimal " + measurement));
		listener.Start();

		meter.CreateCounter<byte>("b").Add(200);
		meter.CreateCounter<short>("s").Add(-30000);
		meter.CreateCounter<int>("i").Add(int.MinValue);
		meter.CreateCounter<long>("l").Add(long.MinValue);
		meter.CreateHistogram<float>("f").Record(1.25f);
		meter.CreateHistogram<double>("d").Record(-2.5e100);
		meter.CreateHistogram<decimal>("m").Record(79228162514264337593543950335m);
		meter.CreateGauge<decimal>("g").Record(-0.0000000000000000000000000001m, Tag("small", true));
		Flush();

		try
		{
			listener.SetMeasurementEventCallback<ulong>((instrument, measurement, tags, state) => { });
		}
		catch (InvalidOperationException)
		{
			Console.WriteLine("InvalidOperationException");
		}

		foreach (Action create in new Action[]
		{
			() => meter.CreateHistogram<char>("c"), () => meter.CreateUpDownCounter<ulong>("u"), () => meter.CreateGauge<bool>("o"), () => meter.CreateObservableGauge<sbyte>("y", () => (sbyte)1),
			() => new InstrumentAdvice<DateTime>(),
		})
		{
			try
			{
				create();
				Console.WriteLine("made");
			}
			catch (InvalidOperationException)
			{
				Console.WriteLine("InvalidOperationException");
			}
		}

		var advice = new InstrumentAdvice<double> { HistogramBucketBoundaries = new[] { 0.5, 1, 2.5, 10 } };
		Histogram<double> advised = meter.CreateHistogram("advised", "s", "With advice", null, advice);
		Console.WriteLine(advised.Advice!.HistogramBucketBoundaries!.Count + " " + advised.Advice.HistogramBucketBoundaries[2] + " " + (meter.CreateHistogram<double>("plain").Advice == null) + " " +
			(new InstrumentAdvice<int>().HistogramBucketBoundaries == null));
		try
		{
			_ = new InstrumentAdvice<int> { HistogramBucketBoundaries = new[] { 1, 3, 3 } };
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine(exception.GetType().Name + " " + exception.ParamName);
		}

		try
		{
			_ = new InstrumentAdvice<int> { HistogramBucketBoundaries = null! };
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine(exception.GetType().Name + " " + exception.ParamName);
		}
	}

	// an instrument of the program's own
	private sealed class Stopwatches : Instrument<double>
	{
		public Stopwatches(Meter meter, string name) : base(meter, name, "ms", "Own instrument")
		{
			Publish();
		}

		public void Lap(double milliseconds, string runner) => RecordMeasurement(milliseconds, new KeyValuePair<string, object?>("runner", runner));
	}

	private sealed class Levels : ObservableInstrument<int>
	{
		public Levels(Meter meter) : base(meter, "levels", null, null)
		{
			Publish();
		}

		protected override IEnumerable<Measurement<int>> Observe()
		{
			yield return new Measurement<int>(1, new KeyValuePair<string, object?>("tank", "north"));
			yield return new Measurement<int>(2, new KeyValuePair<string, object?>("tank", "south"));
		}
	}

	private static void OwnInstruments()
	{
		Console.WriteLine("-- instruments of the program's own");
		using var meter = new Meter("Test.Own");
		using var listener = Listener("own", "Test.Own");
		listener.Start();
		s_log.Clear();

		var stopwatches = new Stopwatches(meter, "laps");
		var levels = new Levels(meter);
		Flush();
		Console.WriteLine(Show(stopwatches));
		Console.WriteLine(Show(levels));
		stopwatches.Lap(12.5, "ann");
		listener.RecordObservableInstruments();
		Flush();

		try
		{
			new Stopwatches(null!, "none");
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("ArgumentNullException " + exception.ParamName);
		}

		try
		{
			new Stopwatches(meter, null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("ArgumentNullException " + exception.ParamName);
		}
	}

	private sealed class Factory : IMeterFactory
	{
		public readonly List<Meter> Made = new List<Meter>();

		public Meter Create(MeterOptions options)
		{
			var meter = new Meter(options);
			Made.Add(meter);
			return meter;
		}

		public void Dispose()
		{
			foreach (Meter meter in Made) meter.Dispose();
		}
	}

	private static void Factories()
	{
		Console.WriteLine("-- a factory");
		using var factory = new Factory();
		Meter meter = factory.Create("Test.Factory", "5", new[] { Tag("made", "here") });
		Console.WriteLine(meter.Name + " " + meter.Version + " " + Tags(meter.Tags) + " " + ReferenceEquals(meter.Scope, factory));
		Meter plain = factory.Create("Test.Factory.Plain");
		Console.WriteLine(plain.Name + " " + (plain.Version ?? "null") + " " + Tags(plain.Tags) + " " + factory.Made.Count);

		var options = new MeterOptions("first");
		options.Name = "second";
		Console.WriteLine(options.Name + " " + (options.Version ?? "null") + " " + (options.Tags == null) + " " + (options.Scope == null));
		try
		{
			options.Name = null!;
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("ArgumentNullException " + exception.ParamName);
		}
	}
}
