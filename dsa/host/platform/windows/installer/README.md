# installer

The Windows installer: `pixel.wxs` is the package (MSI), `bundle.wxs` wraps it in
`setup.exe` with this project's own setup screens (`setup-ui/`). They are built with WiX 5
and the .NET SDK, build tools that are not shipped with Pixel.

```
dotnet tool install --global wix --version 5.0.2
pwsh dsa/host/platform/windows/installer/build.ps1 -Version 1.7.71-fork -Kernel bzImage `
    -GfxstreamBackend gfxstream_backend.dll `
    -ListUrl https://.../images.json -TrustedKey <public key> -AndroidMajor 17 `
    -ProgramListUrl https://.../program-stable.json `
    -PrereleaseProgramListUrl https://.../program-prerelease.json -Channel prerelease
```

The results land in `dsa/target/installer/`.

`-PlaceholderKernel` builds a test package instead, which only checks the installer: its
kernel and graphics library are empty stand-ins. It cannot be taken for the real one. Its
files are `pixel-test-<version>.msi` and `setup-test-<version>.exe`, its product name ends in
"(test package)", and its service writes a line saying so to its log each time it starts.
CI keeps both: `installer-windows-<version>` holds test packages, and
`installer-real-windows` the real one, built with the published kernel and update lists and
the graphics library of the newest graphics build.

A release ships setup.exe only, as `Pixel-v<version>-win-x64-setup.exe`, with its SHA-256 in
`SHA256SUMS.txt`. The package (`pixel-<version>.msi`, and `image.cab` when it carries an
image) is inside it, and that MSI is what deployments with `msiexec` use.
WiX's `wix burn extract Pixel-v<version>-win-x64-setup.exe -o <folder>` takes it out, under the names the
engine keeps inside: `a0` is the package and `a1`, when there is one, the image cabinet.
Rename them to `pixel-<version>.msi` and `image.cab` side by side. (`setup.exe /layout`
copies only `setup.exe` itself, because the package is embedded in it.)

## What the package does

- Installs `pixel-hostd` as the `PixelHost` service (SYSTEM, started automatically) and puts
  `pixel` on the system PATH.
- Writes the service's configuration to `C:\ProgramData\Pixel\pixel-hostd.json`. A later
  install keeps an edited file.
- Lets the user choose both folders in `setup.exe` (Change, on its first screen): the program folder
  (`C:\Program Files\Pixel` by default) and the folder for the configuration, logs and
  Android images (`C:\ProgramData\Pixel` by default). The configuration names them as
  `{program}` and `{data}`, and the service fills them in when it reads it. With the MSI
  alone they are the `INSTALLFOLDER` and `DATAFOLDER` properties. The package records
  both under `HKLM\SOFTWARE\Pixel`, and a later version keeps them.
- With `-ProgramListUrl`, lets the service update Pixel itself: it checks the signed
  program list, downloads a newer `setup.exe` into `C:\ProgramData\Pixel\updates`, and runs
  it quietly once no user's Android is running (or at once on `pixel update`). Setup logs to
  `C:\ProgramData\Pixel\logs\setup-<version>.log`. `"program": false` in the `update`
  section of the configuration turns it off.
- With `-PrereleaseProgramListUrl` as well, a computer that takes pre-releases reads that
  list beside the stable one and installs the higher version. `-Channel` (`stable` or
  `prerelease`) records the channel the installer is published on; a first installation
  starts on it, and an upgrade keeps the channel the computer has.
- Keeps each user's Android disk in their own profile, as
  `%LOCALAPPDATA%\Pixel\android.vhdx`, the way WSL keeps each user's distributions. The
  service creates it the first time that user starts Android, and gives the VM access to
  that one file when it starts.
- Puts the guest kernel in `C:\Program Files\Pixel\vm\` and, when built with `-ImageDir`,
  the first Android image in the update store. `-ImageDir` names a folder made by
  `dsa/guest/image/make-image.py`, and the image's version comes from its `image.json`.
  Without an image the service downloads the newest supported one from `-ListUrl`.
- Installs Pixel Settings, the settings app, in `C:\Program Files\Pixel\settings\` with a
  Start menu shortcut named "归若的Pixel For Windows". It is a self-contained WinUI 3 app
  (built from `dsa/host/platform/windows/settings/`), so it carries the .NET and Windows
  App SDK runtimes and needs nothing installed first. It changes settings only through the service,
  which keeps them in `C:\ProgramData\Pixel\settings` (`settings_dir` in the configuration).
- Installs the APK Installer (`PixelApkInstaller.exe`) beside it, in the same folder and on the
  same runtime, without a Start menu shortcut. `.apk` files open in it, and Open with lists it
  as "APK Installer".
- Puts the licence bundle and master notice in `C:\Program Files\Pixel\licenses\` and
  `C:\Program Files\Pixel\NOTICE.txt`.
- Keeps the image in `image.cab` beside the MSI, because an MSI holds at most 2 GB.
  `setup.exe` carries both.
- Lets Hyper-V's virtual machines (`S-1-5-83-0`) read the kernel and the images, which a VM
  needs to boot from them. `C:\ProgramData\Pixel` is otherwise for SYSTEM and Administrators
  only.
- Replaces every program file on every installation, upgrade and repair, even one whose
  version is higher or that was changed after it was installed. Before that it ends every
  Pixel program still running from them in every session (the window manager, the app
  windows and the settings app), and afterwards starts the window manager again for each
  signed-in user.
- Installs a rebuild of the version already installed (development and CI builds share a
  version) as an upgrade: double-click the newer MSI or `setup.exe`. Each build is its own
  product to Windows Installer, so it replaces the one before it rather than repairing it.
  `msiexec /i pixel-<version>.msi REINSTALL=ALL REINSTALLMODE=vamus` does the same for a newer
  build, and repairs the build that is installed when it is the same package.
- Removes the images, the settings and each user's files only on a real uninstall. A repair
  (`msiexec /fa`, or Repair in Installed apps), a reinstall, a change and an upgrade keep
  them.
- When the image the service last used has missing or broken files, the service moves to
  a usable installed image, or downloads one when there is none, rather than waiting on
  files that cannot boot.
- Does not stop when virtualization is off. `setup.exe` reads what it can (Virtual Machine
  Platform; `hypervisorlaunchtype` of the boot entry Windows started from, which needs
  administrator rights to read, so it is usually inferred) and, on its full screens, shows
  what is off and asks whether to turn it on now. On yes the package's `EnableVirtualization`
  action runs `pixel virtualization fix` as the system, which reads again and turns on only the
  causes approved that read as off: the feature through the DISM API, the launch type set to
  Auto through the BCD WMI provider. Setup then recommends a restart (it ends with 3010 and
  the last screen offers Restart) and never restarts by itself. Its lines go to
  `virtualization-fix.log` in the data folder's `logs`. On No, Pixel installs anyway and Pixel
  Settings offers [Fix and restart] after the first refused start.
- An unattended installation (`/quiet`, `/passive`, or `msiexec /quiet`) asks nothing,
  changes none of it and does not fail, unless the command line says
  `PIXEL_ENABLE_VIRTUALIZATION=1` (or names the causes, such as
  `PIXEL_ENABLE_VIRTUALIZATION=hypervisor_launch_off`).
- Uninstalling removes the program, the service, the downloaded images and setup files,
  and keeps each user's Android disk in their profile.

## Why WiX 5

WiX 6 and later ask organisations that earn revenue to pay a maintenance fee and accept a
licence to build with it. WiX 5 is under the Microsoft Reciprocal License only.

## The setup screens

`setup-ui/` is the program behind `setup.exe`'s window: a managed bootstrapper application
for WiX 5's engine, written in C# with WinUI 3. The engine starts it as its own process
(`PixelSetup.exe`) and drives it through `WixToolset.BootstrapperApplicationApi`. It is
published self-contained and unpackaged, and `setup.exe` carries its whole publish folder
(the .NET and Windows App SDK runtimes included) as bootstrapper payloads, extracted
beside the exe before it starts: setup still installs nothing before it, on Windows 10
and 11 alike. A quiet installation never starts the screens, so the service can update
Pixel as the system, without a desktop.

It is one window in the Windows 11 Settings style: 800x600, centred, light Mica behind it,
rounded corners, its own caption bar with the icon and name on one line and transparent
caption buttons, and the brand green as its accent. Every screen shares the same top, the
logo, the product name, the publisher and three chips (the version, the newest Android
the release supports, and x64), and the same footer, with the buttons on the right.
Screens fade and rise in. The default language is Simplified Chinese.

- **Migration**: when an old DSA installation is found, whether to move its data into
  Pixel's folders (copied and verified by the package, the old service stopped, the old
  copy kept until the move is verified) before installing.
- **Install**: what setup does, the install location with Change, and the licence. Change
  edits both folders, with Browse buttons that open the Windows folder picker. When
  virtualization is off, Install first asks whether to turn it on (see above).
- **Progress**: the percentage, a progress bar and what Windows Installer is doing.
- **Installed**: how to follow Android with `pixel status`.
- **Installed already**: Repair or Uninstall, then Repaired or Uninstalled.
- **Did not finish**: Windows Installer's message, if any, and a link to the log file.
- **Restart**: when Windows needs a restart to finish, the last screen says so and offers
  Restart.
- **Help**: `setup.exe /?` lists the command line.

The command line works without the screens: `/quiet` shows nothing and `/passive` shows
only progress; `/install`, `/repair`, `/uninstall` and `/layout [folder]` choose what to
do; `/norestart` never restarts; `/log file` writes a log; `InstallFolder=<folder>
DataFolder=<folder>` choose the folders; `PIXEL_ENABLE_VIRTUALIZATION=1` turns on Virtual
Machine Platform and the hypervisor where they read as off, without asking; and
`PIXEL_MIGRATE_FROM_DSA=1` migrates an old DSA installation's data without asking. Without
it, an unattended installation migrates nothing.

The logo (`setup-ui/assets/logo.ico` and `logo.png`) is rendered from the Pixel symbol by
`dsa/brand/generate.py`. The window's text, colours and
layout are this project's own.

## Third-party parts and their licences

- WiX 5 (`wix`, the bootstrapper extension, and the engine inside `setup.exe`): Microsoft
  Reciprocal License.
- `WixToolset.BootstrapperApplicationApi` (shipped inside `setup.exe` as
  `WixToolset.BootstrapperApplicationApi.dll` and `mbanative.dll`): Microsoft Reciprocal
  License.
- The .NET runtime (8.0, shipped in the settings folder and inside `setup.exe`): MIT.
- The Windows App SDK runtime (1.7, shipped the same way): Microsoft's licence terms,
  which ship with the runtime.
- `System.Management` (8.0.0, shipped inside `setup.exe`): MIT.

### The licence rule

`generate-licenses.py` writes the licence bundle and fails the build when a shipped
component breaks this rule:

- Rust crates come from `dsa/Cargo.lock` and must carry a licence from `dsa/deny.toml`.
- Every other component (the .NET packages, WiX, gfxstream and its dependencies, the guest
  image and Pixel's guest programs) is listed in `dsa/third-party.toml`. A package that a
  shipped `.csproj` or the agent's `build.gradle.kts` references but that file does not
  list fails the check.
- A component linked into a Pixel program must carry a permissive licence from the allow list
  there. A file-level reciprocal licence (MS-RL) is allowed only for a component shipped
  unmodified. A GPL licence is allowed only for a separate program whose corresponding
  source ships beside it: the guest kernel, which runs in its own virtual machine and is
  never linked with Pixel code. Every release that ships it (the installer and each Android
  image) carries `kernel-source.tar.gz`, made by `dsa/kernel/source-bundle.sh`, and
  `licenses\kernel-source-offer.txt` says where that asset is.

The bundle also has `third-party-components.txt`, which lists those components with their
licences and sources. The settings app's About page opens the bundle's folder.
