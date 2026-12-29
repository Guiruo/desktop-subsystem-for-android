# Uninstalling

**English** · [한국어](ko/uninstall.md) · [日本語](ja/uninstall.md) · [简体中文](zh-CN/uninstall.md) · [繁體中文](zh-TW/uninstall.md) · [Español](es/uninstall.md) · [Français](fr/uninstall.md) · [Deutsch](de/uninstall.md) · [Português (Brasil)](pt-BR/uninstall.md) · [Русский](ru/uninstall.md) · [Italiano](it/uninstall.md) · [Tiếng Việt](vi/uninstall.md) · [Bahasa Indonesia](id/uninstall.md) · [Türkçe](tr/uninstall.md)

## Windows

Uninstall Pixel for Windows (Pixel) in either way:

- Windows **Settings** > **Apps** > **Installed apps**: find Pixel for Windows,
  then select **Uninstall**.
- Run setup again and select **Uninstall**.

Uninstalling removes these, for every user of the PC, signed in or not:

- the program, the `PixelHost` service, the `pixel` command, Pixel Settings and the APK Installer;
- the downloaded Android images and updates;
- the Start menu entries of Android apps and their entries in **Installed apps**;
- **Android** in File Explorer, the `.apk` file association, and the context menu entries;
- Pixel's settings and logs.

It **keeps** each user's Android disk, `%LOCALAPPDATA%\Pixel\android.vhdx`, so a later
install finds your apps and data again. To remove your data too, run `pixel reset-data --yes`
before you uninstall, or delete that file afterwards.

If folder redirection moved a user's Start menu, that user's Android app entries stay,
because the uninstaller looks only in the default place. Delete them by hand.

Your WSL setup is untouched, because Pixel never changes it.

## Linux (not released yet)

```
sudo apt remove desktop-subsystem-for-android    # Debian, Ubuntu
sudo dnf remove desktop-subsystem-for-android    # Fedora
```

Removing the package also removes the package repository entry it added.

---

Android is a trademark of Google LLC. Windows is a trademark of the Microsoft group of
companies. Pixel is not affiliated with, endorsed by or sponsored by Google or Microsoft.
