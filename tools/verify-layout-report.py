#!/usr/bin/env python3
"""Verify the AERON Mission 08 layout audit report.

The desktop screenshot harness renders the real shell and audits every frame it
takes: the surface must be laid out at the requested logical size, nothing may
reach outside the shell, no text run may paint outside the space it was given,
and the frame must carry real content. The harness writes the result of that
audit to a JSON report.

This script reads that report back and turns it into a CI gate. It is the
independent, tooling-side check: the harness fails the test run itself, and this
script fails the workflow step even if the report was written by an older run.

Usage:
    python tools/verify-layout-report.py [--report artifacts/mission08/layout-report.json]
"""

from __future__ import annotations

import argparse
import json
import pathlib
import sys


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--report",
        default="artifacts/mission08/layout-report.json",
        help="the layout audit report written by the screenshot harness",
    )
    parser.add_argument(
        "--min-renders",
        type=int,
        default=35,
        help="the smallest number of audited renders the report must contain",
    )
    arguments = parser.parse_args()

    report_path = pathlib.Path(arguments.report)

    if not report_path.is_file():
        print(f"::error title=AERON layout audit::'{report_path}' was not produced.")
        return 1

    try:
        document = json.loads(report_path.read_text(encoding="utf-8"))
    except Exception as error:  # noqa: BLE001 - the gate must report, not crash
        print(f"::error title=AERON layout audit::'{report_path}' could not be read: {error}")
        return 1

    renders = document.get("renders") or []

    if len(renders) < arguments.min_renders:
        print(
            f"::error title=AERON layout audit::the report holds {len(renders)} audited "
            f"renders, expected at least {arguments.min_renders}."
        )
        return 1

    failures = 0
    summary = []

    for render in renders:
        findings = render.get("Findings") or []
        name = f"{render.get('Screen')} {render.get('Viewport')}"

        summary.append(
            f"{name} {render.get('PixelWidth')}x{render.get('PixelHeight')}px "
            f"@{render.get('Dpi')}dpi "
            f"elements={render.get('ElementCount')} "
            f"colours={render.get('DistinctColours')} "
            f"painted={render.get('PaintedPercent'):.1f}%"
        )

        for finding in findings:
            print(f"::error title=AERON layout audit::{name}: {finding}")
            failures += 1

    print(
        "::notice title=AERON layout audit::"
        f"{len(renders)} audited renders, {len(renders) - failures} clean."
    )

    if summary:
        print("::notice title=AERON layout audit::" + " ~ ".join(summary))

    if failures:
        print(f"::error title=AERON layout audit::{failures} layout defect(s) found.")
        return 1

    print("::notice title=AERON layout audit::every audited render is free of layout defects.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
