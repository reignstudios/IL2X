using System.Collections;
using System.Collections.Generic;

namespace System
{
	/// <summary>Enumerates the UTF-16 code units of a string.</summary>
	public sealed class CharEnumerator : IEnumerator<char>
	{
		private readonly string _text;
		private int _index = -1;

		internal CharEnumerator(string text)
		{
			_text = text;
		}

		public char Current
		{
			get
			{
				if ((uint)_index >= (uint)_text.Length) throw new InvalidOperationException("Enumeration has either not started or has already finished.");
				return _text[_index];
			}
		}

		object? IEnumerator.Current => Current;

		public bool MoveNext()
		{
			if (_index < _text.Length - 1)
			{
				++_index;
				return true;
			}
			_index = _text.Length;
			return false;
		}

		public void Reset() => _index = -1;

		public void Dispose()
		{
		}
	}
}
