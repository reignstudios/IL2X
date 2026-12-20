using System.Runtime.CompilerServices;
using IL2X.Runtime;

namespace System.IO
{
	/// <summary>
	/// A file, read and written through one buffer that holds either data read ahead or data not written yet.
	/// Deviations from .NET:
	/// - Files are reached through the C library of the target (il2x_file.c): <see cref="FileShare"/> has no
	///   effect, Flush(true) cannot force data onto the disk, and positions are limited to what the platform's
	///   C library supports (64 bits on Windows and POSIX systems).
	/// - Paths are used as given, relative to the current directory of the process; <see cref="Name"/> and
	///   exception messages show them unchanged instead of as full paths.
	/// - A missing directory is only told apart from a missing file when the file is to be created.
	/// - A stream that is not disposed is not flushed when the program ends: the class has no finalizer.
	/// - The asynchronous operations are the synchronous ones: they are complete when the call returns
	///   (see AsyncIO.cs), and <see cref="IsAsync"/> is always false.
	/// - No file handles, FileOptions or locking.
	/// </summary>
	public unsafe class FileStream : Stream
	{
		internal const int DefaultBufferSize = 4096;

		private void* _handle; // the native file, null when closed
		private readonly string _name;
		private readonly bool _canRead;
		private readonly bool _canWrite;
		private readonly bool _canSeek;
		private readonly int _bufferSize;
		private readonly long _appendStart; // FileMode.Append: where the file ended when it was opened, otherwise -1

		// Either bytes [_readPosition, _readLength) of the buffer are read ahead, or its first _writePosition bytes
		// wait to be written, never both. The write buffer is written as soon as it is full, so there is always room.
		private byte[]? _buffer;
		private int _readPosition;
		private int _readLength;
		private int _writePosition;

		// Position of the native file: behind the data read ahead, at the start of the data waiting to be written.
		private long _filePosition;

		public FileStream(string path, FileMode mode)
			: this(path, mode, mode == FileMode.Append ? FileAccess.Write : FileAccess.ReadWrite, FileShare.Read, DefaultBufferSize)
		{
		}

		public FileStream(string path, FileMode mode, FileAccess access)
			: this(path, mode, access, FileShare.Read, DefaultBufferSize)
		{
		}

		public FileStream(string path, FileMode mode, FileAccess access, FileShare share)
			: this(path, mode, access, share, DefaultBufferSize)
		{
		}

		/// <param name="bufferSize">Size of the buffer in bytes; 0 or 1 turns buffering off.</param>
		public FileStream(string path, FileMode mode, FileAccess access, FileShare share, int bufferSize)
		{
			if (path == null) throw new ArgumentNullException("path");
			if (path.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "path");
			if (path.IndexOf('\0') >= 0) throw new ArgumentException("Null character in path.", "path");
			if (mode < FileMode.CreateNew || mode > FileMode.Append) throw new ArgumentOutOfRangeException("mode", "Enum value was out of legal range.");
			if (access < FileAccess.Read || access > FileAccess.ReadWrite) throw new ArgumentOutOfRangeException("access", "Enum value was out of legal range.");
			if ((share & ~(FileShare.ReadWrite | FileShare.Delete | FileShare.Inheritable)) != 0) throw new ArgumentOutOfRangeException("share", "Enum value was out of legal range.");
			if (bufferSize < 0) throw new ArgumentOutOfRangeException("bufferSize", "Non-negative number required.");

			if ((access & FileAccess.Write) == 0 && mode != FileMode.Open && mode != FileMode.OpenOrCreate)
			{
				// these modes change the file, which needs write access
				throw new ArgumentException("Combining FileMode: " + ModeName(mode) + " with FileAccess: Read is invalid.", "access");
			}
			if ((access & FileAccess.Read) != 0 && mode == FileMode.Append)
			{
				throw new ArgumentException("Append access can be requested only in write-only mode.", "access");
			}

			void* handle;
			int status;
			fixed (char* chars = &path.GetRawStringData())
			{
				status = RuntimeNative.FileOpen(chars, path.Length, (int)mode, (int)access, &handle);
			}
			if (status != FileStatus.Ok) throw File.CreateException(status, path, mode != FileMode.Open && mode != FileMode.Truncate);

			_handle = handle;
			_name = path;
			_canRead = (access & FileAccess.Read) != 0;
			_canWrite = (access & FileAccess.Write) != 0;
			_bufferSize = bufferSize > 1 ? bufferSize : 1;

			// devices and pipes cannot tell where they are
			long position = RuntimeNative.FileSeek(handle, 0, (int)SeekOrigin.Current);
			_canSeek = position >= 0;
			_filePosition = _canSeek ? position : 0;
			_appendStart = mode == FileMode.Append && _canSeek ? position : -1;
		}

		private static string ModeName(FileMode mode)
		{
			switch (mode)
			{
				case FileMode.CreateNew: return "CreateNew";
				case FileMode.Create: return "Create";
				case FileMode.Truncate: return "Truncate";
				case FileMode.Append: return "Append";
				case FileMode.OpenOrCreate: return "OpenOrCreate";
				default: return "Open";
			}
		}

		/// <summary>The path the stream was opened with. Deviation from .NET: not made absolute.</summary>
		public virtual string Name => _name;

		public override bool CanRead => _canRead && _handle != null;
		public override bool CanWrite => _canWrite && _handle != null;
		public override bool CanSeek => _canSeek && _handle != null;

		/// <summary>Always false: the asynchronous operations are the synchronous ones (see AsyncIO.cs).</summary>
		public virtual bool IsAsync => false;

		public override long Length
		{
			get
			{
				EnsureCanSeek();
				long length = RuntimeNative.FileLength(_handle);
				if (length < 0) throw new IOException("The length of '" + _name + "' could not be determined.");

				// data waiting in the buffer may extend the file
				if (_writePosition != 0 && _filePosition + _writePosition > length) length = _filePosition + _writePosition;
				return length;
			}
		}

		public override long Position
		{
			get
			{
				EnsureCanSeek();
				return _filePosition - _readLength + _readPosition + _writePosition;
			}
			set
			{
				if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
				Seek(value, SeekOrigin.Begin);
			}
		}

		public override long Seek(long offset, SeekOrigin origin)
		{
			if (origin < SeekOrigin.Begin || origin > SeekOrigin.End) throw new ArgumentException("Invalid seek origin.", "origin");
			EnsureCanSeek();

			long target = offset;
			if (origin == SeekOrigin.Current) target += _filePosition - _readLength + _readPosition + _writePosition;
			else if (origin == SeekOrigin.End) target += Length;

			if (target < 0) throw new IOException("An attempt was made to move the position before the beginning of the file.");
			if (target < _appendStart) throw new IOException("Unable seek backward to overwrite data that previously existed in a file opened in Append mode.");

			if (_readLength != 0)
			{
				// stay in the data read ahead when the target is part of it
				long bufferStart = _filePosition - _readLength;
				if (target >= bufferStart && target <= _filePosition)
				{
					_readPosition = (int)(target - bufferStart);
					return target;
				}
				_readPosition = 0;
				_readLength = 0;
			}
			else if (_writePosition != 0)
			{
				FlushWrite();
			}

			if (target != _filePosition) SeekCore(target);
			return target;
		}

		public override void SetLength(long value)
		{
			if (value < 0) throw new ArgumentOutOfRangeException("value", "Non-negative number required.");
			EnsureCanSeek();
			if (!_canWrite) throw new NotSupportedException("Stream does not support writing.");
			if (value < _appendStart) throw new IOException("Unable to truncate data that previously existed in a file opened in Append mode.");

			long position = _filePosition - _readLength + _readPosition + _writePosition;
			if (_writePosition != 0) FlushWrite();
			_readPosition = 0;
			_readLength = 0;

			int status = RuntimeNative.FileSetLength(_handle, value);
			if (status == FileStatus.Unsupported) throw new NotSupportedException("The length of a file cannot be changed on this platform.");
			if (status != FileStatus.Ok) throw new IOException("The length of '" + _name + "' could not be changed.");

			// the position stays where it was unless the file ends before it now
			SeekCore(position < value ? position : value);
		}

		public override int ReadByte()
		{
			if (_readPosition == _readLength && !FillReadBuffer()) return -1;
			return _buffer![_readPosition++];
		}

		public override int Read(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			EnsureCanRead();

			int available = _readLength - _readPosition;
			bool endReached = false;
			if (available == 0)
			{
				if (count == 0) return 0;
				if (count >= _bufferSize)
				{
					// nothing read ahead and the caller's buffer is at least as large as ours: read straight into it
					if (_writePosition != 0) FlushWrite();
					_readPosition = 0;
					_readLength = 0;
					return ReadCore(buffer, offset, count);
				}
				if (!FillReadBuffer()) return 0;
				available = _readLength;

				// less than was asked for: the end of the file, or a device that has no more at the moment
				endReached = available < _bufferSize;
			}

			int copied = count < available ? count : available;
			Array.Copy(_buffer!, _readPosition, buffer, offset, copied);
			_readPosition += copied;

			// Like .NET: a file gives the caller everything it asked for unless it ends before, so the rest is
			// read straight into the caller's buffer. Devices (pipes, the console) hand out what is there
			// instead, because reading again could wait for data that never comes.
			if (copied < count && _canSeek && !endReached)
			{
				_readPosition = 0;
				_readLength = 0;
				copied += ReadCore(buffer, offset + copied, count - copied);
			}
			return copied;
		}

		public override void WriteByte(byte value)
		{
			if (_writePosition == 0) PrepareWrite();
			_buffer![_writePosition++] = value;
			if (_writePosition == _bufferSize) FlushWrite();
		}

		public override void Write(byte[] buffer, int offset, int count)
		{
			ValidateBufferArguments(buffer, offset, count);
			if (_writePosition == 0) PrepareWrite();

			int space = _bufferSize - _writePosition;
			if (count >= space)
			{
				if (_writePosition != 0)
				{
					// complete the buffer and write it
					Array.Copy(buffer, offset, _buffer!, _writePosition, space);
					_writePosition = _bufferSize;
					FlushWrite();
					offset += space;
					count -= space;
				}
				if (count >= _bufferSize)
				{
					// more than the buffer holds: write it directly
					WriteCore(buffer, offset, count);
					return;
				}
			}

			if (count != 0)
			{
				Array.Copy(buffer, offset, _buffer!, _writePosition, count);
				_writePosition += count;
			}
		}

		public override void Flush() => Flush(false);

		/// <summary>
		/// Writes buffered data to the file.
		/// Deviation from .NET: <paramref name="flushToDisk"/> has no effect, the C library cannot force data onto the disk.
		/// </summary>
		public virtual void Flush(bool flushToDisk)
		{
			EnsureOpen();
			if (_writePosition != 0) FlushWrite();
			else if (_readLength != 0) FlushRead();

			if (_canWrite && !RuntimeNative.FileFlush(_handle)) throw new IOException("The data could not be written to '" + _name + "'.");
		}

		protected override void Dispose(bool disposing)
		{
			void* handle = _handle;
			if (handle == null) return;

			// the stream is closed whatever happens to the data that is still buffered
			_handle = null;
			int pending = _writePosition;
			_writePosition = 0;
			_readPosition = 0;
			_readLength = 0;

			bool written = pending == 0 || WriteNative(handle, _buffer!, 0, pending);
			bool closed = RuntimeNative.FileClose(handle);
			_buffer = null;
			if (!written || !closed) throw new IOException("The data could not be written to '" + _name + "'.");
		}

		// ---- state checks ----

		private void EnsureOpen()
		{
			if (_handle == null) throw new ObjectDisposedException(null, "Cannot access a closed file.");
		}

		private void EnsureCanSeek()
		{
			EnsureOpen();
			if (!_canSeek) throw new NotSupportedException("Stream does not support seeking.");
		}

		private void EnsureCanRead()
		{
			EnsureOpen();
			if (!_canRead) throw new NotSupportedException("Stream does not support reading.");
		}

		// ---- buffer ----

		/// <summary>Called before the first byte goes into an empty write buffer: checks the stream and gives up data read ahead.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void PrepareWrite()
		{
			EnsureOpen();
			if (!_canWrite) throw new NotSupportedException("Stream does not support writing.");
			if (_readLength != 0) FlushRead();
			if (_buffer == null) _buffer = new byte[_bufferSize];
		}

		/// <summary>Writes the buffered data to the file. The data is dropped when that fails.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		private void FlushWrite()
		{
			int count = _writePosition;
			_writePosition = 0;
			WriteCore(_buffer!, 0, count);
		}

		/// <summary>Gives up the data read ahead: the file goes back to where the stream is.</summary>
		private void FlushRead()
		{
			int unread = _readLength - _readPosition;
			_readPosition = 0;
			_readLength = 0;
			if (unread != 0 && _canSeek) SeekCore(_filePosition - unread);
		}

		/// <summary>Reads ahead. Returns false at the end of the file.</summary>
		[MethodImpl(MethodImplOptions.NoInlining)]
		private bool FillReadBuffer()
		{
			EnsureCanRead();
			if (_writePosition != 0) FlushWrite();
			if (_buffer == null) _buffer = new byte[_bufferSize];

			_readPosition = 0;
			_readLength = 0;
			_readLength = ReadCore(_buffer, 0, _bufferSize);
			return _readLength != 0;
		}

		// ---- the native file ----

		/// <summary>Reads at the position of the native file; <paramref name="count"/> must not be 0.</summary>
		private int ReadCore(byte[] buffer, int offset, int count)
		{
			int read;
			fixed (byte* destination = &buffer[offset])
			{
				read = RuntimeNative.FileRead(_handle, destination, count);
			}
			if (read < 0) throw new IOException("The data could not be read from '" + _name + "'.");

			_filePosition += read;
			return read;
		}

		/// <summary>Writes at the position of the native file; <paramref name="count"/> must not be 0.</summary>
		private void WriteCore(byte[] buffer, int offset, int count)
		{
			if (!WriteNative(_handle, buffer, offset, count)) throw new IOException("The data could not be written to '" + _name + "'.");
			_filePosition += count;
		}

		private static bool WriteNative(void* handle, byte[] buffer, int offset, int count)
		{
			fixed (byte* source = &buffer[offset])
			{
				return RuntimeNative.FileWrite(handle, source, count);
			}
		}

		private void SeekCore(long position)
		{
			long result = RuntimeNative.FileSeek(_handle, position, (int)SeekOrigin.Begin);
			if (result < 0) throw new IOException("The position in '" + _name + "' could not be changed.");
			_filePosition = result;
		}
	}
}
