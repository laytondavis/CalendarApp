#!/usr/bin/env bash
# Installs the libraries listed in docs/LINUX.md, then checks that the AppImage
# starts and draws the month view. Runs inside a distro container.
set -eu

if command -v apt-get >/dev/null; then
  export DEBIAN_FRONTEND=noninteractive
  apt-get update -qq
  apt-get install -y -qq libicu-dev libx11-6 libxext6 libxi6 libxrandr2 libxcursor1 \
    libfontconfig1 libfreetype6 libgl1 libegl1 fonts-dejavu-core ca-certificates >/dev/null
else
  dnf install -y -q libicu libX11 libXext libXi libXrandr libXcursor \
    fontconfig freetype mesa-libGL mesa-libEGL dejavu-sans-fonts >/dev/null
fi

# Real installs have a machine ID; some container images leave it empty, which
# crashes the D-Bus library the UI toolkit uses.
[ -s /etc/machine-id ] || tr -d '-' </proc/sys/kernel/random/uuid >/etc/machine-id

export HOME=/tmp/home
# Containers have no FUSE, so let the AppImage unpack itself instead.
export APPIMAGE_EXTRACT_AND_RUN=1
mkdir -p "$HOME"
cp /work/app/*.AppImage /tmp/CalendarApp.AppImage
chmod +x /tmp/CalendarApp.AppImage

code=0
timeout 45 /tmp/CalendarApp.AppImage >/tmp/run.log 2>&1 || code=$?

echo "exit code: $code (124 = still running when stopped)"
grep -v -i -E "token|secret|client_id" /tmp/run.log | tail -40

[ "$code" -eq 124 ] || { echo "FAIL: the app exited early"; exit 1; }
grep -q "Month grid" /tmp/run.log || { echo "FAIL: the month view was never drawn"; exit 1; }
echo "PASS"
