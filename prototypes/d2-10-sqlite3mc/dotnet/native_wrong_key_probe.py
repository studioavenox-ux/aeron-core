# AERON D2-10 S0.2 native-diagnostics probe. NON-PRODUCTION; synthetic database only.
# The key is read from the environment, not argv. stdout/stderr are captured by the parent test;
# this child intentionally never prints the key, SQL text, or native error text.
import ctypes
import os
import sys


dll_path, database_path = sys.argv[1], sys.argv[2]
key = os.environ["SPIKE_KEY"].encode("utf-8")

lib = ctypes.CDLL(dll_path)
SQLITE_OPEN_READWRITE = 0x00000002
SQLITE_NOTADB = 26

lib.sqlite3_open_v2.argtypes = [
    ctypes.c_char_p,
    ctypes.POINTER(ctypes.c_void_p),
    ctypes.c_int,
    ctypes.c_char_p,
]
lib.sqlite3_open_v2.restype = ctypes.c_int
lib.sqlite3_key.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_int]
lib.sqlite3_key.restype = ctypes.c_int
lib.sqlite3_exec.argtypes = [
    ctypes.c_void_p,
    ctypes.c_char_p,
    ctypes.c_void_p,
    ctypes.c_void_p,
    ctypes.POINTER(ctypes.c_char_p),
]
lib.sqlite3_exec.restype = ctypes.c_int
lib.sqlite3_close_v2.argtypes = [ctypes.c_void_p]
lib.sqlite3_close_v2.restype = ctypes.c_int

handle = ctypes.c_void_p()
rc = lib.sqlite3_open_v2(database_path.encode("utf-8"), ctypes.byref(handle), SQLITE_OPEN_READWRITE, None)
if rc != 0:
    sys.exit(10)

rc = lib.sqlite3_key(handle, key, len(key))
if rc != 0:
    lib.sqlite3_close_v2(handle)
    sys.exit(11)

error_message = ctypes.c_char_p()
rc = lib.sqlite3_exec(handle, b"SELECT count(*) FROM sqlite_master", None, None, ctypes.byref(error_message))
close_rc = lib.sqlite3_close_v2(handle)
if (rc & 0xFF) != SQLITE_NOTADB:
    sys.exit(12)
if close_rc != 0:
    sys.exit(13)
sys.exit(0)
