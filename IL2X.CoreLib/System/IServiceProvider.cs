namespace System
{
	/// <summary>Gives out the objects a program is built of (its services) by their types.</summary>
	public interface IServiceProvider
	{
		/// <summary>The service of a type; null when there is none.</summary>
		object? GetService(Type serviceType);
	}
}
