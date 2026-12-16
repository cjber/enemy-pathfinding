#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/.."

export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"

echo "== Whitespace format check =="
dotnet format whitespace . --folder --verify-no-changes

echo "== Pure logic tests =="
dotnet build tests/EnemyPathfinding.Tests.csproj -c Release
dotnet run --project tests/EnemyPathfinding.Tests.csproj -c Release --no-build

TML_PATH="${TMODLOADER_PATH:-$HOME/.local/share/Steam/steamapps/common/tModLoader}"
echo "== Mod build (tModLoader: $TML_PATH) =="
if [ ! -f "$TML_PATH/tMLMod.targets" ]; then
  echo "tModLoader not found at $TML_PATH (set TMODLOADER_PATH); skipping mod build." >&2
  exit 1
fi

# tModLoader requires the mod folder name, assembly name and namespace to match,
# so stage the mod sources in a folder named EnemyPathfinding before building.
BUILD_DIR="$PWD/.build/EnemyPathfinding"
SAVE_DIR="$PWD/.tml-save"
rm -rf "$PWD/.build" "$SAVE_DIR"
mkdir -p "$BUILD_DIR/Common" "$BUILD_DIR/Localization"
cp EnemyPathfinding.csproj build.txt description.txt icon.png icon_small.png EnemyPathfinding.cs "$BUILD_DIR/"
cp Common/*.cs "$BUILD_DIR/Common/"
cp Localization/en-US_Mods.EnemyPathfinding.hjson "$BUILD_DIR/Localization/"

dotnet build "$BUILD_DIR/EnemyPathfinding.csproj" -c Debug -p:TmlDir="$TML_PATH" "-p:ExtraBuildModFlags=-tmlsavedirectory $SAVE_DIR"

TMOD_FILE="$SAVE_DIR/Mods/EnemyPathfinding.tmod"
if [ ! -f "$TMOD_FILE" ]; then
  echo "EnemyPathfinding.tmod was not produced at $TMOD_FILE." >&2
  exit 1
fi

mkdir -p dist
cp "$TMOD_FILE" dist/enemy-pathfinding.tmod
echo "Packaged dist/enemy-pathfinding.tmod from $TMOD_FILE"
ls -l dist/enemy-pathfinding.tmod
