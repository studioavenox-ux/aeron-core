"""AERON provider policy: all model inference is routed through the existing OmniRoute gateway."""
from __future__ import annotations

from typing import Any

from .base import Provider, ProviderError

OMNIROUTE_URL = "http://127.0.0.1:20128/v1"

# AERON intentionally exposes one provider only. Free/approved remote routes are selected inside
# the user's existing OmniRoute instance; AERON never falls back to direct paid or local inference.
PRESETS: dict[str, dict[str, Any]] = {
    "gateway": {
        "name": "OmniRoute (AERON remote gateway)",
        "needs_key": False,
        "base_url": OMNIROUTE_URL,
        "key_hint": "Optional local gateway token, only if your existing OmniRoute setup requires one.",
        "embeddings": True,
        "featured": True,
        "badge": "REMOTE ROUTES",
    },
}


def provider_class(provider_id: str) -> type[Provider]:
    if provider_id != "gateway":
        raise ProviderError(f"Provider '{provider_id}' is disabled by AERON's remote-only policy.")
    from .openai_compat import OpenAICompatProvider

    return OpenAICompatProvider


def make_provider(provider_id: str, api_key: str, base_url: str) -> Provider:
    if provider_id != "gateway":
        raise ProviderError(f"Provider '{provider_id}' is disabled by AERON's remote-only policy.")
    url = (base_url or OMNIROUTE_URL).strip().rstrip("/")
    if url != OMNIROUTE_URL:
        raise ProviderError(f"AERON accepts model traffic only through the local OmniRoute endpoint: {OMNIROUTE_URL}")
    return provider_class(provider_id)(provider_id, OMNIROUTE_URL, api_key)


__all__ = ["OMNIROUTE_URL", "PRESETS", "Provider", "ProviderError", "make_provider", "provider_class"]
