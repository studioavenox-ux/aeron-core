from __future__ import annotations

import asyncio
import json
import tempfile
import unittest
from pathlib import Path
from unittest.mock import patch

from jarvis_backend.permissions import ALLOWED_BY_DEFAULT, CAPABILITIES, FULL_CONTROL, POLICIES, decide, policy
from jarvis_backend.providers import GATEWAY_BASE_URL, PRESETS, make_provider
from jarvis_backend.providers.base import ProviderError
from jarvis_backend.settings import DEFAULTS, SettingsStore
from jarvis_backend.tools import TOOLS, ToolSpec


class AERONPolicyTests(unittest.TestCase):
    def test_only_existing_omniroute_provider_is_exposed(self) -> None:
        self.assertEqual(set(PRESETS), {"gateway"})
        self.assertEqual(PRESETS["gateway"]["base_url"], GATEWAY_BASE_URL)

    def test_local_and_direct_providers_are_rejected(self) -> None:
        for provider_id in ("ollama", "gemini", "openai", "anthropic", "custom"):
            with self.subTest(provider_id=provider_id):
                with self.assertRaises(ProviderError):
                    make_provider(provider_id)

    def test_gateway_rejects_direct_keys_and_alternate_endpoints(self) -> None:
        with self.assertRaises(ProviderError):
            make_provider("gateway", api_key="must-not-be-stored")
        with self.assertRaises(ProviderError):
            make_provider("gateway", base_url="https://example.invalid/v1")

    def test_gateway_client_uses_fixed_existing_endpoint(self) -> None:
        provider = make_provider("gateway")
        try:
            self.assertEqual(provider.base, GATEWAY_BASE_URL)
        finally:
            asyncio.run(provider.aclose())

    def test_voice_and_full_control_are_off_by_default(self) -> None:
        self.assertEqual(DEFAULTS["provider"], "gateway")
        self.assertFalse(DEFAULTS["voice_enabled"])
        self.assertFalse(DEFAULTS["startup_briefing"])
        self.assertFalse(DEFAULTS["full_control"])

    def test_every_mapped_capability_requires_approval(self) -> None:
        self.assertEqual(ALLOWED_BY_DEFAULT, frozenset())
        self.assertEqual(FULL_CONTROL, frozenset())
        self.assertTrue(CAPABILITIES)
        for capability, (_label, locked) in CAPABILITIES.items():
            with self.subTest(capability=capability):
                self.assertTrue(locked)
                self.assertEqual(policy(capability, None, False), "ask")
                self.assertEqual(policy(capability, {capability: "allow"}, True), "ask")

    def test_every_builtin_tool_fails_closed_by_default(self) -> None:
        self.assertGreaterEqual(len(TOOLS), 90)
        for spec in TOOLS:
            with self.subTest(tool=spec.name):
                decision, capability = decide(spec, {}, saved=None, full_control=False)
                self.assertIsNotNone(capability)
                self.assertEqual(decision, "ask")

    def test_unknown_and_read_only_connector_tools_fail_closed(self) -> None:
        specs = [
            ToolSpec("future_unknown_tool", "new tool", {"type": "object"}),
            ToolSpec("connector_read_tool", "connector read", {"type": "object"}, risk="connector_read"),
        ]
        for spec in specs:
            with self.subTest(tool=spec.name):
                self.assertEqual(decide(spec, {})[0], "ask")

    def test_settings_store_cannot_enable_privileged_defaults(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            store = SettingsStore(Path(directory) / "settings.dat")
            store._save = lambda: None  # keep this unit test independent of Windows DPAPI
            store.update_profile({
                "full_control": True,
                "voice_enabled": True,
                "startup_briefing": True,
            })
            self.assertFalse(store.get("full_control"))
            self.assertFalse(store.get("voice_enabled"))
            self.assertFalse(store.get("startup_briefing"))

    def test_direct_ai_provider_keys_cannot_be_stored(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            store = SettingsStore(Path(directory) / "settings.dat")
            store._save = lambda: None
            with self.assertRaises(ValueError):
                store.set_api_key("gateway", "must-not-be-saved")
            self.assertEqual(store.api_key("gateway"), "")

    def test_loaded_legacy_profile_is_clamped_and_provider_keys_are_discarded(self) -> None:
        legacy = {
            "version": 2,
            "provider": "gateway",
            "voice_enabled": True,
            "startup_briefing": True,
            "full_control": True,
            "secrets": {
                "api_key:gateway": "legacy-ai-key",
                "service_key:weather": "keep-service-key",
            },
        }
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "settings.dat"
            path.write_bytes(b"encrypted-test-fixture")
            with patch("jarvis_common.dpapi.unprotect", return_value=json.dumps(legacy).encode("utf-8")):
                store = SettingsStore(path)
            self.assertFalse(store.get("voice_enabled"))
            self.assertFalse(store.get("startup_briefing"))
            self.assertFalse(store.get("full_control"))
            self.assertEqual(store.api_key("gateway"), "")
            self.assertEqual(store.service_key("weather"), "keep-service-key")
            self.assertNotIn("api_key:gateway", store.all_secrets())

    def test_gateway_endpoint_cannot_be_overridden_in_settings(self) -> None:
        with tempfile.TemporaryDirectory() as directory:
            store = SettingsStore(Path(directory) / "settings.dat")
            store._save = lambda: None
            with self.assertRaises(ValueError):
                store.set_provider_cfg("gateway", base_url="https://example.invalid/v1")
            self.assertEqual(store.provider_cfg("gateway")["base_url"], GATEWAY_BASE_URL)


if __name__ == "__main__":
    unittest.main()
