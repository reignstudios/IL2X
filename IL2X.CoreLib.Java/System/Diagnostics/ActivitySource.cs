using System.Collections;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace System.Diagnostics
{
	/// <summary>What an activity is to the work around it.</summary>
	public enum ActivityKind
	{
		Internal = 0,
		Server = 1,
		Client = 2,
		Producer = 3,
		Consumer = 4
	}

	/// <summary>How much of an activity a listener wants.</summary>
	public enum ActivitySamplingResult
	{
		/// <summary>No activity is made.</summary>
		None,

		/// <summary>An activity that only carries the ids on.</summary>
		PropagationData,

		/// <summary>An activity with all its data.</summary>
		AllData,

		/// <summary>An activity with all its data that is marked as recorded.</summary>
		AllDataAndRecorded
	}

	/// <summary>The ids, flags and trace state of an activity: what a child, also one in another process, needs of its parent.</summary>
	public readonly struct ActivityContext : IEquatable<ActivityContext>
	{
		public ActivityContext(ActivityTraceId traceId, ActivitySpanId spanId, ActivityTraceFlags traceFlags, string? traceState = null, bool isRemote = false)
		{
			TraceId = traceId;
			SpanId = spanId;
			TraceFlags = traceFlags;
			TraceState = traceState;
			IsRemote = isRemote;
		}

		public ActivityTraceId TraceId { get; }

		public ActivitySpanId SpanId { get; }

		public ActivityTraceFlags TraceFlags { get; }

		public string? TraceState { get; }

		public bool IsRemote { get; }

		/// <summary>
		/// Reads a W3C "traceparent" value: "(version)-(trace id)-(span id)-(flags)" in lower case hexadecimal
		/// digits. As in .NET the characters between the parts are not looked at.
		/// </summary>
		public static bool TryParse(string? traceParent, string? traceState, bool isRemote, out ActivityContext context)
		{
			context = default;
			if (traceParent == null || traceParent.Length != 55) return false;

			// a version: two digits of which the second is not f
			if (!IsDigit(traceParent[0]) || !IsDigit(traceParent[1]) || traceParent[1] == 'f') return false;
			if (!IsId(traceParent, 3, 32) || !IsId(traceParent, 36, 16) || !IsDigit(traceParent[53]) || !IsDigit(traceParent[54])) return false;

			int flags = (Value(traceParent[53]) << 4) | Value(traceParent[54]);
			context = new ActivityContext(new ActivityTraceId(traceParent.Substring(3, 32)), new ActivitySpanId(traceParent.Substring(36, 16)), (ActivityTraceFlags)flags, traceState, isRemote);
			return true;
		}

		public static bool TryParse(string? traceParent, string? traceState, out ActivityContext context) => TryParse(traceParent, traceState, false, out context);

		public static ActivityContext Parse(string traceParent, string? traceState)
		{
			if (traceParent == null) throw new ArgumentNullException("traceParent");
			if (!TryParse(traceParent, traceState, false, out ActivityContext context)) throw new ArgumentException("Invalid trace parent.");
			return context;
		}

		// lower case digits that are not all zero
		private static bool IsId(string text, int start, int length)
		{
			bool isNonZero = false;
			for (int i = start; i < start + length; ++i)
			{
				if (!IsDigit(text[i])) return false;
				if (text[i] != '0') isNonZero = true;
			}

			return isNonZero;
		}

		private static bool IsDigit(char value) => (value >= '0' && value <= '9') || (value >= 'a' && value <= 'f');

		private static int Value(char digit) => digit <= '9' ? digit - '0' : digit - 'a' + 10;

		public bool Equals(ActivityContext value) =>
			SpanId.Equals(value.SpanId) && TraceId.Equals(value.TraceId) && TraceFlags == value.TraceFlags && TraceState == value.TraceState && IsRemote == value.IsRemote;

		public override bool Equals(object? obj) => obj is ActivityContext context && Equals(context);

		public static bool operator ==(ActivityContext left, ActivityContext right) => left.Equals(right);

		public static bool operator !=(ActivityContext left, ActivityContext right) => !left.Equals(right);

		public override int GetHashCode() => HashCode.Combine(TraceId, SpanId, TraceFlags, TraceState, IsRemote);
	}

	/// <summary>
	/// Tags by key, in the order they were added. Setting a key to null through the indexer removes it, and
	/// reading a key that is not there gives null.
	/// </summary>
	public class ActivityTagsCollection : IDictionary<string, object?>
	{
		private readonly List<KeyValuePair<string, object?>> _list = new List<KeyValuePair<string, object?>>();

		public ActivityTagsCollection()
		{
		}

		/// <summary>The tags of a list; a key that comes again replaces the earlier one, and one with a null value is left out.</summary>
		public ActivityTagsCollection(IEnumerable<KeyValuePair<string, object?>> list)
		{
			if (list == null) throw new ArgumentNullException("list");

			foreach (KeyValuePair<string, object?> pair in list)
			{
				if (pair.Key != null) this[pair.Key] = pair.Value;
			}
		}

		public object? this[string key]
		{
			get
			{
				int index = FindIndex(key);
				return index < 0 ? null : _list[index].Value;
			}

			set
			{
				if (key == null) throw new ArgumentNullException("key");

				int index = FindIndex(key);
				if (value == null)
				{
					if (index >= 0) _list.RemoveAt(index);
					return;
				}

				if (index >= 0) _list[index] = new KeyValuePair<string, object?>(key, value);
				else _list.Add(new KeyValuePair<string, object?>(key, value));
			}
		}

		public ICollection<string> Keys
		{
			get
			{
				var keys = new List<string>(_list.Count);
				foreach (KeyValuePair<string, object?> pair in _list) keys.Add(pair.Key);
				return keys;
			}
		}

		public ICollection<object?> Values
		{
			get
			{
				var values = new List<object?>(_list.Count);
				foreach (KeyValuePair<string, object?> pair in _list) values.Add(pair.Value);
				return values;
			}
		}

		public bool IsReadOnly => false;

		public int Count => _list.Count;

		public void Add(string key, object? value)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (FindIndex(key) >= 0) throw new InvalidOperationException("The collection already contains item with same key '" + key + "''");

			_list.Add(new KeyValuePair<string, object?>(key, value));
		}

		public void Add(KeyValuePair<string, object?> item) => Add(item.Key, item.Value);

		public void Clear() => _list.Clear();

		public bool Contains(KeyValuePair<string, object?> item) => _list.Contains(item);

		public bool ContainsKey(string key) => FindIndex(key) >= 0;

		public void CopyTo(KeyValuePair<string, object?>[] array, int arrayIndex) => _list.CopyTo(array, arrayIndex);

		public bool Remove(string key)
		{
			if (key == null) throw new ArgumentNullException("key");

			int index = FindIndex(key);
			if (index < 0) return false;

			_list.RemoveAt(index);
			return true;
		}

		public bool Remove(KeyValuePair<string, object?> item) => _list.Remove(item);

		public bool TryGetValue(string key, out object? value)
		{
			int index = FindIndex(key);
			if (index >= 0)
			{
				value = _list[index].Value;
				return true;
			}

			value = null;
			return false;
		}

		public Enumerator GetEnumerator() => new Enumerator(_list);

		IEnumerator<KeyValuePair<string, object?>> IEnumerable<KeyValuePair<string, object?>>.GetEnumerator() => new Enumerator(_list);

		IEnumerator IEnumerable.GetEnumerator() => new Enumerator(_list);

		private int FindIndex(string key)
		{
			for (int i = 0; i < _list.Count; ++i)
			{
				if (_list[i].Key == key) return i;
			}

			return -1;
		}

		public struct Enumerator : IEnumerator<KeyValuePair<string, object?>>, IEnumerator
		{
			private List<KeyValuePair<string, object?>>.Enumerator _enumerator;

			internal Enumerator(List<KeyValuePair<string, object?>> list)
			{
				_enumerator = list.GetEnumerator();
			}

			public KeyValuePair<string, object?> Current => _enumerator.Current;

			object IEnumerator.Current => ((IEnumerator)_enumerator).Current!;

			public void Dispose() => _enumerator.Dispose();

			public bool MoveNext() => _enumerator.MoveNext();

			void IEnumerator.Reset() => ((IEnumerator)_enumerator).Reset();
		}
	}

	/// <summary>Something that happened at a point in time while an activity ran. It keeps a copy of the tags it is made with.</summary>
	public readonly struct ActivityEvent
	{
		private static readonly KeyValuePair<string, object?>[] s_emptyTags = new KeyValuePair<string, object?>[0];

		private readonly KeyValuePair<string, object?>[]? _tags;

		public ActivityEvent(string name) : this(name, DateTimeOffset.UtcNow, null)
		{
		}

		/// <summary>An event at a time; the default time is now.</summary>
		public ActivityEvent(string name, DateTimeOffset timestamp = default, ActivityTagsCollection? tags = null)
		{
			Name = name ?? string.Empty;
			Timestamp = timestamp != default ? timestamp : DateTimeOffset.UtcNow;
			_tags = CopyTags(tags);
		}

		// The tags of an event or a link: a copy, or null when there is none.
		internal static KeyValuePair<string, object?>[]? CopyTags(ActivityTagsCollection? tags)
		{
			if (tags == null || tags.Count == 0) return null;

			var copy = new KeyValuePair<string, object?>[tags.Count];
			tags.CopyTo(copy, 0);
			return copy;
		}

		public string Name { get; }

		public DateTimeOffset Timestamp { get; }

		public IEnumerable<KeyValuePair<string, object?>> Tags => _tags ?? s_emptyTags;
	}

	/// <summary>
	/// A tie from an activity to one that is not its parent. It keeps a copy of the tags it is made with, so
	/// as in .NET two links are only equal when one is a copy of the other, or when both have no tags.
	/// </summary>
	public readonly struct ActivityLink : IEquatable<ActivityLink>
	{
		public ActivityLink(ActivityContext context, ActivityTagsCollection? tags = null)
		{
			Context = context;
			Tags = ActivityEvent.CopyTags(tags);
		}

		public ActivityContext Context { get; }

		public IEnumerable<KeyValuePair<string, object?>>? Tags { get; }

		public override bool Equals(object? obj) => obj is ActivityLink link && Equals(link);

		public bool Equals(ActivityLink value) => Context == value.Context && ReferenceEquals(Tags, value.Tags);

		public static bool operator ==(ActivityLink left, ActivityLink right) => left.Equals(right);

		public static bool operator !=(ActivityLink left, ActivityLink right) => !left.Equals(right);

		public override int GetHashCode() => HashCode.Combine(Context, Tags);
	}

	/// <summary>
	/// What a listener is asked about before an activity is made: who wants to make it, its name and kind,
	/// its parent (a context, or an id as text), and the tags and links it would start with.
	/// </summary>
	public readonly struct ActivityCreationOptions<T>
	{
		// What a listener may change of the options it is given by reference. The struct is readonly to the
		// program, so .NET writes these through the address of its fields; here they are in an object.
		private sealed class Changes
		{
			internal ActivityTagsCollection? SamplerTags;
			internal ActivityContext Context;
			internal string? TraceState;
		}

		private readonly Changes? _changes;

		internal ActivityCreationOptions(ActivitySource source, string name, T parent, ActivityKind kind, IEnumerable<KeyValuePair<string, object?>>? tags, IEnumerable<ActivityLink>? links)
		{
			Source = source;
			Name = name;
			Kind = kind;
			Parent = parent;
			Tags = tags;
			Links = links;
			var changes = new Changes();
			_changes = changes;
			IsW3C = true;

			if (parent is ActivityContext context && context != default)
			{
				changes.Context = context;
				changes.TraceState = context.TraceState;
			}
			else if (parent is string id)
			{
				// an id that is not a W3C one: the older format, of which only the text is kept
				IsW3C = ActivityContext.TryParse(id, null, out changes.Context);
			}
		}

		public ActivitySource Source { get; }

		public string Name { get; }

		public ActivityKind Kind { get; }

		public T Parent { get; }

		public IEnumerable<KeyValuePair<string, object?>>? Tags { get; }

		public IEnumerable<ActivityLink>? Links { get; }

		/// <summary>Tags a listener adds here are put on the activity when it is made.</summary>
		public ActivityTagsCollection SamplingTags
		{
			get
			{
				Changes? changes = _changes;
				if (changes == null) return new ActivityTagsCollection();
				return changes.SamplerTags ??= new ActivityTagsCollection();
			}
		}

		/// <summary>The trace the activity will belong to; made up now when the activity has no parent, so that a listener can decide by it.</summary>
		public ActivityTraceId TraceId
		{
			get
			{
				Changes? changes = _changes;
				if (changes == null) return default;
				if (Parent is ActivityContext && IsW3C && changes.Context == default)
				{
					changes.Context = new ActivityContext(ActivityTraceId.CreateRandom(), default, ActivityTraceFlags.None);
				}

				return changes.Context.TraceId;
			}
		}

		/// <summary>The trace state the activity starts with; a listener may replace it.</summary>
		public string? TraceState
		{
			get => _changes?.TraceState;
			init
			{
				// the copy this is written for is options of its own
				Changes? before = _changes;
				var changes = new Changes { TraceState = value };
				if (before != null)
				{
					changes.SamplerTags = before.SamplerTags;
					changes.Context = before.Context;
				}
				_changes = changes;
			}
		}

		internal bool IsW3C { get; }

		internal ActivityContext GetContext() => _changes == null ? default : _changes.Context;

		internal ActivityTagsCollection? GetSamplingTags() => _changes?.SamplerTags;

		internal void SetTraceState(string? traceState)
		{
			if (_changes != null) _changes.TraceState = traceState;
		}
	}

	/// <summary>Asks a listener how much of an activity it wants, before the activity is made.</summary>
	public delegate ActivitySamplingResult SampleActivity<T>(ref ActivityCreationOptions<T> options);

	/// <summary>Lets a listener add tags to the event an exception becomes (<see cref="Activity.AddException"/>).</summary>
	public delegate void ExceptionRecorder(Activity activity, Exception exception, ref TagList tags);

	/// <summary>
	/// Listens to the activities of the sources it chooses: it decides whether an activity is made at all and
	/// how much of it, and is told when one starts and stops. It listens from
	/// <see cref="ActivitySource.AddActivityListener"/> until it is disposed.
	/// </summary>
	public sealed class ActivityListener : IDisposable
	{
		public ActivityListener()
		{
		}

		public Action<Activity>? ActivityStarted { get; set; }

		public Action<Activity>? ActivityStopped { get; set; }

		public ExceptionRecorder? ExceptionRecorder { get; set; }

		/// <summary>Chooses the sources; without it the listener hears nothing.</summary>
		public Func<ActivitySource, bool>? ShouldListenTo { get; set; }

		/// <summary>Asked when the parent of the new activity is given as an id.</summary>
		public SampleActivity<string>? SampleUsingParentId { get; set; }

		/// <summary>Asked when the parent of the new activity is a context, the current activity or none.</summary>
		public SampleActivity<ActivityContext>? Sample { get; set; }

		public void Dispose() => ActivitySource.DetachListener(this);
	}

	/// <summary>What <see cref="ActivitySource"/> is made of when more than a name is given.</summary>
	public class ActivitySourceOptions
	{
		private string _name;

		public ActivitySourceOptions(string name)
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

		public string? TelemetrySchemaUrl { get; set; }
	}

	/// <summary>
	/// Makes the activities of one part of a program, by name. An activity is only made when a listener
	/// wants it: without one <see cref="StartActivity(string, ActivityKind)"/> returns null and costs a
	/// check.
	///
	/// Deviation from .NET: the id format a caller asks for is not looked at; ids are always W3C ones (see
	/// <see cref="Activity"/>).
	/// </summary>
	public sealed class ActivitySource : IDisposable
	{
		private static readonly object s_lock = new object();
		private static ActivitySource[] s_activeSources = new ActivitySource[0];
		private static ActivityListener[] s_allListeners = new ActivityListener[0];

		/// <summary>
		/// The source of the activities a program makes itself with new Activity, as in .NET one with an empty
		/// name. It exists from the first use of this class on, which is before a listener can be added.
		/// </summary>
		internal static readonly ActivitySource Default = new ActivitySource(string.Empty);

		static ActivitySource()
		{
			Activity.s_notifier = new Notifier();
		}

		// what Activity tells of its start and stop, see Activity.s_notifier
		private sealed class Notifier : ActivityNotifier
		{
			internal override void Started(Activity activity) => (activity._source ?? Default).NotifyActivityStart(activity);

			internal override void Stopped(Activity activity) => (activity._source ?? Default).NotifyActivityStop(activity);

			internal override void ExceptionAdded(Activity activity, Exception exception, ref TagList tags) =>
				(activity._source ?? Default).NotifyActivityAddException(activity, exception, ref tags);
		}

		// Replaced, never changed, so that it is read without the lock. Null once the source is disposed.
		private ActivityListener[]? _listeners = new ActivityListener[0];

		public ActivitySource(string name) : this(name, "", null, null)
		{
		}

		public ActivitySource(string name, string? version = "") : this(name, version, null, null)
		{
		}

		public ActivitySource(string name, string? version = "", IEnumerable<KeyValuePair<string, object?>>? tags = default) : this(name, version, tags, null)
		{
		}

		public ActivitySource(ActivitySourceOptions options) : this((options ?? throw new ArgumentNullException("options")).Name, options.Version, options.Tags, options.TelemetrySchemaUrl)
		{
		}

		private ActivitySource(string name, string? version, IEnumerable<KeyValuePair<string, object?>>? tags, string? telemetrySchemaUrl)
		{
			Name = name ?? throw new ArgumentNullException("name");
			Version = version;
			TelemetrySchemaUrl = telemetrySchemaUrl;

			if (tags != null)
			{
				var list = new List<KeyValuePair<string, object?>>(tags);
				list.Sort((left, right) => string.CompareOrdinal(left.Key, right.Key));
				Tags = list.AsReadOnly();
			}

			ActivityListener[] listeners;
			lock (s_lock)
			{
				s_activeSources = Append(s_activeSources, this);
				listeners = s_allListeners;
			}

			foreach (ActivityListener listener in listeners)
			{
				Func<ActivitySource, bool>? shouldListenTo = listener.ShouldListenTo;
				if (shouldListenTo != null && shouldListenTo(this)) AddListener(listener);
			}
		}

		public string Name { get; }

		public string? Version { get; }

		/// <summary>The tags the source was made with, ordered by key.</summary>
		public IEnumerable<KeyValuePair<string, object?>>? Tags { get; }

		public string? TelemetrySchemaUrl { get; }

		/// <summary>Whether a listener chose this source. Worth a look before work that is only done for an activity.</summary>
		public bool HasListeners()
		{
			ActivityListener[]? listeners = _listeners;
			return listeners != null && listeners.Length != 0;
		}

		/// <summary>An activity that is not started yet, or null when no listener wants it.</summary>
		public Activity? CreateActivity(string name, ActivityKind kind) =>
			CreateActivity(name, kind, default, null, null, null, default, false);

		public Activity? CreateActivity(string name, ActivityKind kind, ActivityContext parentContext, IEnumerable<KeyValuePair<string, object?>>? tags = null,
			IEnumerable<ActivityLink>? links = null, ActivityIdFormat idFormat = ActivityIdFormat.Unknown) =>
			CreateActivity(name, kind, parentContext, null, tags, links, default, false);

		public Activity? CreateActivity(string name, ActivityKind kind, string? parentId, IEnumerable<KeyValuePair<string, object?>>? tags = null,
			IEnumerable<ActivityLink>? links = null, ActivityIdFormat idFormat = ActivityIdFormat.Unknown) =>
			CreateActivity(name, kind, default, parentId, tags, links, default, false);

		/// <summary>A started activity, the current one of the thread from now on, or null when no listener wants it.</summary>
		public Activity? StartActivity([CallerMemberName] string name = "", ActivityKind kind = ActivityKind.Internal) =>
			CreateActivity(name, kind, default, null, null, null, default, true);

		public Activity? StartActivity(string name, ActivityKind kind, ActivityContext parentContext, IEnumerable<KeyValuePair<string, object?>>? tags = null,
			IEnumerable<ActivityLink>? links = null, DateTimeOffset startTime = default) =>
			CreateActivity(name, kind, parentContext, null, tags, links, startTime, true);

		public Activity? StartActivity(string name, ActivityKind kind, string? parentId, IEnumerable<KeyValuePair<string, object?>>? tags = null,
			IEnumerable<ActivityLink>? links = null, DateTimeOffset startTime = default) =>
			CreateActivity(name, kind, default, parentId, tags, links, startTime, true);

		public Activity? StartActivity(ActivityKind kind, ActivityContext parentContext = default, IEnumerable<KeyValuePair<string, object?>>? tags = null,
			IEnumerable<ActivityLink>? links = null, DateTimeOffset startTime = default, [CallerMemberName] string name = "") =>
			CreateActivity(name, kind, parentContext, null, tags, links, startTime, true);

		/// <summary>Stops the source: its listeners hear no more of it and it makes no more activities.</summary>
		public void Dispose()
		{
			lock (s_lock)
			{
				_listeners = null;
				s_activeSources = Remove(s_activeSources, this);
			}
		}

		/// <summary>Lets a listener hear the sources it chooses, those that exist and those made later.</summary>
		public static void AddActivityListener(ActivityListener listener)
		{
			if (listener == null) throw new ArgumentNullException("listener");

			ActivitySource[] sources;
			lock (s_lock)
			{
				if (Array.IndexOf(s_allListeners, listener) >= 0) return;

				s_allListeners = Append(s_allListeners, listener);
				sources = s_activeSources;
			}

			foreach (ActivitySource source in sources)
			{
				Func<ActivitySource, bool>? shouldListenTo = listener.ShouldListenTo;
				if (shouldListenTo != null && shouldListenTo(source)) source.AddListener(listener);
			}
		}

		internal static void DetachListener(ActivityListener listener)
		{
			lock (s_lock)
			{
				s_allListeners = Remove(s_allListeners, listener);
				foreach (ActivitySource source in s_activeSources)
				{
					if (source._listeners != null) source._listeners = Remove(source._listeners, listener);
				}
			}
		}

		internal void NotifyActivityStart(Activity activity)
		{
			ActivityListener[]? listeners = _listeners;
			if (listeners == null) return;

			foreach (ActivityListener listener in listeners) listener.ActivityStarted?.Invoke(activity);
		}

		internal void NotifyActivityStop(Activity activity)
		{
			ActivityListener[]? listeners = _listeners;
			if (listeners == null) return;

			foreach (ActivityListener listener in listeners) listener.ActivityStopped?.Invoke(activity);
		}

		internal void NotifyActivityAddException(Activity activity, Exception exception, ref TagList tags)
		{
			ActivityListener[]? listeners = _listeners;
			if (listeners == null) return;

			foreach (ActivityListener listener in listeners) listener.ExceptionRecorder?.Invoke(activity, exception, ref tags);
		}

		private void AddListener(ActivityListener listener)
		{
			lock (s_lock)
			{
				if (_listeners != null && Array.IndexOf(_listeners, listener) < 0) _listeners = Append(_listeners, listener);
			}
		}

		private Activity? CreateActivity(string name, ActivityKind kind, ActivityContext context, string? parentId, IEnumerable<KeyValuePair<string, object?>>? tags,
			IEnumerable<ActivityLink>? links, DateTimeOffset startTime, bool startIt)
		{
			ActivityListener[]? listeners = _listeners;
			if (listeners == null || listeners.Length == 0) return null;

			ActivityTagsCollection? samplerTags;
			string? traceState;
			ActivitySamplingResult samplingResult = ActivitySamplingResult.None;

			if (parentId != null)
			{
				var options = new ActivityCreationOptions<string>(this, name, parentId, kind, tags, links);
				ActivityCreationOptions<ActivityContext> optionsWithContext = default;
				if (options.IsW3C) optionsWithContext = new ActivityCreationOptions<ActivityContext>(this, name, options.GetContext(), kind, tags, links);

				foreach (ActivityListener listener in listeners)
				{
					SampleActivity<string>? sampleUsingParentId = listener.SampleUsingParentId;
					if (sampleUsingParentId != null)
					{
						ActivitySamplingResult result = sampleUsingParentId(ref options);
						optionsWithContext.SetTraceState(options.TraceState);
						if (result > samplingResult) samplingResult = result;
					}
					else if (options.IsW3C)
					{
						// a listener that only knows contexts is asked with the context the id stands for
						SampleActivity<ActivityContext>? sample = listener.Sample;
						if (sample != null)
						{
							ActivitySamplingResult result = sample(ref optionsWithContext);
							options.SetTraceState(optionsWithContext.TraceState);
							if (result > samplingResult) samplingResult = result;
						}
					}
				}

				if (context == default)
				{
					if (options.GetContext() != default)
					{
						context = options.GetContext();
						parentId = null;
					}
					else if (optionsWithContext.GetContext() != default)
					{
						context = optionsWithContext.GetContext();
						parentId = null;
					}
				}

				samplerTags = options.GetSamplingTags();
				ActivityTagsCollection? more = optionsWithContext.GetSamplingTags();
				if (more != null)
				{
					if (samplerTags == null)
					{
						samplerTags = more;
					}
					else
					{
						foreach (KeyValuePair<string, object?> tag in more) samplerTags.Add(tag);
					}
				}

				traceState = options.TraceState;
			}
			else
			{
				Activity? current = Activity.Current;
				bool useCurrentActivityContext = context == default && current != null;
				var options = new ActivityCreationOptions<ActivityContext>(this, name, useCurrentActivityContext ? current!.Context : context, kind, tags, links);

				foreach (ActivityListener listener in listeners)
				{
					SampleActivity<ActivityContext>? sample = listener.Sample;
					if (sample != null)
					{
						ActivitySamplingResult result = sample(ref options);
						if (result > samplingResult) samplingResult = result;
					}
				}

				// The trace id may have been made up while the listeners decided. Under the current activity the
				// context stays empty: the new activity becomes its child when it starts.
				if (!useCurrentActivityContext) context = options.GetContext();

				samplerTags = options.GetSamplingTags();
				traceState = options.TraceState;
			}

			if (samplingResult == ActivitySamplingResult.None) return null;

			return Activity.Create(this, name, kind, parentId, context, tags, links, startTime, samplerTags, samplingResult, startIt, traceState);
		}

		private static T[] Append<T>(T[] array, T item)
		{
			var result = new T[array.Length + 1];
			Array.Copy(array, result, array.Length);
			result[array.Length] = item;
			return result;
		}

		private static T[] Remove<T>(T[] array, T item) where T : class
		{
			int index = Array.IndexOf(array, item);
			if (index < 0) return array;

			var result = new T[array.Length - 1];
			Array.Copy(array, 0, result, 0, index);
			Array.Copy(array, index + 1, result, index, array.Length - index - 1);
			return result;
		}
	}
}
