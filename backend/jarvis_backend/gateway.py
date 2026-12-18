"""Probe the existing OmniRoute endpoint without managing its process or files.

AERON never installs, starts, stops, or reconfigures the gateway.
"""
from __future__ import annotations

import httpx

from .providers import GATEWAY_BASE_URL


async def reachable(base_url: str = GATEWAY_BASE_URL, timeout: float = 5.0) -> bool:
    if base_url.strip().rstrip("/") != GATEWAY_BASE_URL.rstrip("/") :
        return False
    try:
        async with httpx.AsyncClient(timeout=timeout, trust_env=False) as client:
            response = await client.get(GATEWAY_BASE_URL + "/models")
        return response.status_code < 500
    except httpx.HTTPError:
        return False


async def ensure(base_url: str = GATEWAY_BASE_URL) -> dict[str, object]:
    """Check the pre-existing endpoint; never launch or install it."""
    if base_url.strip().rstrip("/") != GATEWAY_BASE_URL.rstrip("/") :
        return {"running": False, "error": "AERON is locked to the existing OmniRoute endpoint."}
    if await reachable():
        return {"running": True, "started": False}
    return {
        "running": False,
        "started": False,
        "error": "The existing OmniRoute endpoint is not reachable. Start and configure it yourself; AERON will not install, start, or modify it.",
    }


def installed() -> None:
    """AERON deliberately does not discover or launch gateway executables."""
    return None


def start_soon(_base_url: str) -> None:
    """Compatibility no-op. Gateway lifecycle belongs to its owner."""
    return None
""Probe the existing OmniRoute endpoint without managing its process or files.

AERON never installs, starts, stops, or reconfigures the gateway.
"""
from __future__ import annotations

import httpx

from .providers import GATEWAY_BASE_URL


async def reachable(base_url: str = GATEWAY_BASE_URL, timeout: float = 5.0) -> bool:
    if base_url.strip().rstrip("/") != GATEWAY_BASE_URL.rstrip("/") :
        return False
    try:
        async with httpx.AsyncClient(timeout=timeout, trust_env=False) as client:
            response = await client.get(GATEWAY_BASE_URL + "/models")
        return response.status_code < 500
    except httpx.HTTPError:
        return False


async def ensure(base_url: str = GATEWAY_BASE_URL) -> dict[str, object]:
    """Check the pre-existing endpoint; never launch or install it."""
    if base_url.strip().rstrip("/") != GATEWAY_BASE_URL.rstrip("/") :
        return {"running": False, "error": "AERON is locked to the existing OmniRoute endpoint."}
    if await reachable():
        return {"running": True, "started": False}
    return {
        "running": False,
        "started": False,
        "error": "The existing OmniRoute endpoint is not reachable. Start and configure it yourself; AERON will not install, start, or modify it.",
    }


def installed() -> None:
    """AERON deliberately does not discover or launch gateway executables."""
    return None


def start_soon(_base_url: str) -> None:
    """Compatibility no-op. Gateway lifecycle belongs to its owner."""
    return None
