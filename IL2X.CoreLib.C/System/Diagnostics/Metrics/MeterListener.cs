using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace System.Diagnostics.Metrics
{
	/// <summary>Takes the measurements of the instruments a listener enabled.</summary>
	public delegate void MeasurementCallback<T>(Instrument instrument, T measurement, ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state) where T : struct;

	/// <summary>
	/// Listens to instruments: it is told of every instrument that exists or is made
	/// (<see cref="InstrumentPublished"/>), enables those it wants and gets their measurements through the
	/// callback set for the type of the numbers. It listens from <see cref="Start"/> until it is disposed.
	/// </summary>
	public sealed class MeterListener : IDisposable
	{
		private static readonly List<MeterListener> s_allStartedListeners = new List<MeterListener>();

		private readonly List<Instrument> _enabledMeasurementInstruments = new List<Instrument>();
		private bool _disposed;

		private MeasurementCallback<byte>? _byteMeasurementCallback;
		private MeasurementCallback<short>? _shortMeasurementCallback;
		private MeasurementCallback<int>? _intMeasurementCallback;
		private MeasurementCallback<long>? _longMeasurementCallback;
		private MeasurementCallback<float>? _floatMeasurementCallback;
		private MeasurementCallback<double>? _doubleMeasurementCallback;
		private MeasurementCallback<decimal>? _decimalMeasurementCallback;

		public MeterListener()
		{
		}

		/// <summary>Called for every instrument, once the listener started; the place to enable the ones wanted.</summary>
		public Action<Instrument, MeterListener>? InstrumentPublished { get; set; }

		/// <summary>Called with the state an instrument was enabled with when its measurements end for this listener.</summary>
		public Action<Instrument, object?>? MeasurementsCompleted { get; set; }

		/// <summary>From now on the measurements of the instrument come to this listener, with the state.</summary>
		public void EnableMeasurementEvents(Instrument instrument, object? state = null)
		{
			bool oldStateStored = false;
			bool enabled = false;
			object? oldState = null;

			lock (Instrument.SyncObject)
			{
				if (instrument != null && !_disposed && !instrument.Meter.Disposed)
				{
					if (!_enabledMeasurementInstruments.Contains(instrument)) _enabledMeasurementInstruments.Add(instrument);
					oldState = instrument.EnableMeasurement(new ListenerSubscription(this, state), out oldStateStored);
					enabled = true;
				}
			}

			if (enabled)
			{
				// enabled again: what the instrument was enabled with before is over
				if (oldStateStored) MeasurementsCompleted?.Invoke(instrument!, oldState);
			}
			else
			{
				// the meter or the listener is disposed: nothing was enabled, and the caller is told so
				MeasurementsCompleted?.Invoke(instrument!, state);
			}
		}

		/// <summary>Stops the measurements of the instrument for this listener and returns the state it was enabled with.</summary>
		public object? DisableMeasurementEvents(Instrument instrument)
		{
			object? state;
			lock (Instrument.SyncObject)
			{
				if (instrument == null || !_enabledMeasurementInstruments.Remove(instrument)) return null;

				state = instrument.DisableMeasurements(this);
			}

			MeasurementsCompleted?.Invoke(instrument, state);
			return state;
		}

		/// <summary>Sets what takes the measurements of one type of number; null takes none.</summary>
		public void SetMeasurementEventCallback<T>(MeasurementCallback<T>? measurementCallback) where T : struct
		{
			object? callback = measurementCallback;
			if (typeof(T) == typeof(byte)) _byteMeasurementCallback = (MeasurementCallback<byte>?)callback;
			else if (typeof(T) == typeof(short)) _shortMeasurementCallback = (MeasurementCallback<short>?)callback;
			else if (typeof(T) == typeof(int)) _intMeasurementCallback = (MeasurementCallback<int>?)callback;
			else if (typeof(T) == typeof(long)) _longMeasurementCallback = (MeasurementCallback<long>?)callback;
			else if (typeof(T) == typeof(float)) _floatMeasurementCallback = (MeasurementCallback<float>?)callback;
			else if (typeof(T) == typeof(double)) _doubleMeasurementCallback = (MeasurementCallback<double>?)callback;
			else if (typeof(T) == typeof(decimal)) _decimalMeasurementCallback = (MeasurementCallback<decimal>?)callback;
			else throw new InvalidOperationException(typeof(T) + " is unsupported type for this operation. The only supported types are byte, short, int, long, float, double, and decimal.");
		}

		/// <summary>Starts listening: the listener is told of every instrument there is, and of those made later.</summary>
		public void Start()
		{
			List<Instrument>? publishedInstruments;
			lock (Instrument.SyncObject)
			{
				if (_disposed) return;

				// starting again does nothing
				if (s_allStartedListeners.Contains(this)) return;

				s_allStartedListeners.Add(this);
				publishedInstruments = Meter.GetPublishedInstruments();
			}

			if (publishedInstruments == null) return;

			foreach (Instrument instrument in publishedInstruments) InstrumentPublished?.Invoke(instrument, this);
		}

		/// <summary>
		/// Asks the observable instruments this listener enabled for their present numbers. What their
		/// callbacks throw is collected and thrown together at the end.
		/// </summary>
		public void RecordObservableInstruments()
		{
			Instrument[] instruments;
			lock (Instrument.SyncObject)
			{
				instruments = _enabledMeasurementInstruments.ToArray();
			}

			List<Exception>? exceptions = null;
			foreach (Instrument instrument in instruments)
			{
				if (!instrument.IsObservable) continue;

				try
				{
					instrument.Observe(this);
				}
				catch (Exception exception)
				{
					(exceptions ??= new List<Exception>()).Add(exception);
				}
			}

			if (exceptions != null) throw new AggregateException(exceptions);
		}

		/// <summary>Stops listening; <see cref="MeasurementsCompleted"/> is called for every instrument that was enabled.</summary>
		public void Dispose()
		{
			Instrument[]? instruments = null;
			object?[]? states = null;
			Action<Instrument, object?>? measurementsCompleted = MeasurementsCompleted;

			lock (Instrument.SyncObject)
			{
				if (_disposed) return;

				_disposed = true;
				s_allStartedListeners.Remove(this);

				if (_enabledMeasurementInstruments.Count != 0)
				{
					instruments = _enabledMeasurementInstruments.ToArray();
					states = new object?[instruments.Length];
					for (int i = 0; i < instruments.Length; ++i) states[i] = instruments[i].DisableMeasurements(this);
					_enabledMeasurementInstruments.Clear();
				}
			}

			if (instruments == null || measurementsCompleted == null) return;

			for (int i = 0; i < instruments.Length; ++i) measurementsCompleted(instruments[i], states![i]);
		}

		// With the lock held. The listeners that started, or null when there is none.
		internal static List<MeterListener>? GetAllListeners() => s_allStartedListeners.Count == 0 ? null : new List<MeterListener>(s_allStartedListeners);

		internal void NotifyMeasurement<T>(Instrument instrument, T measurement, ReadOnlySpan<KeyValuePair<string, object?>> tags, object? state) where T : struct
		{
			if (typeof(T) == typeof(byte)) _byteMeasurementCallback?.Invoke(instrument, Unsafe.As<T, byte>(ref measurement), tags, state);
			else if (typeof(T) == typeof(short)) _shortMeasurementCallback?.Invoke(instrument, Unsafe.As<T, short>(ref measurement), tags, state);
			else if (typeof(T) == typeof(int)) _intMeasurementCallback?.Invoke(instrument, Unsafe.As<T, int>(ref measurement), tags, state);
			else if (typeof(T) == typeof(long)) _longMeasurementCallback?.Invoke(instrument, Unsafe.As<T, long>(ref measurement), tags, state);
			else if (typeof(T) == typeof(float)) _floatMeasurementCallback?.Invoke(instrument, Unsafe.As<T, float>(ref measurement), tags, state);
			else if (typeof(T) == typeof(double)) _doubleMeasurementCallback?.Invoke(instrument, Unsafe.As<T, double>(ref measurement), tags, state);
			else if (typeof(T) == typeof(decimal)) _decimalMeasurementCallback?.Invoke(instrument, Unsafe.As<T, decimal>(ref measurement), tags, state);
		}
	}
}
