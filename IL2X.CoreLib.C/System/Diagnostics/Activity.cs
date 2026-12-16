using System.Collections.Generic;
using System.Threading;

namespace System.Diagnostics
{
	[Flags]
	public enum ActivityTraceFlags
	{
		None = 0,
		Recorded = 1
	}

	public enum ActivityIdFormat
	{
		Unknown = 0,
		Hierarchical = 1,
		W3C = 2
	}

	public enum ActivityStatusCode
	{
		Unset = 0,
		Ok = 1,
		Error = 2
	}

	/// <summary>The id of a trace: 16 bytes, kept as 32 lower case hexadecimal digits.</summary>
	public readonly struct ActivityTraceId : IEquatable<ActivityTraceId>
	{
		private const int ByteCount = 16;

		private readonly string? _hexString;

		internal ActivityTraceId(string? hexString)
		{
			_hexString = hexString;
		}

		public static ActivityTraceId CreateRandom() => new ActivityTraceId(ActivityIds.Random(ByteCount));

		public static ActivityTraceId CreateFromBytes(ReadOnlySpan<byte> idData)
		{
			if (idData.Length != ByteCount) throw new ArgumentOutOfRangeException("idData");
			return new ActivityTraceId(Convert.ToHexStringLower(idData));
		}

		public static ActivityTraceId CreateFromUtf8String(ReadOnlySpan<byte> idData) => new ActivityTraceId(ActivityIds.FromText(idData, ByteCount * 2));

		public static ActivityTraceId CreateFromString(ReadOnlySpan<char> idData) => new ActivityTraceId(ActivityIds.FromText(idData, ByteCount * 2));

		public string ToHexString() => _hexString ?? "00000000000000000000000000000000";

		public override string ToString() => ToHexString();

		public void CopyTo(Span<byte> destination) => ActivityIds.ToBytes(ToHexString(), destination);

		public static bool operator ==(ActivityTraceId traceId1, ActivityTraceId traceId2) => traceId1._hexString == traceId2._hexString;

		public static bool operator !=(ActivityTraceId traceId1, ActivityTraceId traceId2) => traceId1._hexString != traceId2._hexString;

		public bool Equals(ActivityTraceId traceId) => _hexString == traceId._hexString;

		public override bool Equals(object? obj) => obj is ActivityTraceId traceId && _hexString == traceId._hexString;

		public override int GetHashCode() => ToHexString().GetHashCode();
	}

	/// <summary>The id of one activity in a trace: 8 bytes, kept as 16 lower case hexadecimal digits.</summary>
	public readonly struct ActivitySpanId : IEquatable<ActivitySpanId>
	{
		private const int ByteCount = 8;

		private readonly string? _hexString;

		internal ActivitySpanId(string? hexString)
		{
			_hexString = hexString;
		}

		public static ActivitySpanId CreateRandom() => new ActivitySpanId(ActivityIds.Random(ByteCount));

		public static ActivitySpanId CreateFromBytes(ReadOnlySpan<byte> idData)
		{
			if (idData.Length != ByteCount) throw new ArgumentOutOfRangeException("idData");
			return new ActivitySpanId(Convert.ToHexStringLower(idData));
		}

		public static ActivitySpanId CreateFromUtf8String(ReadOnlySpan<byte> idData) => new ActivitySpanId(ActivityIds.FromText(idData, ByteCount * 2));

		public static ActivitySpanId CreateFromString(ReadOnlySpan<char> idData) => new ActivitySpanId(ActivityIds.FromText(idData, ByteCount * 2));

		public string ToHexString() => _hexString ?? "0000000000000000";

		public override string ToString() => ToHexString();

		public void CopyTo(Span<byte> destination) => ActivityIds.ToBytes(ToHexString(), destination);

		public static bool operator ==(ActivitySpanId spanId1, ActivitySpanId spanId2) => spanId1._hexString == spanId2._hexString;

		public static bool operator !=(ActivitySpanId spanId1, ActivitySpanId spanId2) => spanId1._hexString != spanId2._hexString;

		public bool Equals(ActivitySpanId spanId) => _hexString == spanId._hexString;

		public override bool Equals(object? obj) => obj is ActivitySpanId spanId && _hexString == spanId._hexString;

		public override int GetHashCode() => ToHexString().GetHashCode();
	}

	internal static class ActivityIds
	{
		internal static string Random(int byteCount)
		{
			byte[] bytes = new byte[byteCount];
			System.Random.Shared.NextBytes(bytes);
			return Convert.ToHexStringLower(bytes);
		}

		internal static string FromText(ReadOnlySpan<char> idData, int length)
		{
			if (idData.Length != length) throw new ArgumentOutOfRangeException("idData");
			for (int i = 0; i < length; ++i)
			{
				if (!IsDigit(idData[i])) throw new ArgumentOutOfRangeException("idData");
			}

			return new string(idData);
		}

		internal static string FromText(ReadOnlySpan<byte> idData, int length)
		{
			if (idData.Length != length) throw new ArgumentOutOfRangeException("idData");
			Span<char> text = stackalloc char[32];
			for (int i = 0; i < length; ++i)
			{
				char digit = (char)idData[i];
				if (!IsDigit(digit)) throw new ArgumentOutOfRangeException("idData");
				text[i] = digit;
			}

			return new string(text.Slice(0, length));
		}

		internal static void ToBytes(string hexString, Span<byte> destination)
		{
			int count = hexString.Length / 2;
			if (destination.Length < count) throw new ArgumentException("Destination is too short.", "destination");
			for (int i = 0; i < count; ++i)
				destination[i] = (byte)((Value(hexString[i * 2]) << 4) | Value(hexString[i * 2 + 1]));
		}

		// upper case digits are no digits of an id
		private static bool IsDigit(char value) => (value >= '0' && value <= '9') || (value >= 'a' && value <= 'f');

		private static int Value(char digit) => digit <= '9' ? digit - '0' : digit - 'a' + 10;
	}

	/// <summary>What an activity tells of itself, for the listeners of its source. See Activity.s_notifier.</summary>
	internal abstract class ActivityNotifier
	{
		internal abstract void Started(Activity activity);

		internal abstract void Stopped(Activity activity);

		internal abstract void ExceptionAdded(Activity activity, Exception exception, ref TagList tags);
	}

	/// <summary>
	/// A piece of work that is traced: it has a name, a time span, ids that tie it to the work it is part of,
	/// and tags and baggage a program attaches to it.
	///
	/// Deviations from .NET:
	/// - <see cref="Current"/> belongs to the thread. In .NET it flows with the execution context, so code after
	///   an await and threads and tasks an activity starts see it; here they do not.
	/// - Ids are always in the W3C format (a trace id and a span id). The older hierarchical format, which
	///   .NET only uses when a program asks for it, does not exist: an activity whose parent is given as an id
	///   in that format keeps it as <see cref="ParentId"/> and starts a trace of its own.
	/// - Listening is that of <see cref="ActivityListener"/>; there is no DiagnosticListener.
	/// </summary>
	public class Activity : IDisposable
	{
		// Tells the listeners of the source of an activity. ActivitySource puts it here when the program first
		// uses that class; nothing can listen before. So a program that only makes activities has no source
		// and no listener in it.
		internal static ActivityNotifier? s_notifier;

		// null for an activity the program made itself: its source is ActivitySource.Default
		internal ActivitySource? _source;
		private Activity? _parent;
		private Activity? _previousActiveActivity;
		private string? _traceId;
		private string? _spanId;
		private string? _parentSpanId;
		private string? _id;
		private string? _parentId;
		private byte _parentTraceFlags;
		private string _displayName;
		private bool _stopped;
		private List<KeyValuePair<string, object?>>? _tags;
		private List<KeyValuePair<string, string?>>? _baggage;
		private List<ActivityEvent>? _events;
		private List<ActivityLink>? _links;

		public Activity(string operationName)
		{
			OperationName = operationName ?? string.Empty;
			_displayName = OperationName;
			IsAllDataRequested = true;
		}

		// What ActivitySource makes once a listener asked for the activity.
		internal static Activity Create(ActivitySource source, string name, ActivityKind kind, string? parentId, ActivityContext parentContext,
			IEnumerable<KeyValuePair<string, object?>>? tags, IEnumerable<ActivityLink>? links, DateTimeOffset startTime,
			ActivityTagsCollection? samplerTags, ActivitySamplingResult request, bool startIt, string? traceState)
		{
			var activity = new Activity(name);
			activity._source = source;
			activity.Kind = kind;
			activity.TraceStateString = traceState;

			if (links != null)
			{
				foreach (ActivityLink link in links) (activity._links ??= new List<ActivityLink>()).Add(link);
			}

			if (tags != null)
			{
				foreach (KeyValuePair<string, object?> tag in tags) (activity._tags ??= new List<KeyValuePair<string, object?>>()).Add(tag);
			}

			if (samplerTags != null)
			{
				foreach (KeyValuePair<string, object?> tag in samplerTags) (activity._tags ??= new List<KeyValuePair<string, object?>>()).Add(tag);
			}

			if (parentId != null)
			{
				activity._parentId = parentId;
			}
			else if (parentContext != default)
			{
				activity._traceId = parentContext.TraceId.ToHexString();
				if (parentContext.SpanId != default) activity._parentSpanId = parentContext.SpanId.ToHexString();
				activity.ActivityTraceFlags = parentContext.TraceFlags;
				activity._parentTraceFlags = (byte)parentContext.TraceFlags;
				activity.HasRemoteParent = parentContext.IsRemote;
			}

			activity.IsAllDataRequested = request == ActivitySamplingResult.AllData || request == ActivitySamplingResult.AllDataAndRecorded;
			if (request == ActivitySamplingResult.AllDataAndRecorded) activity.ActivityTraceFlags |= ActivityTraceFlags.Recorded;
			if (startTime != default) activity.StartTimeUtc = startTime.UtcDateTime;
			if (startIt) activity.Start();
			return activity;
		}

		public static Activity? Current
		{
			get => (Activity?)Thread.CurrentThread._currentActivity;
			set
			{
				// an activity that was not started, or that ended, cannot be the current one
				if (value == null || (value._id != null && !value._stopped)) Thread.CurrentThread._currentActivity = value;
			}
		}

		public static ActivityIdFormat DefaultIdFormat => ActivityIdFormat.W3C;

		public string OperationName { get; }

		/// <summary>The source that made the activity; one with an empty name for an activity the program made itself.</summary>
		public ActivitySource Source => _source ?? ActivitySource.Default;

		public ActivityKind Kind { get; private set; }

		/// <summary>Whether the parent is an activity of another process or machine, as the context it was made from said.</summary>
		public bool HasRemoteParent { get; private set; }

		/// <summary>The ids, flags and trace state that make another activity a child of this one.</summary>
		public ActivityContext Context => new ActivityContext(TraceId, SpanId, ActivityTraceFlags, TraceStateString);

		public string DisplayName
		{
			get => _displayName;
			set => _displayName = value ?? throw new ArgumentNullException("value");
		}

		public Activity? Parent => _parent;

		public DateTime StartTimeUtc { get; private set; }

		public TimeSpan Duration { get; private set; }

		public bool IsStopped => _stopped;

		public bool IsAllDataRequested { get; set; }

		public ActivityTraceFlags ActivityTraceFlags { get; set; }

		public bool Recorded => (ActivityTraceFlags & ActivityTraceFlags.Recorded) != 0;

		public string? TraceStateString { get; set; }

		public ActivityStatusCode Status { get; private set; }

		public string? StatusDescription { get; private set; }

		public ActivityIdFormat IdFormat => _id != null ? ActivityIdFormat.W3C : ActivityIdFormat.Unknown;

		public ActivityTraceId TraceId
		{
			get
			{
				if (_traceId == null && _parent != null && _parent._id != null) _traceId = _parent.TraceId.ToHexString();
				return new ActivityTraceId(_traceId);
			}
		}

		public ActivitySpanId SpanId => new ActivitySpanId(_spanId);

		public ActivitySpanId ParentSpanId
		{
			get
			{
				if (_parentSpanId == null && _parent != null && _parent._id != null) _parentSpanId = _parent._spanId;
				return new ActivitySpanId(_parentSpanId);
			}
		}

		/// <summary>"00-(trace id)-(span id)-(flags)" once the activity started.</summary>
		public string? Id => _id;

		public string? ParentId
		{
			get
			{
				if (_parentId == null)
				{
					if (_parentSpanId != null) _parentId = "00-" + _traceId + "-" + _parentSpanId + ((_parentTraceFlags & 1) != 0 ? "-01" : "-00");
					else if (_parent != null) _parentId = _parent._id;
				}

				return _parentId;
			}
		}

		public string? RootId => _id != null ? _traceId : null;

		public IEnumerable<KeyValuePair<string, string?>> Tags
		{
			get
			{
				if (_tags == null) yield break;
				for (int i = 0; i < _tags.Count; ++i)
				{
					KeyValuePair<string, object?> tag = _tags[i];
					if (tag.Value == null || tag.Value is string) yield return new KeyValuePair<string, string?>(tag.Key, (string?)tag.Value);
				}
			}
		}

		public IEnumerable<KeyValuePair<string, object?>> TagObjects
		{
			get
			{
				if (_tags == null) yield break;
				for (int i = 0; i < _tags.Count; ++i) yield return _tags[i];
			}
		}

		public IEnumerable<ActivityEvent> Events
		{
			get
			{
				if (_events == null) yield break;
				for (int i = 0; i < _events.Count; ++i) yield return _events[i];
			}
		}

		public IEnumerable<ActivityLink> Links
		{
			get
			{
				if (_links == null) yield break;
				for (int i = 0; i < _links.Count; ++i) yield return _links[i];
			}
		}

		/// <summary>The baggage of this activity, newest first, then that of its parents.</summary>
		public IEnumerable<KeyValuePair<string, string?>> Baggage
		{
			get
			{
				for (Activity? activity = this; activity != null; activity = activity._parent)
				{
					List<KeyValuePair<string, string?>>? baggage = activity._baggage;
					if (baggage == null) continue;
					for (int i = baggage.Count - 1; i >= 0; --i) yield return baggage[i];
				}
			}
		}

		public Activity Start()
		{
			if (_id != null) return this;

			// what was current comes back when this one stops, also when it is not the parent
			_previousActiveActivity = Current;

			if (_parentId == null && _parentSpanId == null && _parent == null)
			{
				Activity? current = Current;
				if (current != null) _parent = current;
			}

			if (StartTimeUtc == default) StartTimeUtc = DateTime.UtcNow;

			if (_traceId == null)
			{
				if (_parent != null && _parent._id != null)
				{
					_traceId = _parent._traceId;
					ActivityTraceFlags = _parent.ActivityTraceFlags;
					_parentTraceFlags = (byte)_parent.ActivityTraceFlags;
				}
				else
				{
					_traceId = ActivityIds.Random(16);
				}
			}

			_spanId = ActivityIds.Random(8);
			_id = "00-" + _traceId + "-" + _spanId + (Recorded ? "-01" : "-00");
			Thread.CurrentThread._currentActivity = this;
			s_notifier?.Started(this);
			return this;
		}

		public void Stop()
		{
			if (_id == null || _stopped) return;

			_stopped = true;
			if (Duration == TimeSpan.Zero) SetEndTime(DateTime.UtcNow);

			// the listeners still see the activity as the current one
			s_notifier?.Stopped(this);
			Thread.CurrentThread._currentActivity = _previousActiveActivity;
		}

		public void Dispose()
		{
			if (!_stopped) Stop();
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
		}

		/// <summary>Makes an activity of another process or machine the parent. Only before the activity starts.</summary>
		public Activity SetParentId(ActivityTraceId traceId, ActivitySpanId spanId, ActivityTraceFlags activityTraceFlags = ActivityTraceFlags.None)
		{
			if (_parent != null || _parentId != null || _parentSpanId != null) return this;

			_traceId = traceId.ToHexString();
			_parentSpanId = spanId.ToHexString();
			ActivityTraceFlags = activityTraceFlags;
			_parentTraceFlags = (byte)activityTraceFlags;
			return this;
		}

		public Activity SetStartTime(DateTime startTimeUtc)
		{
			if (startTimeUtc.Kind == DateTimeKind.Utc) StartTimeUtc = startTimeUtc;
			return this;
		}

		public Activity SetEndTime(DateTime endTimeUtc)
		{
			if (endTimeUtc.Kind != DateTimeKind.Utc) return this;

			Duration = endTimeUtc - StartTimeUtc;
			if (Duration.Ticks <= 0) Duration = new TimeSpan(1);
			return this;
		}

		public Activity SetStatus(ActivityStatusCode code, string? description = null)
		{
			Status = code;
			StatusDescription = code == ActivityStatusCode.Error ? description : null;
			return this;
		}

		public Activity AddTag(string key, string? value) => AddTag(key, (object?)value);

		public Activity AddTag(string key, object? value)
		{
			_tags ??= new List<KeyValuePair<string, object?>>();
			_tags.Add(new KeyValuePair<string, object?>(key, value));
			return this;
		}

		/// <summary>Replaces the first tag of that key, or adds one; null removes it.</summary>
		public Activity SetTag(string key, object? value)
		{
			_tags ??= new List<KeyValuePair<string, object?>>();
			for (int i = 0; i < _tags.Count; ++i)
			{
				if (_tags[i].Key != key) continue;

				if (value == null) _tags.RemoveAt(i);
				else _tags[i] = new KeyValuePair<string, object?>(key, value);
				return this;
			}

			if (value != null) _tags.Add(new KeyValuePair<string, object?>(key, value));
			return this;
		}

		public object? GetTagItem(string key)
		{
			if (_tags == null) return null;
			for (int i = 0; i < _tags.Count; ++i)
			{
				if (_tags[i].Key == key) return _tags[i].Value;
			}

			return null;
		}

		public Activity AddEvent(ActivityEvent e)
		{
			(_events ??= new List<ActivityEvent>()).Add(e);
			return this;
		}

		public Activity AddLink(ActivityLink link)
		{
			(_links ??= new List<ActivityLink>()).Add(link);
			return this;
		}

		/// <summary>
		/// Adds an event named "exception" with the message, the text and the type of the exception as tags,
		/// after the listeners had their say about the tags.
		/// </summary>
		public Activity AddException(Exception exception, in TagList tags = default, DateTimeOffset timestamp = default)
		{
			if (exception == null) throw new ArgumentNullException("exception");

			TagList exceptionTags = tags;
			s_notifier?.ExceptionAdded(this, exception, ref exceptionTags);

			bool hasMessage = false;
			bool hasStackTrace = false;
			bool hasType = false;
			for (int i = 0; i < exceptionTags.Count; ++i)
			{
				string key = exceptionTags[i].Key;
				if (key == "exception.message") hasMessage = true;
				else if (key == "exception.stacktrace") hasStackTrace = true;
				else if (key == "exception.type") hasType = true;
			}

			if (!hasMessage) exceptionTags.Add(new KeyValuePair<string, object?>("exception.message", exception.Message));
			if (!hasStackTrace) exceptionTags.Add(new KeyValuePair<string, object?>("exception.stacktrace", exception.ToString()));
			if (!hasType) exceptionTags.Add(new KeyValuePair<string, object?>("exception.type", exception.GetType().ToString()));

			var collection = new ActivityTagsCollection();
			for (int i = 0; i < exceptionTags.Count; ++i) collection[exceptionTags[i].Key] = exceptionTags[i].Value;
			return AddEvent(new ActivityEvent("exception", timestamp, collection));
		}

		public Activity AddBaggage(string key, string? value)
		{
			_baggage ??= new List<KeyValuePair<string, string?>>();
			_baggage.Add(new KeyValuePair<string, string?>(key, value));
			return this;
		}

		/// <summary>Replaces the baggage of that key on this activity, or adds it; null removes it.</summary>
		public Activity SetBaggage(string key, string? value)
		{
			_baggage ??= new List<KeyValuePair<string, string?>>();
			for (int i = _baggage.Count - 1; i >= 0; --i)
			{
				if (_baggage[i].Key != key) continue;

				if (value == null) _baggage.RemoveAt(i);
				else _baggage[i] = new KeyValuePair<string, string?>(key, value);
				return this;
			}

			if (value != null) _baggage.Add(new KeyValuePair<string, string?>(key, value));
			return this;
		}

		public string? GetBaggageItem(string key)
		{
			foreach (KeyValuePair<string, string?> item in Baggage)
			{
				if (item.Key == key) return item.Value;
			}

			return null;
		}
	}
}
