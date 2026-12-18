"""AERON single approved inference route: the existing OmniRoute gateway.

No direct paid provider or local model runtime is exposed by this registry.
"""
from __future__ import annotations

from typing import Any

from .base import Provider, ProviderError

GATEWAY_BASE_URL = "http://127.0.0.1:20128/v1"

PRESETS: dict[str, dict[str, Any]] = {
    "gateway": {
        "name": "Existing OmniRoute gateway (remote inference)",
        "needs_key": False,
        "base_url": GATEWAY_BASE_URL,
        "key_hint": "AERON connects only to your already-running OmniRoute endpoint. It never installs or starts it.",
        "embeddings": True,
        "featured": True,
        "badge": "REMOTE ROUTE",
    },
}


def provider_class(provider_id: str) -> type[Provider]:
    if provider_id != "gateway":
        raise ProviderError("AERON supports remote inference only through the configured OmniRoute gateway.")
    from .openai_compat import OpenAICompatProvider

    return OpenAICompatProvider


def make_provider(provider_id: str, api_key: str = "", base_url: str = "") -> Provider:
    if provider_id != "gateway":
        raise ProviderError("AERON supports remote inference only through the configured OmniRoute gateway.")
    if api_key:
        raise ProviderError("AERON does not accept direct provider API keys. Configure the existing OmniRoute gateway separately.")
    supplied = (base_url or GATEWAY_BASE_URL).strip().rstrip("/")
    if supplied != GATEWAY_BASE_URL.rstrip("/") :
        raise ProviderError(f"AERON is locked to the existing OmniRoute endpoint: {GATEWAY_BASE_URL}")
    from .openai_compat import OpenAICompatProvider

    return OpenAICompatProvider("gateway", GATEWAY_BASE_URL, "", {"X-Title": "AERON"})


__all__ = ["PRESETS", "Provider", "ProviderError", "make_provider", "provider_class"]
