namespace System.Security.Cryptography
{
	/// <summary>
	/// The hash functions themselves: plain code that works on blocks of bytes, the same on every JVM.
	/// Deviation from .NET, which calls the cryptography of the operating system: the results are the same,
	/// the speed is not (no processor instructions for SHA are used), and the code is not hardened against
	/// an attacker who can measure the machine it runs on.
	/// </summary>
	internal abstract class HashProvider
	{
		private readonly byte[] _block;
		private int _buffered;
		private ulong _length;

		protected HashProvider(int blockSize)
		{
			_block = new byte[blockSize];
		}

		/// <summary>The number of bytes the function works on at once: what HMAC pads its key to.</summary>
		internal int BlockSize => _block.Length;

		/// <summary>The number of bytes of a hash.</summary>
		internal abstract int HashSize { get; }

		protected abstract void Compress(ReadOnlySpan<byte> block);
		protected abstract void WriteHash(Span<byte> destination);
		protected abstract void ResetState();
		protected abstract HashProvider CreateCopy();

		/// <summary>MD5 counts its input with the low byte first; the SHA functions with the high byte first.</summary>
		protected virtual bool LittleEndianLength => false;

		internal static HashProvider Create(HashAlgorithmName name)
		{
			switch (name.Name)
			{
				case "SHA256": return new Sha256Provider();
				case "SHA1": return new Sha1Provider();
				case "SHA384": return new Sha512Provider(true);
				case "SHA512": return new Sha512Provider(false);
				case "MD5": return new Md5Provider();
				case null:
				case "": throw new ArgumentException("The hash algorithm name cannot be null or empty.", "hashAlgorithm");
				default: throw new CryptographicException("'" + name.Name + "' is not a known hash algorithm.");
			}
		}

		internal void Reset()
		{
			_buffered = 0;
			_length = 0;
			ResetState();
		}

		/// <summary>A provider with the same input so far, so that the hash of it can be told without ending it.</summary>
		internal HashProvider Duplicate()
		{
			HashProvider copy = CreateCopy();
			for (int i = 0; i != _buffered; ++i) copy._block[i] = _block[i];
			copy._buffered = _buffered;
			copy._length = _length;
			return copy;
		}

		internal void Append(ReadOnlySpan<byte> data)
		{
			int count = data.Length;
			if (count == 0) return;
			_length += (ulong)count;

			int blockSize = _block.Length;
			ReadOnlySpan<byte> source = data;
			{
				int position = 0;
				if (_buffered != 0)
				{
					int take = blockSize - _buffered;
					if (take > count) take = count;
					for (int i = 0; i != take; ++i) _block[_buffered + i] = source[i];
					_buffered += take;
					position = take;
					if (_buffered != blockSize) return;

					Compress(_block);
					_buffered = 0;
				}

				for (; count - position >= blockSize; position += blockSize) Compress(source.Slice(position));
				for (; position != count; ++position) _block[_buffered++] = source[position];
			}
		}

		/// <summary>Stores the hash of the input so far (<see cref="HashSize"/> bytes) and starts over.</summary>
		internal void Finish(Span<byte> destination)
		{
			if (destination.Length < HashSize) throw new ArgumentException("Destination is too short.", "destination");

			int blockSize = _block.Length;
			int lengthSize = blockSize / 8;
			ulong bits = _length << 3;

			byte[] block = _block;
			{
				block[_buffered++] = 0x80;
				if (_buffered > blockSize - lengthSize)
				{
					while (_buffered != blockSize) block[_buffered++] = 0;
					Compress(block);
					_buffered = 0;
				}
				while (_buffered != blockSize) block[_buffered++] = 0;

				if (LittleEndianLength)
				{
					for (int i = 0; i != 8; ++i) block[blockSize - 8 + i] = (byte)(bits >> (8 * i));
				}
				else
				{
					for (int i = 0; i != 8; ++i) block[blockSize - 1 - i] = (byte)(bits >> (8 * i));
					if (lengthSize == 16) block[blockSize - 9] = (byte)(_length >> 61);
				}
				Compress(block);
			}

			WriteHash(destination);
			Reset();
		}

		internal byte[] Finish()
		{
			byte[] hash = new byte[HashSize];
			Finish(hash);
			return hash;
		}

		/// <summary>The hash of one piece of data.</summary>
		internal static int HashData(HashAlgorithmName name, ReadOnlySpan<byte> source, Span<byte> destination)
		{
			HashProvider provider = Create(name);
			if (destination.Length < provider.HashSize) throw new ArgumentException("Destination is too short.", "destination");
			provider.Append(source);
			provider.Finish(destination);
			return provider.HashSize;
		}
	}

	internal sealed class Sha256Provider : HashProvider
	{
		private static readonly uint[] s_k =
		{
			0x428a2f98u, 0x71374491u, 0xb5c0fbcfu, 0xe9b5dba5u, 0x3956c25bu, 0x59f111f1u, 0x923f82a4u, 0xab1c5ed5u,
			0xd807aa98u, 0x12835b01u, 0x243185beu, 0x550c7dc3u, 0x72be5d74u, 0x80deb1feu, 0x9bdc06a7u, 0xc19bf174u,
			0xe49b69c1u, 0xefbe4786u, 0x0fc19dc6u, 0x240ca1ccu, 0x2de92c6fu, 0x4a7484aau, 0x5cb0a9dcu, 0x76f988dau,
			0x983e5152u, 0xa831c66du, 0xb00327c8u, 0xbf597fc7u, 0xc6e00bf3u, 0xd5a79147u, 0x06ca6351u, 0x14292967u,
			0x27b70a85u, 0x2e1b2138u, 0x4d2c6dfcu, 0x53380d13u, 0x650a7354u, 0x766a0abbu, 0x81c2c92eu, 0x92722c85u,
			0xa2bfe8a1u, 0xa81a664bu, 0xc24b8b70u, 0xc76c51a3u, 0xd192e819u, 0xd6990624u, 0xf40e3585u, 0x106aa070u,
			0x19a4c116u, 0x1e376c08u, 0x2748774cu, 0x34b0bcb5u, 0x391c0cb3u, 0x4ed8aa4au, 0x5b9cca4fu, 0x682e6ff3u,
			0x748f82eeu, 0x78a5636fu, 0x84c87814u, 0x8cc70208u, 0x90befffau, 0xa4506cebu, 0xbef9a3f7u, 0xc67178f2u
		};

		private readonly uint[] _state = new uint[8];
		private readonly uint[] _w = new uint[64];

		internal Sha256Provider() : base(64)
		{
			ResetState();
		}

		internal override int HashSize => 32;

		protected override void ResetState()
		{
			_state[0] = 0x6a09e667u;
			_state[1] = 0xbb67ae85u;
			_state[2] = 0x3c6ef372u;
			_state[3] = 0xa54ff53au;
			_state[4] = 0x510e527fu;
			_state[5] = 0x9b05688cu;
			_state[6] = 0x1f83d9abu;
			_state[7] = 0x5be0cd19u;
		}

		protected override HashProvider CreateCopy()
		{
			var copy = new Sha256Provider();
			for (int i = 0; i != 8; ++i) copy._state[i] = _state[i];
			return copy;
		}

		protected override void Compress(ReadOnlySpan<byte> block)
		{
			uint[] w = _w, k = s_k, state = _state;
			{
				for (int i = 0; i != 16; ++i)
				{
					int p = i * 4;
					w[i] = (uint)block[p] << 24 | (uint)block[p + 1] << 16 | (uint)block[p + 2] << 8 | block[p + 3];
				}
				for (int i = 16; i != 64; ++i)
				{
					uint w15 = w[i - 15];
					uint w2 = w[i - 2];
					uint s0 = (w15 >> 7 | w15 << 25) ^ (w15 >> 18 | w15 << 14) ^ (w15 >> 3);
					uint s1 = (w2 >> 17 | w2 << 15) ^ (w2 >> 19 | w2 << 13) ^ (w2 >> 10);
					w[i] = w[i - 16] + s0 + w[i - 7] + s1;
				}

				uint a = state[0], b = state[1], c = state[2], d = state[3], e = state[4], f = state[5], g = state[6], h = state[7];
				for (int i = 0; i != 64; ++i)
				{
					uint t1 = h + ((e >> 6 | e << 26) ^ (e >> 11 | e << 21) ^ (e >> 25 | e << 7)) + ((e & f) ^ (~e & g)) + k[i] + w[i];
					uint t2 = ((a >> 2 | a << 30) ^ (a >> 13 | a << 19) ^ (a >> 22 | a << 10)) + ((a & b) ^ (a & c) ^ (b & c));
					h = g;
					g = f;
					f = e;
					e = d + t1;
					d = c;
					c = b;
					b = a;
					a = t1 + t2;
				}

				state[0] += a;
				state[1] += b;
				state[2] += c;
				state[3] += d;
				state[4] += e;
				state[5] += f;
				state[6] += g;
				state[7] += h;
			}
		}

		protected override void WriteHash(Span<byte> destination)
		{
			for (int i = 0; i != 8; ++i)
			{
				uint word = _state[i];
				destination[i * 4] = (byte)(word >> 24);
				destination[i * 4 + 1] = (byte)(word >> 16);
				destination[i * 4 + 2] = (byte)(word >> 8);
				destination[i * 4 + 3] = (byte)word;
			}
		}
	}

	/// <summary>SHA-512, and SHA-384, which is the same function with other start values and a shorter result.</summary>
	internal sealed class Sha512Provider : HashProvider
	{
		private static readonly ulong[] s_k =
		{
			0x428a2f98d728ae22ul, 0x7137449123ef65cdul, 0xb5c0fbcfec4d3b2ful, 0xe9b5dba58189dbbcul,
			0x3956c25bf348b538ul, 0x59f111f1b605d019ul, 0x923f82a4af194f9bul, 0xab1c5ed5da6d8118ul,
			0xd807aa98a3030242ul, 0x12835b0145706fbeul, 0x243185be4ee4b28cul, 0x550c7dc3d5ffb4e2ul,
			0x72be5d74f27b896ful, 0x80deb1fe3b1696b1ul, 0x9bdc06a725c71235ul, 0xc19bf174cf692694ul,
			0xe49b69c19ef14ad2ul, 0xefbe4786384f25e3ul, 0x0fc19dc68b8cd5b5ul, 0x240ca1cc77ac9c65ul,
			0x2de92c6f592b0275ul, 0x4a7484aa6ea6e483ul, 0x5cb0a9dcbd41fbd4ul, 0x76f988da831153b5ul,
			0x983e5152ee66dfabul, 0xa831c66d2db43210ul, 0xb00327c898fb213ful, 0xbf597fc7beef0ee4ul,
			0xc6e00bf33da88fc2ul, 0xd5a79147930aa725ul, 0x06ca6351e003826ful, 0x142929670a0e6e70ul,
			0x27b70a8546d22ffcul, 0x2e1b21385c26c926ul, 0x4d2c6dfc5ac42aedul, 0x53380d139d95b3dful,
			0x650a73548baf63deul, 0x766a0abb3c77b2a8ul, 0x81c2c92e47edaee6ul, 0x92722c851482353bul,
			0xa2bfe8a14cf10364ul, 0xa81a664bbc423001ul, 0xc24b8b70d0f89791ul, 0xc76c51a30654be30ul,
			0xd192e819d6ef5218ul, 0xd69906245565a910ul, 0xf40e35855771202aul, 0x106aa07032bbd1b8ul,
			0x19a4c116b8d2d0c8ul, 0x1e376c085141ab53ul, 0x2748774cdf8eeb99ul, 0x34b0bcb5e19b48a8ul,
			0x391c0cb3c5c95a63ul, 0x4ed8aa4ae3418acbul, 0x5b9cca4f7763e373ul, 0x682e6ff3d6b2b8a3ul,
			0x748f82ee5defb2fcul, 0x78a5636f43172f60ul, 0x84c87814a1f0ab72ul, 0x8cc702081a6439ecul,
			0x90befffa23631e28ul, 0xa4506cebde82bde9ul, 0xbef9a3f7b2c67915ul, 0xc67178f2e372532bul,
			0xca273eceea26619cul, 0xd186b8c721c0c207ul, 0xeada7dd6cde0eb1eul, 0xf57d4f7fee6ed178ul,
			0x06f067aa72176fbaul, 0x0a637dc5a2c898a6ul, 0x113f9804bef90daeul, 0x1b710b35131c471bul,
			0x28db77f523047d84ul, 0x32caab7b40c72493ul, 0x3c9ebe0a15c9bebcul, 0x431d67c49c100d4cul,
			0x4cc5d4becb3e42b6ul, 0x597f299cfc657e2aul, 0x5fcb6fab3ad6faecul, 0x6c44198c4a475817ul
		};

		private readonly ulong[] _state = new ulong[8];
		private readonly ulong[] _w = new ulong[80];
		private readonly bool _short;

		internal Sha512Provider(bool sha384) : base(128)
		{
			_short = sha384;
			ResetState();
		}

		internal override int HashSize => _short ? 48 : 64;

		protected override void ResetState()
		{
			if (_short)
			{
				_state[0] = 0xcbbb9d5dc1059ed8ul;
				_state[1] = 0x629a292a367cd507ul;
				_state[2] = 0x9159015a3070dd17ul;
				_state[3] = 0x152fecd8f70e5939ul;
				_state[4] = 0x67332667ffc00b31ul;
				_state[5] = 0x8eb44a8768581511ul;
				_state[6] = 0xdb0c2e0d64f98fa7ul;
				_state[7] = 0x47b5481dbefa4fa4ul;
			}
			else
			{
				_state[0] = 0x6a09e667f3bcc908ul;
				_state[1] = 0xbb67ae8584caa73bul;
				_state[2] = 0x3c6ef372fe94f82bul;
				_state[3] = 0xa54ff53a5f1d36f1ul;
				_state[4] = 0x510e527fade682d1ul;
				_state[5] = 0x9b05688c2b3e6c1ful;
				_state[6] = 0x1f83d9abfb41bd6bul;
				_state[7] = 0x5be0cd19137e2179ul;
			}
		}

		protected override HashProvider CreateCopy()
		{
			var copy = new Sha512Provider(_short);
			for (int i = 0; i != 8; ++i) copy._state[i] = _state[i];
			return copy;
		}

		protected override void Compress(ReadOnlySpan<byte> block)
		{
			ulong[] w = _w, k = s_k, state = _state;
			{
				for (int i = 0; i != 16; ++i)
				{
					int p = i * 8;
					w[i] = (ulong)block[p] << 56 | (ulong)block[p + 1] << 48 | (ulong)block[p + 2] << 40 | (ulong)block[p + 3] << 32 | (ulong)block[p + 4] << 24 | (ulong)block[p + 5] << 16 | (ulong)block[p + 6] << 8 | block[p + 7];
				}
				for (int i = 16; i != 80; ++i)
				{
					ulong w15 = w[i - 15];
					ulong w2 = w[i - 2];
					ulong s0 = (w15 >> 1 | w15 << 63) ^ (w15 >> 8 | w15 << 56) ^ (w15 >> 7);
					ulong s1 = (w2 >> 19 | w2 << 45) ^ (w2 >> 61 | w2 << 3) ^ (w2 >> 6);
					w[i] = w[i - 16] + s0 + w[i - 7] + s1;
				}

				ulong a = state[0], b = state[1], c = state[2], d = state[3], e = state[4], f = state[5], g = state[6], h = state[7];
				for (int i = 0; i != 80; ++i)
				{
					ulong t1 = h + ((e >> 14 | e << 50) ^ (e >> 18 | e << 46) ^ (e >> 41 | e << 23)) + ((e & f) ^ (~e & g)) + k[i] + w[i];
					ulong t2 = ((a >> 28 | a << 36) ^ (a >> 34 | a << 30) ^ (a >> 39 | a << 25)) + ((a & b) ^ (a & c) ^ (b & c));
					h = g;
					g = f;
					f = e;
					e = d + t1;
					d = c;
					c = b;
					b = a;
					a = t1 + t2;
				}

				state[0] += a;
				state[1] += b;
				state[2] += c;
				state[3] += d;
				state[4] += e;
				state[5] += f;
				state[6] += g;
				state[7] += h;
			}
		}

		protected override void WriteHash(Span<byte> destination)
		{
			int words = _short ? 6 : 8;
			for (int i = 0; i != words; ++i)
			{
				ulong word = _state[i];
				for (int j = 0; j != 8; ++j) destination[i * 8 + j] = (byte)(word >> (56 - 8 * j));
			}
		}
	}

	internal sealed class Sha1Provider : HashProvider
	{
		private readonly uint[] _state = new uint[5];
		private readonly uint[] _w = new uint[80];

		internal Sha1Provider() : base(64)
		{
			ResetState();
		}

		internal override int HashSize => 20;

		protected override void ResetState()
		{
			_state[0] = 0x67452301u;
			_state[1] = 0xefcdab89u;
			_state[2] = 0x98badcfeu;
			_state[3] = 0x10325476u;
			_state[4] = 0xc3d2e1f0u;
		}

		protected override HashProvider CreateCopy()
		{
			var copy = new Sha1Provider();
			for (int i = 0; i != 5; ++i) copy._state[i] = _state[i];
			return copy;
		}

		protected override void Compress(ReadOnlySpan<byte> block)
		{
			uint[] w = _w, state = _state;
			{
				for (int i = 0; i != 16; ++i)
				{
					int p = i * 4;
					w[i] = (uint)block[p] << 24 | (uint)block[p + 1] << 16 | (uint)block[p + 2] << 8 | block[p + 3];
				}
				for (int i = 16; i != 80; ++i)
				{
					uint mixed = w[i - 3] ^ w[i - 8] ^ w[i - 14] ^ w[i - 16];
					w[i] = mixed << 1 | mixed >> 31;
				}

				uint a = state[0], b = state[1], c = state[2], d = state[3], e = state[4];
				for (int i = 0; i != 80; ++i)
				{
					uint f;
					uint k;
					if (i < 20)
					{
						f = (b & c) | (~b & d);
						k = 0x5a827999u;
					}
					else if (i < 40)
					{
						f = b ^ c ^ d;
						k = 0x6ed9eba1u;
					}
					else if (i < 60)
					{
						f = (b & c) | (b & d) | (c & d);
						k = 0x8f1bbcdcu;
					}
					else
					{
						f = b ^ c ^ d;
						k = 0xca62c1d6u;
					}

					uint next = (a << 5 | a >> 27) + f + e + k + w[i];
					e = d;
					d = c;
					c = b << 30 | b >> 2;
					b = a;
					a = next;
				}

				state[0] += a;
				state[1] += b;
				state[2] += c;
				state[3] += d;
				state[4] += e;
			}
		}

		protected override void WriteHash(Span<byte> destination)
		{
			for (int i = 0; i != 5; ++i)
			{
				uint word = _state[i];
				destination[i * 4] = (byte)(word >> 24);
				destination[i * 4 + 1] = (byte)(word >> 16);
				destination[i * 4 + 2] = (byte)(word >> 8);
				destination[i * 4 + 3] = (byte)word;
			}
		}
	}

	internal sealed class Md5Provider : HashProvider
	{
		private static readonly uint[] s_k =
		{
			0xd76aa478u, 0xe8c7b756u, 0x242070dbu, 0xc1bdceeeu, 0xf57c0fafu, 0x4787c62au, 0xa8304613u, 0xfd469501u,
			0x698098d8u, 0x8b44f7afu, 0xffff5bb1u, 0x895cd7beu, 0x6b901122u, 0xfd987193u, 0xa679438eu, 0x49b40821u,
			0xf61e2562u, 0xc040b340u, 0x265e5a51u, 0xe9b6c7aau, 0xd62f105du, 0x02441453u, 0xd8a1e681u, 0xe7d3fbc8u,
			0x21e1cde6u, 0xc33707d6u, 0xf4d50d87u, 0x455a14edu, 0xa9e3e905u, 0xfcefa3f8u, 0x676f02d9u, 0x8d2a4c8au,
			0xfffa3942u, 0x8771f681u, 0x6d9d6122u, 0xfde5380cu, 0xa4beea44u, 0x4bdecfa9u, 0xf6bb4b60u, 0xbebfbc70u,
			0x289b7ec6u, 0xeaa127fau, 0xd4ef3085u, 0x04881d05u, 0xd9d4d039u, 0xe6db99e5u, 0x1fa27cf8u, 0xc4ac5665u,
			0xf4292244u, 0x432aff97u, 0xab9423a7u, 0xfc93a039u, 0x655b59c3u, 0x8f0ccc92u, 0xffeff47du, 0x85845dd1u,
			0x6fa87e4fu, 0xfe2ce6e0u, 0xa3014314u, 0x4e0811a1u, 0xf7537e82u, 0xbd3af235u, 0x2ad7d2bbu, 0xeb86d391u
		};

		private static readonly byte[] s_shifts =
		{
			7, 12, 17, 22, 7, 12, 17, 22, 7, 12, 17, 22, 7, 12, 17, 22,
			5, 9, 14, 20, 5, 9, 14, 20, 5, 9, 14, 20, 5, 9, 14, 20,
			4, 11, 16, 23, 4, 11, 16, 23, 4, 11, 16, 23, 4, 11, 16, 23,
			6, 10, 15, 21, 6, 10, 15, 21, 6, 10, 15, 21, 6, 10, 15, 21
		};

		private readonly uint[] _state = new uint[4];
		private readonly uint[] _m = new uint[16];

		internal Md5Provider() : base(64)
		{
			ResetState();
		}

		internal override int HashSize => 16;
		protected override bool LittleEndianLength => true;

		protected override void ResetState()
		{
			_state[0] = 0x67452301u;
			_state[1] = 0xefcdab89u;
			_state[2] = 0x98badcfeu;
			_state[3] = 0x10325476u;
		}

		protected override HashProvider CreateCopy()
		{
			var copy = new Md5Provider();
			for (int i = 0; i != 4; ++i) copy._state[i] = _state[i];
			return copy;
		}

		protected override void Compress(ReadOnlySpan<byte> block)
		{
			uint[] m = _m, k = s_k, state = _state;
			byte[] shifts = s_shifts;
			{
				for (int i = 0; i != 16; ++i)
				{
					int p = i * 4;
					m[i] = block[p] | (uint)block[p + 1] << 8 | (uint)block[p + 2] << 16 | (uint)block[p + 3] << 24;
				}

				uint a = state[0], b = state[1], c = state[2], d = state[3];
				for (int i = 0; i != 64; ++i)
				{
					uint f;
					int g;
					if (i < 16)
					{
						f = (b & c) | (~b & d);
						g = i;
					}
					else if (i < 32)
					{
						f = (d & b) | (~d & c);
						g = (5 * i + 1) & 15;
					}
					else if (i < 48)
					{
						f = b ^ c ^ d;
						g = (3 * i + 5) & 15;
					}
					else
					{
						f = c ^ (b | ~d);
						g = (7 * i) & 15;
					}

					f = f + a + k[i] + m[g];
					a = d;
					d = c;
					c = b;
					int shift = shifts[i];
					b += f << shift | f >> (32 - shift);
				}

				state[0] += a;
				state[1] += b;
				state[2] += c;
				state[3] += d;
			}
		}

		protected override void WriteHash(Span<byte> destination)
		{
			for (int i = 0; i != 4; ++i)
			{
				uint word = _state[i];
				destination[i * 4] = (byte)word;
				destination[i * 4 + 1] = (byte)(word >> 8);
				destination[i * 4 + 2] = (byte)(word >> 16);
				destination[i * 4 + 3] = (byte)(word >> 24);
			}
		}
	}

	/// <summary>HMAC (RFC 2104) on top of one of the hash functions.</summary>
	internal sealed class HmacProvider
	{
		private readonly HashProvider _hash;
		private readonly byte[] _inner;
		private readonly byte[] _outer;

		internal HmacProvider(HashAlgorithmName name, ReadOnlySpan<byte> key)
		{
			_hash = HashProvider.Create(name);
			int blockSize = _hash.BlockSize;
			_inner = new byte[blockSize];
			_outer = new byte[blockSize];

			// a key longer than a block is replaced by its hash
			if (key.Length > blockSize)
			{
				_hash.Append(key);
				_hash.Finish(_inner);
			}
			else
			{
				key.CopyTo(_inner);
			}

			for (int i = 0; i != blockSize; ++i)
			{
				byte value = _inner[i];
				_inner[i] = (byte)(value ^ 0x36);
				_outer[i] = (byte)(value ^ 0x5c);
			}
			_hash.Append(_inner);
		}

		private HmacProvider(HmacProvider other)
		{
			_hash = other._hash.Duplicate();
			_inner = other._inner;
			_outer = other._outer;
		}

		internal int HashSize => _hash.HashSize;
		internal int BlockSize => _hash.BlockSize;

		internal HmacProvider Duplicate() => new HmacProvider(this);

		internal void Append(ReadOnlySpan<byte> data) => _hash.Append(data);

		internal void Reset()
		{
			_hash.Reset();
			_hash.Append(_inner);
		}

		/// <summary>Stores the code of the input so far and starts over with the same key.</summary>
		internal void Finish(Span<byte> destination)
		{
			int size = _hash.HashSize;
			if (destination.Length < size) throw new ArgumentException("Destination is too short.", "destination");

			Span<byte> inner = new byte[64];
			inner = inner.Slice(0, size);
			_hash.Finish(inner);
			_hash.Append(_outer);
			_hash.Append(inner);
			_hash.Finish(destination);
			_hash.Append(_inner);
			inner.Clear();
		}

		internal byte[] Finish()
		{
			byte[] code = new byte[_hash.HashSize];
			Finish(code);
			return code;
		}

		/// <summary>Forgets the key.</summary>
		internal void Clear()
		{
			Array.Clear(_inner, 0, _inner.Length);
			Array.Clear(_outer, 0, _outer.Length);
			_hash.Reset();
		}
	}
}
