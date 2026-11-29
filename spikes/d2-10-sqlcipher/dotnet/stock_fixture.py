# AERON D2-10 S0 spike. NON-PRODUCTION. Synthetic data only.
# Uses the stock SQLite bundled with CPython (a separate process, NOT the candidate library)
# to create and verify unkeyed databases. This proves cross-build compatibility for plain files.
import sqlite3
import sys

mode = sys.argv[1]
path = sys.argv[2]

if mode == "create":
    con = sqlite3.connect(path)
    con.execute("PRAGMA journal_mode=WAL")
    con.execute("CREATE TABLE legacy(id INTEGER PRIMARY KEY, body TEXT)")
    con.executemany(
        "INSERT INTO legacy(body) VALUES (?)",
        [("STOCK-TOKEN-A1",), ("legacy row two",), ("legacy row three",)],
    )
    con.commit()
    con.close()
    print("created")
    sys.exit(0)

if mode == "verify":
    table = sys.argv[3]
    expected = int(sys.argv[4])
    con = sqlite3.connect(path)
    count = con.execute(f"SELECT count(*) FROM {table}").fetchone()[0]
    integrity = con.execute("PRAGMA integrity_check").fetchone()[0]
    con.close()
    print(f"rows={count} integrity={integrity}")
    sys.exit(0 if count == expected and integrity == "ok" else 1)

print("unknown mode")
sys.exit(2)
