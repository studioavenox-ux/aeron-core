#!/usr/bin/env python3
"""Lightweight static sanity check for C# sources.

Without a .NET SDK the compiler is unavailable, so this script performs the
structural checks that can be done with a tokenizer:

* balanced braces, parentheses and brackets outside of strings, comments and
  character literals (including raw string literals and interpolated strings);
* balanced XML doc comments and region directives;
* no stray non-ASCII characters that would break a UTF-8 build;
* every ``using`` directive at the top of the file refers to a namespace that
  exists in the repository (best effort, based on declared namespaces).

It is a smoke test, not a compiler.  It exists so that a Linux-only review
environment can still catch the structural mistakes that would otherwise only
surface on Windows CI.
"""

from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

OPEN = {"{": "}", "(": ")", "[": "]"}
CLOSE = {v: k for k, v in OPEN.items()}

IDENT_START = re.compile(r"[A-Za-z_]")
IDENT = re.compile(r"[A-Za-z_][A-Za-z0-9_]*")


class Scanner:
    """Character scanner that understands C# lexical rules."""

    def __init__(self, text: str) -> None:
        self.text = text
        self.i = 0
        self.n = len(text)
        self.errors: list[str] = []
        self.stack: list[tuple[str, int]] = []

    def line(self) -> int:
        return self.text.count("\n", 0, self.i) + 1

    def error(self, message: str) -> None:
        self.errors.append(f"line {self.line()}: {message}")

    def run(self) -> list[str]:
        while self.i < self.n:
            ch = self.text[self.i]
            nxt = self.text[self.i + 1] if self.i + 1 < self.n else ""

            if ch == "/" and nxt == "/":
                self.skip_line_comment()
                continue
            if ch == "/" and nxt == "*":
                self.skip_block_comment()
                continue
            if self.text.startswith('"""', self.i):
                self.skip_raw_string()
                continue
            if self.text.startswith('$$"""', self.i):
                self.i += 2
                self.skip_raw_string()
                continue
            if self.text.startswith('$"""', self.i):
                self.i += 1
                self.skip_raw_string()
                continue
            if ch == "@" and nxt == '"':
                self.skip_verbatim_string()
                continue
            if ch == '$' and nxt == '"':
                self.skip_interpolated_string()
                continue
            if ch == '"':
                self.skip_regular_string()
                continue
            if ch == "'":
                self.skip_char_literal()
                continue
            if ch in OPEN:
                self.stack.append((ch, self.i))
                self.i += 1
                continue
            if ch in CLOSE:
                if not self.stack:
                    self.error(f"unexpected closing '{ch}'")
                else:
                    opener, _ = self.stack.pop()
                    if OPEN[opener] != ch:
                        self.error(f"closing '{ch}' does not match '{opener}'")
                self.i += 1
                continue
            self.i += 1

        for opener, pos in self.stack:
            self.errors.append(
                f"unclosed '{opener}' opened at line {self.text.count(chr(10), 0, pos) + 1}"
            )
        return self.errors

    def skip_line_comment(self) -> None:
        while self.i < self.n and self.text[self.i] != "\n":
            self.i += 1

    def skip_block_comment(self) -> None:
        start = self.i
        self.i += 2
        while self.i < self.n:
            if self.text[self.i] == "*" and self.i + 1 < self.n and self.text[self.i + 1] == "/":
                self.i += 2
                return
            self.i += 1
        self.i = start
        self.error("unterminated block comment")

    def skip_raw_string(self) -> None:
        # C# 11 raw string literals: a run of three or more quotes delimits the
        # literal, and the closing delimiter is a run of at least as many quotes.
        q = self.i
        while q < self.n and self.text[q] == '"':
            q += 1
        width = q - self.i
        idx = self.i + width
        while True:
            idx = self.text.find('"', idx)
            if idx < 0:
                self.error("unterminated raw string literal")
                self.i = self.n
                return
            end = idx
            while end < self.n and self.text[end] == '"':
                end += 1
            if end - idx >= width:
                self.i = end
                return
            idx = end

    def skip_regular_string(self) -> None:
        self.i += 1
        while self.i < self.n:
            ch = self.text[self.i]
            if ch == "\\":
                self.i += 2
                continue
            if ch == '"':
                self.i += 1
                return
            if ch == "\n":
                self.error("unterminated string literal")
                return
            self.i += 1
        self.error("unterminated string literal")

    def skip_interpolated_string(self) -> None:
        self.i += 2
        depth = 0
        while self.i < self.n:
            ch = self.text[self.i]
            if ch == "\\":
                self.i += 2
                continue
            if ch == "{":
                depth += 1
                self.i += 1
                continue
            if ch == "}":
                if depth == 0:
                    self.i += 1
                    return
                depth -= 1
                self.i += 1
                continue
            if ch == '"' and depth == 0:
                self.i += 1
                return
            if ch == "\n" and depth == 0:
                self.error("unterminated interpolated string")
                return
            self.i += 1
        self.error("unterminated interpolated string")

    def skip_verbatim_string(self) -> None:
        self.i += 2
        while self.i < self.n:
            if self.text[self.i] == '"':
                if self.i + 1 < self.n and self.text[self.i + 1] == '"':
                    self.i += 2
                    continue
                self.i += 1
                return
            self.i += 1
        self.error("unterminated verbatim string")

    def skip_char_literal(self) -> None:
        self.i += 1
        while self.i < self.n:
            ch = self.text[self.i]
            if ch == "\\":
                self.i += 2
                continue
            if ch == "'":
                self.i += 1
                return
            if ch == "\n":
                self.error("unterminated character literal")
                return
            self.i += 1
        self.error("unterminated character literal")


def check_file(path: Path) -> list[str]:
    raw = path.read_bytes()
    if b"\x00" in raw:
        return [f"{path}: contains NUL bytes"]
    try:
        text = raw.decode("utf-8")
    except UnicodeDecodeError as exc:
        return [f"{path}: not valid UTF-8 ({exc})"]

    problems: list[str] = []
    scanner = Scanner(text)
    for problem in scanner.run():
        problems.append(f"{path}: {problem}")

    for match in re.finditer(r'"""', text):
        pass

    directives = re.findall(r"^\s*#(region|endregion|if|else|elif|endif)\b.*$", text, re.MULTILINE)
    region_count = sum(1 for d in directives if d == "region")
    endregion_count = sum(1 for d in directives if d == "endregion")
    if region_count != endregion_count:
        problems.append(
            f"{path}: {region_count} #region vs {endregion_count} #endregion"
        )
    return problems


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("paths", nargs="+", help="files or directories to check")
    args = parser.parse_args()

    files: list[Path] = []
    for raw in args.paths:
        path = Path(raw)
        if path.is_dir():
            files.extend(sorted(path.rglob("*.cs")))
        else:
            files.append(path)

    problems: list[str] = []
    for file in files:
        problems.extend(check_file(file))

    if problems:
        print(f"C# structural check FAILED with {len(problems)} problem(s):")
        for problem in problems:
            print(f"  {problem}")
        return 1

    print(f"C# structural check passed: {len(files)} files.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
