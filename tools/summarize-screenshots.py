#!/usr/bin/env python3
"""Summarise the AERON screen renders.

The renders are produced by the desktop screenshot harness. This script reads the
PNG files back and reports, for each one, objective facts about the frame:
its pixel size, how many distinct colours it carries, and how much of the
surface is actually painted rather than left as the canvas colour.

The script is deliberately dependency free: it decodes the PNG with the standard
library only, so it runs on a bare Windows runner.

Usage:
    python tools/summarize-screenshots.py [--directory artifacts/screenshots]
"""

from __future__ import annotations

import argparse
import pathlib
import struct
import sys
import zlib

# The AERON canvas colour, taken from the design system token file.
CANVAS = (0x08, 0x0B, 0x10)


def _paeth(a: int, b: int, c: int) -> int:
    p = a + b - c
    pa = abs(p - a)
    pb = abs(p - b)
    pc = abs(p - c)

    if pa <= pb and pa <= pc:
        return a
    if pb <= pc:
        return b
    return c


def decode_png(path: pathlib.Path) -> tuple[int, int, bytearray]:
    """Decode an 8-bit PNG into (width, height, RGB pixels)."""
    data = path.read_bytes()

    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"{path.name} is not a PNG file")

    offset = 8
    width = height = 0
    bit_depth = colour_type = 0
    idat = bytearray()

    while offset < len(data):
        (length,) = struct.unpack(">I", data[offset:offset + 4])
        chunk_type = data[offset + 4:offset + 8]
        payload = data[offset + 8:offset + 8 + length]
        offset += 12 + length

        if chunk_type == b"IHDR":
            width, height, bit_depth, colour_type, _, _, interlace = struct.unpack(">IIBBBBB", payload)
            if bit_depth != 8:
                raise ValueError(f"{path.name} uses an unsupported bit depth {bit_depth}")
            if interlace:
                raise ValueError(f"{path.name} is interlaced")
        elif chunk_type == b"IDAT":
            idat.extend(payload)
        elif chunk_type == b"IEND":
            break

    channels = {0: 1, 2: 3, 3: 1, 4: 2, 6: 4}[colour_type]
    raw = zlib.decompress(bytes(idat))

    stride = width * channels
    pixels = bytearray(width * height * 3)
    previous = bytearray(stride)

    position = 0
    for row in range(height):
        filter_type = raw[position]
        position += 1

        line = bytearray(raw[position:position + stride])
        position += stride

        if filter_type == 1:
            for index in range(channels, stride):
                line[index] = (line[index] + line[index - channels]) & 0xFF
        elif filter_type == 2:
            for index in range(stride):
                line[index] = (line[index] + previous[index]) & 0xFF
        elif filter_type == 3:
            for index in range(stride):
                left = line[index - channels] if index >= channels else 0
                line[index] = (line[index] + ((left + previous[index]) >> 1)) & 0xFF
        elif filter_type == 4:
            for index in range(stride):
                left = line[index - channels] if index >= channels else 0
                upper_left = previous[index - channels] if index >= channels else 0
                line[index] = (line[index] + _paeth(left, previous[index], upper_left)) & 0xFF
        elif filter_type != 0:
            raise ValueError(f"{path.name} uses an unsupported filter {filter_type}")

        base = row * width * 3
        if channels == 3:
            pixels[base:base + width * 3] = line[:width * 3]
        elif channels == 4:
            for column in range(width):
                source = column * 4
                target = base + column * 3
                pixels[target] = line[source]
                pixels[target + 1] = line[source + 1]
                pixels[target + 2] = line[source + 2]
        else:
            raise ValueError(f"{path.name} uses an unsupported colour type {colour_type}")

        previous = line

    return width, height, pixels


def analyse(path: pathlib.Path) -> dict:
    width, height, pixels = decode_png(path)

    colours: set[int] = set()
    canvas = 0
    painted = 0
    sampled = 0

    # Sample every fourth pixel in each direction. That is enough to characterise
    # the frame and keeps the summary fast on a cold runner.
    for y in range(0, height, 4):
        row = y * width * 3
        for x in range(0, width, 4):
            index = row + x * 3
            red, green, blue = pixels[index], pixels[index + 1], pixels[index + 2]
            colours.add((red << 16) | (green << 8) | blue)
            sampled += 1
            if (red, green, blue) == CANVAS:
                canvas += 1
            else:
                painted += 1

    return {
        "name": path.name,
        "width": width,
        "height": height,
        "colours": len(colours),
        "canvas_pct": (canvas * 100.0 / sampled) if sampled else 0.0,
        "painted_pct": (painted * 100.0 / sampled) if sampled else 0.0,
        "bytes": path.stat().st_size,
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--directory",
        default="artifacts/screenshots",
        help="the directory that holds the rendered PNG files",
    )
    parser.add_argument(
        "--expect",
        type=int,
        default=0,
        help="the exact number of renders the harness is expected to produce (0 disables the check)",
    )
    parser.add_argument(
        "--min-renders",
        type=int,
        default=0,
        help="the smallest number of renders the harness is allowed to produce",
    )
    arguments = parser.parse_args()

    directory = pathlib.Path(arguments.directory)

    if not directory.is_dir():
        print(f"::error title=AERON screen renders::'{directory}' does not exist.")
        return 1

    renders = sorted(directory.glob("*.png"))

    if arguments.expect and len(renders) != arguments.expect:
        print(
            f"::error title=AERON screen renders::expected {arguments.expect} renders, "
            f"found {len(renders)}."
        )
        return 1

    if arguments.min_renders and len(renders) < arguments.min_renders:
        print(
            f"::error title=AERON screen renders::expected at least {arguments.min_renders} renders, "
            f"found {len(renders)}."
        )
        return 1

    print("::notice title=AERON screen renders::"
          f"{len(renders)} renders analysed from '{directory}'.")

    failures = 0
    reports: list[dict] = []

    for render in renders:
        try:
            report = analyse(render)
        except Exception as error:  # noqa: BLE001 - the summary must report, not crash
            print(f"::error title=AERON screen render::{render.name} could not be read: {error}")
            failures += 1
            continue

        reports.append(report)

        # A frame that carries fewer than a handful of colours, or that is almost
        # entirely canvas, did not paint the shell.
        if report["colours"] < 4 or report["painted_pct"] < 10.0:
            print(
                f"::error title=AERON screen render::{report['name']} does not look "
                f"like a rendered shell (colours={report['colours']}, "
                f"painted={report['painted_pct']:.1f}%)."
            )
            failures += 1

    # One consolidated line so the whole set of frames is visible without opening
    # the artifact, followed by the per-frame detail.
    if reports:
        table = " ~ ".join(
            f"{report['name']} {report['width']}x{report['height']} "
            f"c={report['colours']} p={report['painted_pct']:.0f}%"
            for report in reports
        )
        print(f"::notice title=AERON screen renders::{table}")

    for report in reports:
        print(
            f"::notice title=AERON screen render::{report['name']} "
            f"{report['width']}x{report['height']} "
            f"colours={report['colours']} "
            f"painted={report['painted_pct']:.1f}% "
            f"canvas={report['canvas_pct']:.1f}% "
            f"bytes={report['bytes']}"
        )

    if failures:
        print(f"::error title=AERON screen renders::{failures} render(s) failed the visual sanity check.")
        return 1

    print(f"::notice title=AERON screen renders::all {len(renders)} renders passed the visual sanity check.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
