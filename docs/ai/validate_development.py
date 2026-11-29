"""Validate the unreleased UiTimePicker reference against this checkout."""
from pathlib import Path
import re
import subprocess
import sys
import tempfile
from typing import Optional
import xml.etree.ElementTree as ET

DOCS = Path(__file__).resolve().parent
ROOT = DOCS.parents[1]
SOURCE = ROOT / "src/ChampUI/Components/Forms/UiTimePicker.razor"
REFERENCE = DOCS / "component-reference/UiTimePicker.md"
DEMO = ROOT / "demo/ChampUI.Demo/ChampUI.Demo.csproj"
TESTS = ROOT / "tests/ChampUI.Tests/ChampUI.Tests.csproj"

# An explicit contract prevents a synchronized but incorrect source/doc change
# from making the reference validator pass by itself.
EXPECTED = [
    ("TimeOnly?", "Value", None),
    ("EventCallback<TimeOnly?>", "ValueChanged", None),
    ("TimeOnly?", "Min", None),
    ("TimeOnly?", "Max", None),
    ("int", "StepMinutes", "1"),
    ("string?", "Label", None),
    ("string?", "HelpText", None),
    ("string?", "Error", None),
    ("bool", "Disabled", None),
    ("bool", "ReadOnly", None),
    ("bool", "Small", None),
    ("string?", "Class", None),
    ("string?", "AccessibleLabel", None),
]


def command(args: list[str], log: Path) -> None:
    print("$ " + " ".join(args), flush=True)
    with log.open("a", encoding="utf-8") as output:
        output.write("$ " + " ".join(args) + "\n")
        output.flush()
        result = subprocess.run(args, cwd=ROOT, text=True, stdout=output,
                                stderr=subprocess.STDOUT)
    if result.returncode:
        print(f"FAILED ({result.returncode}); see {log}", file=sys.stderr)
        raise SystemExit(result.returncode)


def verify_api() -> None:
    source = SOURCE.read_text()
    reference = REFERENCE.read_text()
    signature = re.compile(
        r"\[Parameter\]\s+public\s+([^\s]+)\s+(\w+)\s*\{\s*get;\s*set;\s*\}"
        r"(?:\s*=\s*([^;]+);)?"
    )
    actual = [(typ, name, default.strip() if default else None)
              for typ, name, default in signature.findall(source)]
    if actual != EXPECTED:
        raise AssertionError(f"Source API differs from the expected contract: {actual!r}")

    rows = re.findall(r"^\| `([^`]+)` \| `([^`]+)` \| ([^|]+) \|", reference, re.M)
    documented = []
    for name, typ, default in rows:
        documented.append((typ, name, default.strip().strip("`")))
    def documented_default(typ: str, name: str, default: Optional[str]) -> str:
        if default is not None:
            return default
        if typ.startswith("EventCallback"):
            return "Unset callback"
        return "null" if typ.endswith("?") else "false"

    expected_docs = [(typ, name, documented_default(typ, name, default))
                     for typ, name, default in EXPECTED]
    if documented != expected_docs:
        raise AssertionError(f"Documented API differs from source: {documented!r}")

    assert "included in the published ChampUI 0.3.3 NuGet package" in reference
    assert "**not**" in reference
    assert "ValueChanged.InvokeAsync(null)" in source
    assert "ValueChanged.InvokeAsync(parsed)" in source
    assert "StepMinutes is < 1 or > 1440" in source
    assert "Min > Max" in source
    assert "@bind-Value=\"appointmentTime\"" in reference
    assert "@bind-Value=\"openingTime\"" in reference
    assert 'private readonly string _inputType = "time";' in source
    assert "aria-describedby=\"@DescribedBy\"" in source
    assert "are not supported" in reference
    assert "optimistic local display" in reference
    assert "component does not implement `EditContext` validation" in reference
    print(f"PASS: {len(actual)} exact source parameters, callback, documented samples and validation rules")


def main() -> None:
    evidence = Path(tempfile.mkdtemp(prefix="champui-timepicker-development-docs-"))
    print(f"Development validation evidence: {evidence}", flush=True)
    verify_api()
    command(["dotnet", "restore", str(DEMO), "-warnaserror"], evidence / "demo-restore.log")
    command(["dotnet", "build", str(DEMO), "-c", "Release", "--no-restore",
             "--disable-build-servers", "-warnaserror"], evidence / "demo-build.log")
    trx = evidence / "focused-tests.trx"
    command(["dotnet", "test", str(TESTS), "-c", "Release", "--no-restore",
             "--disable-build-servers", "-m:1", "-warnaserror",
             "--filter", "FullyQualifiedName~UiTimePickerFocusedTests",
             "--logger", f"trx;LogFileName={trx.name}", "--results-directory", str(evidence)],
            evidence / "focused-tests.log")
    result_file = evidence / trx.name
    if not result_file.exists():
        raise AssertionError(f"Focused test TRX was not produced: {result_file}")
    counters = ET.parse(result_file).find(".//{*}Counters")
    totals = {key: int(value) for key, value in counters.attrib.items()}
    if totals.get("passed") != 8 or totals.get("failed") != 0 or totals.get("notExecuted") != 0:
        raise AssertionError(f"Expected exactly 8 passing focused tests: {totals}")
    print(f"PASS: focused unit tests {totals}; evidence: {evidence}")


if __name__ == "__main__":
    main()
