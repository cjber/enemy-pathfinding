"""Check each shipped locale against the mod's English catalog."""

from collections import Counter
import hjson
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[1]
TERRARIA = "de-DE es-ES fr-FR it-IT pl-PL pt-BR ru-RU zh-Hans".split()
# Localizers can reorder placeholders, but each argument, chat tag and tooltip break must survive.
TOKEN = re.compile(r"\{[^{}]+\}|\[(?:i(?:/[^:\]]+)?|c/[^:\]]+):[^\]]+\]|\n")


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
    try:
        data = hjson.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=unique)
        return unique(flatten(data))
    except (OSError, ValueError) as exc:
        raise SystemExit(f"{path.name}: {exc}") from exc


def main():
    [source] = ROOT.glob("*/Localization/en-US_Mods.*.hjson")
    english = read(source)
    suffix = source.name.removeprefix("en-US")
    locales = {path.name.removesuffix(suffix) for path in source.parent.glob("*" + suffix)}
    languages = sorted((locales | set(TERRARIA)) - {"en-US"})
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
