"""Bounded Linux worker diagnostics for the existing Render health probe."""

import logging
from pathlib import Path
from threading import Lock
from time import monotonic

STATUS = Path("/proc/self/status")
WARNING_KIB = 300 * 1024
logger = logging.getLogger("uvicorn.error")


class MemorySampler:
    def __init__(self):
        self._lock = Lock()
        self._next_sample = float("-inf")
        self._peak_warned = False

    def sample(self) -> None:
        with self._lock:
            now = monotonic()
            if now < self._next_sample:
                return
            self._next_sample = now + 60
            try:
                values = {}
                for line in STATUS.read_bytes().splitlines():
                    if line.startswith((b"VmRSS:", b"VmHWM:")):
                        name, value, unit = line.split()
                        if unit == b"kB" and value.isdigit():
                            values[name] = int(value)
                rss, peak = values[b"VmRSS:"], values[b"VmHWM:"]
            except (OSError, KeyError, ValueError):
                return
            high = rss > WARNING_KIB or (peak > WARNING_KIB and not self._peak_warned)
            self._peak_warned |= peak > WARNING_KIB
            logger.log(
                logging.WARNING if high else logging.INFO,
                "worker_memory rss_kib=%d peak_kib=%d",
                rss,
                peak,
            )
