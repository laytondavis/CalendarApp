#!/usr/bin/env bash
# Checks that the app starts and draws the month view. Runs inside a distro
# container. With no argument it installs the libraries listed in docs/LINUX.md
# and runs the AppImage; with "package" it installs the .deb or .rpm, which must
# pull in everything it needs by itself.
set -eu

mode="${1:-appimage}"

if command -v apt-get >/dev/null; then
  export DEBIAN_FRONTEND=noninteractive
  apt-get update -qq
  if [ "$mode" = package ]; then
    apt-get install -y -qq --no-install-recommends /work/app/*.deb >/dev/null
  else
    apt-get install -y -qq libicu-dev libx11-6 libxext6 libxi6 libxrandr2 libxcursor1 \
      libfontconfig1 libfreetype6 libgl1 libegl1 fonts-dejavu-core ca-certificates >/dev/null
  fi
else
  if [ "$mode" = package ]; then
    dnf install -y -q --setopt=install_weak_deps=False /work/app/*.rpm >/dev/null
  else
    dnf install -y -q libicu libX11 libXext libXi libXrandr libXcursor \
      fontconfig freetype mesa-libGL mesa-libEGL dejavu-sans-fonts >/dev/null
  fi
fi

# Real installs have a machine ID; some container images leave it empty, which
# crashes the D-Bus library the UI toolkit uses.
[ -s /etc/machine-id ] || tr -d '-' </proc/sys/kernel/random/uuid >/etc/machine-id

export HOME=/tmp/home
mkdir -p "$HOME"

if [ "$mode" = package ]; then
  app=calendarapp
else
  # Containers have no FUSE, so let the AppImage unpack itself instead.
  export APPIMAGE_EXTRACT_AND_RUN=1
  cp /work/app/*.AppImage /tmp/CalendarApp.AppImage
  chmod +x /tmp/CalendarApp.AppImage
  app=/tmp/CalendarApp.AppImage
fi

code=0
timeout 45 "$app" >/tmp/run.log 2>&1 || code=$?

echo "exit code: $code (124 = still running when stopped)"
grep -v -i -E "token|secret|client_id" /tmp/run.log | tail -40

[ "$code" -eq 124 ] || { echo "FAIL: the app exited early"; exit 1; }
grep -q "Month grid" /tmp/run.log || { echo "FAIL: the month view was never drawn"; exit 1; }
echo "PASS"
