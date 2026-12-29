# Builds the Pixel package (pixel-<version>.msi) and setup.exe (setup-<version>.exe) into
# dsa\target\installer. Needs Rust, Visual Studio's MSBuild and the .NET 8 SDK (for the
# setup screens in setup-ui\ and the settings app in ..\settings\) and WiX 5. The WinUI
# programs are published with MSBuild, not dotnet publish: PriGen's ExpandPriContent task
# is in Visual Studio's MSBuild only, and the dotnet CLI fails on it (MSB4062):
#
#   dotnet tool install --global wix --version 5.0.2
#
# The bootstrapper extension is downloaded from NuGet into dsa\target\installer and passed
# to WiX by path. (In 5.0.2 its DLL is named WixToolset.BootstrapperApplications.wixext.dll,
# which WiX does not find under the package's name.) setup.exe needs it for the variables
# that the command line may set.
#
# -AndroidMajor is the Android major the default setup.exe installs: the newest image's in the
# release's image list. The first screen of setup.exe shows it. Without it that screen leaves
# it out.
#
# -PresetMajors builds, beside the default setup.exe, one preset setup.exe per Android major
# (setup-a<major>-<version>.exe, with pixel-a<major>-<version>.msi inside): the same programs,
# with installer-preset.json added, which fixes the computer to that major. Its first screen
# names that major as fixed. Only the packages are built again, not the programs.
#
# -ImageDir names an image folder made by dsa/guest/image/make-image.py; its version comes
# from its image.json. (-ImageVersion, -ImageMajor and -ImageBuild describe an older folder
# that holds only system.vhdx.) Without -ImageDir the package carries no Android image; the service then downloads the
# newest supported image from -ListUrl after installation. -PlaceholderKernel puts an empty
# kernel in the package, for testing the installer before a kernel is built.
#
# -PlaceholderKernel makes a test package, which must never be taken for the real one: its
# files are pixel-test-<version>.msi and setup-test-<version>.exe, its product name ends in
# "(test package)", and its service says it is a test package each time it starts. A real
# package needs -Kernel and -GfxstreamBackend (or the library a local graphics build left).
#
# -Arch is the platform the package is for: x64 or arm64. Without it the package is for the
# machine that builds it. The programs are built for that platform's Rust target
# (x86_64-pc-windows-msvc or aarch64-pc-windows-msvc) and the settings app for its runtime
# (win-x64 or win-arm64). The arm64 package installs only on ARM64 Windows; its kernel is the
# arm64 build's Image rather than bzImage. The setup screens stay x64 in both: they are a
# WinUI 3 program that the engine starts as its own process, and ARM64 Windows 11 runs it
# under emulation.
#
# -ProgramListUrl names the signed program list the service updates Pixel itself from (it
# needs -ListUrl, and the same -TrustedKey signs both lists). Without it the installed Pixel
# is updated by hand. It is the stable channel's list; -PrereleaseProgramListUrl names the
# pre-release channel's, which a computer that takes pre-releases reads beside it.
#
# -Channel is the release channel this installer is published on, stable or prerelease. A
# computer whose settings record no channel yet starts on it; upgrades keep the channel the
# computer has. Without it the version decides: below 1.0 every release is a pre-release.
#
# -ReleaseTag names the GitHub release this build is published as (v<version>); the licence
# bundle points at the kernel source asset of that release.
#
# -GeodataDir names a folder that dsa/host/core/geodata/build-geodata.py filled (its
# address-boundaries.bin and NOTICE.txt): the boundaries the window manager turns positions
# into addresses with. Without it this script runs build-geodata.py, which downloads its pinned
# sources once into .scratch\geodata in the repository.
param(
    [string]$Version = "1.7.71-fork",
    [string]$Kernel,
    [switch]$PlaceholderKernel,
    [string]$ImageDir,
    [string]$ImageVersion,
    [int]$ImageMajor,
    [long]$ImageBuild,
    [string]$ListUrl,
    [string[]]$TrustedKey = @(),
    [string]$ProgramListUrl,
    [string]$PrereleaseProgramListUrl,
    [ValidateSet("", "stable", "prerelease")]
    [string]$Channel = "",
    [string]$PipeSddl,
    [int]$AndroidMajor,
    [int[]]$PresetMajors = @(),
    [string]$GfxstreamBackend,
    [string]$ReleaseTag,
    [string]$GeodataDir,
    [ValidateSet("x64", "arm64")]
    [string]$Arch
)
$ErrorActionPreference = "Stop"

if (-not $Arch) {
    # The machine's own processor: PROCESSOR_ARCHITEW6432 is set when this PowerShell is
    # itself emulated.
    $native = if ($env:PROCESSOR_ARCHITEW6432) { $env:PROCESSOR_ARCHITEW6432 } else { $env:PROCESSOR_ARCHITECTURE }
    $Arch = if ($native -eq "ARM64") { "arm64" } else { "x64" }
}
# Windows Installer and the setup engine take versions of numbers only. A release's version
# is that already. A development build's, <major>.<minor>.<patch>-dev.<n>, which the
# Development build workflow passes, comes after the release before <major>.<minor>.<patch>
# and before that release itself, so it is packaged as the release before it with <n> as a
# fourth part: 0.2.4-dev.7 is 0.2.3.7. Setup then upgrades 0.2.3 to it, one development build
# to the next, and it to 0.2.4. The programs, the service's update check and the file names
# keep the full version.
if ($Version -match '^(\d+)\.(\d+)\.(\d+)-dev\.(\d+)$') {
    $vMajor = [int]$Matches[1]; $vMinor = [int]$Matches[2]; $vPatch = [int]$Matches[3]; $vDev = [int]$Matches[4]
    if ($vDev -gt 65535) { throw "the development build number $vDev is above 65535, which a package version cannot hold" }
    if ($vPatch -gt 0) { $vPatch -= 1 }
    elseif ($vMinor -gt 0) { $vMinor -= 1; $vPatch = 65534 }
    elseif ($vMajor -gt 0) { $vMajor -= 1; $vMinor = 255; $vPatch = 65534 }
    else { throw "$Version has no release before it to package it after" }
    $packageVersion = "$vMajor.$vMinor.$vPatch.$vDev"
} elseif ($Version -match '^(\d+\.\d+\.\d+)-fork$') {
    # This fork's builds: 1.7.71-fork packages as 1.7.71; the programs and file names
    # keep the full version.
    $packageVersion = $Matches[1]
} elseif ($Version -match '^\d+(\.\d+){0,3}$') {
    $packageVersion = $Version
} else {
    throw "$Version is not a version of numbers (such as 1.7.71), a fork build's (such as 1.7.71-fork) or a development build's (such as 0.2.4-dev.7)"
}

$rustTarget = if ($Arch -eq "arm64") { "aarch64-pc-windows-msvc" } else { "x86_64-pc-windows-msvc" }
$kernelName = if ($Arch -eq "arm64") { "Image" } else { "bzImage" }

$localGraphics = if ($Arch -eq "arm64") { "build-host-arm64" } else { "build-host" }

$testPackage = [bool]$PlaceholderKernel
$productName = if ($testPackage) { "归若的Pixel For Windows（测试包）" } else { "归若的Pixel For Windows" }
$fileTag = if ($testPackage) { "test-" } else { "" }

$installer = $PSScriptRoot
$pixel = Resolve-Path (Join-Path $installer "..\..\..\..")
$out = Join-Path $pixel "target\installer"
$stage = Join-Path $out "stage"

# Visual Studio's MSBuild, which publishes the WinUI programs below (see the header):
# the one on PATH when there is one (CI's microsoft/setup-msbuild puts it there), else
# the newest Visual Studio installation vswhere finds that carries MSBuild.
$msbuild = $null
$msbuildCommand = Get-Command msbuild -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if ($msbuildCommand) {
    $msbuild = $msbuildCommand.Source
} else {
    $vswhere = if (${env:ProgramFiles(x86)}) {
        Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
    }
    if ($vswhere -and (Test-Path $vswhere)) {
        $found = & $vswhere -latest -products "*" -requires Microsoft.Component.MSBuild `
            -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
        if ($found -and (Test-Path $found)) { $msbuild = $found }
    }
}
if (-not $msbuild) {
    throw "Visual Studio's MSBuild was not found on PATH or by vswhere; install Visual Studio (or its Build Tools) with MSBuild and the .NET 8 SDK, since dotnet publish cannot publish the WinUI programs (PriGen's ExpandPriContent task is in Visual Studio's MSBuild only)"
}

Remove-Item -Recurse -Force $stage -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force $stage | Out-Null

# The programs report this release's version, not their crates' own.
$env:PIXEL_VERSION = $Version
Push-Location $pixel
try {
    cargo build --release --target $rustTarget -p pixel-host-windows --bin pixel-hostd --bin pixel-wm --bin pixel-gfx --bin pixel-app-window -p pixel-cli --bin pixel
    if ($LASTEXITCODE -ne 0) { throw "cargo build for $rustTarget failed (rustup target add $rustTarget adds the target)" }
} finally { Pop-Location }
$built = Join-Path $pixel "target\$rustTarget\release"
foreach ($program in @("pixel-hostd.exe", "pixel-wm.exe", "pixel-gfx.exe", "pixel-app-window.exe", "pixel.exe")) {
    Copy-Item (Join-Path $built $program) $stage
}

if ($GfxstreamBackend) {
    Copy-Item $GfxstreamBackend (Join-Path $stage "gfxstream_backend.dll")
} elseif (Test-Path (Join-Path $stage "gfxstream_backend.dll")) {
    # Already staged.
} elseif (Test-Path (Join-Path $pixel "..\..\..\.scratch\$localGraphics\dist\bin\gfxstream_backend.dll")) {
    Copy-Item (Join-Path $pixel "..\..\..\.scratch\$localGraphics\dist\bin\gfxstream_backend.dll") (Join-Path $stage "gfxstream_backend.dll")
} elseif ($PlaceholderKernel) {
    Set-Content -Path (Join-Path $stage "gfxstream_backend.dll") -Value "" -NoNewline
} else {
    throw "name the gfxstream backend library with -GfxstreamBackend (or -PlaceholderKernel for an installer test)"
}

# Generate the licence bundle for all shipped components and dependencies.
$python = if (Get-Command python3 -ErrorAction SilentlyContinue) { "python3" } else { "python" }
$licensesDir = Join-Path $stage "licenses"
$masterNotice = Join-Path $stage "NOTICE.txt"
$generateScript = Join-Path $installer "generate-licenses.py"
$releaseTagArgs = if ($ReleaseTag) { @("--release-tag", $ReleaseTag) } else { @() }
& $python $generateScript --workspace $pixel --out-dir $licensesDir --master-notice $masterNotice @releaseTagArgs
if ($LASTEXITCODE -ne 0) { throw "generating the licence bundle failed" }

# The address data: the administrative boundaries the window manager answers Android's
# address lookups from, with no server.
$stageGeodata = Join-Path $stage "geodata"
New-Item -ItemType Directory -Force $stageGeodata | Out-Null
if (-not $GeodataDir) {
    $GeodataDir = Join-Path $out "geodata"
    $geodataScript = Join-Path $pixel "host\core\geodata\build-geodata.py"
    $geodataArgs = @($geodataScript, "--out", (Join-Path $GeodataDir "address-boundaries.bin"))
    if (Get-Command uv -ErrorAction SilentlyContinue) {
        uv run @geodataArgs
    } else {
        & $python @geodataArgs
    }
    if ($LASTEXITCODE -ne 0) { throw "building the address data failed" }
}
foreach ($name in @("address-boundaries.bin", "NOTICE.txt")) {
    $file = Join-Path $GeodataDir $name
    if (-not (Test-Path $file)) { throw "$GeodataDir has no $name (build-geodata.py makes it)" }
    Copy-Item $file $stageGeodata
}

# Reject Microsoft WSA binaries or components in the payload.
$checkNoWsaScript = Join-Path $installer "check-no-wsa.py"
& $python $checkNoWsaScript --manifests (Join-Path $installer "pixel.wxs") (Join-Path $installer "bundle.wxs") `
    --stage-dir $stage --image-inputs (Join-Path $pixel "guest\image\inputs.json")
if ($LASTEXITCODE -ne 0) { throw "WSA binary check failed" }

if ($Kernel) {
    Copy-Item $Kernel (Join-Path $stage $kernelName)
} elseif ($PlaceholderKernel) {
    Set-Content -Path (Join-Path $stage $kernelName) -Value "" -NoNewline
} else {
    throw "name the guest kernel with -Kernel (or -PlaceholderKernel for an installer test)"
}

if ($ImageDir) { $ImageDir = (Resolve-Path $ImageDir).Path }
$imageManifest = $ImageDir -and (Test-Path (Join-Path $ImageDir "image.json"))
if ($imageManifest) {
    $image = Get-Content -Raw (Join-Path $ImageDir "image.json") | ConvertFrom-Json
    foreach ($name in @($image.files.PSObject.Properties.Name)) {
        if ($name -notin @("disk.vhdx", "system.vhdx", "data.vhdx", "initrd.img", $kernelName, "NOTICE.html.gz", "NOTICE.xml.gz", "NOTICE.txt")) {
            throw "image.json names $name, which this package does not know how to install"
        }
        if (-not (Test-Path (Join-Path $ImageDir $name))) { throw "$ImageDir has no $name" }
    }
    $ImageVersion = $image.version
    $ImageMajor = $image.android_major
    $ImageBuild = $image.build
}
if ($ImageDir) {
    if (-not $ImageVersion) { throw "-ImageDir needs an image.json, or -ImageVersion, -ImageMajor and -ImageBuild" }
    $first = [ordered]@{ version = $ImageVersion; android_major = $ImageMajor; build = $ImageBuild }
} else {
    # No image yet: any supported image is newer than this, so the first check downloads one.
    $first = [ordered]@{ version = "none"; android_major = 0; build = 0 }
}
# The user chooses both folders while installing, so the service fills in {program} (its
# own folder) and {data} (this file's folder) when it reads the file. Each user's Android
# disk is in their own profile, so the file names no data_dir.
$config = [ordered]@{
    kernel        = "{program}\vm\$kernelName"
    images_dir    = "{data}\images"
    first_image   = $first
    log_file      = "{data}\logs\pixel-hostd.log"
    settings_dir  = "{data}\settings"
}
if ($testPackage) { $config.test_package = $true }
if ($PipeSddl) { $config.pipe_sddl = $PipeSddl }
if ($ListUrl) {
    if ($TrustedKey.Count -eq 0) { throw "-ListUrl needs at least one -TrustedKey" }
    $config.update = [ordered]@{ list_url = $ListUrl; trusted_keys = $TrustedKey }
}
if ($ProgramListUrl) {
    if (-not $ListUrl) { throw "-ProgramListUrl needs -ListUrl and -TrustedKey" }
    # Downloaded setup files go to the service's own folder, which only SYSTEM and
    # Administrators can write to, since the service runs them.
    $config.update.program_list_url = $ProgramListUrl
    $config.update.program_dir = "{data}\updates"
}
if ($PrereleaseProgramListUrl) {
    if (-not $ProgramListUrl) { throw "-PrereleaseProgramListUrl needs -ProgramListUrl" }
    $config.update.prerelease_program_list_url = $PrereleaseProgramListUrl
}
if ($Channel) {
    if (-not $ProgramListUrl) { throw "-Channel needs -ProgramListUrl" }
    $config.update.channel = $Channel
}
$config | ConvertTo-Json -Depth 5 | Set-Content -Encoding utf8NoBOM (Join-Path $stage "pixel-hostd.json")
# An upgrade keeps pixel-hostd.json as the user left it, so it goes on naming the first
# installation's image and release lists. This file is replaced by every installation and
# tells the service what this package carries: the image it bundled (booted when newer than
# the current one) and the lists it was built for.
$package = [ordered]@{ first_image = $first }
if ($testPackage) { $package.test_package = $true }
if ($config.Contains("update")) { $package.update = $config.update }
$package | ConvertTo-Json -Depth 5 | Set-Content -Encoding utf8NoBOM (Join-Path $stage "installed-package.json")

# The setup screens: a WinUI 3 program, published self-contained and unpackaged, that
# setup.exe carries (the whole publish folder, as bootstrapper payloads) and starts.
# They stay x64 in both packages; ARM64 Windows 11 runs them under emulation.
$setupUi = Join-Path $out "setup-ui"
Remove-Item -Recurse -Force $setupUi -ErrorAction SilentlyContinue
& $msbuild (Join-Path $installer "setup-ui\PixelSetup.csproj") /restore /t:Publish `
    /p:Configuration=Release /p:Platform=x64 /p:RuntimeIdentifier=win-x64 /p:SelfContained=true `
    /p:Version=$packageVersion /p:InformationalVersion=$Version "/p:PublishDir=$setupUi/"
if ($LASTEXITCODE -ne 0) { throw "building the setup screens failed" }
foreach ($file in @("PixelSetup.exe", "PixelSetup.pri", "mbanative.dll", "WixToolset.BootstrapperApplicationApi.dll", "Microsoft.UI.Xaml.dll")) {
    if (-not (Test-Path (Join-Path $setupUi $file))) { throw "the setup screens have no $file" }
}
# WiX 5 has no harvesting element under BootstrapperApplication (a <Payloads Include>
# there is WIX0005), so enumerate the publish folder here and generate the payload
# fragment bundle.wxs references as SetupUiPayloads. Every file beside the exe rides
# along, subfolders included, so a Windows App SDK update cannot leave a file behind;
# PixelSetup.exe itself is the BootstrapperApplication's SourceFile, so it is left
# out. Name is the path relative to the publish folder, with backslashes: the
# destination path the engine extracts the payload to beside the exe.
$setupUiPayloads = Join-Path $out "payloads.wxs"
$setupUiRoot = (Resolve-Path -LiteralPath $setupUi).Path.TrimEnd("\")
$payloadLines = [System.Collections.Generic.List[string]]::new()
$escapeXml = { param($value) $value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace('"', "&quot;") }
foreach ($file in (Get-ChildItem -LiteralPath $setupUiRoot -Recurse -File -Force | Sort-Object FullName)) {
    $relativePath = $file.FullName.Substring($setupUiRoot.Length).TrimStart("\")
    if ($relativePath -eq "PixelSetup.exe") { continue }
    $name = & $escapeXml $relativePath
    $sourceFile = & $escapeXml $file.FullName
    $payloadLines.Add("            <Payload Name=""$name"" SourceFile=""$sourceFile"" />")
}
if ($payloadLines.Count -eq 0) { throw "the setup screens have no payload files beside PixelSetup.exe in $setupUi" }
@(
    '<?xml version="1.0" encoding="utf-8"?>'
    '<!-- Generated by build.ps1 from the setup-ui publish folder; do not edit. -->'
    '<Wix xmlns="http://wixtoolset.org/schemas/v4/wxs">'
    '    <Fragment>'
    '        <PayloadGroup Id="SetupUiPayloads">'
    $payloadLines
    '        </PayloadGroup>'
    '    </Fragment>'
    '</Wix>'
) | Set-Content -LiteralPath $setupUiPayloads -Encoding utf8NoBOM

# The settings app: a self-contained WinUI 3 app (the .NET and Windows App SDK runtimes
# in its own folder), installed
# in the program folder's settings\ folder beside pixel.exe.
$settingsApp = Join-Path $out "settings-app"
Remove-Item -Recurse -Force $settingsApp -ErrorAction SilentlyContinue
& $msbuild (Join-Path $installer "..\settings\PixelSettings\PixelSettings.csproj") /restore /t:Publish `
    /p:Configuration=Release /p:Platform=$Arch /p:RuntimeIdentifier=win-$Arch /p:SelfContained=true `
    /p:Version=$packageVersion /p:InformationalVersion=$Version "/p:PublishDir=$settingsApp/"
if ($LASTEXITCODE -ne 0) { throw "building the settings app failed" }
foreach ($file in @("PixelSettings.exe", "PixelSettings.pri")) { if (-not (Test-Path (Join-Path $settingsApp $file))) { throw "the settings app has no $file" } }
# The APK Installer, the program .apk files open in: published into the same folder, where it
# shares the settings app's copy of the .NET and Windows App SDK runtimes.
& $msbuild (Join-Path $installer "..\settings\PixelApkInstaller\PixelApkInstaller.csproj") /restore /t:Publish `
    /p:Configuration=Release /p:Platform=$Arch /p:RuntimeIdentifier=win-$Arch /p:SelfContained=true `
    /p:Version=$packageVersion /p:InformationalVersion=$Version "/p:PublishDir=$settingsApp/"
if ($LASTEXITCODE -ne 0) { throw "building the APK Installer failed" }
foreach ($file in @("PixelApkInstaller.exe", "PixelApkInstaller.pri")) { if (-not (Test-Path (Join-Path $settingsApp $file))) { throw "the settings folder has no $file" } }

$balVersion = "5.0.2"
$balDir = Join-Path $out "ext\bal-$balVersion"
$balDll = Join-Path $balDir "wixext5\WixToolset.BootstrapperApplications.wixext.dll"
if (-not (Test-Path $balDll)) {
    New-Item -ItemType Directory -Force $balDir | Out-Null
    $nupkg = Join-Path $balDir "bal.zip"
    Invoke-WebRequest -Uri "https://api.nuget.org/v3-flatcontainer/wixtoolset.bal.wixext/$balVersion/wixtoolset.bal.wixext.$balVersion.nupkg" -OutFile $nupkg
    Expand-Archive -Path $nupkg -DestinationPath $balDir -Force
    if (-not (Test-Path $balDll)) { throw "the bootstrapper extension has no $balDll" }
}

$utilVersion = "5.0.2"
$utilDir = Join-Path $out "ext\util-$utilVersion"
$utilDll = Join-Path $utilDir "wixext5\WixToolset.Util.wixext.dll"
if (-not (Test-Path $utilDll)) {
    New-Item -ItemType Directory -Force $utilDir | Out-Null
    $nupkg = Join-Path $utilDir "util.zip"
    Invoke-WebRequest -Uri "https://api.nuget.org/v3-flatcontainer/wixtoolset.util.wixext/$utilVersion/wixtoolset.util.wixext.$utilVersion.nupkg" -OutFile $nupkg
    Expand-Archive -Path $nupkg -DestinationPath $utilDir -Force
    if (-not (Test-Path $utilDll)) { throw "the util extension has no $utilDll" }
}

$msi = Join-Path $out "pixel-$fileTag$Version.msi"
$setup = Join-Path $out "setup-$fileTag$Version.exe"
$defines = @("-d", "Arch=$Arch", "-d", "KernelName=$kernelName", "-d", "Version=$packageVersion", "-d", "ProductName=$productName", "-d", "SourceDir=$stage", "-d", "SettingsDir=$settingsApp")
if ($ImageDir) { $defines += @("-d", "ImageDir=$ImageDir", "-d", "ImageVersion=$ImageVersion") }
if ($imageManifest) {
    $defines += @("-d", "ImageManifest=1")
    # An image of one disk (disk.vhdx), or of a system image and a data disk template.
    if ($image.files.PSObject.Properties.Name -contains "system.vhdx") { $defines += @("-d", "ImageSplitDisks=1") }
    if ($image.files.PSObject.Properties.Name -contains $kernelName) { $defines += @("-d", "ImageKernel=$kernelName") }
    foreach ($noticeCandidate in @("NOTICE.html.gz", "NOTICE.xml.gz", "NOTICE.txt")) {
        if (Test-Path (Join-Path $ImageDir $noticeCandidate)) {
            $defines += @("-d", "ImageNotice=$noticeCandidate")
            break
        }
    }
}

Push-Location $installer
try {
    $msiExt = if (Test-Path $utilDll) { @("-ext", $utilDll) } else { @("-ext", "WixToolset.Util.wixext") }
    # The package's own tables are Simplified Chinese (this fork's default language, one
    # language for the machine's package); every word Windows shows each user afterwards is
    # an indirect string into pixel-app-window.exe, in that user's display language.
    # pixel.<culture>.wxl holds the same strings in each of the other interface languages,
    # for a package built with that -culture.
    $loc = @("-culture", "zh-CN", "-loc", "pixel.zh-cn.wxl")
    foreach ($wxl in @("pixel.en-us.wxl", "pixel.ko-kr.wxl", "pixel.ja-jp.wxl", "pixel.zh-tw.wxl", "pixel.es-es.wxl", "pixel.fr-fr.wxl",
            "pixel.de-de.wxl", "pixel.pt-br.wxl", "pixel.ru-ru.wxl", "pixel.it-it.wxl", "pixel.vi-vn.wxl", "pixel.id-id.wxl", "pixel.tr-tr.wxl")) {
        $loc += @("-loc", $wxl)
    }
    wix build -arch $Arch @msiExt @defines @loc pixel.wxs -o $msi
    if ($LASTEXITCODE -ne 0) { throw "building the package failed" }
    $bundleDefines = @("-d", "Arch=$Arch", "-d", "Version=$packageVersion", "-d", "ProductName=$productName", "-d", "MsiPath=$msi", "-d", "SetupUiDir=$setupUi")
    if ($AndroidMajor -gt 0) { $bundleDefines += @("-d", "AndroidMajor=$AndroidMajor") }
    if ($ImageDir) { $bundleDefines += @("-d", "BundledImage=1") }
    wix build -arch $Arch -ext $balDll @bundleDefines bundle.wxs $setupUiPayloads -o $setup
    if ($LASTEXITCODE -ne 0) { throw "building setup.exe failed" }
    Write-Host "built $msi and $setup"

    # The preset packages: the same stage with installer-preset.json added.
    $presetFile = Join-Path $stage "installer-preset.json"
    try {
        foreach ($major in $PresetMajors) {
            if ($major -le 0) { throw "-PresetMajors names $major, which is no Android major" }
            ([ordered]@{ android_major = $major } | ConvertTo-Json) | Set-Content -Encoding utf8NoBOM $presetFile
            $presetMsi = Join-Path $out "pixel-${fileTag}a$major-$Version.msi"
            $presetSetup = Join-Path $out "setup-${fileTag}a$major-$Version.exe"
            wix build -arch $Arch @msiExt @defines -d "PresetMajor=$major" @loc pixel.wxs -o $presetMsi
            if ($LASTEXITCODE -ne 0) { throw "building the Android $major package failed" }
            $presetDefines = @("-d", "Arch=$Arch", "-d", "Version=$packageVersion", "-d", "ProductName=$productName", "-d", "MsiPath=$presetMsi",
                "-d", "SetupUiDir=$setupUi", "-d", "AndroidMajor=$major", "-d", "AndroidPinned=1")
            if ($ImageDir) { $presetDefines += @("-d", "BundledImage=1") }
            wix build -arch $Arch -ext $balDll @presetDefines bundle.wxs $setupUiPayloads -o $presetSetup
            if ($LASTEXITCODE -ne 0) { throw "building the Android $major setup.exe failed" }
            Write-Host "built $presetMsi and $presetSetup"
        }
    } finally { Remove-Item -Force $presetFile -ErrorAction SilentlyContinue }
} finally { Pop-Location }
