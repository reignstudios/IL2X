namespace System.ComponentModel
{
	/// <summary>An object that is told when a batch of changes to its properties begins and ends.</summary>
	public interface ISupportInitialize
	{
		void BeginInit();
		void EndInit();
	}
}
