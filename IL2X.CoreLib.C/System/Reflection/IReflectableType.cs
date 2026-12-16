namespace System.Reflection
{
	/// <summary>An object that names the type code is to ask for its members instead of the type it is of.</summary>
	public interface IReflectableType
	{
		TypeInfo GetTypeInfo();
	}
}
