using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace System.Diagnostics.Metrics
{
	/// <summary>
	/// Something of a <see cref="Meter"/> that reports numbers: a counter, a histogram, a gauge. It reports to
	/// the listeners that enabled it and does nothing while there is none.
	/// </summary>
	public abstract class Instrument
	{
		// Replaced, never changed, so that a measurement reads it without the lock.
		private ListenerSubscription[] _subscriptions = s_noSubscriptions;

		private static readonly ListenerSubscription[] s_noSubscriptions = new ListenerSubscription[0];

		protected Instrument(Meter meter, string name) : this(meter, name, null, null, null)
		{
		}

		protected Instrument(Meter meter, string name, string? unit, string? description) : this(meter, name, unit, description, null)
		{
		}

		protected Instrument(Meter meter, string name, string? unit = default, string? description = default, IEnumerable<KeyValuePair<string, object?>>? tags = default)
		{
			Meter = meter ?? throw new ArgumentNullException("meter");
			Name = name ?? throw new ArgumentNullException("name");
			Description = description;
			Unit = unit;
			Tags = MetricTags.Sorted(tags);
		}

		/// <summary>The lock of everything that publishes instruments and ties listeners to them.</summary>
		internal static object SyncObject { get; } = new object();

		public Meter Meter { get; }

		public string Name { get; }

		public string? Description { get; }

		public string? Unit { get; }

		/// <summary>The tags the instrument was made with, ordered by key.</summary>
		public IEnumerable<KeyValuePair<string, object?>>? Tags { get; }

		/// <summary>Whether a listener takes the measurements. Worth a look before work that is only done to measure.</summary>
		public bool Enabled => _subscriptions.Length != 0;

		/// <summary>Whether the instrument is asked for its numbers (true) or reports them itself.</summary>
		public virtual bool IsObservable => false;

		/// <summary>
		/// Makes the instrument known to the listeners. Every instrument calls this at the end of its
		/// constructor; those of the library do it themselves.
		/// </summary>
		protected void Publish()
		{
			List<MeterListener>? listeners;
			lock (SyncObject)
			{
				if (Meter.Disposed || !Meter.AddInstrument(this)) return;

				listeners = MeterListener.GetAllListeners();
			}

			if (listeners == null) return;

			foreach (MeterListener listener in listeners) listener.InstrumentPublished?.Invoke(this, listener);
		}

		internal ListenerSubscription[] Subscriptions => _subscriptions;

		// With the lock held. Returns the state of the subscription the listener had before, if it had one.
		internal object? EnableMeasurement(ListenerSubscription subscription, out bool oldStateStored)
		{
			ListenerSubscription[] subscriptions = _subscriptions;
			for (int i = 0; i < subscriptions.Length; ++i)
			{
				if (!ReferenceEquals(subscriptions[i].Listener, subscription.Listener)) continue;

				object? oldState = subscriptions[i].State;
				var replaced = (ListenerSubscription[])subscriptions.Clone();
				replaced[i] = subscription;
				_subscriptions = replaced;
				oldStateStored = true;
				return oldState;
			}

			var added = new ListenerSubscription[subscriptions.Length + 1];
			Array.Copy(subscriptions, added, subscriptions.Length);
			added[subscriptions.Length] = subscription;
			_subscriptions = added;
			oldStateStored = false;
			return null;
		}

		// With the lock held. Returns the state the listener enabled the instrument with.
		internal object? DisableMeasurements(MeterListener listener)
		{
			ListenerSubscription[] subscriptions = _subscriptions;
			for (int i = 0; i < subscriptions.Length; ++i)
			{
				if (!ReferenceEquals(subscriptions[i].Listener, listener)) continue;

				object? state = subscriptions[i].State;
				var removed = new ListenerSubscription[subscriptions.Length - 1];
				Array.Copy(subscriptions, 0, removed, 0, i);
				Array.Copy(subscriptions, i + 1, removed, i, subscriptions.Length - i - 1);
				_subscriptions = removed.Length == 0 ? s_noSubscriptions : removed;
				return state;
			}

			return null;
		}

		// The meter is disposed: every listener is told that the measurements of the instrument ended.
		internal void NotifyForUnpublishedInstrument()
		{
			foreach (ListenerSubscription subscription in _subscriptions) subscription.Listener.DisableMeasurementEvents(this);

			_subscriptions = s_noSubscriptions;
		}

		internal object? GetSubscriptionState(MeterListener listener)
		{
			foreach (ListenerSubscription subscription in _subscriptions)
			{
				if (ReferenceEquals(subscription.Listener, listener)) return subscription.State;
			}

			return null;
		}

		// An observable instrument reports its present numbers to one listener.
		internal virtual void Observe(MeterListener listener)
		{
			throw new InvalidOperationException();
		}

		// The types a measurement can have.
		internal static void ValidateTypeParameter<T>()
		{
			Type type = typeof(T);
			if (type != typeof(byte) && type != typeof(short) && type != typeof(int) && type != typeof(long) &&
				type != typeof(double) && type != typeof(float) && type != typeof(decimal))
			{
				throw new InvalidOperationException(type + " is unsupported type for this operation. The only supported types are byte, short, int, long, float, double, and decimal.");
			}
		}
	}

	internal readonly struct ListenerSubscription
	{
		internal ListenerSubscription(MeterListener listener, object? state = null)
		{
			Listener = listener;
			State = state;
		}

		internal MeterListener Listener { get; }

		internal object? State { get; }
	}

	internal static class MetricTags
	{
		internal static readonly KeyValuePair<string, object?>[] Empty = new KeyValuePair<string, object?>[0];

		// The tags of a meter or an instrument: a copy, ordered by key.
		internal static IEnumerable<KeyValuePair<string, object?>>? Sorted(IEnumerable<KeyValuePair<string, object?>>? tags)
		{
			if (tags == null) return null;

			var list = new List<KeyValuePair<string, object?>>(tags);
			list.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));
			return list.AsReadOnly();
		}

		// Whether tags that are ordered already and tags in any order are the same.
		internal static bool Same(IEnumerable<KeyValuePair<string, object?>>? sorted, IEnumerable<KeyValuePair<string, object?>>? tags)
		{
			if (sorted == null) return tags == null;
			if (tags == null) return false;

			var left = new List<KeyValuePair<string, object?>>(sorted);
			var right = new List<KeyValuePair<string, object?>>(tags);
			if (left.Count != right.Count) return false;

			right.Sort((first, second) => string.CompareOrdinal(first.Key, second.Key));
			for (int i = 0; i < left.Count; ++i)
			{
				if (left[i].Key != right[i].Key || !Equals(left[i].Value, right[i].Value)) return false;
			}

			return true;
		}
	}

	/// <summary>What the maker of an instrument suggests to those who collect its numbers.</summary>
	public sealed class InstrumentAdvice<T> where T : struct
	{
		private readonly IReadOnlyList<T>? _histogramBucketBoundaries;

		public InstrumentAdvice()
		{
			Instrument.ValidateTypeParameter<T>();
		}

		/// <summary>The limits of the buckets a histogram is best collected in, in rising order.</summary>
		public IReadOnlyList<T>? HistogramBucketBoundaries
		{
			get => _histogramBucketBoundaries;
			init
			{
				if (value == null) throw new ArgumentNullException("value");

				var copy = new List<T>(value);
				Comparer<T> comparer = Comparer<T>.Default;
				for (int i = 1; i < copy.Count; ++i)
				{
					if (comparer.Compare(copy[i - 1], copy[i]) >= 0) throw new ArgumentException("Histogram bucket boundaries must be in ascending order with distinct values.", "value");
				}

				_histogramBucketBoundaries = copy.AsReadOnly();
			}
		}
	}

	/// <summary>
	/// An instrument whose numbers are of one type: byte, short, int, long, float, double or decimal. The
	/// classes that derive from it report with <see cref="RecordMeasurement(T)"/>.
	/// </summary>
	public abstract class Instrument<T> : Instrument where T : struct
	{
		protected Instrument(Meter meter, string name) : this(meter, name, null, null, null, null)
		{
		}

		protected Instrument(Meter meter, string name, string? unit, string? description) : this(meter, name, unit, description, null, null)
		{
		}

		protected Instrument(Meter meter, string name, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) : this(meter, name, unit, description, tags, null)
		{
		}

		protected Instrument(Meter meter, string name, string? unit = default, string? description = default, IEnumerable<KeyValuePair<string, object?>>? tags = default, InstrumentAdvice<T>? advice = default)
			: base(meter, name, unit, description, tags)
		{
			ValidateTypeParameter<T>();
			Advice = advice;
		}

		public InstrumentAdvice<T>? Advice { get; }

		protected void RecordMeasurement(T measurement) => RecordMeasurement(measurement, default(ReadOnlySpan<KeyValuePair<string, object?>>));

		protected void RecordMeasurement(T measurement, KeyValuePair<string, object?> tag)
		{
			if (!Enabled) return;

			RecordMeasurement(measurement, new ReadOnlySpan<KeyValuePair<string, object?>>(new[] { tag }));
		}

		protected void RecordMeasurement(T measurement, KeyValuePair<string, object?> tag1, KeyValuePair<string, object?> tag2)
		{
			if (!Enabled) return;

			var tags = new InlineArray2<KeyValuePair<string, object?>>();
			tags[0] = tag1;
			tags[1] = tag2;
			RecordMeasurement(measurement, (ReadOnlySpan<KeyValuePair<string, object?>>)tags);
		}

		protected void RecordMeasurement(T measurement, KeyValuePair<string, object?> tag1, KeyValuePair<string, object?> tag2, KeyValuePair<string, object?> tag3)
		{
			if (!Enabled) return;

			var tags = new InlineArray3<KeyValuePair<string, object?>>();
			tags[0] = tag1;
			tags[1] = tag2;
			tags[2] = tag3;
			RecordMeasurement(measurement, (ReadOnlySpan<KeyValuePair<string, object?>>)tags);
		}

		protected void RecordMeasurement(T measurement, in TagList tagList)
		{
			if (!Enabled) return;

			RecordMeasurement(measurement, tagList.Tags);
		}

		protected void RecordMeasurement(T measurement, ReadOnlySpan<KeyValuePair<string, object?>> tags)
		{
			foreach (ListenerSubscription subscription in Subscriptions) subscription.Listener.NotifyMeasurement(this, measurement, tags, subscription.State);
		}
	}

	/// <summary>Counts up: each <see cref="Add(T)"/> reports how much was added.</summary>
	public sealed class Counter<T> : Instrument<T> where T : struct
	{
		internal Counter(Meter meter, string name, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) : base(meter, name, unit, description, tags)
		{
			Publish();
		}

		public void Add(T delta) => RecordMeasurement(delta);

		public void Add(T delta, KeyValuePair<string, object?> tag) => RecordMeasurement(delta, tag);

		public void Add(T delta, KeyValuePair<string, object?> tag1, KeyValuePair<string, object?> tag2) => RecordMeasurement(delta, tag1, tag2);

		public void Add(T delta, KeyValuePair<string, object?> tag1, KeyValuePair<string, object?> tag2, KeyValuePair<string, object?> tag3) => RecordMeasurement(delta, tag1, tag2, tag3);

		public void Add(T delta, params ReadOnlySpan<KeyValuePair<string, object?>> tags) => RecordMeasurement(delta, tags);

		public void Add(T delta, params KeyValuePair<string, object?>[] tags) => RecordMeasurement(delta, new ReadOnlySpan<KeyValuePair<string, object?>>(tags));

		public void Add(T delta, in TagList tagList) => RecordMeasurement(delta, in tagList);
	}

	/// <summary>Counts up and down: each <see cref="Add(T)"/> reports the change.</summary>
	public sealed class UpDownCounter<T> : Instrument<T> where T : struct
	{
		internal UpDownCounter(Meter meter, string name, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) : base(meter, name, unit, description, tags)
		{
			Publish();
		}

		public void Add(T delta) => RecordMeasurement(delta);

		public void Add(T delta, KeyValuePair<string, object?> tag) => RecordMeasurement(delta, tag);

		public void Add(T delta, KeyValuePair<string, object?> tag1, KeyValuePair<string, object?> tag2) => RecordMeasurement(delta, tag1, tag2);

		public void Add(T delta, KeyValuePair<string, object?> tag1, KeyValuePair<string, object?> tag2, KeyValuePair<string, object?> tag3) => RecordMeasurement(delta, tag1, tag2, tag3);

		public void Add(T delta, params ReadOnlySpan<KeyValuePair<string, object?>> tags) => RecordMeasurement(delta, tags);

		public void Add(T delta, params KeyValuePair<string, object?>[] tags) => RecordMeasurement(delta, new ReadOnlySpan<KeyValuePair<string, object?>>(tags));

		public void Add(T delta, in TagList tagList) => RecordMeasurement(delta, in tagList);
	}

	/// <summary>Reports single values whose spread matters, such as how long something took.</summary>
	public sealed class Histogram<T> : Instrument<T> where T : struct
	{
		internal Histogram(Meter meter, string name, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags, InstrumentAdvice<T>? advice)
			: base(meter, name, unit, description, tags, advice)
		{
			Publish();
		}

		public void Record(T value) => RecordMeasurement(value);

		public void Record(T value, KeyValuePair<string, object?> tag) => RecordMeasurement(value, tag);

		public void Record(T value, KeyValuePair<string, object?> tag1, KeyValuePair<string, object?> tag2) => RecordMeasurement(value, tag1, tag2);

		public void Record(T value, KeyValuePair<string, object?> tag1, KeyValuePair<string, object?> tag2, KeyValuePair<string, object?> tag3) => RecordMeasurement(value, tag1, tag2, tag3);

		public void Record(T value, params ReadOnlySpan<KeyValuePair<string, object?>> tags) => RecordMeasurement(value, tags);

		public void Record(T value, params KeyValuePair<string, object?>[] tags) => RecordMeasurement(value, new ReadOnlySpan<KeyValuePair<string, object?>>(tags));

		public void Record(T value, in TagList tagList) => RecordMeasurement(value, in tagList);
	}

	/// <summary>Reports the present value of something each time it changes.</summary>
	public sealed class Gauge<T> : Instrument<T> where T : struct
	{
		internal Gauge(Meter meter, string name, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) : base(meter, name, unit, description, tags)
		{
			Publish();
		}

		public void Record(T value) => RecordMeasurement(value);

		public void Record(T value, KeyValuePair<string, object?> tag) => RecordMeasurement(value, tag);

		public void Record(T value, KeyValuePair<string, object?> tag1, KeyValuePair<string, object?> tag2) => RecordMeasurement(value, tag1, tag2);

		public void Record(T value, KeyValuePair<string, object?> tag1, KeyValuePair<string, object?> tag2, KeyValuePair<string, object?> tag3) => RecordMeasurement(value, tag1, tag2, tag3);

		public void Record(T value, params ReadOnlySpan<KeyValuePair<string, object?>> tags) => RecordMeasurement(value, tags);

		public void Record(T value, params KeyValuePair<string, object?>[] tags) => RecordMeasurement(value, new ReadOnlySpan<KeyValuePair<string, object?>>(tags));

		public void Record(T value, in TagList tagList) => RecordMeasurement(value, in tagList);
	}

	/// <summary>A number with the tags it was measured for.</summary>
	public readonly struct Measurement<T> where T : struct
	{
		private readonly KeyValuePair<string, object?>[]? _tags;

		public Measurement(T value)
		{
			_tags = MetricTags.Empty;
			Value = value;
		}

		public Measurement(T value, IEnumerable<KeyValuePair<string, object?>>? tags)
		{
			_tags = tags == null ? MetricTags.Empty : new List<KeyValuePair<string, object?>>(tags).ToArray();
			Value = value;
		}

		public Measurement(T value, params KeyValuePair<string, object?>[]? tags)
		{
			_tags = tags == null ? MetricTags.Empty : (KeyValuePair<string, object?>[])tags.Clone();
			Value = value;
		}

		public Measurement(T value, params ReadOnlySpan<KeyValuePair<string, object?>> tags)
		{
			_tags = tags.ToArray();
			Value = value;
		}

		public Measurement(T value, in TagList tags)
		{
			_tags = tags.ToArray();
			Value = value;
		}

		public ReadOnlySpan<KeyValuePair<string, object?>> Tags => new ReadOnlySpan<KeyValuePair<string, object?>>(_tags);

		public T Value { get; }
	}

	/// <summary>
	/// An instrument that is asked for its numbers: it reports when a listener calls
	/// <see cref="MeterListener.RecordObservableInstruments"/>.
	/// </summary>
	public abstract class ObservableInstrument<T> : Instrument where T : struct
	{
		protected ObservableInstrument(Meter meter, string name, string? unit, string? description) : this(meter, name, unit, description, null)
		{
		}

		protected ObservableInstrument(Meter meter, string name, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) : base(meter, name, unit, description, tags)
		{
			ValidateTypeParameter<T>();
		}

		public override bool IsObservable => true;

		/// <summary>The present numbers of the instrument.</summary>
		protected abstract IEnumerable<Measurement<T>> Observe();

		internal override void Observe(MeterListener listener)
		{
			object? state = GetSubscriptionState(listener);

			IEnumerable<Measurement<T>> measurements = Observe();
			if (measurements == null) return;

			foreach (Measurement<T> measurement in measurements) listener.NotifyMeasurement(this, measurement.Value, measurement.Tags, state);
		}

		// The callback is one of the three kinds the meter takes: a number, a measurement, or several.
		internal static IEnumerable<Measurement<T>> Observe(object callback)
		{
			if (callback is Func<T> value) return new Measurement<T>[] { new Measurement<T>(value()) };
			if (callback is Func<Measurement<T>> measurement) return new Measurement<T>[] { measurement() };
			return ((Func<IEnumerable<Measurement<T>>>)callback)();
		}
	}

	/// <summary>Reports a total that only grows, read from the program when asked.</summary>
	public sealed class ObservableCounter<T> : ObservableInstrument<T> where T : struct
	{
		private readonly object _callback;

		internal ObservableCounter(Meter meter, string name, object callback, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) : base(meter, name, unit, description, tags)
		{
			_callback = callback ?? throw new ArgumentNullException("callback");
			Publish();
		}

		protected override IEnumerable<Measurement<T>> Observe() => Observe(_callback);
	}

	/// <summary>Reports a total that grows and shrinks, read from the program when asked.</summary>
	public sealed class ObservableUpDownCounter<T> : ObservableInstrument<T> where T : struct
	{
		private readonly object _callback;

		internal ObservableUpDownCounter(Meter meter, string name, object callback, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) : base(meter, name, unit, description, tags)
		{
			_callback = callback ?? throw new ArgumentNullException("callback");
			Publish();
		}

		protected override IEnumerable<Measurement<T>> Observe() => Observe(_callback);
	}

	/// <summary>Reports the present value of something, read from the program when asked.</summary>
	public sealed class ObservableGauge<T> : ObservableInstrument<T> where T : struct
	{
		private readonly object _callback;

		internal ObservableGauge(Meter meter, string name, object callback, string? unit, string? description, IEnumerable<KeyValuePair<string, object?>>? tags) : base(meter, name, unit, description, tags)
		{
			_callback = callback ?? throw new ArgumentNullException("callback");
			Publish();
		}

		protected override IEnumerable<Measurement<T>> Observe() => Observe(_callback);
	}
}
