using System.Collections.Generic;

namespace System.Diagnostics.Metrics
{
	/// <summary>What a <see cref="Meter"/> is made of when more than a name is given.</summary>
	public class MeterOptions
	{
		private string _name;

		public MeterOptions(string name)
		{
			_name = name ?? throw new ArgumentNullException("name");
		}

		public string Name
		{
			get => _name;
			set => _name = value ?? throw new ArgumentNullException("value");
		}

		public string? Version { get; set; }

		public IEnumerable<KeyValuePair<string, object?>>? Tags { get; set; }

		public object? Scope { get; set; }

		public string? TelemetrySchemaUrl { get; set; }
	}

	/// <summary>Makes meters for the parts of a program; a program or a library brings its own.</summary>
	public interface IMeterFactory : IDisposable
	{
		Meter Create(MeterOptions options);
	}

	public static class MeterFactoryExtensions
	{
		public static Meter Create(this IMeterFactory meterFactory, string name, string? version = null, IEnumerable<KeyValuePair<string, object?>>? tags = null)
		{
			if (meterFactory == null) throw new ArgumentNullException("meterFactory");

			return meterFactory.Create(new MeterOptions(name) { Version = version, Tags = tags, Scope = meterFactory });
		}
	}

	/// <summary>
	/// The instruments of one part of a program, by name. An instrument reports to the listeners
	/// (<see cref="MeterListener"/>) that enabled it; while there is none, reporting costs a check.
	/// </summary>
	public class Meter : IDisposable
	{
		private static readonly List<Meter> s_allMeters = new List<Meter>();

		private List<Instrument> _instruments = new List<Instrument>();

		// The instruments that report themselves, to hand out the same one when it is asked for again.
		private readonly List<Instrument> _nonObservableInstruments = new List<Instrument>();

		public Meter(string name) : this(name, null, null, null, null)
		{
		}

		public Meter(string name, string? version) : this(name, version, null, null, null)
		{
		}

		public Meter(string name, string? version, IEnumerable<KeyValuePair<string, object?>>? tags, object? scope = null) : this(name, version, tags, scope, null)
		{
		}

		public Meter(MeterOptions options) : this((options ?? throw new ArgumentNullException("options")).Name, options.Version, options.Tags, options.Scope, options.TelemetrySchemaUrl)
		{
		}

		private Meter(string name, string? version, IEnumerable<KeyValuePair<string, object?>>? tags, object? scope, string? telemetrySchemaUrl)
		{
			Name = name ?? throw new ArgumentNullException("name");
			Version = version;
			Tags = MetricTags.Sorted(tags);
			Scope = scope;
			TelemetrySchemaUrl = telemetrySchemaUrl;

			lock (Instrument.SyncObject)
			{
				s_allMeters.Add(this);
			}
		}

		public string Name { get; }

		public string? Version { get; }

		/// <summary>The tags the meter was made with, ordered by key.</summary>
		public IEnumerable<KeyValuePair<string, object?>>? Tags { get; }

		public object? Scope { get; }

		public string? TelemetrySchemaUrl { get; }

		internal bool Disposed { get; private set; }

		public Counter<T> CreateCounter<T>(string name, string? unit = null, string? description = null) where T : struct => CreateCounter<T>(name, unit, description, null);

		public Counter<T> CreateCounter<T>(string name, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			GetCachedInstrument<Counter<T>>(name, unit, description, tags) ?? Cache(new Counter<T>(this, name, unit, description, tags));

		public UpDownCounter<T> CreateUpDownCounter<T>(string name, string? unit = null, string? description = null) where T : struct => CreateUpDownCounter<T>(name, unit, description, null);

		public UpDownCounter<T> CreateUpDownCounter<T>(string name, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			GetCachedInstrument<UpDownCounter<T>>(name, unit, description, tags) ?? Cache(new UpDownCounter<T>(this, name, unit, description, tags));

		public Histogram<T> CreateHistogram<T>(string name) where T : struct => CreateHistogram<T>(name, null, null, null, null);

		public Histogram<T> CreateHistogram<T>(string name, string? unit, string? description) where T : struct => CreateHistogram<T>(name, unit, description, null, null);

		public Histogram<T> CreateHistogram<T>(string name, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			CreateHistogram<T>(name, unit, description, tags, null);

		public Histogram<T> CreateHistogram<T>(string name, string? unit = default, string? description = default, IEnumerable<KeyValuePair<string, object?>>? tags = default, InstrumentAdvice<T>? advice = default) where T : struct =>
			GetCachedInstrument<Histogram<T>>(name, unit, description, tags) ?? Cache(new Histogram<T>(this, name, unit, description, tags, advice));

		public Gauge<T> CreateGauge<T>(string name, string? unit = null, string? description = null) where T : struct => CreateGauge<T>(name, unit, description, null);

		public Gauge<T> CreateGauge<T>(string name, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			GetCachedInstrument<Gauge<T>>(name, unit, description, tags) ?? Cache(new Gauge<T>(this, name, unit, description, tags));

		public ObservableCounter<T> CreateObservableCounter<T>(string name, Func<T> observeValue, string? unit = null, string? description = null) where T : struct =>
			new ObservableCounter<T>(this, name, observeValue, unit, description, null);

		public ObservableCounter<T> CreateObservableCounter<T>(string name, Func<T> observeValue, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			new ObservableCounter<T>(this, name, observeValue, unit, description, tags);

		public ObservableCounter<T> CreateObservableCounter<T>(string name, Func<Measurement<T>> observeValue, string? unit = null, string? description = null) where T : struct =>
			new ObservableCounter<T>(this, name, observeValue, unit, description, null);

		public ObservableCounter<T> CreateObservableCounter<T>(string name, Func<Measurement<T>> observeValue, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			new ObservableCounter<T>(this, name, observeValue, unit, description, tags);

		public ObservableCounter<T> CreateObservableCounter<T>(string name, Func<IEnumerable<Measurement<T>>> observeValues, string? unit = null, string? description = null) where T : struct =>
			new ObservableCounter<T>(this, name, observeValues, unit, description, null);

		public ObservableCounter<T> CreateObservableCounter<T>(string name, Func<IEnumerable<Measurement<T>>> observeValues, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			new ObservableCounter<T>(this, name, observeValues, unit, description, tags);

		public ObservableUpDownCounter<T> CreateObservableUpDownCounter<T>(string name, Func<T> observeValue, string? unit = null, string? description = null) where T : struct =>
			new ObservableUpDownCounter<T>(this, name, observeValue, unit, description, null);

		public ObservableUpDownCounter<T> CreateObservableUpDownCounter<T>(string name, Func<T> observeValue, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			new ObservableUpDownCounter<T>(this, name, observeValue, unit, description, tags);

		public ObservableUpDownCounter<T> CreateObservableUpDownCounter<T>(string name, Func<Measurement<T>> observeValue, string? unit = null, string? description = null) where T : struct =>
			new ObservableUpDownCounter<T>(this, name, observeValue, unit, description, null);

		public ObservableUpDownCounter<T> CreateObservableUpDownCounter<T>(string name, Func<Measurement<T>> observeValue, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			new ObservableUpDownCounter<T>(this, name, observeValue, unit, description, tags);

		public ObservableUpDownCounter<T> CreateObservableUpDownCounter<T>(string name, Func<IEnumerable<Measurement<T>>> observeValues, string? unit = null, string? description = null) where T : struct =>
			new ObservableUpDownCounter<T>(this, name, observeValues, unit, description, null);

		public ObservableUpDownCounter<T> CreateObservableUpDownCounter<T>(string name, Func<IEnumerable<Measurement<T>>> observeValues, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			new ObservableUpDownCounter<T>(this, name, observeValues, unit, description, tags);

		public ObservableGauge<T> CreateObservableGauge<T>(string name, Func<T> observeValue, string? unit = null, string? description = null) where T : struct =>
			new ObservableGauge<T>(this, name, observeValue, unit, description, null);

		public ObservableGauge<T> CreateObservableGauge<T>(string name, Func<T> observeValue, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			new ObservableGauge<T>(this, name, observeValue, unit, description, tags);

		public ObservableGauge<T> CreateObservableGauge<T>(string name, Func<Measurement<T>> observeValue, string? unit = null, string? description = null) where T : struct =>
			new ObservableGauge<T>(this, name, observeValue, unit, description, null);

		public ObservableGauge<T> CreateObservableGauge<T>(string name, Func<Measurement<T>> observeValue, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			new ObservableGauge<T>(this, name, observeValue, unit, description, tags);

		public ObservableGauge<T> CreateObservableGauge<T>(string name, Func<IEnumerable<Measurement<T>>> observeValues, string? unit = null, string? description = null) where T : struct =>
			new ObservableGauge<T>(this, name, observeValues, unit, description, null);

		public ObservableGauge<T> CreateObservableGauge<T>(string name, Func<IEnumerable<Measurement<T>>> observeValues, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where T : struct =>
			new ObservableGauge<T>(this, name, observeValues, unit, description, tags);

		/// <summary>Ends the meter: the listeners are told that the measurements of its instruments are over.</summary>
		public void Dispose() => Dispose(true);

		protected virtual void Dispose(bool disposing)
		{
			if (!disposing) return;

			List<Instrument> instruments;
			lock (Instrument.SyncObject)
			{
				if (Disposed) return;

				Disposed = true;
				s_allMeters.Remove(this);
				instruments = _instruments;
				_instruments = new List<Instrument>();
				_nonObservableInstruments.Clear();
			}

			foreach (Instrument instrument in instruments) instrument.NotifyForUnpublishedInstrument();
		}

		// With the lock held.
		internal bool AddInstrument(Instrument instrument)
		{
			if (_instruments.Contains(instrument)) return false;

			_instruments.Add(instrument);
			return true;
		}

		// With the lock held. The instruments of all meters, or null when there is none.
		internal static List<Instrument>? GetPublishedInstruments()
		{
			List<Instrument>? instruments = null;
			foreach (Meter meter in s_allMeters)
			{
				foreach (Instrument instrument in meter._instruments) (instruments ??= new List<Instrument>()).Add(instrument);
			}

			return instruments;
		}

		// An instrument that reports itself is made once: asking again with the same name, unit, description
		// and tags gives the same one.
		private TInstrument? GetCachedInstrument<TInstrument>(string name, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) where TInstrument : Instrument
		{
			lock (Instrument.SyncObject)
			{
				foreach (Instrument instrument in _nonObservableInstruments)
				{
					if (instrument is TInstrument found && instrument.Name == name && instrument.Unit == unit &&
						instrument.Description == description && MetricTags.Same(instrument.Tags, tags))
					{
						return found;
					}
				}
			}

			return null;
		}

		private TInstrument Cache<TInstrument>(TInstrument instrument) where TInstrument : Instrument
		{
			lock (Instrument.SyncObject)
			{
				_nonObservableInstruments.Add(instrument);
			}

			return instrument;
		}
	}
}
