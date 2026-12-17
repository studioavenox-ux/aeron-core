"""AERON policy regression tests: no direct providers, no local inference, no broad implicit grants."""
from __future__ import annotations

import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(ROOT / "backend"), str(ROOT / "common")]

from jarvis_backend.permissions import FULL_CONTROL, ALLOWED_BY_DEFAULT, policy  # noqa: E402
from jarvis_backend.providers import PRESETS, ProviderError, make_provider  # noqa: E402
from jarvis_backend.settings import DEFAULTS  # noqa: E402


class AERONPolicyTests(unittest.TestCase):
    def test_only_omniroute_gateway_is_registered(self):
        self.assertEqual(set(PRESETS), {"gateway"})
        self.assertEqual(PRESETS["gateway"]["base_url"], "http://127.0.0.1:20128/v1")

    def test_direct_and_local_providers_are_rejected(self):
        for provider in ("ollama", "gemini", "openai", "anthropic", "openrouter", "custom"):
            with self.subTest(provider=provider), self.assertRaises(ProviderError):
                make_provider(provider, "", "")

    def test_gateway_endpoint_is_pinned(self):
        with self.assertRaises(ProviderError):
            make_provider("gateway", "", "http://127.0.0.1:11434/v1")

    def test_defaults_disable_voice_briefing_and_full_control(self):
        self.assertEqual(DEFAULTS["provider"], "gateway")
        self.assertFalse(DEFAULTS["voice_enabled"])
        self.assertFalse(DEFAULTS["startup_briefing"])
        self.assertFalse(DEFAULTS["full_control"])

    def test_no_capability_is_implicitly_allowed(self):
        self.assertEqual(ALLOWED_BY_DEFAULT, frozenset())
        self.assertEqual(FULL_CONTROL, frozenset())
        self.assertEqual(policy("change_files", None, True), "ask")
        self.assertEqual(policy("run_commands", None, True), "ask")

    def test_locked_capabilities_cannot_be_saved_as_allow(self):
        self.assertEqual(policy("send_or_pay", {"send_or_pay": "allow"}, True), "ask")


if __name__ == "__main__":
    unittest.main()
