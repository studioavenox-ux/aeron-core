# AERON D2-10 S0.2 crash child. NON-PRODUCTION. Synthetic rows only.
#
# Loads a candidate native library (SQLCipher or SQLite3MC) in THIS process with ctypes and writes
# keyed batches. Progress is appended to a file so the parent can decide when to kill this process
# (TerminateProcess: no clean shutdown, no sqlite3_close). The key comes from the environment,
# never from the command line, so it does not appear in process listings.
#
# Usage: crash_child.py <native-dll> <db-path> <progress-file> <batches>
#   batches: number of committed batches of 50 rows to write before opening an uncommitted batch.
import ctypes
import os
import sys
import time

dll, db, progress, batches = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4])
key = os.environ["SPIKE_KEY"].encode("utf-8")

lib = ctypes.CDLL(dll)
SQLITE_OPEN_READWRITE = 0x2
SQLITE_OPEN_CREATE = 0x4

lib.sqlite3_open_v2.argtypes = [ctypes.c_char_p, ctypes.POINTER(ctypes.c_void_p), ctypes.c_int, ctypes.c_char_p]
lib.sqlite3_open_v2.restype = ctypes.c_int
lib.sqlite3_key.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_int]
lib.sqlite3_key.restype = ctypes.c_int
lib.sqlite3_exec.argtypes = [ctypes.c_void_p, ctypes.c_char_p, ctypes.c_void_p, ctypes.c_void_p, ctypes.POINTER(ctypes.c_char_p)]
lib.sqlite3_exec.restype = ctypes.c_int
lib.sqlite3_errmsg.argtypes = [ctypes.c_void_p]
lib.sqlite3_errmsg.restype = ctypes.c_char_p

handle = ctypes.c_void_p()
rc = lib.sqlite3_open_v2(db.encode("utf-8"), ctypes.byref(handle), SQLITE_OPEN_READWRITE | SQLITE_OPEN_CREATE, None)
if rc != 0:
    sys.exit(f"open failed rc={rc}")
rc = lib.sqlite3_key(handle, key, len(key))
if rc != 0:
    sys.exit(f"key failed rc={rc}")


def run(sql):
    rc_exec = lib.sqlite3_exec(handle, sql.encode("utf-8"), None, None, None)
    if rc_exec != 0:
        message = lib.sqlite3_errmsg(handle).decode("utf-8", "replace")
        sys.exit(f"exec failed rc={rc_exec}: {message}")


def note(line):
    # Append, flush and fsync so the parent sees each marker only after it is durable on this side.
    with open(progress, "a", encoding="utf-8") as f:
        f.write(line + "\n")
        f.flush()
        os.fsync(f.fileno())


run("PRAGMA synchronous = FULL")
run("PRAGMA journal_mode = WAL")
run("CREATE TABLE IF NOT EXISTS log(id INTEGER PRIMARY KEY, body TEXT)")
note("START")

for b in range(batches):
    values = ",".join(f"('batch-{b}-row-{i}')" for i in range(50))
    run("BEGIN; INSERT INTO log(body) VALUES " + values + "; COMMIT;")
    note(f"COMMIT {b + 1}")

# Deliberate interruption point: an uncommitted batch is open when the parent kills this process.
values = ",".join(f"('open-{i}')" for i in range(50))
run("BEGIN; INSERT INTO log(body) VALUES " + values + ";")
note("OPEN_TXN")
time.sleep(3600)
