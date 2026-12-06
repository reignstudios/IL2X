/*
 * IL2X secure connections, see il2x_tls.h.
 */
#include "il2x_tls.h"
#include "il2x_runtime.h"

#include <stdlib.h>
#include <string.h>

#if defined(_WIN32) && !defined(IL2X_NO_TLS)

/*
 * ==== Windows: Schannel ====
 *
 * Like Winsock in il2x_socket.c, the library is not included and not linked: it is loaded when the first
 * session is created, and its functions are called through pointers. The types below are the ones of
 * <sspi.h> and <schannel.h> under names of their own.
 *
 * Sessions are created with the older form of the credentials (SCHANNEL_CRED), which every version of
 * Windows knows. With it the system offers TLS 1.2 at most: TLS 1.3 needs the newer form, and with it
 * messages after the handshake that this file would have to take care of.
 */

typedef il2x_native_int (__stdcall *il2x_tls_farproc)(void);

#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall LoadLibraryW(const wchar_t* fileName);
__declspec(dllimport) il2x_tls_farproc __stdcall GetProcAddress(void* module, const char* name);
#define IL2X_TLS_MODULE(library) (library)
#else
#define IL2X_TLS_MODULE(library) ((HMODULE)(library))
#endif

/* unsigned long has 32 bits on Windows, like the ULONG and DWORD of the headers of the system */
typedef unsigned long il2x_sc_ulong;

typedef struct il2x_sc_handle /* CredHandle, CtxtHandle */
{
	il2x_native_uint lower;
	il2x_native_uint upper;
} il2x_sc_handle;

typedef struct il2x_sc_buffer /* SecBuffer */
{
	il2x_sc_ulong count;
	il2x_sc_ulong type;
	void* data;
} il2x_sc_buffer;

typedef struct il2x_sc_buffers /* SecBufferDesc */
{
	il2x_sc_ulong version;
	il2x_sc_ulong count;
	il2x_sc_buffer* buffers;
} il2x_sc_buffers;

typedef struct il2x_sc_sizes /* SecPkgContext_StreamSizes */
{
	il2x_sc_ulong header;
	il2x_sc_ulong trailer;
	il2x_sc_ulong maximum;
	il2x_sc_ulong buffers;
	il2x_sc_ulong blockSize;
} il2x_sc_sizes;

typedef struct il2x_sc_credentials /* SCHANNEL_CRED */
{
	il2x_sc_ulong version;
	il2x_sc_ulong certificateCount;
	void* certificates;
	void* rootStore;
	il2x_sc_ulong mapperCount;
	void* mappers;
	il2x_sc_ulong algorithmCount;
	void* algorithms;
	il2x_sc_ulong protocols;
	il2x_sc_ulong minimumStrength;
	il2x_sc_ulong maximumStrength;
	il2x_sc_ulong sessionLifespan;
	il2x_sc_ulong flags;
	il2x_sc_ulong format;
} il2x_sc_credentials;

#define IL2X_SC_BUFFER_EMPTY   0
#define IL2X_SC_BUFFER_DATA    1
#define IL2X_SC_BUFFER_TOKEN   2
#define IL2X_SC_BUFFER_EXTRA   5
#define IL2X_SC_BUFFER_TRAILER 6
#define IL2X_SC_BUFFER_HEADER  7

#define IL2X_SC_OK                     0L
#define IL2X_SC_CONTINUE_NEEDED        0x00090312L
#define IL2X_SC_CONTEXT_EXPIRED        0x00090317L
#define IL2X_SC_INCOMPLETE_CREDENTIALS 0x00090320L
#define IL2X_SC_RENEGOTIATE            0x00090321L
#define IL2X_SC_INCOMPLETE_MESSAGE     ((long)0x80090318UL)

#define IL2X_SC_CREDENTIALS_VERSION 4
#define IL2X_SC_CREDENTIALS_OUTBOUND 2
#define IL2X_SC_ATTRIBUTE_STREAM_SIZES 4
#define IL2X_SC_SHUTDOWN 1

/* SCH_CRED_NO_DEFAULT_CREDS | SCH_CRED_AUTO_CRED_VALIDATION | SCH_USE_STRONG_CRYPTO */
#define IL2X_SC_CREDENTIAL_FLAGS (0x00000010UL | 0x00000020UL | 0x00400000UL)

/* ISC_REQ_REPLAY_DETECT | SEQUENCE_DETECT | CONFIDENTIALITY | USE_SUPPLIED_CREDS | ALLOCATE_MEMORY | EXTENDED_ERROR | STREAM */
#define IL2X_SC_REQUEST_FLAGS (0x00000004UL | 0x00000008UL | 0x00000010UL | 0x00000080UL | 0x00000100UL | 0x00004000UL | 0x00008000UL)

static struct il2x_sc_functions
{
	long (__stdcall *acquireCredentials)(wchar_t* principal, wchar_t* package, il2x_sc_ulong use, void* logon, void* data,
		void* getKey, void* getKeyArgument, il2x_sc_handle* credentials, il2x_i64* expiry);
	long (__stdcall *freeCredentials)(il2x_sc_handle* credentials);
	long (__stdcall *initializeContext)(il2x_sc_handle* credentials, il2x_sc_handle* context, wchar_t* target, il2x_sc_ulong request,
		il2x_sc_ulong reserved1, il2x_sc_ulong representation, il2x_sc_buffers* input, il2x_sc_ulong reserved2,
		il2x_sc_handle* newContext, il2x_sc_buffers* output, il2x_sc_ulong* attributes, il2x_i64* expiry);
	long (__stdcall *deleteContext)(il2x_sc_handle* context);
	long (__stdcall *freeBuffer)(void* buffer);
	long (__stdcall *queryAttributes)(il2x_sc_handle* context, il2x_sc_ulong attribute, void* buffer);
	long (__stdcall *encrypt)(il2x_sc_handle* context, il2x_sc_ulong quality, il2x_sc_buffers* message, il2x_sc_ulong sequence);
	long (__stdcall *decrypt)(il2x_sc_handle* context, il2x_sc_buffers* message, il2x_sc_ulong sequence, il2x_sc_ulong* quality);
	long (__stdcall *applyToken)(il2x_sc_handle* context, il2x_sc_buffers* input);
} il2x_sc;

static il2x_bool il2x_sc_started = 0;
static il2x_bool il2x_sc_available = 0;

#if defined(IL2X_THREADS)
static il2x_mutex il2x_sc_mutex = IL2X_MUTEX_INIT;
#endif

typedef struct il2x_tls_session
{
	il2x_sc_handle credentials;
	il2x_sc_handle context;
	il2x_bool hasContext;
	wchar_t* host;
	il2x_sc_sizes sizes;
} il2x_tls_session;

/* Stores the address of a function of the library in a member of il2x_sc. Returns 0 when there is no such function. */
static il2x_bool il2x_sc_load(void* library, const char* name, void* member)
{
	il2x_tls_farproc function = (il2x_tls_farproc)GetProcAddress(IL2X_TLS_MODULE(library), name);
	memcpy(member, &function, sizeof(function));
	return (il2x_bool)(function != 0);
}

/* Loads the library once. Returns whether it is there. */
static il2x_bool il2x_sc_start(void)
{
	il2x_bool available;
#if defined(IL2X_THREADS)
	il2x_mutex_lock(&il2x_sc_mutex);
#endif
	if (!il2x_sc_started)
	{
		void* library = (void*)LoadLibraryW(L"secur32.dll");
		il2x_sc_available = (il2x_bool)(library != 0
			&& il2x_sc_load(library, "AcquireCredentialsHandleW", &il2x_sc.acquireCredentials)
			&& il2x_sc_load(library, "FreeCredentialsHandle", &il2x_sc.freeCredentials)
			&& il2x_sc_load(library, "InitializeSecurityContextW", &il2x_sc.initializeContext)
			&& il2x_sc_load(library, "DeleteSecurityContext", &il2x_sc.deleteContext)
			&& il2x_sc_load(library, "FreeContextBuffer", &il2x_sc.freeBuffer)
			&& il2x_sc_load(library, "QueryContextAttributesW", &il2x_sc.queryAttributes)
			&& il2x_sc_load(library, "EncryptMessage", &il2x_sc.encrypt)
			&& il2x_sc_load(library, "DecryptMessage", &il2x_sc.decrypt)
			&& il2x_sc_load(library, "ApplyControlToken", &il2x_sc.applyToken));
		il2x_sc_started = 1;
	}
	available = il2x_sc_available;
#if defined(IL2X_THREADS)
	il2x_mutex_unlock(&il2x_sc_mutex);
#endif
	return available;
}

il2x_i32 il2x_tls_create(const il2x_char* host, il2x_native_int* session)
{
	static wchar_t package[] = L"Microsoft Unified Security Protocol Provider";
	il2x_tls_session* created;
	il2x_sc_credentials credentials;
	il2x_i64 expiry = 0;
	size_t length = 0;
	size_t i;
	long status;

	*session = 0;
	if (host == 0) return IL2X_TLS_ERROR_ARGUMENT;
	if (!il2x_sc_start()) return IL2X_TLS_ERROR_NOT_SUPPORTED;

	while (host[length] != 0) ++length;
	created = (il2x_tls_session*)malloc(sizeof(il2x_tls_session));
	if (created == 0) return IL2X_TLS_ERROR_MEMORY;
	memset(created, 0, sizeof(il2x_tls_session));

	created->host = (wchar_t*)malloc((length + 1) * sizeof(wchar_t));
	if (created->host == 0)
	{
		free(created);
		return IL2X_TLS_ERROR_MEMORY;
	}
	for (i = 0; i < length; ++i) created->host[i] = (wchar_t)host[i];
	created->host[length] = 0;

	/* the protocols and algorithms the system allows; no certificate of the client; the system checks the one of the server */
	memset(&credentials, 0, sizeof(credentials));
	credentials.version = IL2X_SC_CREDENTIALS_VERSION;
	credentials.flags = IL2X_SC_CREDENTIAL_FLAGS;

	status = il2x_sc.acquireCredentials(0, package, IL2X_SC_CREDENTIALS_OUTBOUND, 0, &credentials, 0, 0, &created->credentials, &expiry);
	if (status != IL2X_SC_OK)
	{
		free(created->host);
		free(created);
		return (il2x_i32)status;
	}

	*session = (il2x_native_int)created;
	return 0;
}

void il2x_tls_free(il2x_native_int session)
{
	il2x_tls_session* tls = (il2x_tls_session*)session;
	if (tls == 0) return;

	if (tls->hasContext) il2x_sc.deleteContext(&tls->context);
	il2x_sc.freeCredentials(&tls->credentials);
	free(tls->host);
	free(tls);
}

/* Copies what the system wants sent (and allocated for it) to the output, and frees it. */
static il2x_i32 il2x_sc_take_token(il2x_sc_buffer* token, il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount)
{
	il2x_i32 result = 0;
	if (token->data == 0) return 0;

	if (token->count != 0)
	{
		if (token->count > (il2x_sc_ulong)outputCapacity)
		{
			result = IL2X_TLS_ERROR_BUFFER;
		}
		else
		{
			memcpy(output, token->data, (size_t)token->count);
			*outputCount = (il2x_i32)token->count;
		}
	}
	il2x_sc.freeBuffer(token->data);
	token->data = 0;
	return result;
}

il2x_i32 il2x_tls_handshake(il2x_native_int session, const il2x_u8* input, il2x_i32 inputCount, il2x_i32* inputUsed,
	il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount, il2x_i32* state)
{
	il2x_tls_session* tls = (il2x_tls_session*)session;
	il2x_sc_buffer inBuffers[2];
	il2x_sc_buffer outBuffers[1];
	il2x_sc_buffers inDescription;
	il2x_sc_buffers outDescription;
	il2x_sc_ulong attributes = 0;
	il2x_i64 expiry = 0;
	il2x_i32 result;
	long status;

	*inputUsed = 0;
	*outputCount = 0;
	*state = IL2X_TLS_MORE;
	if (tls == 0 || inputCount < 0 || outputCapacity < 0) return IL2X_TLS_ERROR_ARGUMENT;

	/* nothing can be done without bytes of the server once the first message is out */
	if (tls->hasContext && inputCount == 0) return 0;

	outBuffers[0].count = 0;
	outBuffers[0].type = IL2X_SC_BUFFER_TOKEN;
	outBuffers[0].data = 0;
	outDescription.version = 0;
	outDescription.count = 1;
	outDescription.buffers = outBuffers;

	if (!tls->hasContext)
	{
		status = il2x_sc.initializeContext(&tls->credentials, 0, tls->host, IL2X_SC_REQUEST_FLAGS, 0, 0, 0, 0,
			&tls->context, &outDescription, &attributes, &expiry);
		if (status == IL2X_SC_OK || status == IL2X_SC_CONTINUE_NEEDED) tls->hasContext = 1;
	}
	else
	{
		inBuffers[0].count = (il2x_sc_ulong)inputCount;
		inBuffers[0].type = IL2X_SC_BUFFER_TOKEN;
		inBuffers[0].data = (void*)input; /* only read by the system */
		inBuffers[1].count = 0;
		inBuffers[1].type = IL2X_SC_BUFFER_EMPTY;
		inBuffers[1].data = 0;
		inDescription.version = 0;
		inDescription.count = 2;
		inDescription.buffers = inBuffers;

		status = il2x_sc.initializeContext(&tls->credentials, &tls->context, tls->host, IL2X_SC_REQUEST_FLAGS, 0, 0, &inDescription, 0,
			0, &outDescription, &attributes, &expiry);

		if (status == IL2X_SC_INCOMPLETE_MESSAGE)
		{
			il2x_sc_take_token(&outBuffers[0], output, 0, outputCount);
			return 0;
		}

		/* all of the input was used, except what the system says is of a later message */
		if (status == IL2X_SC_OK || status == IL2X_SC_CONTINUE_NEEDED || status == IL2X_SC_INCOMPLETE_CREDENTIALS)
		{
			*inputUsed = inputCount;
			if (inBuffers[1].type == IL2X_SC_BUFFER_EXTRA && inBuffers[1].count <= (il2x_sc_ulong)inputCount)
			{
				*inputUsed = inputCount - (il2x_i32)inBuffers[1].count;
			}
		}
	}

	/* also on errors: the message that tells the server what went wrong */
	result = il2x_sc_take_token(&outBuffers[0], output, outputCapacity, outputCount);

	if (status == IL2X_SC_OK)
	{
		if (result != 0) return result;
		status = il2x_sc.queryAttributes(&tls->context, IL2X_SC_ATTRIBUTE_STREAM_SIZES, &tls->sizes);
		if (status != IL2X_SC_OK) return (il2x_i32)status;
		*state = IL2X_TLS_DONE;
		return 0;
	}

	/* the server asks for a certificate of the client: the next step goes on without one */
	if (status == IL2X_SC_CONTINUE_NEEDED || status == IL2X_SC_INCOMPLETE_CREDENTIALS)
	{
		if (result != 0) return result;
		*state = IL2X_TLS_CONTINUE;
		return 0;
	}
	return (il2x_i32)status;
}

il2x_i32 il2x_tls_sizes(il2x_native_int session, il2x_i32* header, il2x_i32* trailer, il2x_i32* maximum)
{
	il2x_tls_session* tls = (il2x_tls_session*)session;
	if (tls == 0 || tls->sizes.maximum == 0) return IL2X_TLS_ERROR_ARGUMENT;

	*header = (il2x_i32)tls->sizes.header;
	*trailer = (il2x_i32)tls->sizes.trailer;
	*maximum = (il2x_i32)tls->sizes.maximum;
	return 0;
}

il2x_i32 il2x_tls_encrypt(il2x_native_int session, const il2x_u8* data, il2x_i32 count,
	il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount)
{
	il2x_tls_session* tls = (il2x_tls_session*)session;
	il2x_sc_buffer buffers[4];
	il2x_sc_buffers description;
	long status;

	*outputCount = 0;
	if (tls == 0 || count < 0 || (il2x_sc_ulong)count > tls->sizes.maximum) return IL2X_TLS_ERROR_ARGUMENT;
	if (outputCapacity < 0 || (il2x_sc_ulong)outputCapacity < tls->sizes.header + (il2x_sc_ulong)count + tls->sizes.trailer) return IL2X_TLS_ERROR_BUFFER;

	/* the record is made in place: header, bytes, trailer */
	if (count != 0) memcpy(output + tls->sizes.header, data, (size_t)count);

	buffers[0].count = tls->sizes.header;
	buffers[0].type = IL2X_SC_BUFFER_HEADER;
	buffers[0].data = output;
	buffers[1].count = (il2x_sc_ulong)count;
	buffers[1].type = IL2X_SC_BUFFER_DATA;
	buffers[1].data = output + tls->sizes.header;
	buffers[2].count = tls->sizes.trailer;
	buffers[2].type = IL2X_SC_BUFFER_TRAILER;
	buffers[2].data = output + tls->sizes.header + count;
	buffers[3].count = 0;
	buffers[3].type = IL2X_SC_BUFFER_EMPTY;
	buffers[3].data = 0;
	description.version = 0;
	description.count = 4;
	description.buffers = buffers;

	status = il2x_sc.encrypt(&tls->context, 0, &description, 0);
	if (status != IL2X_SC_OK) return (il2x_i32)status;

	*outputCount = (il2x_i32)(buffers[0].count + buffers[1].count + buffers[2].count);
	return 0;
}

il2x_i32 il2x_tls_decrypt(il2x_native_int session, il2x_u8* input, il2x_i32 inputCount, il2x_i32* inputUsed,
	il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount, il2x_i32* state)
{
	il2x_tls_session* tls = (il2x_tls_session*)session;
	il2x_sc_buffer buffers[4];
	il2x_sc_buffers description;
	il2x_sc_ulong extra = 0;
	long status;
	int i;

	*inputUsed = 0;
	*outputCount = 0;
	*state = IL2X_TLS_MORE;
	if (tls == 0 || inputCount < 0 || outputCapacity < 0) return IL2X_TLS_ERROR_ARGUMENT;
	if (inputCount == 0) return 0;

	buffers[0].count = (il2x_sc_ulong)inputCount;
	buffers[0].type = IL2X_SC_BUFFER_DATA;
	buffers[0].data = input;
	for (i = 1; i < 4; ++i)
	{
		buffers[i].count = 0;
		buffers[i].type = IL2X_SC_BUFFER_EMPTY;
		buffers[i].data = 0;
	}
	description.version = 0;
	description.count = 4;
	description.buffers = buffers;

	status = il2x_sc.decrypt(&tls->context, &description, 0, 0);
	if (status == IL2X_SC_INCOMPLETE_MESSAGE) return 0;
	if (status != IL2X_SC_OK && status != IL2X_SC_CONTEXT_EXPIRED && status != IL2X_SC_RENEGOTIATE) return (il2x_i32)status;

	/* the bytes of the record are somewhere in the input now; what follows the record is "extra" */
	for (i = 0; i < 4; ++i)
	{
		if (buffers[i].type == IL2X_SC_BUFFER_DATA && status == IL2X_SC_OK && buffers[i].count != 0)
		{
			if (buffers[i].count > (il2x_sc_ulong)outputCapacity) return IL2X_TLS_ERROR_BUFFER;
			memcpy(output, buffers[i].data, (size_t)buffers[i].count);
			*outputCount = (il2x_i32)buffers[i].count;
		}
		else if (buffers[i].type == IL2X_SC_BUFFER_EXTRA)
		{
			extra = buffers[i].count;
		}
	}
	*inputUsed = extra <= (il2x_sc_ulong)inputCount ? inputCount - (il2x_i32)extra : inputCount;

	if (status == IL2X_SC_CONTEXT_EXPIRED) *state = IL2X_TLS_CLOSED;
	else if (status == IL2X_SC_RENEGOTIATE) *state = IL2X_TLS_RENEGOTIATE;
	else *state = IL2X_TLS_DONE;
	return 0;
}

il2x_i32 il2x_tls_shutdown(il2x_native_int session, il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount)
{
	il2x_tls_session* tls = (il2x_tls_session*)session;
	il2x_sc_buffer inBuffers[1];
	il2x_sc_buffer outBuffers[1];
	il2x_sc_buffers inDescription;
	il2x_sc_buffers outDescription;
	il2x_sc_ulong token = IL2X_SC_SHUTDOWN;
	il2x_sc_ulong attributes = 0;
	il2x_i64 expiry = 0;
	long status;

	*outputCount = 0;
	if (tls == 0 || outputCapacity < 0) return IL2X_TLS_ERROR_ARGUMENT;
	if (!tls->hasContext) return 0;

	inBuffers[0].count = (il2x_sc_ulong)sizeof(token);
	inBuffers[0].type = IL2X_SC_BUFFER_TOKEN;
	inBuffers[0].data = &token;
	inDescription.version = 0;
	inDescription.count = 1;
	inDescription.buffers = inBuffers;
	status = il2x_sc.applyToken(&tls->context, &inDescription);
	if (status != IL2X_SC_OK) return (il2x_i32)status;

	outBuffers[0].count = 0;
	outBuffers[0].type = IL2X_SC_BUFFER_TOKEN;
	outBuffers[0].data = 0;
	outDescription.version = 0;
	outDescription.count = 1;
	outDescription.buffers = outBuffers;
	status = il2x_sc.initializeContext(&tls->credentials, &tls->context, tls->host, IL2X_SC_REQUEST_FLAGS, 0, 0, 0, 0,
		0, &outDescription, &attributes, &expiry);

	if (status != IL2X_SC_OK && status != IL2X_SC_CONTEXT_EXPIRED)
	{
		il2x_sc_take_token(&outBuffers[0], output, 0, outputCount);
		return (il2x_i32)status;
	}
	return il2x_sc_take_token(&outBuffers[0], output, outputCapacity, outputCount);
}

#else

/*
 * ==== No TLS ====
 *
 * Platforms with a TLS library add their own block above.
 */

il2x_i32 il2x_tls_create(const il2x_char* host, il2x_native_int* session)
{
	(void)host;
	*session = 0;
	return IL2X_TLS_ERROR_NOT_SUPPORTED;
}

void il2x_tls_free(il2x_native_int session)
{
	(void)session;
}

il2x_i32 il2x_tls_handshake(il2x_native_int session, const il2x_u8* input, il2x_i32 inputCount, il2x_i32* inputUsed,
	il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount, il2x_i32* state)
{
	(void)session;
	(void)input;
	(void)inputCount;
	(void)output;
	(void)outputCapacity;
	*inputUsed = 0;
	*outputCount = 0;
	*state = IL2X_TLS_MORE;
	return IL2X_TLS_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_tls_sizes(il2x_native_int session, il2x_i32* header, il2x_i32* trailer, il2x_i32* maximum)
{
	(void)session;
	*header = 0;
	*trailer = 0;
	*maximum = 0;
	return IL2X_TLS_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_tls_encrypt(il2x_native_int session, const il2x_u8* data, il2x_i32 count,
	il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount)
{
	(void)session;
	(void)data;
	(void)count;
	(void)output;
	(void)outputCapacity;
	*outputCount = 0;
	return IL2X_TLS_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_tls_decrypt(il2x_native_int session, il2x_u8* input, il2x_i32 inputCount, il2x_i32* inputUsed,
	il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount, il2x_i32* state)
{
	(void)session;
	(void)input;
	(void)inputCount;
	(void)output;
	(void)outputCapacity;
	*inputUsed = 0;
	*outputCount = 0;
	*state = IL2X_TLS_MORE;
	return IL2X_TLS_ERROR_NOT_SUPPORTED;
}

il2x_i32 il2x_tls_shutdown(il2x_native_int session, il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount)
{
	(void)session;
	(void)output;
	(void)outputCapacity;
	*outputCount = 0;
	return IL2X_TLS_ERROR_NOT_SUPPORTED;
}

#endif
