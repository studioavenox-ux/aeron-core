#!/usr/bin/env python3
"""Static validation of the AERON XAML resource and binding graph.

The script parses every XAML file in the desktop project and verifies that:

* the file is well-formed XML (no ``--`` inside comments, no duplicate ``Style``);
* every ``{StaticResource Key}`` reference resolves through the merged-dictionary chain;
* every ``{Binding Path}`` names a property that actually exists on the model that
  is in scope at that point in the tree, so a typo cannot silently produce an
  empty surface.

The binding check is scope aware: it follows ``DataTemplate DataType`` declarations
and explicit ``DataContext`` bindings, so item templates are checked against the
item model rather than the screen model.

Usage: python3 tools/verify-xaml-resources.py
"""

from __future__ import annotations

import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[1]
PROJECT = REPO_ROOT / "src" / "Aeron.Desktop"

XAML_NS = "{http://schemas.microsoft.com/winfx/2006/xaml/presentation}"
X_KEY = "{http://schemas.microsoft.com/winfx/2006/xaml}Key"

STATIC_RESOURCE = re.compile(r"\{StaticResource\s+([A-Za-z0-9_.]+)\s*\}")
DYNAMIC_RESOURCE = re.compile(r"\{DynamicResource\s+([A-Za-z0-9_.]+)\s*\}")
BINDING = re.compile(r"\{Binding\s+([^,}]+?)(?:,[^}]*)?\}")

VIEW_MODEL_BY_VIEW = {
    "AssistantWorkspaceView.xaml": "AssistantWorkspaceViewModel",
    "ActiveConversationView.xaml": "ActiveConversationViewModel",
    "VoiceInterfaceView.xaml": "VoiceInterfaceViewModel",
    "OverviewDashboardView.xaml": "OverviewDashboardViewModel",
    "SecurityDashboardView.xaml": "SecurityDashboardViewModel",
    "ActivityAuditView.xaml": "ActivityAuditViewModel",
    "SystemSettingsView.xaml": "SystemSettingsViewModel",
    "ShellView.xaml": "ShellViewModel",
}

CLASS_DECLARATION = re.compile(
    r"(?:public|internal)\s+(?:sealed\s+|abstract\s+|partial\s+|static\s+)*class\s+([A-Za-z0-9_]+)"
)
PROPERTY_DECLARATION = re.compile(
    r"public\s+(?:override\s+|virtual\s+|static\s+|readonly\s+|new\s+)*"
    r"([A-Za-z0-9_<>\.\,\[\]\?\s]+?)\s+([A-Z][A-Za-z0-9_]*)\s*(?:\{\s*get|\(|=>)"
)
X_TYPE = re.compile(r"\{x:Type\s+([A-Za-z0-9_]+):([A-Za-z0-9_]+)\}")


def collect_definitions(path: Path) -> set[str]:
    tree = ET.parse(path)
    return {element.get(X_KEY) for element in tree.iter() if element.get(X_KEY)}


def collect_merges(path: Path) -> list[str]:
    tree = ET.parse(path)
    merges: list[str] = []
    for element in tree.iter(f"{XAML_NS}ResourceDictionary"):
        source = element.get("Source")
        if source:
            merges.append(source)
    return merges


def collect_references(path: Path) -> list[str]:
    text = path.read_text(encoding="utf-8")
    return STATIC_RESOURCE.findall(text) + DYNAMIC_RESOURCE.findall(text)


def resolve_chain(path: Path, seen: set[Path] | None = None) -> set[str]:
    seen = seen or set()
    resolved = path.resolve()
    if resolved in seen:
        return set()
    seen.add(resolved)

    keys = collect_definitions(path)
    for source in collect_merges(path):
        merged = (path.parent / source).resolve()
        if merged.exists():
            keys |= resolve_chain(merged, seen)
    return keys


def check_duplicate_style(path: Path) -> list[str]:
    tree = ET.parse(path)
    problems: list[str] = []
    for element in tree.iter():
        has_property_element = any(
            child.tag == f"{element.tag}.Style" for child in list(element)
        )
        if has_property_element and element.get("Style"):
            problems.append(f"{path.name}: <{element.tag}> sets Style twice")
    return problems


def simplify_type(raw: str) -> str:
    """Reduces a declared type to the bare name used for lookups."""
    text = raw.strip()
    generic = re.search(r"<([^<>]+)>", text)
    if generic:
        inner = generic.group(1).strip()
        return simplify_type(inner.split(",")[0])
    text = text.replace("?", "").strip()
    return text.rsplit(".", 1)[-1]


def load_models() -> dict[str, dict[str, str]]:
    """Maps each view model class to { property name: declared type }."""
    models: dict[str, dict[str, str]] = {}

    for source in sorted((PROJECT / "ViewModels").glob("*.cs")):
        text = source.read_text(encoding="utf-8")
        classes = CLASS_DECLARATION.findall(text)
        for class_name in classes:
            models.setdefault(class_name, {})

        for match in PROPERTY_DECLARATION.finditer(text):
            declared = simplify_type(match.group(1))
            name = match.group(2)
            for class_name in classes:
                models[class_name].setdefault(name, declared)

    # Inherited members.
    for class_name, members in list(models.items()):
        for base in ("ObservableObject", "ScreenViewModelBase", "IScreenViewModel"):
            for name, declared in models.get(base, {}).items():
                members.setdefault(name, declared)

    return models


def binding_paths(text: str) -> list[str]:
    results: list[str] = []
    for match in BINDING.finditer(text):
        raw = match.group(1).strip()
        if not raw or raw.startswith((".", "(")):
            continue
        if "RelativeSource" in match.group(0):
            continue
        results.append(raw)
    return results


def check_bindings(element, context: str, models: dict[str, dict[str, str]], failures: list[str], where: str) -> None:
    for child in list(element):
        child_context = context

        data_type = child.get("DataType")
        if data_type:
            match = X_TYPE.search(data_type)
            if match:
                child_context = match.group(2)

        # An explicit DataContext binding is evaluated against the incoming context and
        # then becomes the context for the element's own remaining bindings.
        data_context = child.get("DataContext")
        if data_context and "Binding" in data_context:
            path = re.sub(r"\{Binding\s+([^,}]+).*", r"\1", data_context).strip()
            head = path.split(".")[0]
            if context in models and head not in models[context]:
                failures.append(
                    f"{where}: '{path}' is not a property of {context}"
                )
            declared = models.get(context, {}).get(head)
            if declared:
                child_context = declared

        if child_context in models:
            for attribute, value in child.attrib.items():
                if attribute == "DataContext" or "Binding" not in value:
                    continue
                for binding in binding_paths(value):
                    head = binding.split(".")[0].strip()
                    if not head:
                        continue
                    if head not in models[child_context]:
                        failures.append(
                            f"{where}: '{binding}' is not a property of {child_context}"
                        )

        check_bindings(child, child_context, models, failures, where)


def main() -> int:
    files = sorted(PROJECT.rglob("*.xaml"))
    if not files:
        print("no XAML files found")
        return 1

    root_keys = resolve_chain(PROJECT / "App.xaml")
    models = load_models()

    failures: list[str] = []
    for path in files:
        failures.extend(check_duplicate_style(path))

        visible = root_keys | collect_definitions(path)
        for reference in collect_references(path):
            if reference not in visible:
                failures.append(f"{path.relative_to(REPO_ROOT)}: unresolved resource '{reference}'")

        model_name = VIEW_MODEL_BY_VIEW.get(path.name)
        if model_name:
            if model_name not in models:
                failures.append(f"{path.relative_to(REPO_ROOT)}: unknown view model '{model_name}'")
                continue
            tree = ET.parse(path)
            check_bindings(
                tree.getroot(),
                model_name,
                models,
                failures,
                str(path.relative_to(REPO_ROOT)),
            )

    theme = PROJECT / "Themes"
    for path in sorted(theme.glob("*.xaml")):
        visible = resolve_chain(path)
        for reference in collect_references(path):
            if reference not in visible:
                failures.append(f"{path.relative_to(REPO_ROOT)}: unresolved local resource '{reference}'")

    if failures:
        print("XAML resource validation FAILED:")
        for failure in sorted(set(failures)):
            print(f"  - {failure}")
        return 1

    total_refs = sum(len(collect_references(path)) for path in files)
    print(
        f"XAML resource validation passed: {len(files)} files, "
        f"{total_refs} resource references resolved."
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
