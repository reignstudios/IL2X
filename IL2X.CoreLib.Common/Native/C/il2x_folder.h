/*
 * IL2X special folders of Windows (System.Environment.GetFolderPath). Only linked into programs that ask for
 * one. On the other systems the core library finds the folders itself, from environment variables.
 */
#ifndef IL2X_FOLDER_H
#define IL2X_FOLDER_H

#include "il2x_platform.h"

/* The buffer il2x_folder_path writes to must have room for this many characters (MAX_PATH of Windows). */
#define IL2X_FOLDER_CAPACITY 260

/*
 * Stores the path of a special folder as UTF-16 text that is not zero terminated and returns its length; 0
 * when the system has no such folder, when the folder does not exist, and on systems other than Windows.
 * folder is a value of System.Environment.SpecialFolder, which is a CSIDL of Windows; options is a value of
 * System.Environment.SpecialFolderOption, which are flags for it.
 */
il2x_i32 il2x_folder_path(il2x_i32 folder, il2x_i32 options, il2x_char* buffer);

#endif
