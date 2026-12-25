namespace System
{
	/// <summary>How <see cref="Lazy{T}"/> creates its value when several threads ask for it.</summary>
	public enum LazyThreadSafetyMode
	{
		None = 0,
		PublicationOnly = 1,
		ExecutionAndPublication = 2
	}

	/// <summary>
	/// A value created the first time it is asked for.
	/// Deviation from .NET: PublicationOnly is treated like ExecutionAndPublication.
	/// </summary>
	public class Lazy<T>
	{
		private readonly Func<T> _factory;
		private readonly object _lock = new object();
		private T? _value;
		private volatile bool _created;

		public Lazy(Func<T> valueFactory) : this(valueFactory, LazyThreadSafetyMode.ExecutionAndPublication)
		{
		}

		public Lazy(Func<T> valueFactory, bool isThreadSafe)
			: this(valueFactory, isThreadSafe ? LazyThreadSafetyMode.ExecutionAndPublication : LazyThreadSafetyMode.None)
		{
		}

		public Lazy(Func<T> valueFactory, LazyThreadSafetyMode mode)
		{
			if (valueFactory == null) throw new ArgumentNullException("valueFactory");
			_ = mode;
			_factory = valueFactory;
		}

		public Lazy() : this(ActivatorCreate)
		{
		}

		private static T ActivatorCreate() => Activator.CreateInstance<T>();

		public bool IsValueCreated => _created;

		public T Value
		{
			get
			{
				if (_created) return _value!;
				lock (_lock)
				{
					if (!_created)
					{
						_value = _factory();
						_created = true;
					}
					return _value!;
				}
			}
		}

		public override string ToString() => _created ? (_value?.ToString() ?? string.Empty) : "Value is not created.";
	}
}
