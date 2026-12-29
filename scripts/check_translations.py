"""Check each shipped locale against the mod's English catalog."""

from collections import Counter
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
STARDEW = "de es fr hu it ja ko pt ru tr zh".split()
TERRARIA = "de-DE es-ES fr-FR it-IT pl-PL pt-BR ru-RU zh-Hans".split()
# Both games allow placeholders to move. Counts matter when a value occurs twice.
TOKEN = re.compile(
    r"\{\{[^{}]+\}\}|\{[^{}]+\}|\[(?:i(?:/[^:\]]+)?|c/[^:\]]+):[^\]]+\]"
    r"|\([A-Za-z]+\)(?:[A-Za-z0-9_]+(?:\.[A-Za-z0-9_]+)*|(?=\{\{))|\[\d+\]|%item\b.*?%%"
    r"|\$[A-Za-z0-9]+|[#^@]"
)


def unique(pairs):
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"duplicate key {key}")
        result[key] = value
    return result


def flatten(obj, prefix=""):
    for key, value in obj.items():
        name = prefix + key
        if isinstance(value, dict):
            yield from flatten(value, name + ".")
        elif isinstance(value, str):
            yield name, value
        else:
            raise ValueError(f"{name} must be text")


def read(path):
    parser = json
    if path.suffix == ".hjson":
        import hjson as parser

    try:
        data = parser.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=unique)
        return unique(flatten(data))
    except (OSError, ValueError) as exc:
        raise SystemExit(f"{path.name}: {exc}") from exc


def main():
    [source] = [*ROOT.glob("*/i18n/default.json"), *ROOT.glob("*/Localization/en-US_Mods.*.hjson")]
    english = read(source)
    languages = STARDEW if source.suffix == ".json" else TERRARIA
    suffix = ".json" if source.suffix == ".json" else source.name.removeprefix("en-US")
    errors = []
    for language in languages:
        path = source.with_name(language + suffix)
        actual = read(path)
        for key in sorted(english.keys() - actual.keys()):
            errors.append(f"{path.name}: missing {key}")
        for key in sorted(actual.keys() - english.keys()):
            errors.append(f"{path.name}: extra {key}")
        for key in sorted(english.keys() & actual.keys()):
            expected = Counter(TOKEN.findall(english[key]))
            found = Counter(TOKEN.findall(actual[key]))
            if expected != found:
                errors.append(f"{path.name}: {key} expected {dict(expected)}, got {dict(found)}")
            if english[key].strip() and not actual[key].strip():
                errors.append(f"{path.name}: empty {key}")
    if errors:
        raise SystemExit("\n".join(errors))
    print(f"{source.parent.parent.name}: {len(languages)} translations, {len(english)} keys each")


if __name__ == "__main__":
    main()
