namespace System.Threading
{
	public delegate void ContextCallback(object? state);

	/// <summary>
	/// What .NET carries along from a thread to the work it starts elsewhere.
	///
	/// Deviation from .NET: there is nothing to carry. A program has no AsyncLocal values, and the culture and
	/// the synchronization context belong to the thread and stay there. The class is there for code that
	/// captures a context and runs a callback in it: all contexts are the same object, and
	/// <see cref="Run"/> calls the callback as it is.
	/// </summary>
	public sealed class ExecutionContext : IDisposable
	{
		private static readonly ExecutionContext s_default = new ExecutionContext();

		private ExecutionContext()
		{
		}

		/// <summary>The context of the calling thread; null while the thread suppresses the flow, like in .NET.</summary>
		public static ExecutionContext? Capture() => Thread.CurrentThread.FlowSuppressed ? null : s_default;

		/// <summary>Calls the callback. The context has to be one that was captured.</summary>
		public static void Run(ExecutionContext executionContext, ContextCallback callback, object? state)
		{
			if (executionContext == null) throw new InvalidOperationException("Cannot call Set on a null context");
			callback(state);
		}

		/// <summary>Has nothing to restore.</summary>
		public static void Restore(ExecutionContext executionContext)
		{
			if (executionContext == null) throw new InvalidOperationException("Cannot call Set on a null context");
		}

		public static bool IsFlowSuppressed() => Thread.CurrentThread.FlowSuppressed;

		/// <summary>
		/// Makes <see cref="Capture"/> return null on the calling thread until the result is disposed or
		/// <see cref="RestoreFlow"/> is called. A thread that suppresses the flow already gets a result that
		/// undoes nothing.
		/// </summary>
		public static AsyncFlowControl SuppressFlow()
		{
			Thread thread = Thread.CurrentThread;
			if (thread.FlowSuppressed) return default;
			thread.FlowSuppressed = true;
			return new AsyncFlowControl(true);
		}

		public static void RestoreFlow()
		{
			Thread thread = Thread.CurrentThread;
			if (!thread.FlowSuppressed) throw new InvalidOperationException("Cannot restore context flow when it is not suppressed.");
			thread.FlowSuppressed = false;
		}

		public ExecutionContext CreateCopy() => this;

		public void Dispose()
		{
		}
	}

	/// <summary>Undoes ExecutionContext.SuppressFlow.</summary>
	public struct AsyncFlowControl : IDisposable, IEquatable<AsyncFlowControl>
	{
		private bool _active;

		internal AsyncFlowControl(bool active)
		{
			_active = active;
		}

		/// <summary>Restores the flow; does nothing the second time, and for a result that undoes nothing.</summary>
		public void Undo()
		{
			if (!_active) return;
			_active = false;
			ExecutionContext.RestoreFlow();
		}

		public void Dispose()
		{
			Undo();
		}

		public bool Equals(AsyncFlowControl obj) => _active == obj._active;
		public override bool Equals(object? obj) => obj is AsyncFlowControl other && Equals(other);
		public override int GetHashCode() => _active ? 1 : 0;
		public static bool operator ==(AsyncFlowControl a, AsyncFlowControl b) => a.Equals(b);
		public static bool operator !=(AsyncFlowControl a, AsyncFlowControl b) => !a.Equals(b);
	}
}
