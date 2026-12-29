# Getting started

**English** · [한국어](ko/getting-started.md) · [日本語](ja/getting-started.md) · [简体中文](zh-CN/getting-started.md) · [繁體中文](zh-TW/getting-started.md) · [Español](es/getting-started.md) · [Français](fr/getting-started.md) · [Deutsch](de/getting-started.md) · [Português (Brasil)](pt-BR/getting-started.md) · [Русский](ru/getting-started.md) · [Italiano](it/getting-started.md) · [Tiếng Việt](vi/getting-started.md) · [Bahasa Indonesia](id/getting-started.md) · [Türkçe](tr/getting-started.md)

Pixel for Windows (Pixel) runs Android in a lightweight virtual machine with
its own kernel. Each Android app opens in its own window on your desktop.

## Status by platform

| Host | Status |
|---|---|
| Windows 11, x64 | Released. |
| Windows 11, ARM64 | Released. Android is ARM64 too, so ARM apps run without translation. |
| Linux, x64 and ARM64 | In progress. The `.deb` and `.rpm` packages build in CI; not released yet. |
| macOS, Apple silicon | In progress. `Pixel.app`, its `.pkg` and its `.dmg` build in CI; not released yet. |

## Install on Windows

You need Windows 11 on an x64 or ARM64 PC, with the Windows feature **Virtual Machine
Platform** turned on.

1. Turn on Virtual Machine Platform. Open **Turn Windows features on or off**, tick
   **Virtual Machine Platform**, select **OK**, and restart. Or run
   `dism /online /enable-feature /featurename:VirtualMachinePlatform /all` in an
   administrator terminal. Setup does not turn it on for you: it stops with a message if
   the feature is off.
2. Download the setup program and `SHA256SUMS.txt` from the
   [latest release](https://github.com/Guiruo/desktop-subsystem-for-android/releases/latest):
   `Pixel-v<version>-win-x64-setup.exe` on an x64 PC, `Pixel-v<version>-win-arm64-setup.exe` on
   an ARM64 PC.
3. Check the download. The hash this command prints must match the line in
   `SHA256SUMS.txt`:

   ```
   certutil -hashfile Pixel-v<version>-win-x64-setup.exe SHA256
   ```

4. Run setup, select **Install**, and approve the administrator prompt.
5. Wait for the first Android image. When setup does not carry one, the Pixel service
   downloads it in the background. `pixel status` shows the download.
6. Open an app from the Start menu, or check from a terminal:

   ```
   pixel start --wait
   pixel launch com.android.settings
   ```

## What setup installs

- The `PixelHost` service, which runs each user's Android.
- The `pixel` command.
- **Pixel Settings** in the Start menu.
- **Android** in the navigation pane of File Explorer, which opens Android's files.
- The APK Installer, which opens `.apk` files.
- The Pixel Window Manager (`pixel-wm`). It starts when you sign in and starts Android then,
  so the first app you open does not wait for Android to boot.

Each Windows user has their own Android and their own data disk,
`%LOCALAPPDATA%\Pixel\android.vhdx`. Other users cannot read it.

Pixel uses its own kernel and its own virtual machine. It does not use or change your WSL
settings, kernel or distributions.

## Updates

Pixel updates itself and the Android image. Both are signed, and Pixel applies nothing whose
signature, size or hash does not match.

- **Pixel itself** is updated when no user's Android is running. Until then the update waits;
  `pixel update` installs it at once. Pixel never moves to a lower version.
- **Release channels.** From 1.0, Pixel has a stable channel and a pre-release channel for
  versions still being finished. Your channel starts from the installer you used, and
  upgrades keep it. An administrator changes it with **Get pre-release versions** on the
  **Updates** page of Pixel Settings. Every release before 1.0 is a pre-release.
- **The Android image** does not depend on the channel. If an image fails to boot, Pixel goes
  back to the previous one, and `pixel status` says so.

An administrator can turn updates off on the **Updates** page of Pixel Settings. See
[Settings](settings.md) for every switch.

## Linux (in progress, not released)

Pixel for Linux is built as a `.deb` (Debian, Ubuntu) and an `.rpm` (Fedora, openSUSE). It
needs KVM (`/dev/kvm`) and a Wayland desktop. Android runs in a crosvm virtual machine.

Installing a package also adds Pixel's signed package repository, so later versions arrive
through `apt`, `dnf`, `zypper` or the software center. Pixel has no updater of its own on
Linux.

- Debian and Ubuntu: `/etc/apt/sources.list.d/pixel.sources`, with the key in
  `/usr/share/keyrings/pixel-archive-keyring.gpg`.
- Fedora and openSUSE: `/etc/yum.repos.d/pixel.repo` (and `/etc/zypp/repos.d/pixel.repo` where
  zypper is present), with the key in `/etc/pki/rpm-gpg/RPM-GPG-KEY-pixel`.

The repository is to be served from
`https://guiruo.github.io/desktop-subsystem-for-android/`. It is not published yet.

Once released, the first install looks like this:

```
sudo apt install ./desktop-subsystem-for-android_<version>_amd64.deb   # Debian, Ubuntu
sudo dnf install ./desktop-subsystem-for-android-<version>*.rpm       # Fedora
```

The package installs the `pixel-hostd` system service, the `pixel-devices` and
`pixel-compositor` user services, the `pixel` command in `/usr/bin`, the **Pixel Files** menu
entry, and the file actions **Open in an Android app**, **Share with an Android app** and
**Install in Android**.

## macOS (in progress, not released)

Pixel for macOS runs Android on Apple's Virtualization framework, on Apple silicon. It is
built as `Pixel.app`, in an installer package (`Pixel-<version>.pkg`) and a disk image
(`Pixel-<version>.dmg`). The CI builds are signed ad hoc, so they run only on the machine that
built them. No release signed with a Developer ID exists yet.

## Next

- [Apps and windows](apps.md)
- [Installing APKs](install-apks.md)

---

Android is a trademark of Google LLC. Windows is a trademark of the Microsoft group of
companies. macOS is a trademark of Apple Inc. Pixel is not affiliated with, endorsed by or
sponsored by Google, Microsoft or Apple.
