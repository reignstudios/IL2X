using System.Collections.Generic;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

// The HTTP client behind HttpClient and HttpWebRequest: one request and its response, HTTP/1.1.
//
// Deviations from .NET (for both classes):
// - Every request has a connection of its own ("Connection: close"): connections are not kept and used
//   again, and there is no HTTP/2 or HTTP/3.
// - No proxies, no cookies, no credentials, no automatic decompression (no Accept-Encoding header is sent).
// - "https" addresses need the TLS of the system, see SslStream.

namespace System.Net
{
	/// <summary>A request and, once it was sent, its response.</summary>
	internal sealed class HttpExchange
	{
		internal const int Connecting = 0;
		internal const int Sending = 1;
		internal const int Receiving = 2;

		// ---- the request ----

		internal string Method = "GET";
		internal Uri Uri;
		internal readonly WebHeaderCollection Headers = new WebHeaderCollection();
		internal byte[]? Body;
		internal int BodyOffset;
		internal int BodyCount;
		internal bool AllowAutoRedirect = true;
		internal int MaxRedirects = 50;

		/// <summary>How long sending and receiving may wait, in milliseconds, for <see cref="Send"/>; 0 and less: without limit.</summary>
		internal int Timeout;

		// ---- the response ----

		internal int StatusCode;
		internal string ReasonPhrase = string.Empty;
		internal Version Version = HttpVersion.Version11;
		internal WebHeaderCollection ResponseHeaders = new WebHeaderCollection();
		internal long ContentLength = -1;
		internal Stream ResponseStream = Stream.Null;

		/// <summary>What the exchange was doing when it failed: one of the constants above.</summary>
		internal int Stage;

		internal HttpExchange(Uri uri)
		{
			Uri = uri;
		}

		private void CheckUri()
		{
			if (!Uri.IsAbsoluteUri) throw new InvalidOperationException("An invalid request URI was provided. The request URI must be an absolute URI.");
			if (Uri.Scheme != Uri.UriSchemeHttp && Uri.Scheme != Uri.UriSchemeHttps)
			{
				throw new NotSupportedException("The '" + Uri.Scheme + "' scheme is not supported.");
			}
		}

		private bool IsSecure => Uri.Scheme == Uri.UriSchemeHttps;

		// ---- the connection ----

		private static Socket CreateSocket()
		{
			var socket = new Socket(SocketType.Stream, ProtocolType.Tcp);
			try
			{
				socket.NoDelay = true;
			}
			catch (SocketException)
			{
			}
			return socket;
		}

		private HttpWire Connect()
		{
			Stage = Connecting;
			Socket socket = CreateSocket();
			Stream? stream = null;
			try
			{
				socket.Connect(Uri.DnsSafeHost, Uri.Port);
				if (Timeout > 0)
				{
					socket.SendTimeout = Timeout;
					socket.ReceiveTimeout = Timeout;
				}

				stream = new NetworkStream(socket, true);
				if (IsSecure)
				{
					var secure = new SslStream(stream, false);
					stream = secure;
					secure.AuthenticateAsClient(Uri.DnsSafeHost);
				}
				return new HttpWire(stream);
			}
			catch
			{
				if (stream != null) stream.Dispose();
				else socket.Dispose();
				throw;
			}
		}

		private async Task<HttpWire> ConnectAsync(CancellationToken cancellationToken)
		{
			Stage = Connecting;
			Socket socket = CreateSocket();
			Stream? stream = null;
			try
			{
				await socket.ConnectAsync(Uri.DnsSafeHost, Uri.Port, cancellationToken).ConfigureAwait(false);

				stream = new NetworkStream(socket, true);
				if (IsSecure)
				{
					var secure = new SslStream(stream, false);
					stream = secure;
					await secure.AuthenticateAsClientAsync(Uri.DnsSafeHost, cancellationToken).ConfigureAwait(false);
				}
				return new HttpWire(stream);
			}
			catch
			{
				if (stream != null) stream.Dispose();
				else socket.Dispose();
				throw;
			}
		}

		private static void Close(HttpWire wire)
		{
			try
			{
				wire.Stream.Dispose();
			}
			catch (IOException)
			{
			}
			catch (SocketException)
			{
			}
		}

		// ---- the request on the connection ----

		private bool HasBody => Body != null || Method == "POST" || Method == "PUT" || Method == "PATCH";

		/// <summary>The request the way it is sent; without its body when that is long (it is sent after the head then).</summary>
		private byte[] CreateRequest(out bool bodyIncluded)
		{
			var head = new StringBuilder(256);
			string target = Uri.PathAndQuery;
			head.Append(Method).Append(' ').Append(target.Length == 0 ? "/" : target).Append(" HTTP/1.1\r\n");

			if (Headers.Get("Host") == null)
			{
				head.Append("Host: ").Append(Uri.Host);
				if (!Uri.IsDefaultPort) head.Append(':').Append(Uri.Port);
				head.Append("\r\n");
			}

			for (int i = 0; i != Headers.Count; ++i)
			{
				string? name = Headers.GetKey(i);
				if (name == null) continue;
				if (string.Equals(name, "Content-Length", StringComparison.OrdinalIgnoreCase)) continue;
				if (string.Equals(name, "Transfer-Encoding", StringComparison.OrdinalIgnoreCase)) continue;
				if (string.Equals(name, "Connection", StringComparison.OrdinalIgnoreCase)) continue;
				if (string.Equals(name, "Keep-Alive", StringComparison.OrdinalIgnoreCase)) continue;
				if (string.Equals(name, "Expect", StringComparison.OrdinalIgnoreCase)) continue;

				string[]? values = Headers.GetValues(i);
				if (values == null) continue;
				head.Append(name).Append(": ");
				for (int n = 0; n != values.Length; ++n)
				{
					if (n != 0) head.Append(", ");
					head.Append(values[n]);
				}
				head.Append("\r\n");
			}

			int bodyCount = Body == null ? 0 : BodyCount;
			if (HasBody) head.Append("Content-Length: ").Append(bodyCount).Append("\r\n");
			head.Append("Connection: close\r\n\r\n");

			byte[] headBytes = Encoding.UTF8.GetBytes(head.ToString());
			bodyIncluded = bodyCount <= 16 * 1024;
			if (!bodyIncluded || bodyCount == 0) return headBytes;

			byte[] all = new byte[headBytes.Length + bodyCount];
			Buffer.BlockCopy(headBytes, 0, all, 0, headBytes.Length);
			Buffer.BlockCopy(Body!, BodyOffset, all, headBytes.Length, bodyCount);
			return all;
		}

		/// <summary>
		/// Takes the head of a response. Returns false for one that only says that the server goes on
		/// (status 100 and the like): the response itself follows.
		/// </summary>
		private bool ParseHead(List<string>? head)
		{
			if (head == null) throw new IOException("The server closed the connection without sending a response.");

			// "HTTP/1.1 200 OK"
			string first = head[0];
			if (!first.StartsWith("HTTP/", StringComparison.Ordinal) || first.Length < 12) throw new IOException("The server returned an invalid or unrecognized response.");

			int codeStart = first.IndexOf(' ');
			if (codeStart < 0 || codeStart + 4 > first.Length) throw new IOException("The server returned an invalid or unrecognized response.");

			int code = 0;
			for (int i = codeStart + 1; i != codeStart + 4; ++i)
			{
				char c = first[i];
				if (c < '0' || c > '9') throw new IOException("The server returned an invalid or unrecognized response.");
				code = code * 10 + (c - '0');
			}

			if (code < 200 && code != 101) return false;

			StatusCode = code;
			ReasonPhrase = first.Length > codeStart + 5 ? first.Substring(codeStart + 5) : string.Empty;
			Version = first.StartsWith("HTTP/1.0", StringComparison.Ordinal) ? HttpVersion.Version10 : HttpVersion.Version11;

			ResponseHeaders = new WebHeaderCollection();
			if (!HttpWire.ParseHeaders(head, ResponseHeaders)) throw new IOException("The server returned an invalid or unrecognized response.");
			return true;
		}

		/// <summary>Makes the stream of the body of the response; the connection is closed at its end.</summary>
		private void SetBody(HttpWire wire)
		{
			int kind;
			long length = -1;
			string? lengthText = ResponseHeaders.Get("Content-Length");
			if (lengthText != null && (!long.TryParse(lengthText.Trim(), out length) || length < 0)) length = -1;

			if (Method == "HEAD" || StatusCode == 204 || StatusCode == 304)
			{
				kind = HttpBody.None;
			}
			else if (HttpWire.HasToken(ResponseHeaders.Get("Transfer-Encoding"), "chunked"))
			{
				kind = HttpBody.Chunked;
				length = -1;
			}
			else if (length >= 0)
			{
				kind = length == 0 ? HttpBody.None : HttpBody.Length;
			}
			else
			{
				kind = HttpBody.UntilClose;
			}

			ContentLength = length;
			ResponseStream = new HttpBodyStream(wire, new HttpBody(wire, kind, length), delegate (bool complete) { Close(wire); });
		}

		/// <summary>
		/// Whether the response sends the client to another address that is to be asked instead. Changes the
		/// request for that address then.
		/// </summary>
		private bool FollowRedirect(int hops)
		{
			if (!AllowAutoRedirect || hops >= MaxRedirects) return false;
			if (StatusCode != 301 && StatusCode != 302 && StatusCode != 303 && StatusCode != 307 && StatusCode != 308) return false;

			string? location = ResponseHeaders.Get("Location");
			Uri? target;
			if (string.IsNullOrEmpty(location) || !Uri.TryCreate(Uri, location, out target)) return false;
			if (target!.Scheme != Uri.UriSchemeHttp && target.Scheme != Uri.UriSchemeHttps) return false;

			// like .NET: never from a secure address to one that is not
			if (IsSecure && target.Scheme == Uri.UriSchemeHttp) return false;

			if (StatusCode == 303 || ((StatusCode == 301 || StatusCode == 302) && Method == "POST"))
			{
				if (Method != "HEAD") Method = "GET";
				Body = null;
				BodyCount = 0;
				Headers.SetInternal("Content-Type", null);
			}
			if (!string.Equals(target.Host, Uri.Host, StringComparison.OrdinalIgnoreCase)) Headers.SetInternal("Authorization", null);

			ResponseStream.Dispose();
			Uri = target;
			return true;
		}

		// ---- sending ----

		/// <summary>Sends the request and receives the head of the response; its body is read from <see cref="ResponseStream"/>.</summary>
		internal void Send()
		{
			for (int hops = 0; ; ++hops)
			{
				CheckUri();
				HttpWire wire = Connect();
				try
				{
					Stage = Sending;
					bool bodyIncluded;
					byte[] request = CreateRequest(out bodyIncluded);
					wire.Stream.Write(request, 0, request.Length);
					if (!bodyIncluded) wire.Stream.Write(Body!, BodyOffset, BodyCount);

					Stage = Receiving;
					while (!ParseHead(wire.ReadHead(false))) { }
					SetBody(wire);
				}
				catch
				{
					Close(wire);
					throw;
				}
				if (!FollowRedirect(hops)) return;
			}
		}

		internal async Task SendAsync(CancellationToken cancellationToken)
		{
			for (int hops = 0; ; ++hops)
			{
				CheckUri();
				HttpWire wire = await ConnectAsync(cancellationToken).ConfigureAwait(false);
				try
				{
					Stage = Sending;
					bool bodyIncluded;
					byte[] request = CreateRequest(out bodyIncluded);
					await wire.Stream.WriteAsync(request, 0, request.Length, cancellationToken).ConfigureAwait(false);
					if (!bodyIncluded) await wire.Stream.WriteAsync(Body!, BodyOffset, BodyCount, cancellationToken).ConfigureAwait(false);

					Stage = Receiving;
					while (!ParseHead(await wire.ReadHeadAsync(false, cancellationToken).ConfigureAwait(false))) { }
					SetBody(wire);
				}
				catch
				{
					Close(wire);
					throw;
				}
				if (!FollowRedirect(hops)) return;
			}
		}
	}
}
