namespace System.Runtime.ConstrainedExecution
{
	/// <summary>
	/// In .NET, a base class for objects whose finalizer has to run even when the program is being torn down.
	/// Deviation from .NET: no finalizer runs when the program ends, as in .NET Core, so the class changes
	/// nothing; it is there for classes that derive from it.
	/// </summary>
	public abstract class CriticalFinalizerObject
	{
		protected CriticalFinalizerObject()
		{
		}
	}
}
