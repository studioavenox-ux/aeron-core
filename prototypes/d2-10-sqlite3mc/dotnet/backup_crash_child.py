# AERON D2-10 S0.2 interrupted-backup child. NON-PRODUCTION; synthetic rows only.
# Opens two pre-created encrypted databases, copies one page at a time with SQLite's backup API,
# and fsyncs progress so the parent can terminate this process mid-copy. Key is environment-only.
# Usage: backup_crash_child.py <native-dll> <source-db> <destination-db> <progress-file>
import ctypes
import os
import sys
import time


dll_path, source_path, destination_path, progress_path = sys.argv[1:]
key = os.environ["SPIKE_KEY"].encode("utf-8")

lib = ctypes.CDLL(dll_path)
SQLITE_OPEN_READWRITE = 0x00000002
SQLITE_OK = 0
SQLITE_BUSY = 5
SQLITE_LOCKED = 6
SQLITE_DONE = 101

lib.sqlite3_open_v2.argtypes = [
    ctypes.c_char_p,
    ctypes.POINTER(ctypes.c_void_p),
    ctypes.c_int,
    ctypes.c_char_p,
]
lib.sqlite3_open_v2.restype = ctypes.c_int
lib.sqlite3_key.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_int]
lib.sqlite3_key.restype = ctypes.c_int
lib.sqlite3_backup_init.argtypes = [
    ctypes.c_void_p,
    ctypes.c_char_p,
    ctypes.c_void_p,
    ctypes.c_char_p,
]
lib.sqlite3_backup_init.restype = ctypes.c_void_p
lib.sqlite3_backup_step.argtypes = [ctypes.c_void_p, ctypes.c_int]
lib.sqlite3_backup_step.restype = ctypes.c_int
lib.sqlite3_backup_finish.argtypes = [ctypes.c_void_p]
lib.sqlite3_backup_finish.restype = ctypes.c_int
lib.sqlite3_close_v2.argtypes = [ctypes.c_void_p]
lib.sqlite3_close_v2.restype = ctypes.c_int


def note(message):
    with open(progress_path, "a", encoding="utf-8") as stream:
        stream.write(message + "\n")
        stream.flush()
        os.fsync(stream.fileno())


def open_keyed(path):
    handle = ctypes.c_void_p()
    rc = lib.sqlite3_open_v2(path.encode("utf-8"), ctypes.byref(handle), SQLITE_OPEN_READWRITE, None)
    if rc != SQLITE_OK:
        return None
    rc = lib.sqlite3_key(handle, key, len(key))
    if rc != SQLITE_OK:
        lib.sqlite3_close_v2(handle)
        return None
    return handle


source = open_keyed(source_path)
destination = open_keyed(destination_path)
if source is None or destination is None:
    sys.exit(20)

backup = lib.sqlite3_backup_init(destination, b"main", source, b"main")
if not backup:
    sys.exit(21)

note("BACKUP_STARTED")
calls = 0
copied_pages = 0
while True:
    rc = lib.sqlite3_backup_step(backup, 1)
    calls += 1
    if rc == SQLITE_OK:
        copied_pages += 1
    elif rc == SQLITE_DONE:
        note(f"BACKUP_DONE copied={copied_pages}")
        finish_rc = lib.sqlite3_backup_finish(backup)
        lib.sqlite3_close_v2(source)
        lib.sqlite3_close_v2(destination)
        sys.exit(0 if finish_rc == SQLITE_OK else 22)
    elif rc not in (SQLITE_BUSY, SQLITE_LOCKED):
        note(f"BACKUP_ERROR rc={rc} copied={copied_pages}")
        lib.sqlite3_backup_finish(backup)
        lib.sqlite3_close_v2(source)
        lib.sqlite3_close_v2(destination)
        sys.exit(23)

    note(f"BACKUP_STEP calls={calls} copied={copied_pages} rc={rc}")
    time.sleep(0.005)
