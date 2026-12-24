namespace IL2X.Java.Net
{
	// Classes of javax.net.ssl, as far as the core library uses them (see JavaClassAttribute): the secure
	// connections of the JVM. Nothing here is newer than Java 7.

	/// <summary><c>javax.net.ssl.SSLContext</c>: the settings secure connections are made with.</summary>
	[JavaClass("javax/net/ssl/SSLContext")]
	internal sealed class SslContext
	{
		private SslContext() { }

		/// <summary>The settings of the JVM: its protocols, and the certificates it trusts.</summary>
		[NativeExtern(NativeTarget.Java, "javax/net/ssl/SSLContext.getDefault()Ljavax/net/ssl/SSLContext;")]
		internal static extern SslContext GetDefault();

		/// <summary>An engine for a connection with a host; the name and the port tell it which earlier session it may take up again.</summary>
		[NativeExtern(NativeTarget.Java, "createSSLEngine(Ljava/lang/String;I)Ljavax/net/ssl/SSLEngine;")]
		internal extern SslEngine CreateEngine(string host, int port);
	}

	/// <summary><c>javax.net.ssl.SSLEngine</c>: one side of a secure connection, which works on bytes and sends nothing itself.</summary>
	[JavaClass("javax/net/ssl/SSLEngine")]
	internal abstract class SslEngine
	{
		private protected SslEngine() { }

		[NativeExtern(NativeTarget.Java, "setUseClientMode")]
		internal extern void SetUseClientMode(bool client);

		[NativeExtern(NativeTarget.Java, "getSSLParameters()Ljavax/net/ssl/SSLParameters;")]
		internal extern SslParameters GetParameters();

		[NativeExtern(NativeTarget.Java, "setSSLParameters(Ljavax/net/ssl/SSLParameters;)V")]
		internal extern void SetParameters(SslParameters parameters);

		[NativeExtern(NativeTarget.Java, "beginHandshake")]
		internal extern void BeginHandshake();

		/// <summary>What the handshake needs next: an object of the enumeration <c>SSLEngineResult.HandshakeStatus</c>.</summary>
		[NativeExtern(NativeTarget.Java, "getHandshakeStatus()Ljavax/net/ssl/SSLEngineResult$HandshakeStatus;")]
		internal extern object GetHandshakeStatus();

		/// <summary>Work the engine leaves to its user, a <c>java.lang.Runnable</c>; null when there is none.</summary>
		[NativeExtern(NativeTarget.Java, "getDelegatedTask()Ljava/lang/Runnable;")]
		internal extern object? GetDelegatedTask();

		/// <summary>Makes bytes to send of the bytes of the program, or of what the handshake has to say.</summary>
		[NativeExtern(NativeTarget.Java, "wrap(Ljava/nio/ByteBuffer;Ljava/nio/ByteBuffer;)Ljavax/net/ssl/SSLEngineResult;")]
		internal extern SslEngineResult Wrap(ByteBuffer source, ByteBuffer target);

		/// <summary>Takes bytes of the other side and gives the bytes of its program that are in them.</summary>
		[NativeExtern(NativeTarget.Java, "unwrap(Ljava/nio/ByteBuffer;Ljava/nio/ByteBuffer;)Ljavax/net/ssl/SSLEngineResult;")]
		internal extern SslEngineResult Unwrap(ByteBuffer source, ByteBuffer target);

		[NativeExtern(NativeTarget.Java, "getSession()Ljavax/net/ssl/SSLSession;")]
		internal extern SslSession GetSession();

		/// <summary>Says that this side sends no more; the next <see cref="Wrap"/> makes the message that tells the other side.</summary>
		[NativeExtern(NativeTarget.Java, "closeOutbound")]
		internal extern void CloseOutbound();
	}

	[JavaClass("javax/net/ssl/SSLParameters")]
	internal sealed class SslParameters
	{
		private SslParameters() { }

		/// <summary>How the name of the host is compared with the certificate; "HTTPS" is the rule of web servers. Without it the name is not looked at.</summary>
		[NativeExtern(NativeTarget.Java, "setEndpointIdentificationAlgorithm")]
		internal extern void SetEndpointIdentificationAlgorithm(string algorithm);
	}

	[JavaClass("javax/net/ssl/SSLSession")]
	internal interface SslSession
	{
		/// <summary>The most bytes one record has on the wire.</summary>
		[NativeExtern(NativeTarget.Java, "getPacketBufferSize")]
		int GetPacketBufferSize();

		/// <summary>The most bytes of the program one record holds.</summary>
		[NativeExtern(NativeTarget.Java, "getApplicationBufferSize")]
		int GetApplicationBufferSize();
	}

	[JavaClass("javax/net/ssl/SSLEngineResult")]
	internal sealed class SslEngineResult
	{
		private SslEngineResult() { }

		/// <summary>An object of the enumeration <c>SSLEngineResult.Status</c>.</summary>
		[NativeExtern(NativeTarget.Java, "getStatus()Ljavax/net/ssl/SSLEngineResult$Status;")]
		internal extern object GetStatus();

		[NativeExtern(NativeTarget.Java, "getHandshakeStatus()Ljavax/net/ssl/SSLEngineResult$HandshakeStatus;")]
		internal extern object GetHandshakeStatus();

		[NativeExtern(NativeTarget.Java, "bytesConsumed")]
		internal extern int BytesConsumed();

		[NativeExtern(NativeTarget.Java, "bytesProduced")]
		internal extern int BytesProduced();
	}

	internal static class JavaTasks
	{
		/// <summary>
		/// Runs a <c>java.lang.Runnable</c> of Java. Not a call through the interface
		/// <see cref="IL2X.Java.Lang.Runnable"/>: the compiler knows every class of the program that implements
		/// an interface and calls the method of the one class there is (System.Threading.Thread) directly,
		/// and an object of Java is none of the program.
		/// </summary>
		[NativeExtern(NativeTarget.Java, "interface java/lang/Runnable.run()V")]
		internal static extern void Run(object task);
	}

	internal static class JavaEnums
	{
		/// <summary>The name of a value of an enumeration of Java, as its class declares it.</summary>
		[NativeExtern(NativeTarget.Java, "virtual java/lang/Enum.name()Ljava/lang/String;")]
		internal static extern string Name(object value);
	}
}
