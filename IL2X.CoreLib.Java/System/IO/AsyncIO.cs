using System.Text;
using System.Threading;
using System.Threading.Tasks;

// The asynchronous members of streams, readers and writers.
//
// Deviation from .NET: a stream that has no asynchronous operations of its own completes them at once, on
// the thread of the caller: ReadAsync is Read, with the result (or the exception) in a task that has
// completed. .NET runs such a Read on a thread of the thread pool instead. The thread pool of this library
// has a fixed number of threads, which reads that wait would use up; and the streams of files and of memory
// complete at once in .NET too in most cases. No stream of this library has asynchronous operations of its
// own so far (it has no streams of connections). Readers and writers on top of streams use those of their stream.

namespace System.IO
{
	internal static class AsyncIOHelpers
	{
		/// <summary>A completed task for an operation that threw: cancelled for an OperationCanceledException, failed otherwise.</summary>
		internal static Task<TResult> FromThrown<TResult>(Exception exception)
		{
			var task = new Task<TResult>(TaskCreationOptions.None, null);
			task.TrySetFromException(exception);
			return task;
		}

		internal static Task FromThrown(Exception exception) => FromThrown<VoidTaskResult>(exception);
	}

	public abstract partial class Stream : IAsyncDisposable
	{
		public Task<int> ReadAsync(byte[] buffer, int offset, int count) => ReadAsync(buffer, offset, count, CancellationToken.None);

		public virtual Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			ValidateBufferArguments(buffer, offset, count);
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<int>(cancellationToken);
			try
			{
				return Task.FromResult(Read(buffer, offset, count));
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown<int>(exception);
			}
		}

		/// <summary>Like in .NET this is the method for arrays unless a stream has its own: overriding that one is enough.</summary>
		public virtual ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
		{
			byte[]? array = buffer.Array;
			if (array == null && buffer.Length != 0) return new ValueTask<int>(ReadThroughArrayAsync(buffer, cancellationToken));

			Task<int> task = ReadAsync(array ?? Array.Empty<byte>(), buffer.Start, buffer.Length, cancellationToken);
			return task.IsCompletedSuccessfully ? new ValueTask<int>(task.Result) : new ValueTask<int>(task);
		}

		// memory of a manager: the method for arrays reads into an array, which is copied
		private async Task<int> ReadThroughArrayAsync(Memory<byte> buffer, CancellationToken cancellationToken)
		{
			byte[] array = new byte[buffer.Length];
			int read = await ReadAsync(array, 0, array.Length, cancellationToken).ConfigureAwait(false);
			new ReadOnlySpan<byte>(array, 0, read).CopyTo(buffer.Span);
			return read;
		}

		public ValueTask ReadExactlyAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
		{
			return new ValueTask(ReadAtLeastCoreAsync(buffer, buffer.Length, true, cancellationToken));
		}

		public ValueTask ReadExactlyAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken = default)
		{
			ValidateBufferArguments(buffer, offset, count);
			return new ValueTask(ReadAtLeastCoreAsync(new Memory<byte>(buffer, offset, count), count, true, cancellationToken));
		}

		public ValueTask<int> ReadAtLeastAsync(Memory<byte> buffer, int minimumBytes, bool throwOnEndOfStream = true, CancellationToken cancellationToken = default)
		{
			if (minimumBytes < 0) throw new ArgumentOutOfRangeException("minimumBytes");
			if (buffer.Length < minimumBytes) throw new ArgumentOutOfRangeException("minimumBytes");
			return new ValueTask<int>(ReadAtLeastCoreAsync(buffer, minimumBytes, throwOnEndOfStream, cancellationToken));
		}

		private async Task<int> ReadAtLeastCoreAsync(Memory<byte> buffer, int minimumBytes, bool throwOnEndOfStream, CancellationToken cancellationToken)
		{
			int total = 0;
			while (total < minimumBytes)
			{
				int read = await ReadAsync(buffer.Slice(total), cancellationToken).ConfigureAwait(false);
				if (read == 0)
				{
					if (throwOnEndOfStream) throw new EndOfStreamException("Unable to read beyond the end of the stream.");
					break;
				}
				total += read;
			}
			return total;
		}

		public Task WriteAsync(byte[] buffer, int offset, int count) => WriteAsync(buffer, offset, count, CancellationToken.None);

		public virtual Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
		{
			ValidateBufferArguments(buffer, offset, count);
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			try
			{
				Write(buffer, offset, count);
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public virtual ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
		{
			byte[]? array = buffer.Array;
			int start = buffer.Start;

			// memory of a manager is written from a copy
			if (array == null && buffer.Length != 0)
			{
				array = buffer.ToArray();
				start = 0;
			}

			Task task = WriteAsync(array ?? Array.Empty<byte>(), start, buffer.Length, cancellationToken);
			return task.IsCompletedSuccessfully ? default : new ValueTask(task);
		}

		public Task FlushAsync() => FlushAsync(CancellationToken.None);

		public virtual Task FlushAsync(CancellationToken cancellationToken)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			try
			{
				Flush();
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public Task CopyToAsync(Stream destination) => CopyToAsync(destination, CopyBufferSize, CancellationToken.None);

		public Task CopyToAsync(Stream destination, int bufferSize) => CopyToAsync(destination, bufferSize, CancellationToken.None);

		public Task CopyToAsync(Stream destination, CancellationToken cancellationToken) => CopyToAsync(destination, CopyBufferSize, cancellationToken);

		public virtual Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
		{
			ValidateCopyToArguments(destination, bufferSize);
			if (!CanRead) throw new NotSupportedException("Stream does not support reading.");
			if (!destination.CanWrite) throw new NotSupportedException("Stream does not support writing.");
			return CopyToCoreAsync(destination, bufferSize, cancellationToken);
		}

		private async Task CopyToCoreAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
		{
			byte[] buffer = new byte[bufferSize];
			int read;
			while ((read = await ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) != 0)
			{
				await destination.WriteAsync(buffer, 0, read, cancellationToken).ConfigureAwait(false);
			}
		}

		public virtual ValueTask DisposeAsync()
		{
			Dispose();
			return default;
		}
	}

	public abstract partial class TextReader
	{
		public virtual Task<string?> ReadLineAsync()
		{
			try
			{
				return Task.FromResult(ReadLine());
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown<string?>(exception);
			}
		}

		public virtual ValueTask<string?> ReadLineAsync(CancellationToken cancellationToken)
		{
			if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<string?>(cancellationToken);
			return new ValueTask<string?>(ReadLineAsync());
		}

		public virtual Task<string> ReadToEndAsync()
		{
			try
			{
				return Task.FromResult(ReadToEnd());
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown<string>(exception);
			}
		}

		public virtual Task<string> ReadToEndAsync(CancellationToken cancellationToken)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<string>(cancellationToken);
			return ReadToEndAsync();
		}

		public virtual Task<int> ReadAsync(char[] buffer, int index, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0 || count < 0) throw new ArgumentOutOfRangeException(index < 0 ? "index" : "count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			return ReadAsync(new Memory<char>(buffer, index, count)).AsTask();
		}

		public virtual ValueTask<int> ReadAsync(Memory<char> buffer, CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<int>(cancellationToken);
			try
			{
				return new ValueTask<int>(Read(buffer.Span));
			}
			catch (Exception exception)
			{
				return new ValueTask<int>(AsyncIOHelpers.FromThrown<int>(exception));
			}
		}

		public virtual Task<int> ReadBlockAsync(char[] buffer, int index, int count)
		{
			if (buffer == null) throw new ArgumentNullException("buffer");
			if (index < 0 || count < 0) throw new ArgumentOutOfRangeException(index < 0 ? "index" : "count", "Non-negative number required.");
			if (buffer.Length - index < count) throw new ArgumentException("Offset and length were out of bounds for the array or count is greater than the number of elements from index to the end of the source collection.");
			return ReadBlockAsync(new Memory<char>(buffer, index, count)).AsTask();
		}

		public virtual ValueTask<int> ReadBlockAsync(Memory<char> buffer, CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<int>(cancellationToken);
			try
			{
				return new ValueTask<int>(ReadBlock(buffer.Span));
			}
			catch (Exception exception)
			{
				return new ValueTask<int>(AsyncIOHelpers.FromThrown<int>(exception));
			}
		}
	}

	public abstract partial class TextWriter : IAsyncDisposable
	{
		public virtual Task WriteAsync(char value)
		{
			try
			{
				Write(value);
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public virtual Task WriteAsync(string? value)
		{
			try
			{
				Write(value);
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public Task WriteAsync(char[]? buffer) => buffer == null ? Task.CompletedTask : WriteAsync(buffer, 0, buffer.Length);

		public virtual Task WriteAsync(char[] buffer, int index, int count)
		{
			try
			{
				Write(buffer, index, count);
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public virtual Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			try
			{
				Write(buffer.Span);
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public virtual Task WriteLineAsync()
		{
			try
			{
				WriteLine();
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public virtual Task WriteLineAsync(char value)
		{
			try
			{
				WriteLine(value);
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public virtual Task WriteLineAsync(string? value)
		{
			try
			{
				WriteLine(value);
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public Task WriteLineAsync(char[]? buffer) => buffer == null ? WriteLineAsync() : WriteLineAsync(buffer, 0, buffer.Length);

		public virtual Task WriteLineAsync(char[] buffer, int index, int count)
		{
			try
			{
				WriteLine(buffer, index, count);
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public virtual Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			try
			{
				WriteLine(buffer.Span);
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public virtual Task FlushAsync()
		{
			try
			{
				Flush();
				return Task.CompletedTask;
			}
			catch (Exception exception)
			{
				return AsyncIOHelpers.FromThrown(exception);
			}
		}

		public virtual Task FlushAsync(CancellationToken cancellationToken)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			return FlushAsync();
		}

		public virtual ValueTask DisposeAsync()
		{
			Dispose();
			return default;
		}
	}

	public partial class StreamReader
	{
		/// <summary>Like ReadBuffer, with the asynchronous read of the stream.</summary>
		private async ValueTask<int> ReadBufferAsync(CancellationToken cancellationToken)
		{
			_charPos = 0;
			_charLen = 0;

			byte[] bytes = _byteBuffer;
			while (true)
			{
				int kept = BeginFill();
				int read = await _stream.ReadAsync(bytes, kept, bytes.Length - kept, cancellationToken).ConfigureAwait(false);
				if (EndFill(read)) return _charLen;
			}
		}

		public override Task<string?> ReadLineAsync() => ReadLineAsync(CancellationToken.None).AsTask();

		public override ValueTask<string?> ReadLineAsync(CancellationToken cancellationToken)
		{
			ThrowIfDisposed();
			if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<string?>(cancellationToken);

			// a line that is in the buffer already needs no task
			int end = _charLen;
			char[] chars = _charBuffer;
			for (int i = _charPos; i < end; ++i)
			{
				char ch = chars[i];
				if (ch == '\n' || (ch == '\r' && i + 1 < end))
				{
					string line = new string(chars, _charPos, i - _charPos);
					_charPos = i + 1;
					if (ch == '\r' && chars[_charPos] == '\n') ++_charPos;
					return new ValueTask<string?>(line);
				}
				if (ch == '\r') break;
			}
			return new ValueTask<string?>(ReadLineCoreAsync(cancellationToken));
		}

		private async Task<string?> ReadLineCoreAsync(CancellationToken cancellationToken)
		{
			if (_charPos == _charLen && await ReadBufferAsync(cancellationToken).ConfigureAwait(false) == 0) return null;

			StringBuilder? builder = null;
			do
			{
				char[] chars = _charBuffer;
				int start = _charPos;
				int end = _charLen;
				int i = start;
				while (i < end && chars[i] != '\r' && chars[i] != '\n') ++i;

				if (i < end)
				{
					char ch = chars[i];
					string line;
					if (builder == null)
					{
						line = new string(chars, start, i - start);
					}
					else
					{
						builder.Append(chars, start, i - start);
						line = builder.ToString();
					}

					_charPos = i + 1;
					if (ch == '\r')
					{
						// "\r\n" is one end of line; the '\n' may be the next thing in the stream
						if (_charPos < _charLen || await ReadBufferAsync(cancellationToken).ConfigureAwait(false) != 0)
						{
							if (_charBuffer[_charPos] == '\n') ++_charPos;
						}
					}
					return line;
				}

				builder ??= new StringBuilder();
				builder.Append(chars, start, end - start);
				_charPos = end;
			}
			while (await ReadBufferAsync(cancellationToken).ConfigureAwait(false) != 0);

			return builder.ToString();
		}

		public override Task<string> ReadToEndAsync() => ReadToEndAsync(CancellationToken.None);

		public override Task<string> ReadToEndAsync(CancellationToken cancellationToken)
		{
			ThrowIfDisposed();
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled<string>(cancellationToken);
			return ReadToEndCoreAsync(cancellationToken);
		}

		private async Task<string> ReadToEndCoreAsync(CancellationToken cancellationToken)
		{
			var builder = new StringBuilder();
			do
			{
				builder.Append(_charBuffer, _charPos, _charLen - _charPos);
				_charPos = _charLen;
			}
			while (await ReadBufferAsync(cancellationToken).ConfigureAwait(false) != 0);
			return builder.ToString();
		}

		/// <summary>Reads what is there, up to the size of the buffer: waits only when nothing is.</summary>
		public override ValueTask<int> ReadAsync(Memory<char> buffer, CancellationToken cancellationToken = default)
		{
			ThrowIfDisposed();
			if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<int>(cancellationToken);
			if (buffer.Length == 0) return new ValueTask<int>(0);
			if (_charPos < _charLen) return new ValueTask<int>(TakeBuffered(buffer));
			return new ValueTask<int>(ReadCoreAsync(buffer, false, cancellationToken));
		}

		/// <summary>Reads until the buffer is full or the stream ends.</summary>
		public override ValueTask<int> ReadBlockAsync(Memory<char> buffer, CancellationToken cancellationToken = default)
		{
			ThrowIfDisposed();
			if (cancellationToken.IsCancellationRequested) return ValueTask.FromCanceled<int>(cancellationToken);
			if (buffer.Length == 0) return new ValueTask<int>(0);
			return new ValueTask<int>(ReadCoreAsync(buffer, true, cancellationToken));
		}

		private int TakeBuffered(Memory<char> buffer)
		{
			int n = _charLen - _charPos;
			if (n > buffer.Length) n = buffer.Length;
			new ReadOnlySpan<char>(_charBuffer, _charPos, n).CopyTo(buffer.Span);
			_charPos += n;
			return n;
		}

		private async Task<int> ReadCoreAsync(Memory<char> buffer, bool fill, CancellationToken cancellationToken)
		{
			int total = 0;
			while (total < buffer.Length)
			{
				if (_charPos == _charLen && await ReadBufferAsync(cancellationToken).ConfigureAwait(false) == 0) break;
				total += TakeBuffered(buffer.Slice(total));
				if (!fill) break;
			}
			return total;
		}
	}

	public partial class StreamWriter
	{
		// The asynchronous methods are the synchronous ones with the encoded bytes collected instead of
		// written to the stream; the collected bytes then go to the stream with its asynchronous write.
		private MemoryStream? _collected;
		private bool _collecting;
		private bool _collectedFlush;

		private void BeginCollecting()
		{
			ThrowIfDisposed();
			if (_collecting) throw new InvalidOperationException("The stream is currently in use by a previous operation on the stream.");
			_collected ??= new MemoryStream();
			_collecting = true;
			_collectedFlush = false;
		}

		private Task EndCollecting(bool failed)
		{
			MemoryStream collected = _collected!;
			_collecting = false;
			if (failed)
			{
				collected.SetLength(0);
				return Task.CompletedTask;
			}

			bool flush = _collectedFlush;
			if (collected.Length == 0) return flush ? _stream.FlushAsync() : Task.CompletedTask;

			byte[] bytes = collected.ToArray();
			collected.SetLength(0);
			return SendCollected(bytes, flush);
		}

		private async Task SendCollected(byte[] bytes, bool flush)
		{
			await _stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
			if (flush) await _stream.FlushAsync().ConfigureAwait(false);
		}

		public override Task WriteAsync(char value)
		{
			BeginCollecting();
			bool failed = true;
			try
			{
				Write(value);
				failed = false;
			}
			finally
			{
				if (failed) EndCollecting(true);
			}
			return EndCollecting(false);
		}

		public override Task WriteAsync(string? value)
		{
			BeginCollecting();
			bool failed = true;
			try
			{
				Write(value);
				failed = false;
			}
			finally
			{
				if (failed) EndCollecting(true);
			}
			return EndCollecting(false);
		}

		public override Task WriteAsync(char[] buffer, int index, int count)
		{
			BeginCollecting();
			bool failed = true;
			try
			{
				Write(buffer, index, count);
				failed = false;
			}
			finally
			{
				if (failed) EndCollecting(true);
			}
			return EndCollecting(false);
		}

		public override Task WriteAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			BeginCollecting();
			bool failed = true;
			try
			{
				Write(buffer.Span);
				failed = false;
			}
			finally
			{
				if (failed) EndCollecting(true);
			}
			return EndCollecting(false);
		}

		public override Task WriteLineAsync()
		{
			BeginCollecting();
			bool failed = true;
			try
			{
				WriteLine();
				failed = false;
			}
			finally
			{
				if (failed) EndCollecting(true);
			}
			return EndCollecting(false);
		}

		public override Task WriteLineAsync(char value)
		{
			BeginCollecting();
			bool failed = true;
			try
			{
				WriteLine(value);
				failed = false;
			}
			finally
			{
				if (failed) EndCollecting(true);
			}
			return EndCollecting(false);
		}

		public override Task WriteLineAsync(string? value)
		{
			BeginCollecting();
			bool failed = true;
			try
			{
				WriteLine(value);
				failed = false;
			}
			finally
			{
				if (failed) EndCollecting(true);
			}
			return EndCollecting(false);
		}

		public override Task WriteLineAsync(char[] buffer, int index, int count)
		{
			BeginCollecting();
			bool failed = true;
			try
			{
				WriteLine(buffer, index, count);
				failed = false;
			}
			finally
			{
				if (failed) EndCollecting(true);
			}
			return EndCollecting(false);
		}

		public override Task WriteLineAsync(ReadOnlyMemory<char> buffer, CancellationToken cancellationToken = default)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			BeginCollecting();
			bool failed = true;
			try
			{
				WriteLine(buffer.Span);
				failed = false;
			}
			finally
			{
				if (failed) EndCollecting(true);
			}
			return EndCollecting(false);
		}

		public override Task FlushAsync()
		{
			BeginCollecting();
			bool failed = true;
			try
			{
				Flush();
				failed = false;
			}
			finally
			{
				if (failed) EndCollecting(true);
			}
			return EndCollecting(false);
		}

		public override Task FlushAsync(CancellationToken cancellationToken)
		{
			if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);
			return FlushAsync();
		}

		/// <summary>Writes what is buffered and closes the stream, unless the writer was told to leave it open.</summary>
		public override ValueTask DisposeAsync()
		{
			if (_disposed) return default;
			return new ValueTask(DisposeCoreAsync());
		}

		private async Task DisposeCoreAsync()
		{
			try
			{
				await FlushAsync().ConfigureAwait(false);
			}
			finally
			{
				// nothing is buffered any more: this only closes
				Dispose(true);
				GC.SuppressFinalize(this);
			}
		}
	}
}
