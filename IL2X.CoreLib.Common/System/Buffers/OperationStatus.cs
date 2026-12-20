namespace System.Buffers
{
	/// <summary>How an operation on a buffer of data ended.</summary>
	public enum OperationStatus
	{
		/// <summary>Everything was read and written.</summary>
		Done,

		/// <summary>The destination is too small for what there is to write.</summary>
		DestinationTooSmall,

		/// <summary>The source ends in the middle of something; with more data it may go on.</summary>
		NeedMoreData,

		/// <summary>The source holds data that is not valid.</summary>
		InvalidData
	}
}
