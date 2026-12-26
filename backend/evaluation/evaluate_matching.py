"""Run the offline US-19 benchmark, or verify the archived report without writing."""

import argparse
import os
import platform
import sys
from hashlib import sha256
from itertools import zip_longest
from pathlib import Path

from . import validation

REPORT = Path(__file__).resolve().parents[2] / "docs/evaluation/report-v1.0.md"
ARCHIVED_MEASUREMENTS = (
    "bbfef7d50eaed0729e8fda9de6ec67b0fd327037bb9f489d709e16c52088bdfd"
)


def peak_bytes():
    if sys.platform != "win32":
        import resource

        rss = resource.getrusage(resource.RUSAGE_SELF).ru_maxrss
        return rss if sys.platform == "darwin" else rss * 1024

    import ctypes as ct
    from ctypes import wintypes

    class Counters(ct.Structure):
        _fields_ = [
            ("cb", wintypes.DWORD),
            ("faults", wintypes.DWORD),
            ("peak", ct.c_size_t),
            ("working_set_and_quotas", ct.c_size_t * 7),
        ]

    counters = Counters()
    counters.cb = ct.sizeof(counters)
    current = ct.windll.kernel32.GetCurrentProcess
    current.restype = wintypes.HANDLE
    get_memory = ct.windll.psapi.GetProcessMemoryInfo
    get_memory.argtypes = (wintypes.HANDLE, ct.POINTER(Counters), wintypes.DWORD)
    if not get_memory(current(), ct.byref(counters), counters.cb):
        raise ct.WinError()
    return counters.peak


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dataset", type=Path, default=validation.DATASET)
    parser.add_argument("--background-corpus", type=Path, default=validation.CORPUS)
    parser.add_argument(
        "--scorer", choices=["lightweight_v10"], default="lightweight_v10"
    )
    parser.add_argument("--threshold", type=float, default=0.55)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--sweep", action="store_true")
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args(argv)
    if not 0 <= args.threshold <= 1 or (args.check and args.threshold != 0.55):
        parser.error("Expected a threshold from 0 to 1, fixed at 0.55 for --check")
    try:
        run(args)
    except (OSError, ValueError) as exc:
        # Never echo the contents of invalid private fields.
        print(
            f"Benchmark validation failed ({type(exc).__name__}). Check inputs and archived report.",
            file=sys.stderr,
        )
        return 1
    return 0


def run(args):
    pairs, corpus = validation.load_dataset(args.dataset, args.background_corpus)
    digest = validation.fingerprint(args.dataset, args.background_corpus)
    # Set before importing the scoring engine (which loads NumPy).
    os.environ["OPENBLAS_NUM_THREADS"] = os.environ["OMP_NUM_THREADS"] = "1"
    import numpy
    import PIL

    from .benchmark import Engine
    from .report import Measurements, render

    engine = Engine(pairs, corpus, args.dataset.parent)
    result = engine.evaluate()
    if args.check:
        previous = (args.output or REPORT).read_text("utf8")
        raw = previous.partition("```json\n")[2].partition("\n```")[0]
        if sha256(raw.encode()).hexdigest() != ARCHIVED_MEASUREMENTS:
            raise ValueError("Archived timing samples changed")
        measurements = Measurements.model_validate_json(raw)
    else:
        samples = engine.measure()
        environment = (
            f"{platform.platform()} ({platform.machine()}), Python {platform.python_version()}, "
            f"NumPy {numpy.__version__}, Pillow {PIL.__version__}"
        )
        measurements = Measurements(
            environment=environment, peak_bytes=peak_bytes(), samples_ns=samples
        )
    content = render(
        result, measurements, digest, args.threshold, args.sweep or args.check
    )
    if args.check:
        if previous != content:
            # Locate drift without printing report text from user-supplied files.
            for number, (saved, computed) in enumerate(
                zip_longest(
                    previous.splitlines(keepends=True),
                    content.splitlines(keepends=True),
                    fillvalue="",
                ),
                1,
            ):
                if saved != computed:
                    field = next(
                        (
                            i
                            for i, (a, b) in enumerate(
                                zip_longest(saved.split("|"), computed.split("|"))
                            )
                            if a != b
                        ),
                        0,
                    )
                    print(
                        f"Report mismatch at line {number}, field {field}",
                        file=sys.stderr,
                    )
            raise ValueError("Report mismatch")
    elif args.output:
        args.output.write_text(content, encoding="utf8", newline="\n")
    else:
        sys.stdout.buffer.write(content.encode())


if __name__ == "__main__":
    raise SystemExit(main())
