namespace System.Windows.Input
{
	/// <summary>An action a control can run, which says itself whether it can run now.</summary>
	public interface ICommand
	{
		/// <summary>Raised when the answer of <see cref="CanExecute"/> may have changed.</summary>
		event EventHandler? CanExecuteChanged;

		bool CanExecute(object? parameter);
		void Execute(object? parameter);
	}
}
