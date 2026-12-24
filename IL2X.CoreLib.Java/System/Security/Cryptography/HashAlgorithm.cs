using System.IO;
using System.Threading;
using System.Threading.Tasks;
using IL2X.Runtime;

namespace System.Security.Cryptography
{
	/// <summary>An operation of cryptography failed.</summary>
	public class CryptographicException : SystemException
	{
		public CryptographicException() : base("Error occurred during a cryptographic operation.") { }
		public CryptographicException(string? message) : base(message) { }
		public CryptographicException(string? message, Exception? inner) : base(message, inner) { }
	}

	/// <summary>The name of a hash function: "MD5", "SHA1", "SHA256", "SHA384" or "SHA512".</summary>
	public readonly struct HashAlgorithmName : IEquatable<HashAlgorithmName>
	{
		private readonly string? _name;

		public HashAlgorithmName(string? name)
		{
			_name = name;
		}

		public static HashAlgorithmName MD5 => new HashAlgorithmName("MD5");
		public static HashAlgorithmName SHA1 => new HashAlgorithmName("SHA1");
		public static HashAlgorithmName SHA256 => new HashAlgorithmName("SHA256");
		public static HashAlgorithmName SHA384 => new HashAlgorithmName("SHA384");
		public static HashAlgorithmName SHA512 => new HashAlgorithmName("SHA512");

		public string? Name => _name;

		public override string ToString() => _name ?? string.Empty;
		public override bool Equals(object? obj) => obj is HashAlgorithmName other && Equals(other);
		public bool Equals(HashAlgorithmName other) => _name == other._name;
		public override int GetHashCode() => _name == null ? 0 : _name.GetHashCode();

		public static bool operator ==(HashAlgorithmName left, HashAlgorithmName right) => left.Equals(right);
		public static bool operator !=(HashAlgorithmName left, HashAlgorithmName right) => !left.Equals(right);
	}

	/// <summary>
	/// A hash function: MD5, SHA-1, SHA-256, SHA-384 and SHA-512, and the message authentication codes made
	/// with them (HMAC).
	///
	/// Deviation from .NET: the functions are portable code of the core library instead of calls of the
	/// cryptography of the operating system. The results are the same on every platform IL2X compiles for;
	/// see HashProvider for what that costs. Nothing else of System.Security.Cryptography exists: no
	/// ciphers (AES), no public key algorithms (RSA, ECDSA) and no certificates.
	/// </summary>
	public abstract class HashAlgorithm : IDisposable
	{
		/// <summary>The number of bits of a hash.</summary>
		protected int HashSizeValue;

		/// <summary>The hash of the last computation.</summary>
		protected internal byte[]? HashValue;

		/// <summary>Not 0 while data of a hash is being added piece by piece.</summary>
		protected int State;

		private bool _disposed;

		protected HashAlgorithm() { }

		public virtual int HashSize => HashSizeValue;
		public virtual bool CanReuseTransform => true;
		public virtual bool CanTransformMultipleBlocks => true;
		public virtual int InputBlockSize => 1;
		public virtual int OutputBlockSize => 1;

		/// <summary>The hash of the last computation; a copy, like in .NET.</summary>
		public virtual byte[]? Hash
		{
			get
			{
				if (_disposed) throw new ObjectDisposedException(null);
				if (State != 0) throw new CryptographicException("Hash must be finalized before the hash value is retrieved.");
				return HashValue != null ? (byte[])HashValue.Clone() : null;
			}
		}

		/// <summary>Deviation from .NET: there is no table of algorithms by name; this always throws. Use SHA256.Create() and the like.</summary>
		public static HashAlgorithm Create() => throw new PlatformNotSupportedException("HashAlgorithm.Create is not supported; create the algorithm by its type, like SHA256.Create().");

		public abstract void Initialize();
		protected abstract void HashCore(byte[] array, int ibStart, int cbSize);
		protected abstract byte[] HashFinal();

		protected virtual void HashCore(ReadOnlySpan<byte> source)
		{
			byte[] copy = source.ToArray();
			HashCore(copy, 0, copy.Length);
		}

		protected virtual bool TryHashFinal(Span<byte> destination, out int bytesWritten)
		{
			byte[] hash = HashFinal();
			if (destination.Length < hash.Length)
			{
				bytesWritten = 0;
				return false;
			}
			new ReadOnlySpan<byte>(hash).CopyTo(destination);
			bytesWritten = hash.Length;
			return true;
		}

		private byte[] CaptureHashAndReinitialize()
		{
			byte[] hash = HashFinal();
			HashValue = hash;
			Initialize();
			return (byte[])hash.Clone();
		}

		public byte[] ComputeHash(byte[] buffer)
		{
			if (_disposed) throw new ObjectDisposedException(null);
			if (buffer == null) throw new ArgumentNullException("buffer");

			HashCore(buffer, 0, buffer.Length);
			return CaptureHashAndReinitialize();
		}

		public byte[] ComputeHash(byte[] buffer, int offset, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (offset < 0) throw new ArgumentOutOfRangeException("offset", "Non-negative number required.");
			if (count < 0 || count > buffer.Length) throw new ArgumentException("Value was invalid.");
			if (buffer.Length - count < offset) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			if (_disposed) throw new ObjectDisposedException(null);

			HashCore(buffer, offset, count);
			return CaptureHashAndReinitialize();
		}

		/// <summary>The hash of everything the stream has from its position on.</summary>
		public byte[] ComputeHash(Stream inputStream)
		{
			if (_disposed) throw new ObjectDisposedException(null);
			if (inputStream == null) throw new ArgumentNullException("inputStream");

			byte[] buffer = new byte[4096];
			int read;
			while ((read = inputStream.Read(buffer, 0, buffer.Length)) > 0) HashCore(buffer, 0, read);
			return CaptureHashAndReinitialize();
		}

		public async Task<byte[]> ComputeHashAsync(Stream inputStream, CancellationToken cancellationToken = default)
		{
			if (_disposed) throw new ObjectDisposedException(null);
			if (inputStream == null) throw new ArgumentNullException("inputStream");

			byte[] buffer = new byte[4096];
			int read;
			while ((read = await inputStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0) HashCore(buffer, 0, read);
			return CaptureHashAndReinitialize();
		}

		public bool TryComputeHash(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
		{
			if (_disposed) throw new ObjectDisposedException(null);
			if (destination.Length < HashSizeValue / 8)
			{
				bytesWritten = 0;
				return false;
			}

			HashCore(source);
			if (!TryHashFinal(destination, out bytesWritten)) throw new InvalidOperationException("The algorithm's implementation is incorrect.");
			HashValue = null;
			Initialize();
			return true;
		}

		/// <summary>Adds a piece of the data of a hash. Like .NET, the piece is copied to the output buffer when there is one.</summary>
		public int TransformBlock(byte[] inputBuffer, int inputOffset, int inputCount, byte[]? outputBuffer, int outputOffset)
		{
			ValidateTransformBlock(inputBuffer, inputOffset, inputCount);
			State = 1;
			HashCore(inputBuffer, inputOffset, inputCount);
			if (outputBuffer != null && (inputBuffer != outputBuffer || inputOffset != outputOffset))
			{
				Buffer.BlockCopy(inputBuffer, inputOffset, outputBuffer, outputOffset, inputCount);
			}
			return inputCount;
		}

		/// <summary>Adds the last piece of the data of a hash; <see cref="Hash"/> is the hash afterwards.</summary>
		public byte[] TransformFinalBlock(byte[] inputBuffer, int inputOffset, int inputCount)
		{
			ValidateTransformBlock(inputBuffer, inputOffset, inputCount);
			HashCore(inputBuffer, inputOffset, inputCount);
			HashValue = HashFinal();
			Initialize();

			byte[] output = new byte[inputCount];
			Buffer.BlockCopy(inputBuffer, inputOffset, output, 0, inputCount);
			State = 0;
			return output;
		}

		private void ValidateTransformBlock(byte[] inputBuffer, int inputOffset, int inputCount)
		{
			if (inputBuffer == null) throw new ArgumentNullException("inputBuffer");
			if (inputOffset < 0) throw new ArgumentOutOfRangeException("inputOffset", "Non-negative number required.");
			if (inputCount < 0 || inputCount > inputBuffer.Length) throw new ArgumentException("Value was invalid.");
			if (inputBuffer.Length - inputCount < inputOffset) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			if (_disposed) throw new ObjectDisposedException(null);
		}

		/// <summary>The hash of what is left of a stream, for the static HashData methods.</summary>
		internal static byte[] HashStream(HashAlgorithmName name, Stream source)
		{
			HashProvider provider = HashProvider.Create(name);
			byte[] buffer = new byte[4096];
			int read;
			while ((read = source.Read(buffer, 0, buffer.Length)) > 0) provider.Append(new ReadOnlySpan<byte>(buffer, 0, read));
			return provider.Finish();
		}

		public void Clear() => Dispose();

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing)
		{
			if (disposing) _disposed = true;
		}
	}

	/// <summary>A hash function with a key.</summary>
	public abstract class KeyedHashAlgorithm : HashAlgorithm
	{
		protected byte[] KeyValue = new byte[0];

		protected KeyedHashAlgorithm() { }

		/// <summary>The key; a copy, like in .NET.</summary>
		public virtual byte[] Key
		{
			get => (byte[])KeyValue.Clone();
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				KeyValue = (byte[])value.Clone();
			}
		}

		/// <summary>Deviation from .NET: there is no table of algorithms by name; this always throws. Use new HMACSHA256(key) and the like.</summary>
		public static new KeyedHashAlgorithm Create() => throw new PlatformNotSupportedException("KeyedHashAlgorithm.Create is not supported; create the algorithm by its type, like new HMACSHA256(key).");

		protected override void Dispose(bool disposing)
		{
			if (disposing) Array.Clear(KeyValue, 0, KeyValue.Length);
			base.Dispose(disposing);
		}
	}

	/// <summary>
	/// A message authentication code (RFC 2104): HMACSHA256 and its siblings.
	/// Deviation from .NET: the class cannot be derived from outside of the core library.
	/// </summary>
	public abstract class HMAC : KeyedHashAlgorithm
	{
		private readonly HashAlgorithmName _name;
		private HmacProvider _provider;

		private protected HMAC(HashAlgorithmName name, byte[] key)
		{
			if (key == null) throw new ArgumentNullException("key");
			_name = name;
			KeyValue = (byte[])key.Clone();
			_provider = new HmacProvider(name, key);
			HashSizeValue = _provider.HashSize * 8;
			BlockSizeValue = _provider.BlockSize;
		}

		/// <summary>The number of bytes the hash function works on at once.</summary>
		protected int BlockSizeValue;

		public string HashName => _name.Name!;

		public override byte[] Key
		{
			get => base.Key;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				if (State != 0) throw new CryptographicException("Hash key cannot be changed after the first write to the stream.");
				_provider.Clear();
				KeyValue = (byte[])value.Clone();
				_provider = new HmacProvider(_name, KeyValue);
			}
		}

		public override void Initialize() => _provider.Reset();
		protected override void HashCore(byte[] rgb, int ib, int cb) => _provider.Append(new ReadOnlySpan<byte>(rgb, ib, cb));
		protected override void HashCore(ReadOnlySpan<byte> source) => _provider.Append(source);
		protected override byte[] HashFinal() => _provider.Finish();

		protected override bool TryHashFinal(Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < _provider.HashSize)
			{
				bytesWritten = 0;
				return false;
			}
			_provider.Finish(destination);
			bytesWritten = _provider.HashSize;
			return true;
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing) _provider.Clear();
			base.Dispose(disposing);
		}
	}

	/// <summary>A hash or a message authentication code of data that arrives in pieces.</summary>
	public sealed class IncrementalHash : IDisposable
	{
		private readonly HashAlgorithmName _name;
		private HashProvider? _hash;
		private HmacProvider? _hmac;
		private bool _disposed;

		private IncrementalHash(HashAlgorithmName name, HashProvider? hash, HmacProvider? hmac)
		{
			_name = name;
			_hash = hash;
			_hmac = hmac;
		}

		public static IncrementalHash CreateHash(HashAlgorithmName hashAlgorithm) => new IncrementalHash(hashAlgorithm, HashProvider.Create(hashAlgorithm), null);

		public static IncrementalHash CreateHMAC(HashAlgorithmName hashAlgorithm, byte[] key)
		{
			if (key == null) throw new ArgumentNullException("key");
			return new IncrementalHash(hashAlgorithm, null, new HmacProvider(hashAlgorithm, key));
		}

		public static IncrementalHash CreateHMAC(HashAlgorithmName hashAlgorithm, ReadOnlySpan<byte> key) => new IncrementalHash(hashAlgorithm, null, new HmacProvider(hashAlgorithm, key));

		public HashAlgorithmName AlgorithmName => _name;

		/// <summary>The number of bytes of the result.</summary>
		public int HashLengthInBytes => _hash != null ? _hash.HashSize : _hmac != null ? _hmac.HashSize : 0;

		private void CheckDisposed()
		{
			if (_disposed) throw new ObjectDisposedException("IncrementalHash");
		}

		public void AppendData(byte[] data)
		{
			if (data == null) throw new ArgumentNullException("data");
			AppendData(new ReadOnlySpan<byte>(data));
		}

		public void AppendData(byte[] data, int offset, int count)
		{
			if (data == null) throw new ArgumentNullException("data");
			if (offset < 0) throw new ArgumentOutOfRangeException("offset", "Non-negative number required.");
			if (count < 0 || count > data.Length) throw new ArgumentOutOfRangeException("count");
			if (data.Length - count < offset) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			AppendData(new ReadOnlySpan<byte>(data, offset, count));
		}

		public void AppendData(ReadOnlySpan<byte> data)
		{
			CheckDisposed();
			if (_hash != null) _hash.Append(data);
			else _hmac!.Append(data);
		}

		/// <summary>The result for the data so far; the next data starts a new one.</summary>
		public byte[] GetHashAndReset()
		{
			CheckDisposed();
			return _hash != null ? _hash.Finish() : _hmac!.Finish();
		}

		public int GetHashAndReset(Span<byte> destination)
		{
			if (!TryGetHashAndReset(destination, out int written)) throw new ArgumentException("Destination is too short.", "destination");
			return written;
		}

		public bool TryGetHashAndReset(Span<byte> destination, out int bytesWritten)
		{
			CheckDisposed();
			int size = HashLengthInBytes;
			if (destination.Length < size)
			{
				bytesWritten = 0;
				return false;
			}
			if (_hash != null) _hash.Finish(destination);
			else _hmac!.Finish(destination);
			bytesWritten = size;
			return true;
		}

		/// <summary>The result for the data so far; more data can follow.</summary>
		public byte[] GetCurrentHash()
		{
			CheckDisposed();
			return _hash != null ? _hash.Duplicate().Finish() : _hmac!.Duplicate().Finish();
		}

		public int GetCurrentHash(Span<byte> destination)
		{
			if (!TryGetCurrentHash(destination, out int written)) throw new ArgumentException("Destination is too short.", "destination");
			return written;
		}

		public bool TryGetCurrentHash(Span<byte> destination, out int bytesWritten)
		{
			CheckDisposed();
			int size = HashLengthInBytes;
			if (destination.Length < size)
			{
				bytesWritten = 0;
				return false;
			}
			if (_hash != null) _hash.Duplicate().Finish(destination);
			else _hmac!.Duplicate().Finish(destination);
			bytesWritten = size;
			return true;
		}

		public void Dispose()
		{
			if (_disposed) return;
			_disposed = true;
			_hmac?.Clear();
			_hash?.Reset();
			_hmac = null;
			_hash = null;
		}
	}

	public static class CryptographicOperations
	{
		/// <summary>
		/// Whether two pieces of data are the same, in a time that depends on their lengths and not on where
		/// they differ, so that the time tells nothing about a secret one of them is.
		/// </summary>
		[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining | System.Runtime.CompilerServices.MethodImplOptions.NoOptimization)]
		public static bool FixedTimeEquals(ReadOnlySpan<byte> left, ReadOnlySpan<byte> right)
		{
			if (left.Length != right.Length) return false;

			int difference = 0;
			for (int i = 0; i != left.Length; ++i) difference |= left[i] ^ right[i];
			return difference == 0;
		}

		/// <summary>Fills memory that held a secret with zeros.</summary>
		[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining | System.Runtime.CompilerServices.MethodImplOptions.NoOptimization)]
		public static void ZeroMemory(Span<byte> buffer) => buffer.Clear();

		public static byte[] HashData(HashAlgorithmName hashAlgorithm, byte[] source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return HashData(hashAlgorithm, new ReadOnlySpan<byte>(source));
		}

		public static byte[] HashData(HashAlgorithmName hashAlgorithm, ReadOnlySpan<byte> source)
		{
			HashProvider provider = HashProvider.Create(hashAlgorithm);
			provider.Append(source);
			return provider.Finish();
		}

		public static byte[] HmacData(HashAlgorithmName hashAlgorithm, byte[] key, byte[] source)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (source == null) throw new ArgumentNullException("source");
			return HmacData(hashAlgorithm, new ReadOnlySpan<byte>(key), new ReadOnlySpan<byte>(source));
		}

		public static byte[] HmacData(HashAlgorithmName hashAlgorithm, ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
		{
			var provider = new HmacProvider(hashAlgorithm, key);
			provider.Append(source);
			byte[] code = provider.Finish();
			provider.Clear();
			return code;
		}
	}

	/// <summary>
	/// Random numbers nobody can guess, which keys, tokens and salts have to be made of (System.Random is
	/// not fit for that): those of <c>java.security.SecureRandom</c>.
	///
	/// Deviation from .NET: the class cannot be derived from outside of the core library.
	/// </summary>
	public abstract class RandomNumberGenerator : IDisposable
	{
		private protected RandomNumberGenerator() { }

		public static RandomNumberGenerator Create() => new SystemGenerator();

		private static IL2X.Java.Util.SecureRandom? s_source;

		// one for all threads: a SecureRandom of Java may be used by several at once
		private static IL2X.Java.Util.SecureRandom Source() => s_source ??= IL2X.Java.Util.SecureRandom.Create();

		/// <summary>Fills the memory with random bytes.</summary>
		public static void Fill(Span<byte> data)
		{
			if (data.Length == 0) return;
			byte[] bytes = new byte[data.Length];
			Source().NextBytes(bytes);
			new ReadOnlySpan<byte>(bytes).CopyTo(data);
		}

		public static byte[] GetBytes(int count)
		{
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			byte[] data = new byte[count];
			Fill(data);
			return data;
		}

		/// <summary>A random number from 0 up to, but not including, a limit; every number is as likely as every other.</summary>
		public static int GetInt32(int toExclusive)
		{
			if (toExclusive <= 0) throw new ArgumentOutOfRangeException("toExclusive", "Positive number required.");
			return GetInt32(0, toExclusive);
		}

		public static int GetInt32(int fromInclusive, int toExclusive)
		{
			if (fromInclusive >= toExclusive) throw new ArgumentException("Range of random number does not contain at least one possibility.");

			// the smallest mask that covers the range; numbers outside of the range are thrown away
			uint range = (uint)toExclusive - (uint)fromInclusive - 1;
			if (range == 0) return fromInclusive;

			uint mask = range;
			mask |= mask >> 1;
			mask |= mask >> 2;
			mask |= mask >> 4;
			mask |= mask >> 8;
			mask |= mask >> 16;

			uint result;
			do
			{
				byte[] four = new byte[4];
				Fill(four);
				uint value = four[0] | (uint)four[1] << 8 | (uint)four[2] << 16 | (uint)four[3] << 24;
				result = mask & value;
			}
			while (result > range);
			return (int)result + fromInclusive;
		}

		/// <summary>Random hexadecimal digits.</summary>
		public static string GetHexString(int stringLength, bool lowercase = false)
		{
			if (stringLength < 0) throw new ArgumentOutOfRangeException("stringLength", "Non-negative number required.");
			byte[] data = GetBytes((stringLength + 1) / 2);
			string digits = lowercase ? Convert.ToHexStringLower(data) : Convert.ToHexString(data);
			return digits.Length == stringLength ? digits : digits.Substring(0, stringLength);
		}

		/// <summary>Random characters, each one of the given choices.</summary>
		public static string GetString(ReadOnlySpan<char> choices, int length)
		{
			if (choices.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "choices");
			if (length < 0) throw new ArgumentOutOfRangeException("length", "Non-negative number required.");

			char[] text = new char[length];
			for (int i = 0; i != length; ++i) text[i] = choices[GetInt32(choices.Length)];
			return new string(text);
		}

		public virtual void GetBytes(byte[] data)
		{
			if (data == null) throw new ArgumentNullException("data");
			Fill(data);
		}

		public virtual void GetBytes(byte[] data, int offset, int count)
		{
			if (data == null) throw new ArgumentNullException("data");
			if (offset < 0) throw new ArgumentOutOfRangeException("offset", "Non-negative number required.");
			if (count < 0) throw new ArgumentOutOfRangeException("count", "Non-negative number required.");
			if (count > data.Length - offset) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			Fill(new Span<byte>(data, offset, count));
		}

		public virtual void GetBytes(Span<byte> data) => Fill(data);

		/// <summary>Random bytes none of which is 0.</summary>
		public virtual void GetNonZeroBytes(byte[] data)
		{
			if (data == null) throw new ArgumentNullException("data");
			GetNonZeroBytes(new Span<byte>(data));
		}

		public virtual void GetNonZeroBytes(Span<byte> data)
		{
			Fill(data);
			for (int i = 0; i != data.Length; ++i)
			{
				while (data[i] == 0) Fill(data.Slice(i, 1));
			}
		}

		public void Dispose()
		{
			Dispose(true);
			GC.SuppressFinalize(this);
		}

		protected virtual void Dispose(bool disposing) { }

		private sealed class SystemGenerator : RandomNumberGenerator
		{
		}
	}

	/// <summary>
	/// Keys made of passwords (PBKDF2, RFC 2898): what a password is stored as.
	/// Deviation from .NET: only the static Pbkdf2 methods exist.
	/// </summary>
	public static class Rfc2898DeriveBytes
	{
		public static byte[] Pbkdf2(byte[] password, byte[] salt, int iterations, HashAlgorithmName hashAlgorithm, int outputLength)
		{
			if (password == null) throw new ArgumentNullException("password");
			if (salt == null) throw new ArgumentNullException("salt");
			return Pbkdf2(new ReadOnlySpan<byte>(password), new ReadOnlySpan<byte>(salt), iterations, hashAlgorithm, outputLength);
		}

		public static byte[] Pbkdf2(string password, byte[] salt, int iterations, HashAlgorithmName hashAlgorithm, int outputLength)
		{
			if (password == null) throw new ArgumentNullException("password");
			if (salt == null) throw new ArgumentNullException("salt");
			return Pbkdf2(System.Text.Encoding.UTF8.GetBytes(password), salt, iterations, hashAlgorithm, outputLength);
		}

		public static byte[] Pbkdf2(ReadOnlySpan<byte> password, ReadOnlySpan<byte> salt, int iterations, HashAlgorithmName hashAlgorithm, int outputLength)
		{
			if (outputLength < 0) throw new ArgumentOutOfRangeException("outputLength", "Non-negative number required.");
			byte[] result = new byte[outputLength];
			Pbkdf2(password, salt, result, iterations, hashAlgorithm);
			return result;
		}

		public static void Pbkdf2(ReadOnlySpan<byte> password, ReadOnlySpan<byte> salt, Span<byte> destination, int iterations, HashAlgorithmName hashAlgorithm)
		{
			if (iterations <= 0) throw new ArgumentOutOfRangeException("iterations", "Positive number required.");

			var hmac = new HmacProvider(hashAlgorithm, password);
			int size = hmac.HashSize;
			byte[] block = new byte[size];
			byte[] sum = new byte[size];
			byte[] counter = new byte[4];

			int position = 0;
			for (uint index = 1; position < destination.Length; ++index)
			{
				counter[0] = (byte)(index >> 24);
				counter[1] = (byte)(index >> 16);
				counter[2] = (byte)(index >> 8);
				counter[3] = (byte)index;

				hmac.Append(salt);
				hmac.Append(counter);
				hmac.Finish(block);
				for (int i = 0; i != size; ++i) sum[i] = block[i];

				for (int round = 1; round < iterations; ++round)
				{
					hmac.Append(block);
					hmac.Finish(block);
					for (int i = 0; i != size; ++i) sum[i] ^= block[i];
				}

				int take = destination.Length - position;
				if (take > size) take = size;
				for (int i = 0; i != take; ++i) destination[position + i] = sum[i];
				position += take;
			}

			hmac.Clear();
			Array.Clear(block, 0, size);
			Array.Clear(sum, 0, size);
		}
	}
}
