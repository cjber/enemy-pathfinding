#!/usr/bin/env bash
# Rebuilds docs/screenshots from a fresh fixed-seed world with the mod and the test-only
# capture helper loaded. Runs the tModLoader client on its own Xvfb display, never the user's.
set -euo pipefail
# Steam needs a D-Bus session bus. When the caller has none and dbus-daemon is
# available, start and own a private no-fork session daemon, export its address,
# and stop and reap it from cleanup. The daemon PID is $!, never parsed text.
private_bus_pid=
private_bus_address=
bus_address_file=
cleanup_private_bus() {
  if [[ ${private_bus_pid:-} =~ ^[0-9]+$ ]]; then
    kill -TERM "$private_bus_pid" 2>/dev/null || true
    wait "$private_bus_pid" 2>/dev/null || true
  fi
  private_bus_pid=
  if [[ -n ${bus_address_file:-} ]]; then
    rm -f "$bus_address_file"
    bus_address_file=
  fi
}
if [[ -z ${DBUS_SESSION_BUS_ADDRESS:-} ]] && command -v dbus-daemon >/dev/null 2>&1; then
  private_bus_pending=
  request_private_bus_stop() {
    private_bus_pending=$1
    if [[ ${private_bus_pid:-} =~ ^[0-9]+$ ]]; then
      kill -TERM "$private_bus_pid" 2>/dev/null || true
    fi
  }
  trap cleanup_private_bus EXIT
  trap 'request_private_bus_stop 130' INT
  trap 'request_private_bus_stop 143' TERM
  bus_address_file=$(mktemp "${TMPDIR:-/tmp}/capture-dbus-address.XXXXXX")
  dbus-daemon --session --nofork --print-address=1 > "$bus_address_file" 2>/dev/null &
  private_bus_pid=$!
  trap 'cleanup_private_bus; exit 130' INT
  trap 'cleanup_private_bus; exit 143' TERM
  if [[ -n ${private_bus_pending:-} ]]; then
    cleanup_private_bus
    exit "$private_bus_pending"
  fi
  set +e
  for _ in {1..200}; do
    [[ -s $bus_address_file ]] && break
    kill -0 "$private_bus_pid" 2>/dev/null || break
    sleep 0.05
  done
  if [[ -s $bus_address_file ]]; then
    if ! IFS= read -r private_bus_address < "$bus_address_file"; then
      private_bus_address=
    fi
  fi
  set -e
  rm -f "$bus_address_file"
  bus_address_file=
  if [[ -z ${private_bus_address:-} || ! ${private_bus_pid:-} =~ ^[0-9]+$ ]]; then
    cleanup_private_bus
    echo "could not start private D-Bus session" >&2
    exit 1
  fi
  export DBUS_SESSION_BUS_ADDRESS="$private_bus_address"
fi
cd "$(dirname "$0")/.."
export DOTNET_ROOT="${DOTNET_ROOT:-$HOME/.dotnet}"
export PATH="$DOTNET_ROOT:$PATH"
export SDL_AUDIODRIVER=dummy
export ALSOFT_DRIVERS=null
# Keep the helper build from leaving a compiler server running.
export DOTNET_CLI_USE_MSBUILD_SERVER=0
export UseSharedCompilation=false
tml=${TML_DIR:-${TMODLOADER_PATH:-$HOME/.local/share/Steam/steamapps/common/tModLoader}}
if [[ ! -f $tml/tModLoader.dll ]]; then
  echo "tModLoader not found at $tml (set TML_DIR to your tModLoader install)" >&2
  exit 1
fi
real_home=$HOME
save=$PWD/.tml-save/capture
out=$PWD/.cache/capture-out
# The previous run's links into the Steam tree must be gone before gate.sh walks the repository.
rm -rf "$save" "$out"
if [[ ! -f dist/enemy-pathfinding.tmod || -n $(find EnemyPathfinding -type f -newer dist/enemy-pathfinding.tmod -not -path '*/obj/*' -not -path '*/bin/*' -print -quit) ]]; then
  bash scripts/gate.sh
fi

export LD_LIBRARY_PATH="$tml/Libraries/Native/Linux${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
mkdir -p "$save/Mods" "$save/Worlds" "$save/home/.steam" "$out"

# Isolate tModLoader's logs and runtime directory under the repo-local capture save.
run_tml=$save/tml
mkdir -p "$run_tml/tModLoader-Logs"
for entry in "$tml"/*; do
  if [[ $(basename "$entry") == tModLoader-Logs ]]; then
    continue
  fi
  ln -s "$entry" "$run_tml/$(basename "$entry")"
done
rm "$run_tml/tModLoader.dll"
cp "$tml/tModLoader.dll" "$run_tml/tModLoader.dll"

dotnet build tests/capture/EnemyPathfindingCapture/EnemyPathfindingCapture.csproj -c Debug \
  -p:TmlDir="$tml" "-p:ExtraBuildModFlags=-tmlsavedirectory $save" > "$save/helper-build.log" 2>&1 || {
  tail -n 60 "$save/helper-build.log" >&2
  exit 1
}
if [[ ! -f $save/Mods/EnemyPathfindingCapture.tmod ]]; then
  echo "capture helper did not build into $save/Mods" >&2
  exit 1
fi
cp dist/enemy-pathfinding.tmod "$save/Mods/EnemyPathfinding.tmod"
printf '[\n  "EnemyPathfinding",\n  "EnemyPathfindingCapture"\n]\n' > "$save/Mods/enabled.json"
cp tests/capture/capture-config.json "$save/config.json"

ln -sfn "$real_home/.local/share/Steam/linux64" "$save/home/.steam/sdk64"
# The isolated profile only borrows the running Steam client's pipe and SDK; game saves stay repo-local.
for f in steam.pid steam.token steam.pipe registry.vdf root steam; do
  if [[ -e $real_home/.steam/$f ]]; then
    ln -sfn "$real_home/.steam/$f" "$save/home/.steam/$f"
  fi
done
mkdir -p "$save/home/.local/share"
ln -sfn "$real_home/.local/share/Steam" "$save/home/.local/share/Steam"

# tModLoader's client needs a running Steam client. Start a temporary headless one on its own
# Xvfb display when none is running, and stop only the processes started here.
steam_display=
steam_xvfb_pid=
steam_start_pid=
started_steam=0
gen_pid=
client_pid=
cleanup() {
  set +e
  trap '' INT TERM
  trap - EXIT
  rm -rf "$save/home"
  if [[ -n ${gen_pid:-} ]] && kill -0 "$gen_pid" 2>/dev/null; then
    kill "$gen_pid" 2>/dev/null
    wait "$gen_pid" 2>/dev/null
  fi
  if [[ -n ${client_pid:-} ]]; then
    kill -- -"$client_pid" 2>/dev/null
    kill "$client_pid" 2>/dev/null
    sleep 1
    kill -9 -- -"$client_pid" 2>/dev/null
    wait "$client_pid" 2>/dev/null
  fi
  if (( started_steam )); then
    DISPLAY=":$steam_display" steam -shutdown >/dev/null 2>&1 || true
    sleep 4
    if [[ -n ${steam_start_pid:-} ]]; then
      kill -TERM -- -"$steam_start_pid" 2>/dev/null || true
      sleep 2
      kill -KILL -- -"$steam_start_pid" 2>/dev/null || true
    fi
    if [[ -n ${steam_xvfb_pid:-} ]] && kill -0 "$steam_xvfb_pid" 2>/dev/null; then
      kill "$steam_xvfb_pid" 2>/dev/null || true
      wait "$steam_xvfb_pid" 2>/dev/null || true
    fi
  fi
  cleanup_private_bus
}
trap cleanup EXIT
trap 'exit 130' INT
trap 'exit 143' TERM
if ! ps -eo comm= | grep -qx steamwebhelper; then
  started_steam=1
  for n in $(seq 150 199); do
    if [[ ! -e /tmp/.X11-unix/X$n && ! -e /tmp/.X$n-lock ]]; then
      steam_display=$n
      break
    fi
  done
  if [[ -z $steam_display ]]; then
    echo "no free X display for Steam" >&2
    exit 1
  fi
  Xvfb ":$steam_display" -screen 0 1024x768x24 -nolisten tcp > "$save/steam-xvfb.log" 2>&1 &
  steam_xvfb_pid=$!
  sleep 1
  setsid env DISPLAY=":$steam_display" steam -silent -nobrowser -noreactlogin -nobootstrapupdate -skipinitialbootstrap \
    > "$save/steam.log" 2>&1 &
  steam_start_pid=$!
  deadline=$((SECONDS + 60))
  while (( SECONDS < deadline )); do
    if ps -eo comm= | grep -qx steamwebhelper; then
      sleep 25
      break
    fi
    sleep 1
  done
  if ! ps -eo comm= | grep -qx steamwebhelper; then
    echo "temporary Steam did not start" >&2
    tail -n 40 "$save/steam.log" >&2 || true
    exit 1
  fi
fi


# Generate a fresh small world on a dedicated server so the client opens the same fixed scene.
genlog=$save/gen.log
fifo=$save/gen.stdin
mkfifo "$fifo"
exec 3<>"$fifo"
port=$((20000 + (RANDOM % 20000)))
( cd "$run_tml" && exec env -u ENEMY_PATHFINDING_CAPTURE -u ENEMY_PATHFINDING_CAPTURE_DIR dotnet "$run_tml/tModLoader.dll" \
    -server -nosteam -tmlsavedirectory "$save" -modpath "$save/Mods" \
    -world "$save/Worlds/EnemyPathfindingCapture.wld" -autocreate 1 -seed enemy-pathfinding-capture -worldname EnemyPathfindingCapture -port "$port" ) \
  <&3 > "$genlog" 2>&1 &
gen_pid=$!
deadline=$((SECONDS + 180))
ready=0
while (( SECONDS < deadline )); do
  if ! kill -0 "$gen_pid" 2>/dev/null; then
    echo "world generation server exited early" >&2
    tail -n 60 "$genlog" >&2 || true
    exit 1
  fi
  if grep -q 'Server started' "$genlog" 2>/dev/null; then
    ready=1
    break
  fi
  sleep 1
done
if (( ! ready )); then
  echo "timed out generating the capture world" >&2
  tail -n 80 "$genlog" >&2 || true
  exit 1
fi
printf 'exit\n' >&3
wait "$gen_pid" || true
gen_pid=
exec 3>&-
rm -f "$fifo"
sleep 2
cp tests/capture/capture-config.json "$save/config.json"

export CAPTURE_SAVE="$save" CAPTURE_TML="$run_tml" CAPTURE_WORLD="EnemyPathfindingCapture"
export ENEMY_PATHFINDING_CAPTURE=1 ENEMY_PATHFINDING_CAPTURE_DIR="$out"
clientlog=$run_tml/tModLoader-Logs/client.log
setsid xvfb-run -n $((400 + RANDOM % 400)) -a -s "-screen 0 1600x900x24 -nolisten tcp" bash -c '
  export HOME="$CAPTURE_SAVE/home"
  export XDG_DATA_HOME="$CAPTURE_SAVE/home/.local/share"
  export XDG_CONFIG_HOME="$CAPTURE_SAVE/home/.config"
  export XDG_CACHE_HOME="$CAPTURE_SAVE/home/.cache"
  export LD_LIBRARY_PATH="$CAPTURE_TML/Libraries/Native/Linux${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
  export SDL_AUDIODRIVER=disk SDL_DISKAUDIOFILE=/dev/null ALSOFT_DRIVERS=null SDL_VIDEODRIVER=x11 GDK_BACKEND=x11 XDG_SESSION_TYPE=x11
  unset WAYLAND_DISPLAY
  cd "$CAPTURE_TML"
  exec dotnet "$CAPTURE_TML/tModLoader.dll" -nosteam -nosound \
    -tmlsavedirectory "$CAPTURE_SAVE" -modpath "$CAPTURE_SAVE/Mods" \
    -skipselect "Capture:$CAPTURE_WORLD"
' > "$save/client.stdout.log" 2>&1 &
client_pid=$!

deadline=$((SECONDS + 300))
captured=0
while (( SECONDS < deadline )); do
  if grep -q 'ENEMY_PATHFINDING_CAPTURE DONE' "$clientlog" 2>/dev/null; then
    captured=1
    break
  fi
  if grep -q 'ENEMY_PATHFINDING_CAPTURE FAIL' "$clientlog" 2>/dev/null; then
    break
  fi
  if grep -q 'Please ensure Steam is logged in\|/FATAL]' "$clientlog" 2>/dev/null; then
    break
  fi
  if grep -q 'Invalid MIT-MAGIC-COOKIE\|Failed to create graphics device\|Video Diver: offscreen' "$save/client.stdout.log" 2>/dev/null; then
    echo "the client could not open its display; giving up" >&2
    break
  fi
  if ! kill -0 "$client_pid" 2>/dev/null; then
    break
  fi
  sleep 1
done
if grep -q 'ENEMY_PATHFINDING_CAPTURE FAIL' "$clientlog" 2>/dev/null; then
  echo "capture mode reported a failure" >&2
  grep 'ENEMY_PATHFINDING_CAPTURE' "$clientlog" >&2 || true
  exit 1
fi
if (( ! captured )); then
  echo "timed out waiting for the capture run" >&2
  tail -n 100 "$clientlog" 2>&1 || true
  tail -n 40 "$save/client.stdout.log" 2>&1 || true
  exit 1
fi
for _ in 1 2 3 4 5; do
  if ! kill -0 "$client_pid" 2>/dev/null; then break; fi
  sleep 1
done
kill -- -"$client_pid" 2>/dev/null || true
sleep 1
kill -9 -- -"$client_pid" 2>/dev/null || true
wait "$client_pid" 2>/dev/null || true
client_pid=
cleanup

python3 - "$out" <<'PY'
import os
import shutil
import sys
from pathlib import Path
from PIL import Image, ImageStat

out = Path(sys.argv[1])
dest = Path("docs/screenshots")
names = ["house-stuck.png", "lead-tower-house.png", "lure-totem-pit.png", "items.png", "config.png"]
# Day shots keep the default brightness limits. The night lead frames a lit interior inside a dark
# exterior: the measured capture had mean 35.6 and 0.31 dark pixels, so its limits leave a deliberate
# margin below those values while still rejecting a blank or black frame.
limits = {"lead-tower-house.png": (25.0, 0.45), "lure-totem-pit.png": (25.0, 0.45)}
failed = set()
# Passing shots are copied even when others fail; CAPTURE_SHOTS=a,b judges and copies only those.
only = os.environ.get("CAPTURE_SHOTS", "").replace(",", " ").split()
if only:
    unknown = set(only) - {name[:-4] for name in names}
    if unknown:
        sys.exit(f"unknown CAPTURE_SHOTS: {', '.join(sorted(unknown))}")
    names = [name for name in names if name[:-4] in only]
for name in names:
    path = out / name
    if not path.is_file():
        print(f"missing capture {path}", file=sys.stderr)
        failed.add(name)
        continue
    im = Image.open(path).convert("RGB")
    w, h = im.size
    stat = ImageStat.Stat(im)
    mean = sum(stat.mean) / 3.0
    std = sum(stat.stddev) / 3.0
    pixels = list(im.resize((160, 90)).getdata())
    dark = sum(1 for r, g, b in pixels if (r + g + b) / 3.0 < 20) / len(pixels)
    print(f"{name}: {w}x{h} mean={mean:.1f} std={std:.1f} dark={dark:.2f}")
    if w < 1600 or h < 900:
        print(f"  rejected: too small", file=sys.stderr)
        failed.add(name)
    min_mean, max_dark = limits.get(name, (45.0, 0.15))
    if mean < min_mean or std < 12.0:
        print(f"  rejected: dark or blank", file=sys.stderr)
        failed.add(name)
    if dark > max_dark:
        print(f"  rejected: more than {max_dark:.0%} dark pixels ({dark:.2f})", file=sys.stderr)
        failed.add(name)
dest.mkdir(parents=True, exist_ok=True)
passed = [name for name in names if name not in failed]
for name in passed:
    shutil.copyfile(out / name, dest / name)
print("captured docs/screenshots/" + ", ".join(passed))
rejected = [name[:-4] for name in names if name in failed]
if rejected:
    sys.exit(f"rejected: {', '.join(rejected)}; redo with CAPTURE_SHOTS={','.join(rejected)}")
PY
