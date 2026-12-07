using System;
using System.Net;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

// WebSockets on the Minimal API stack: UseWebSockets and HttpContext.WebSockets.AcceptWebSocketAsync,
// backed by System.Net.HttpListenerContext.AcceptWebSocketAsync.
//
// Deviations from ASP.NET Core: no wss, no compression, no middleware that buffers; Accept must run before
// the response is written. The underlying HttpListenerContext is kept on DefaultHttpContext.

namespace Microsoft.AspNetCore.Builder
{
	/// <summary>Options of the WebSocket middleware (stored; keep-alive is not sent automatically).</summary>
	public class WebSocketOptions
	{
		public TimeSpan KeepAliveInterval { get; set; } = System.Net.WebSockets.WebSocket.DefaultKeepAliveInterval;
		public int ReceiveBufferSize { get; set; } = 4 * 1024;
	}

	public static class WebSocketMiddlewareExtensions
	{
		/// <summary>
		/// Enables WebSockets for the application. Registers <see cref="WebSocketOptions"/>; accepting a
		/// socket is done with <c>context.WebSockets.AcceptWebSocketAsync</c> in a handler.
		/// </summary>
		public static IApplicationBuilder UseWebSockets(this IApplicationBuilder app)
		{
			return UseWebSockets(app, new WebSocketOptions());
		}

		public static IApplicationBuilder UseWebSockets(this IApplicationBuilder app, WebSocketOptions options)
		{
			if (app == null) throw new ArgumentNullException("app");
			if (options == null) throw new ArgumentNullException("options");
			app.Properties["__WebSocketsEnabled"] = options;
			return app.Use(next => context =>
			{
				if (context is DefaultHttpContext known) known.WebSocketsEnabled = true;
				return next(context);
			});
		}

		public static IApplicationBuilder UseWebSockets(this IApplicationBuilder app, Action<WebSocketOptions> configure)
		{
			if (configure == null) throw new ArgumentNullException("configure");
			var options = new WebSocketOptions();
			configure(options);
			return UseWebSockets(app, options);
		}
	}
}

namespace Microsoft.AspNetCore.Http
{
	/// <summary>WebSocket upgrades of a request.</summary>
	public class WebSocketManager
	{
		private readonly HttpContext _context;

		internal WebSocketManager(HttpContext context)
		{
			_context = context;
		}

		/// <summary>Whether the request asks to upgrade to a WebSocket.</summary>
		public bool IsWebSocketRequest
		{
			get
			{
				var known = _context as DefaultHttpContext;
				return known?.ListenerContext?.Request.IsWebSocketRequest == true;
			}
		}

		public Task<WebSocket> AcceptWebSocketAsync() => AcceptWebSocketAsync(null);

		public async Task<WebSocket> AcceptWebSocketAsync(string? subProtocol)
		{
			var known = _context as DefaultHttpContext;
			if (known == null || known.ListenerContext == null)
			{
				throw new InvalidOperationException("WebSockets can only be accepted on a request of the IL2X host (HttpListener).");
			}
			if (!known.WebSocketsEnabled)
			{
				throw new InvalidOperationException("WebSockets are not enabled. Call app.UseWebSockets() when building the application.");
			}

			HttpListenerWebSocketContext accepted = await known.ListenerContext.AcceptWebSocketAsync(subProtocol).ConfigureAwait(false);
			known.WebSocketAccepted = true;
			return accepted.WebSocket;
		}
	}

}

namespace Microsoft.Extensions.DependencyInjection
{
	public static class WebSocketServiceExtensions
	{
		/// <summary>Registers default <see cref="Microsoft.AspNetCore.Builder.WebSocketOptions"/>.</summary>
		public static IServiceCollection AddWebSockets(this IServiceCollection services, Action<Microsoft.AspNetCore.Builder.WebSocketOptions>? configure = null)
		{
			var options = new Microsoft.AspNetCore.Builder.WebSocketOptions();
			configure?.Invoke(options);
			services.AddSingleton(options);
			return services;
		}
	}
}
