namespace System.ComponentModel
{
	/// <summary>Data of an event whose handlers can cancel what is about to happen.</summary>
	public class CancelEventArgs : EventArgs
	{
		public CancelEventArgs() { }

		public CancelEventArgs(bool cancel)
		{
			Cancel = cancel;
		}

		/// <summary>Whether the operation should be cancelled.</summary>
		public bool Cancel { get; set; }
	}

	/// <summary>A method that handles an event that can be cancelled.</summary>
	public delegate void CancelEventHandler(object? sender, CancelEventArgs e);
}
