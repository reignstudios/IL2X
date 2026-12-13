namespace System
{
	/// <summary>Base class of the data of an event; itself the data of an event that has none.</summary>
	public class EventArgs
	{
		/// <summary>The value to pass for an event without data.</summary>
		public static readonly EventArgs Empty = new EventArgs();

		public EventArgs() { }
	}

	/// <summary>
	/// A method that handles an event without data.
	/// Deviation from .NET: delegates cannot be combined yet (see <see cref="Delegate"/>), so the type can be
	/// used for fields, parameters and calls, but not for C# events with more than one handler.
	/// </summary>
	public delegate void EventHandler(object? sender, EventArgs e);

	/// <summary>A method that handles an event with data.</summary>
	public delegate void EventHandler<TEventArgs>(object? sender, TEventArgs e);
}
