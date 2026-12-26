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
        "--scorer",
        choices=["lightweight_v10", "onnx_v10", "lightweight_v11"],
        default="lightweight_v10",
    )
    parser.add_argument(
        "--compare-scorers",
        choices=["lightweight_v10,onnx_v10", "lightweight_v10,lightweight_v11"],
    )
    parser.add_argument("--holdout", type=Path)
    parser.add_argument("--cv-folds", type=int, choices=[0, 5], default=0)
    parser.add_argument("--threshold", type=float, default=0.55)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--sweep", action="store_true")
    parser.add_argument("--check", action="store_true")
    args = parser.parse_args(argv)
    if args.compare_scorers == "lightweight_v10,lightweight_v11":
        if (
            not args.holdout
            or args.cv_folds != 5
            or args.sweep
            or args.threshold != 0.55
            or args.scorer != "lightweight_v10"
        ):
            parser.error("CR-01 requires --holdout and --cv-folds 5 at 0.55")
    elif (
        args.holdout
        or args.cv_folds
        or (args.scorer == "lightweight_v11" and (args.check or args.compare_scorers))
    ):
        parser.error("Use the CR-01 comparison for holdout, CV or v1.1 verification")
    elif (args.compare_scorers or args.scorer == "onnx_v10") and (
        args.check or args.sweep or args.threshold != 0.55
    ):
        parser.error(
            "Image comparison uses the frozen threshold 0.55 without --check or --sweep"
        )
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


def locate_drift(previous: str, content: str):
    """Locate differences without printing text from user-supplied reports."""
    lines = zip_longest(
        previous.splitlines(True), content.splitlines(True), fillvalue=""
    )
    for number, (saved, computed) in enumerate(lines, 1):
        for field, (left, right) in enumerate(
            zip_longest(saved.split("|"), computed.split("|"))
        ):
            if left != right:
                print(
                    f"Report mismatch at line {number}, field {field}", file=sys.stderr
                )
                break


def run(args):
    # Set before importing the scoring engine (which loads NumPy).
    os.environ["OPENBLAS_NUM_THREADS"] = os.environ["OMP_NUM_THREADS"] = "1"
    if args.holdout:
        from .maintenance import compare_versions

        return compare_versions(args, REPORT)
    pairs, corpus = validation.load_dataset(args.dataset, args.background_corpus)
    digest = validation.fingerprint(args.dataset, args.background_corpus)
    if args.compare_scorers or args.scorer == "onnx_v10":
        from .comparison import compare_images

        return compare_images(args, digest, REPORT)
    import numpy
    import PIL

    from app.modules.matching.ports import MatchingScorerV11

    from .benchmark import Engine
    from .report import Measurements, render

    strategy = MatchingScorerV11() if args.scorer == "lightweight_v11" else None
    engine = Engine(pairs, corpus, args.dataset.parent, strategy=strategy)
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
        result,
        measurements,
        digest,
        args.threshold,
        args.sweep or args.check,
        version=engine.strategy.version,
    )
    if args.check:
        from .comparison import SECTION, verify_archive

        baseline = previous.partition(SECTION)[0]
        if baseline != content:
            locate_drift(baseline, content)
            raise ValueError("Report mismatch")
        verify_archive(previous)
    elif args.output:
        if args.output.resolve() == REPORT.resolve():
            raise ValueError("Use a separate output for new measurements")
        args.output.write_text(content, encoding="utf8", newline="\n")
    else:
        sys.stdout.buffer.write(content.encode())


if __name__ == "__main__":
    raise SystemExit(main())
