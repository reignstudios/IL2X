namespace System.Collections.Generic
{
	/// <summary>Creates pairs with the type arguments inferred from the values.</summary>
	public static class KeyValuePair
	{
		public static KeyValuePair<TKey, TValue> Create<TKey, TValue>(TKey key, TValue value) => new KeyValuePair<TKey, TValue>(key, value);
	}

	/// <summary>A key with its value: the element of dictionaries.</summary>
	public readonly struct KeyValuePair<TKey, TValue>
	{
		private readonly TKey key;
		private readonly TValue value;

		public KeyValuePair(TKey key, TValue value)
		{
			this.key = key;
			this.value = value;
		}

		public TKey Key => key;

		public TValue Value => value;

		/// <summary>"[key, value]"; a null key or value leaves its place empty.</summary>
		public override string ToString()
		{
			return "[" + (key == null ? "" : key.ToString()) + ", " + (value == null ? "" : value.ToString()) + "]";
		}

		public void Deconstruct(out TKey key, out TValue value)
		{
			key = Key;
			value = Value;
		}
	}
}
