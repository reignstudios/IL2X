using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace System
{
	/// <summary>Several exceptions that happened during one operation, for example in the threads of Parallel.For.</summary>
	public class AggregateException : Exception
	{
		private const string DefaultMessage = "One or more errors occurred.";

		private readonly Exception[] _innerExceptions;
		private ReadOnlyCollection<Exception>? _collection;

		public AggregateException() : base(DefaultMessage)
		{
			_innerExceptions = Array.Empty<Exception>();
		}

		public AggregateException(string? message) : base(message)
		{
			_innerExceptions = Array.Empty<Exception>();
		}

		public AggregateException(string? message, Exception innerException) : base(message, innerException)
		{
			if (innerException == null) throw new ArgumentNullException("innerException");
			_innerExceptions = new[] { innerException };
		}

		public AggregateException(params Exception[] innerExceptions) : this(DefaultMessage, innerExceptions)
		{
		}

		public AggregateException(IEnumerable<Exception> innerExceptions) : this(DefaultMessage, innerExceptions)
		{
		}

		public AggregateException(string? message, IEnumerable<Exception> innerExceptions)
			: this(message, innerExceptions != null ? new List<Exception>(innerExceptions).ToArray() : null!)
		{
		}

		public AggregateException(string? message, params Exception[] innerExceptions)
			: base(message, innerExceptions != null && innerExceptions.Length != 0 ? innerExceptions[0] : null)
		{
			if (innerExceptions == null) throw new ArgumentNullException("innerExceptions");

			var copy = new Exception[innerExceptions.Length];
			for (int i = 0; i != copy.Length; ++i)
			{
				copy[i] = innerExceptions[i] ?? throw new ArgumentException("An element of innerExceptions was null.");
			}
			_innerExceptions = copy;
		}

		public ReadOnlyCollection<Exception> InnerExceptions => _collection ??= new ReadOnlyCollection<Exception>(_innerExceptions);

		/// <summary>The message followed by the message of every inner exception in parentheses, like in .NET.</summary>
		public override string Message
		{
			get
			{
				string message = base.Message;
				for (int i = 0; i != _innerExceptions.Length; ++i)
				{
					message = message + " (" + _innerExceptions[i].Message + ")";
				}
				return message;
			}
		}

		/// <summary>The exception that is the root cause: the first inner exception, followed through nested aggregates.</summary>
		public override Exception GetBaseException()
		{
			Exception? back = this;
			AggregateException? backAsAggregate = this;
			while (backAsAggregate != null && backAsAggregate._innerExceptions.Length == 1)
			{
				back = back!.InnerException;
				backAsAggregate = back as AggregateException;
			}
			return back!;
		}
	}
}
