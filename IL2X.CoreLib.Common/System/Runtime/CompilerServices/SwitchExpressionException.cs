namespace System.Runtime.CompilerServices
{
	/// <summary>A switch expression of C# was given a value none of its arms matches.</summary>
	public sealed class SwitchExpressionException : InvalidOperationException
	{
		private const string DefaultMessage = "Non-exhaustive switch expression failed to match its input.";

		public SwitchExpressionException() : base(DefaultMessage)
		{
		}

		public SwitchExpressionException(Exception? innerException) : base(DefaultMessage, innerException)
		{
		}

		public SwitchExpressionException(object? unmatchedValue) : base(DefaultMessage)
		{
			UnmatchedValue = unmatchedValue;
		}

		public SwitchExpressionException(string? message) : base(message ?? DefaultMessage)
		{
		}

		public SwitchExpressionException(string? message, Exception? innerException) : base(message ?? DefaultMessage, innerException)
		{
		}

		/// <summary>The value that was not matched; null when the exception was made without one.</summary>
		public object? UnmatchedValue { get; }

		public override string Message
		{
			get
			{
				if (UnmatchedValue == null) return base.Message;
				return base.Message + Environment.NewLine + "Unmatched value was " + UnmatchedValue + ".";
			}
		}
	}
}
