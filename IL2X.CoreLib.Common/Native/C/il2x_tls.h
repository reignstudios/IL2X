/*
 * IL2X secure connections (System.Net.Security.SslStream, and with it "https" for the HTTP clients). Only
 * linked into programs that use them.
 *
 * The runtime has no cryptography of its own: il2x_tls.c uses what the operating system has.
 *
 *   Windows        Schannel (secur32.dll), loaded when the first session is created: TLS 1.2 and older
 *                  versions the system allows, with the certificate of the server checked against the
 *                  certificates the system trusts and against the name of the host
 *   anything else  il2x_tls_create returns IL2X_TLS_ERROR_NOT_SUPPORTED. Platforms with a TLS library add
 *                  their own block to il2x_tls.c.
 *
 * The functions do not touch the network: they turn bytes into bytes. What a function writes to its output
 * is to be sent to the other side; what the other side sent is passed as input. That way the caller decides
 * how bytes are sent and received (waiting or not).
 *
 * Every function returns 0, one of the IL2X_TLS_ERROR codes, or an error code of the system (on Windows a
 * SECURITY_STATUS such as 0x80090325, a negative number).
 *
 * A session is used by one thread at a time, except that one thread may encrypt while another decrypts.
 */
#ifndef IL2X_TLS_H
#define IL2X_TLS_H

#include "il2x_platform.h"

#define IL2X_TLS_ERROR_NOT_SUPPORTED (-1)
#define IL2X_TLS_ERROR_BUFFER        (-2) /* the output does not fit */
#define IL2X_TLS_ERROR_MEMORY        (-3)
#define IL2X_TLS_ERROR_ARGUMENT      (-4)

/* What a step of the handshake or of decryption ended with. */
#define IL2X_TLS_DONE        0 /* handshake: complete. decrypt: the output has the bytes of a record (maybe none) */
#define IL2X_TLS_MORE        1 /* nothing was used: more bytes of the other side are needed first */
#define IL2X_TLS_CLOSED      2 /* decrypt: the other side has ended the session */
#define IL2X_TLS_RENEGOTIATE 3 /* decrypt: the other side asks for a new handshake, which is not supported */
#define IL2X_TLS_CONTINUE    4 /* handshake: call again, with the input that was not used and what arrives */

/* Creates a session of a client with the server of the given name (zero terminated UTF-16). */
il2x_i32 il2x_tls_create(const il2x_char* host, il2x_native_int* session);

/* Frees a session. Nothing is sent. */
void il2x_tls_free(il2x_native_int session);

/*
 * A step of the handshake. The first call has no input. inputUsed receives how many bytes of the input were
 * used, outputCount how many bytes for the other side were written to output, state one of IL2X_TLS_DONE,
 * IL2X_TLS_MORE and IL2X_TLS_CONTINUE. Input that was not used when the handshake is done is for
 * il2x_tls_decrypt.
 */
il2x_i32 il2x_tls_handshake(il2x_native_int session, const il2x_u8* input, il2x_i32 inputCount, il2x_i32* inputUsed,
	il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount, il2x_i32* state);

/*
 * After the handshake: what encryption adds before (header) and after (trailer) the bytes of a record, and
 * how many bytes a record can have (maximum).
 */
il2x_i32 il2x_tls_sizes(il2x_native_int session, il2x_i32* header, il2x_i32* trailer, il2x_i32* maximum);

/* Encrypts up to "maximum" bytes into a record; the output needs room for header + count + trailer bytes. */
il2x_i32 il2x_tls_encrypt(il2x_native_int session, const il2x_u8* data, il2x_i32 count,
	il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount);

/*
 * Decrypts the first record of the input, which is changed by it. inputUsed receives how many bytes of the
 * input were used, outputCount how many bytes were written to output (it needs room for "maximum" bytes),
 * state one of IL2X_TLS_DONE, IL2X_TLS_MORE, IL2X_TLS_CLOSED and IL2X_TLS_RENEGOTIATE.
 */
il2x_i32 il2x_tls_decrypt(il2x_native_int session, il2x_u8* input, il2x_i32 inputCount, il2x_i32* inputUsed,
	il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount, il2x_i32* state);

/* Writes the message that tells the other side that the session ends. */
il2x_i32 il2x_tls_shutdown(il2x_native_int session, il2x_u8* output, il2x_i32 outputCapacity, il2x_i32* outputCount);

#endif
