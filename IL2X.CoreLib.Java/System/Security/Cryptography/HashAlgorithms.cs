namespace System.Security.Cryptography
{
	/// <summary>The SHA256 hash function. See <see cref="HashAlgorithm"/> for how IL2X computes hashes.</summary>
	public abstract class SHA256 : HashAlgorithm
	{
		/// <summary>The number of bits of a hash.</summary>
		public const int HashSizeInBits = 256;

		/// <summary>The number of bytes of a hash.</summary>
		public const int HashSizeInBytes = HashSizeInBits / 8;

		protected SHA256()
		{
			HashSizeValue = HashSizeInBits;
		}

		public static new SHA256 Create() => new Implementation();

		/// <summary>The hash of the data.</summary>
		public static byte[] HashData(byte[] source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return HashData(new ReadOnlySpan<byte>(source));
		}

		public static byte[] HashData(ReadOnlySpan<byte> source)
		{
			byte[] hash = new byte[HashSizeInBytes];
			HashProvider.HashData(HashAlgorithmName.SHA256, source, hash);
			return hash;
		}

		/// <summary>Stores the hash of the data and returns its size. The destination must have room for it.</summary>
		public static int HashData(ReadOnlySpan<byte> source, Span<byte> destination)
		{
			if (destination.Length < HashSizeInBytes) throw new ArgumentException("Destination is too short.", "destination");
			return HashProvider.HashData(HashAlgorithmName.SHA256, source, destination);
		}

		public static bool TryHashData(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < HashSizeInBytes)
			{
				bytesWritten = 0;
				return false;
			}
			bytesWritten = HashProvider.HashData(HashAlgorithmName.SHA256, source, destination);
			return true;
		}

		/// <summary>The hash of everything the stream has from its position on.</summary>
		public static byte[] HashData(System.IO.Stream source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return HashStream(HashAlgorithmName.SHA256, source);
		}

		private sealed class Implementation : SHA256
		{
			private readonly HashProvider _provider = HashProvider.Create(HashAlgorithmName.SHA256);

			public override void Initialize() => _provider.Reset();
			protected override void HashCore(byte[] array, int ibStart, int cbSize) => _provider.Append(new ReadOnlySpan<byte>(array, ibStart, cbSize));
			protected override void HashCore(ReadOnlySpan<byte> source) => _provider.Append(source);
			protected override byte[] HashFinal() => _provider.Finish();

			protected override bool TryHashFinal(Span<byte> destination, out int bytesWritten)
			{
				if (destination.Length < HashSizeInBytes)
				{
					bytesWritten = 0;
					return false;
				}
				_provider.Finish(destination);
				bytesWritten = HashSizeInBytes;
				return true;
			}
		}
	}

	/// <summary>The SHA1 hash function. See <see cref="HashAlgorithm"/> for how IL2X computes hashes.</summary>
	public abstract class SHA1 : HashAlgorithm
	{
		/// <summary>The number of bits of a hash.</summary>
		public const int HashSizeInBits = 160;

		/// <summary>The number of bytes of a hash.</summary>
		public const int HashSizeInBytes = HashSizeInBits / 8;

		protected SHA1()
		{
			HashSizeValue = HashSizeInBits;
		}

		public static new SHA1 Create() => new Implementation();

		/// <summary>The hash of the data.</summary>
		public static byte[] HashData(byte[] source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return HashData(new ReadOnlySpan<byte>(source));
		}

		public static byte[] HashData(ReadOnlySpan<byte> source)
		{
			byte[] hash = new byte[HashSizeInBytes];
			HashProvider.HashData(HashAlgorithmName.SHA1, source, hash);
			return hash;
		}

		/// <summary>Stores the hash of the data and returns its size. The destination must have room for it.</summary>
		public static int HashData(ReadOnlySpan<byte> source, Span<byte> destination)
		{
			if (destination.Length < HashSizeInBytes) throw new ArgumentException("Destination is too short.", "destination");
			return HashProvider.HashData(HashAlgorithmName.SHA1, source, destination);
		}

		public static bool TryHashData(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < HashSizeInBytes)
			{
				bytesWritten = 0;
				return false;
			}
			bytesWritten = HashProvider.HashData(HashAlgorithmName.SHA1, source, destination);
			return true;
		}

		/// <summary>The hash of everything the stream has from its position on.</summary>
		public static byte[] HashData(System.IO.Stream source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return HashStream(HashAlgorithmName.SHA1, source);
		}

		private sealed class Implementation : SHA1
		{
			private readonly HashProvider _provider = HashProvider.Create(HashAlgorithmName.SHA1);

			public override void Initialize() => _provider.Reset();
			protected override void HashCore(byte[] array, int ibStart, int cbSize) => _provider.Append(new ReadOnlySpan<byte>(array, ibStart, cbSize));
			protected override void HashCore(ReadOnlySpan<byte> source) => _provider.Append(source);
			protected override byte[] HashFinal() => _provider.Finish();

			protected override bool TryHashFinal(Span<byte> destination, out int bytesWritten)
			{
				if (destination.Length < HashSizeInBytes)
				{
					bytesWritten = 0;
					return false;
				}
				_provider.Finish(destination);
				bytesWritten = HashSizeInBytes;
				return true;
			}
		}
	}

	/// <summary>The SHA384 hash function. See <see cref="HashAlgorithm"/> for how IL2X computes hashes.</summary>
	public abstract class SHA384 : HashAlgorithm
	{
		/// <summary>The number of bits of a hash.</summary>
		public const int HashSizeInBits = 384;

		/// <summary>The number of bytes of a hash.</summary>
		public const int HashSizeInBytes = HashSizeInBits / 8;

		protected SHA384()
		{
			HashSizeValue = HashSizeInBits;
		}

		public static new SHA384 Create() => new Implementation();

		/// <summary>The hash of the data.</summary>
		public static byte[] HashData(byte[] source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return HashData(new ReadOnlySpan<byte>(source));
		}

		public static byte[] HashData(ReadOnlySpan<byte> source)
		{
			byte[] hash = new byte[HashSizeInBytes];
			HashProvider.HashData(HashAlgorithmName.SHA384, source, hash);
			return hash;
		}

		/// <summary>Stores the hash of the data and returns its size. The destination must have room for it.</summary>
		public static int HashData(ReadOnlySpan<byte> source, Span<byte> destination)
		{
			if (destination.Length < HashSizeInBytes) throw new ArgumentException("Destination is too short.", "destination");
			return HashProvider.HashData(HashAlgorithmName.SHA384, source, destination);
		}

		public static bool TryHashData(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < HashSizeInBytes)
			{
				bytesWritten = 0;
				return false;
			}
			bytesWritten = HashProvider.HashData(HashAlgorithmName.SHA384, source, destination);
			return true;
		}

		/// <summary>The hash of everything the stream has from its position on.</summary>
		public static byte[] HashData(System.IO.Stream source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return HashStream(HashAlgorithmName.SHA384, source);
		}

		private sealed class Implementation : SHA384
		{
			private readonly HashProvider _provider = HashProvider.Create(HashAlgorithmName.SHA384);

			public override void Initialize() => _provider.Reset();
			protected override void HashCore(byte[] array, int ibStart, int cbSize) => _provider.Append(new ReadOnlySpan<byte>(array, ibStart, cbSize));
			protected override void HashCore(ReadOnlySpan<byte> source) => _provider.Append(source);
			protected override byte[] HashFinal() => _provider.Finish();

			protected override bool TryHashFinal(Span<byte> destination, out int bytesWritten)
			{
				if (destination.Length < HashSizeInBytes)
				{
					bytesWritten = 0;
					return false;
				}
				_provider.Finish(destination);
				bytesWritten = HashSizeInBytes;
				return true;
			}
		}
	}

	/// <summary>The SHA512 hash function. See <see cref="HashAlgorithm"/> for how IL2X computes hashes.</summary>
	public abstract class SHA512 : HashAlgorithm
	{
		/// <summary>The number of bits of a hash.</summary>
		public const int HashSizeInBits = 512;

		/// <summary>The number of bytes of a hash.</summary>
		public const int HashSizeInBytes = HashSizeInBits / 8;

		protected SHA512()
		{
			HashSizeValue = HashSizeInBits;
		}

		public static new SHA512 Create() => new Implementation();

		/// <summary>The hash of the data.</summary>
		public static byte[] HashData(byte[] source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return HashData(new ReadOnlySpan<byte>(source));
		}

		public static byte[] HashData(ReadOnlySpan<byte> source)
		{
			byte[] hash = new byte[HashSizeInBytes];
			HashProvider.HashData(HashAlgorithmName.SHA512, source, hash);
			return hash;
		}

		/// <summary>Stores the hash of the data and returns its size. The destination must have room for it.</summary>
		public static int HashData(ReadOnlySpan<byte> source, Span<byte> destination)
		{
			if (destination.Length < HashSizeInBytes) throw new ArgumentException("Destination is too short.", "destination");
			return HashProvider.HashData(HashAlgorithmName.SHA512, source, destination);
		}

		public static bool TryHashData(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < HashSizeInBytes)
			{
				bytesWritten = 0;
				return false;
			}
			bytesWritten = HashProvider.HashData(HashAlgorithmName.SHA512, source, destination);
			return true;
		}

		/// <summary>The hash of everything the stream has from its position on.</summary>
		public static byte[] HashData(System.IO.Stream source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return HashStream(HashAlgorithmName.SHA512, source);
		}

		private sealed class Implementation : SHA512
		{
			private readonly HashProvider _provider = HashProvider.Create(HashAlgorithmName.SHA512);

			public override void Initialize() => _provider.Reset();
			protected override void HashCore(byte[] array, int ibStart, int cbSize) => _provider.Append(new ReadOnlySpan<byte>(array, ibStart, cbSize));
			protected override void HashCore(ReadOnlySpan<byte> source) => _provider.Append(source);
			protected override byte[] HashFinal() => _provider.Finish();

			protected override bool TryHashFinal(Span<byte> destination, out int bytesWritten)
			{
				if (destination.Length < HashSizeInBytes)
				{
					bytesWritten = 0;
					return false;
				}
				_provider.Finish(destination);
				bytesWritten = HashSizeInBytes;
				return true;
			}
		}
	}

	/// <summary>The MD5 hash function. See <see cref="HashAlgorithm"/> for how IL2X computes hashes.</summary>
	public abstract class MD5 : HashAlgorithm
	{
		/// <summary>The number of bits of a hash.</summary>
		public const int HashSizeInBits = 128;

		/// <summary>The number of bytes of a hash.</summary>
		public const int HashSizeInBytes = HashSizeInBits / 8;

		protected MD5()
		{
			HashSizeValue = HashSizeInBits;
		}

		public static new MD5 Create() => new Implementation();

		/// <summary>The hash of the data.</summary>
		public static byte[] HashData(byte[] source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return HashData(new ReadOnlySpan<byte>(source));
		}

		public static byte[] HashData(ReadOnlySpan<byte> source)
		{
			byte[] hash = new byte[HashSizeInBytes];
			HashProvider.HashData(HashAlgorithmName.MD5, source, hash);
			return hash;
		}

		/// <summary>Stores the hash of the data and returns its size. The destination must have room for it.</summary>
		public static int HashData(ReadOnlySpan<byte> source, Span<byte> destination)
		{
			if (destination.Length < HashSizeInBytes) throw new ArgumentException("Destination is too short.", "destination");
			return HashProvider.HashData(HashAlgorithmName.MD5, source, destination);
		}

		public static bool TryHashData(ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < HashSizeInBytes)
			{
				bytesWritten = 0;
				return false;
			}
			bytesWritten = HashProvider.HashData(HashAlgorithmName.MD5, source, destination);
			return true;
		}

		/// <summary>The hash of everything the stream has from its position on.</summary>
		public static byte[] HashData(System.IO.Stream source)
		{
			if (source == null) throw new ArgumentNullException("source");
			return HashStream(HashAlgorithmName.MD5, source);
		}

		private sealed class Implementation : MD5
		{
			private readonly HashProvider _provider = HashProvider.Create(HashAlgorithmName.MD5);

			public override void Initialize() => _provider.Reset();
			protected override void HashCore(byte[] array, int ibStart, int cbSize) => _provider.Append(new ReadOnlySpan<byte>(array, ibStart, cbSize));
			protected override void HashCore(ReadOnlySpan<byte> source) => _provider.Append(source);
			protected override byte[] HashFinal() => _provider.Finish();

			protected override bool TryHashFinal(Span<byte> destination, out int bytesWritten)
			{
				if (destination.Length < HashSizeInBytes)
				{
					bytesWritten = 0;
					return false;
				}
				_provider.Finish(destination);
				bytesWritten = HashSizeInBytes;
				return true;
			}
		}
	}

	/// <summary>A message authentication code made with SHA256 (HMAC, RFC 2104): a hash only the owners of the key can compute.</summary>
	public class HMACSHA256 : HMAC
	{
		/// <summary>The number of bits of a code.</summary>
		public const int HashSizeInBits = 256;

		/// <summary>The number of bytes of a code.</summary>
		public const int HashSizeInBytes = HashSizeInBits / 8;

		/// <summary>With a new random key of the size of a block of the hash function.</summary>
		public HMACSHA256() : this(RandomNumberGenerator.GetBytes(64))
		{
		}

		public HMACSHA256(byte[] key) : base(HashAlgorithmName.SHA256, key)
		{
		}

		/// <summary>The code of the data for a key.</summary>
		public static byte[] HashData(byte[] key, byte[] source)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (source == null) throw new ArgumentNullException("source");
			return HashData(new ReadOnlySpan<byte>(key), new ReadOnlySpan<byte>(source));
		}

		public static byte[] HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
		{
			byte[] code = new byte[HashSizeInBytes];
			HashData(key, source, code);
			return code;
		}

		/// <summary>Stores the code of the data and returns its size. The destination must have room for it.</summary>
		public static int HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source, Span<byte> destination)
		{
			if (destination.Length < HashSizeInBytes) throw new ArgumentException("Destination is too short.", "destination");
			var provider = new HmacProvider(HashAlgorithmName.SHA256, key);
			provider.Append(source);
			provider.Finish(destination);
			provider.Clear();
			return HashSizeInBytes;
		}

		public static bool TryHashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < HashSizeInBytes)
			{
				bytesWritten = 0;
				return false;
			}
			bytesWritten = HashData(key, source, destination);
			return true;
		}

		/// <summary>The code of everything the stream has from its position on.</summary>
		public static byte[] HashData(byte[] key, System.IO.Stream source)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (source == null) throw new ArgumentNullException("source");
			using (var hmac = new HMACSHA256(key)) return hmac.ComputeHash(source);
		}
	}

	/// <summary>A message authentication code made with SHA1 (HMAC, RFC 2104): a hash only the owners of the key can compute.</summary>
	public class HMACSHA1 : HMAC
	{
		/// <summary>The number of bits of a code.</summary>
		public const int HashSizeInBits = 160;

		/// <summary>The number of bytes of a code.</summary>
		public const int HashSizeInBytes = HashSizeInBits / 8;

		/// <summary>With a new random key of the size of a block of the hash function.</summary>
		public HMACSHA1() : this(RandomNumberGenerator.GetBytes(64))
		{
		}

		public HMACSHA1(byte[] key) : base(HashAlgorithmName.SHA1, key)
		{
		}

		/// <summary>The code of the data for a key.</summary>
		public static byte[] HashData(byte[] key, byte[] source)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (source == null) throw new ArgumentNullException("source");
			return HashData(new ReadOnlySpan<byte>(key), new ReadOnlySpan<byte>(source));
		}

		public static byte[] HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
		{
			byte[] code = new byte[HashSizeInBytes];
			HashData(key, source, code);
			return code;
		}

		/// <summary>Stores the code of the data and returns its size. The destination must have room for it.</summary>
		public static int HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source, Span<byte> destination)
		{
			if (destination.Length < HashSizeInBytes) throw new ArgumentException("Destination is too short.", "destination");
			var provider = new HmacProvider(HashAlgorithmName.SHA1, key);
			provider.Append(source);
			provider.Finish(destination);
			provider.Clear();
			return HashSizeInBytes;
		}

		public static bool TryHashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < HashSizeInBytes)
			{
				bytesWritten = 0;
				return false;
			}
			bytesWritten = HashData(key, source, destination);
			return true;
		}

		/// <summary>The code of everything the stream has from its position on.</summary>
		public static byte[] HashData(byte[] key, System.IO.Stream source)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (source == null) throw new ArgumentNullException("source");
			using (var hmac = new HMACSHA1(key)) return hmac.ComputeHash(source);
		}
	}

	/// <summary>A message authentication code made with SHA384 (HMAC, RFC 2104): a hash only the owners of the key can compute.</summary>
	public class HMACSHA384 : HMAC
	{
		/// <summary>The number of bits of a code.</summary>
		public const int HashSizeInBits = 384;

		/// <summary>The number of bytes of a code.</summary>
		public const int HashSizeInBytes = HashSizeInBits / 8;

		/// <summary>With a new random key of the size of a block of the hash function.</summary>
		public HMACSHA384() : this(RandomNumberGenerator.GetBytes(128))
		{
		}

		public HMACSHA384(byte[] key) : base(HashAlgorithmName.SHA384, key)
		{
		}

		/// <summary>The code of the data for a key.</summary>
		public static byte[] HashData(byte[] key, byte[] source)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (source == null) throw new ArgumentNullException("source");
			return HashData(new ReadOnlySpan<byte>(key), new ReadOnlySpan<byte>(source));
		}

		public static byte[] HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
		{
			byte[] code = new byte[HashSizeInBytes];
			HashData(key, source, code);
			return code;
		}

		/// <summary>Stores the code of the data and returns its size. The destination must have room for it.</summary>
		public static int HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source, Span<byte> destination)
		{
			if (destination.Length < HashSizeInBytes) throw new ArgumentException("Destination is too short.", "destination");
			var provider = new HmacProvider(HashAlgorithmName.SHA384, key);
			provider.Append(source);
			provider.Finish(destination);
			provider.Clear();
			return HashSizeInBytes;
		}

		public static bool TryHashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < HashSizeInBytes)
			{
				bytesWritten = 0;
				return false;
			}
			bytesWritten = HashData(key, source, destination);
			return true;
		}

		/// <summary>The code of everything the stream has from its position on.</summary>
		public static byte[] HashData(byte[] key, System.IO.Stream source)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (source == null) throw new ArgumentNullException("source");
			using (var hmac = new HMACSHA384(key)) return hmac.ComputeHash(source);
		}
	}

	/// <summary>A message authentication code made with SHA512 (HMAC, RFC 2104): a hash only the owners of the key can compute.</summary>
	public class HMACSHA512 : HMAC
	{
		/// <summary>The number of bits of a code.</summary>
		public const int HashSizeInBits = 512;

		/// <summary>The number of bytes of a code.</summary>
		public const int HashSizeInBytes = HashSizeInBits / 8;

		/// <summary>With a new random key of the size of a block of the hash function.</summary>
		public HMACSHA512() : this(RandomNumberGenerator.GetBytes(128))
		{
		}

		public HMACSHA512(byte[] key) : base(HashAlgorithmName.SHA512, key)
		{
		}

		/// <summary>The code of the data for a key.</summary>
		public static byte[] HashData(byte[] key, byte[] source)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (source == null) throw new ArgumentNullException("source");
			return HashData(new ReadOnlySpan<byte>(key), new ReadOnlySpan<byte>(source));
		}

		public static byte[] HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
		{
			byte[] code = new byte[HashSizeInBytes];
			HashData(key, source, code);
			return code;
		}

		/// <summary>Stores the code of the data and returns its size. The destination must have room for it.</summary>
		public static int HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source, Span<byte> destination)
		{
			if (destination.Length < HashSizeInBytes) throw new ArgumentException("Destination is too short.", "destination");
			var provider = new HmacProvider(HashAlgorithmName.SHA512, key);
			provider.Append(source);
			provider.Finish(destination);
			provider.Clear();
			return HashSizeInBytes;
		}

		public static bool TryHashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < HashSizeInBytes)
			{
				bytesWritten = 0;
				return false;
			}
			bytesWritten = HashData(key, source, destination);
			return true;
		}

		/// <summary>The code of everything the stream has from its position on.</summary>
		public static byte[] HashData(byte[] key, System.IO.Stream source)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (source == null) throw new ArgumentNullException("source");
			using (var hmac = new HMACSHA512(key)) return hmac.ComputeHash(source);
		}
	}

	/// <summary>A message authentication code made with MD5 (HMAC, RFC 2104): a hash only the owners of the key can compute.</summary>
	public class HMACMD5 : HMAC
	{
		/// <summary>The number of bits of a code.</summary>
		public const int HashSizeInBits = 128;

		/// <summary>The number of bytes of a code.</summary>
		public const int HashSizeInBytes = HashSizeInBits / 8;

		/// <summary>With a new random key of the size of a block of the hash function.</summary>
		public HMACMD5() : this(RandomNumberGenerator.GetBytes(64))
		{
		}

		public HMACMD5(byte[] key) : base(HashAlgorithmName.MD5, key)
		{
		}

		/// <summary>The code of the data for a key.</summary>
		public static byte[] HashData(byte[] key, byte[] source)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (source == null) throw new ArgumentNullException("source");
			return HashData(new ReadOnlySpan<byte>(key), new ReadOnlySpan<byte>(source));
		}

		public static byte[] HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source)
		{
			byte[] code = new byte[HashSizeInBytes];
			HashData(key, source, code);
			return code;
		}

		/// <summary>Stores the code of the data and returns its size. The destination must have room for it.</summary>
		public static int HashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source, Span<byte> destination)
		{
			if (destination.Length < HashSizeInBytes) throw new ArgumentException("Destination is too short.", "destination");
			var provider = new HmacProvider(HashAlgorithmName.MD5, key);
			provider.Append(source);
			provider.Finish(destination);
			provider.Clear();
			return HashSizeInBytes;
		}

		public static bool TryHashData(ReadOnlySpan<byte> key, ReadOnlySpan<byte> source, Span<byte> destination, out int bytesWritten)
		{
			if (destination.Length < HashSizeInBytes)
			{
				bytesWritten = 0;
				return false;
			}
			bytesWritten = HashData(key, source, destination);
			return true;
		}

		/// <summary>The code of everything the stream has from its position on.</summary>
		public static byte[] HashData(byte[] key, System.IO.Stream source)
		{
			if (key == null) throw new ArgumentNullException("key");
			if (source == null) throw new ArgumentNullException("source");
			using (var hmac = new HMACMD5(key)) return hmac.ComputeHash(source);
		}
	}
}
