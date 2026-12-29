# CalendarApp on Linux

For 64-bit Intel/AMD computers with a desktop environment. ARM (for example Raspberry Pi) is not supported.

## Supported distributions

- Ubuntu 22.04, 24.04, 26.04
- Linux Mint 21, 22
- Debian 12, 13
- Fedora (current release)
- AlmaLinux, Rocky Linux and RHEL 8, 9, 10

## Install

Download one file from the [latest release](https://github.com/laytondavis/CalendarApp/releases/latest). The `.deb` and `.rpm` install the libraries they need and add CalendarApp to your applications menu.

**Ubuntu, Mint, Debian**

```
sudo apt install ./calendarapp_*_amd64.deb
```

**Fedora, AlmaLinux, Rocky, RHEL**

```
sudo dnf install ./calendarapp-*.x86_64.rpm
```

To remove it, use `sudo apt remove calendarapp` or `sudo dnf remove calendarapp`.

**Updates:** a `.deb` or `.rpm` install does not update itself. Install the newer file the same way. The AppImage does update itself.

## AppImage

Runs without installing. Make `CalendarApp.AppImage` executable and run it:

```
chmod +x CalendarApp.AppImage
./CalendarApp.AppImage
```

### If the AppImage doesn't start

A normal desktop install already has most of what is needed. Minimal installs may not.

**Ubuntu, Mint, Debian**

```
sudo apt install libicu-dev libx11-6 libxext6 libxi6 libxrandr2 libxcursor1 libfontconfig1 libfreetype6 libgl1 libegl1 fonts-dejavu-core
```

AppImages also need FUSE: `fuse3` (usually already installed) and `libfuse2` (`libfuse2t64` on Ubuntu 24.04 and later).

**Fedora, AlmaLinux, Rocky, RHEL**

```
sudo dnf install libicu libX11 libXext libXi libXrandr libXcursor fontconfig freetype mesa-libGL mesa-libEGL dejavu-sans-fonts fuse fuse-libs
```

Without FUSE you can still run it with `./CalendarApp.AppImage --appimage-extract-and-run`.

## Differences from Windows and Android

There is no automatic location. Set yours under **Settings > Locations** so that sunset times are correct.
