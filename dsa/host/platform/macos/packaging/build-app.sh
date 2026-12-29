#!/usr/bin/env bash
# Puts the macOS host's programs together as Pixel.app, signs it with the virtualization
# entitlement, and wraps it in an installer package (.pkg) and a disk image (.dmg).
#
# Usage: build-app.sh <version> <programs folder> <output folder> [renderer dylib]
#
# The programs folder holds the release builds (pixel-app-window, pixel, and the service, window
# manager, graphics renderer and device lender programs when they are built). The settings app (pixel-settings)
# is taken from there too, or built from the Swift package in ../settings when it is not.
# The icons are the ones pixel/brand/generate.py renders into ./icon. PIXEL_SIGN_IDENTITY names
# the Developer ID to sign with; without it the bundle is signed ad hoc, which runs on the machine that
# built it and is ready to be signed for distribution. PIXEL_INSTALLER_IDENTITY signs the
# package the same way.
#
# PIXEL_PRESET_MAJORS names Android majors (such as "17 16") to build preset packages for, beside
# the default ones: Pixel-<version>-a<major>.pkg and .dmg. Each is the same signed programs with
# Contents/Resources/installer-preset.json added, which fixes the computer to that major; only
# the bundle's outer signature is made again. The release names them
# Pixel-v<version>-a<major>-macos-arm64.pkg and .dmg.
#
# The address data (the administrative boundaries the device lender turns Android's positions
# into addresses with) goes into Contents/Resources/geodata: from PIXEL_GEODATA_DIR, a folder
# dsa/host/core/geodata/build-geodata.py filled, or made here by that script, which downloads
# its pinned sources once into .scratch/geodata in the repository.
set -euo pipefail

version="${1:?the version, such as 0.1.0}"
programs="${2:?the folder of the built programs}"
out_arg="${3:?the output folder}"
renderer="${4:-}"

here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
root="$(cd "$here/../../../../.." && pwd)"
mkdir -p "$out_arg"
out="$(cd "$out_arg" && pwd)"

app="$out/Pixel.app"
rm -rf "$app"
mkdir -p "$app/Contents/MacOS" "$app/Contents/Frameworks" "$app/Contents/Resources/licenses"

sed "s/@VERSION@/$version/g" "$here/Info.plist" > "$app/Contents/Info.plist"
plutil -lint "$app/Contents/Info.plist"
printf 'APPL????' > "$app/Contents/PkgInfo"

# The bundle's executable is the settings app (SwiftUI): its window, its menu bar item and its
# Dock icon are what opening Pixel.app shows. It is built here from the Swift package beside
# this folder unless the programs folder already holds it.
settings_package="$here/../settings"
if [[ ! -x "$programs/pixel-settings" ]]; then
    scratch="$root/pixel/target/pixel-settings"
    swift build -c release --package-path "$settings_package" --scratch-path "$scratch" \
        --product pixel-settings
    swift_bin="$(swift build -c release --package-path "$settings_package" --scratch-path "$scratch" --show-bin-path)"
else
    swift_bin="$programs"
fi
cp "$swift_bin/pixel-settings" "$app/Contents/MacOS/"

# The window host is required: it is the template each app's own bundle copies, and the
# window manager runs it for an app that has no bundle. It lives in a helper bundle of its own,
# with its own bundle identifier, and never in Pixel.app's Contents/MacOS: a window host that ran
# as Pixel.app would make macOS take Pixel.app for running, and opening Pixel.app would then bring
# that window forward instead of starting the settings app.
helper="$app/Contents/Helpers/Pixel App Window.app"
mkdir -p "$helper/Contents/MacOS" "$helper/Contents/Resources"
sed "s/@VERSION@/$version/g" "$here/window-host-Info.plist" > "$helper/Contents/Info.plist"
plutil -lint "$helper/Contents/Info.plist"
printf 'APPL????' > "$helper/Contents/PkgInfo"
cp "$programs/pixel-app-window" "$helper/Contents/MacOS/"
# The others are taken when they were built.
for program in pixel pixel-hostd pixel-gfx; do
    if [[ -f "$programs/$program" ]]; then
        cp "$programs/$program" "$app/Contents/MacOS/"
    fi
done
# The window manager and the device lender run all session long and talk to the window
# server, so each gets a helper bundle of its own, with its own bundle identifier, like the
# window host. Run from Pixel.app's Contents/MacOS, either would make macOS take Pixel.app for
# running, and opening Pixel.app would only reactivate it instead of starting the settings app.
# make_helper <bundle name> <program> <Info.plist>: the helper's path is printed.
make_helper() {
    local bundle="$app/Contents/Helpers/$1"
    mkdir -p "$bundle/Contents/MacOS" "$bundle/Contents/Resources"
    sed "s/@VERSION@/$version/g" "$here/$3" > "$bundle/Contents/Info.plist"
    plutil -lint "$bundle/Contents/Info.plist" >&2
    printf 'APPL????' > "$bundle/Contents/PkgInfo"
    cp "$programs/$2" "$bundle/Contents/MacOS/"
    cp "$here/icon/Pixel.icns" "$bundle/Contents/Resources/Pixel.icns"
    printf '%s\n' "$bundle"
}
wm_helper=""
if [[ -f "$programs/pixel-wm" ]]; then
    wm_helper="$(make_helper "Pixel Window Manager.app" pixel-wm pixel-wm-Info.plist)"
fi
devices_helper=""
if [[ -f "$programs/pixel-devices" ]]; then
    devices_helper="$(make_helper "Pixel Devices.app" pixel-devices pixel-devices-Info.plist)"
fi
# The agents Pixel.app registers through SMAppService (pixel-hostd install-agent), so macOS names
# them Pixel in its background item notices and Login Items settings. Each property list names
# its program relative to the bundle and is sealed by the app's signature below. One whose
# program was not built is left out, and install-agent then falls back to legacy agents.
agents="$app/Contents/Library/LaunchAgents"
mkdir -p "$agents"
add_agent() {
    sed "s/@VERSION@/$version/g" "$here/launch-agents/$1.plist" > "$agents/$1.plist"
    plutil -lint "$agents/$1.plist"
}
if [[ -f "$app/Contents/MacOS/pixel-hostd" ]]; then
    add_agent io.github.guiruo.pixel.hostd
fi
if [[ -n "$wm_helper" ]]; then
    add_agent io.github.guiruo.pixel.wm
fi
if [[ -n "$devices_helper" ]]; then
    add_agent io.github.guiruo.pixel.devices
fi
if [[ -n "$renderer" ]]; then
    frameworks="$app/Contents/Frameworks"
    cp "$renderer" "$frameworks/libgfxstream_backend.dylib"
    # The renderer links the Vulkan loader from where it was built (Homebrew). The loader
    # comes along into Frameworks and the renderer is pointed at that copy, so Pixel.app runs
    # on a Mac without Homebrew.
    while read -r dependency; do
        case "$dependency" in
            /usr/lib/* | /System/* | @*) continue ;;
        esac
        name="$(basename "$dependency")"
        cp "$dependency" "$frameworks/$name"
        chmod u+w "$frameworks/$name"
        install_name_tool -id "@rpath/$name" "$frameworks/$name"
        install_name_tool -change "$dependency" "@loader_path/$name" \
            "$frameworks/libgfxstream_backend.dylib"
    done < <(otool -L "$renderer" | tail -n +2 | awk '{print $1}')
    # The renderer opens the Vulkan loader by name when it runs, so nothing above listed it.
    loader="${PIXEL_VULKAN_LOADER:-}"
    if [[ -z "$loader" ]] && command -v brew >/dev/null; then
        loader="$(brew --prefix vulkan-loader 2>/dev/null)/lib/libvulkan.dylib"
    fi
    if [[ -n "$loader" && -f "$loader" ]]; then
        bash "$here/bundle-vulkan-loader.sh" "$loader" "$frameworks"
    else
        echo "the Vulkan loader was not found (set PIXEL_VULKAN_LOADER); the renderer needs it" >&2
        exit 1
    fi
    # MoltenVK is the Vulkan driver the loader opens; its description sits in Resources,
    # where the window manager points the loader (VK_ICD_FILENAMES).
    moltenvk="${PIXEL_MOLTENVK:-}"
    if [[ -z "$moltenvk" ]] && command -v brew >/dev/null; then
        moltenvk="$(brew --prefix molten-vk 2>/dev/null)/lib/libMoltenVK.dylib"
    fi
    if [[ -n "$moltenvk" && -f "$moltenvk" ]]; then
        cp "$moltenvk" "$frameworks/libMoltenVK.dylib"
        mkdir -p "$app/Contents/Resources/vulkan/icd.d"
        cat > "$app/Contents/Resources/vulkan/icd.d/MoltenVK_icd.json" <<'JSON'
{
    "file_format_version": "1.0.0",
    "ICD": {
        "library_path": "../../../Frameworks/libMoltenVK.dylib",
        "api_version": "1.2.0",
        "is_portability_driver": true
    }
}
JSON
    else
        echo "MoltenVK was not found (set PIXEL_MOLTENVK); the renderer needs it installed" >&2
    fi
fi
cp "$root/LICENSE" "$app/Contents/Resources/licenses/Pixel.txt"

geodata="${PIXEL_GEODATA_DIR:-}"
if [[ -z "$geodata" ]]; then
    geodata="$out/geodata"
    if command -v uv >/dev/null; then
        uv run "$root/dsa/host/core/geodata/build-geodata.py" --out "$geodata/address-boundaries.bin"
    else
        python3 "$root/dsa/host/core/geodata/build-geodata.py" --out "$geodata/address-boundaries.bin"
    fi
fi
mkdir -p "$app/Contents/Resources/geodata"
for file in address-boundaries.bin NOTICE.txt; do
    if [[ ! -f "$geodata/$file" ]]; then
        echo "$geodata has no $file (build-geodata.py makes it)" >&2
        exit 1
    fi
    cp "$geodata/$file" "$app/Contents/Resources/geodata/"
done

# The app icon, one for every macOS version, at every size from 16 to 1024 px in one .icns,
# and the menu bar's template image at 1x and 2x.
cp "$here/icon/Pixel.icns" "$app/Contents/Resources/Pixel.icns"
cp "$here/icon/Pixel.icns" "$helper/Contents/Resources/Pixel.icns"
# Each companion app's own icon in the same format and sizes, none with a badge: the settings
# app (Pixel.app itself) and Files are the plain symbol, the APK Installer the open box.
cp "$here/icon/Settings.icns" "$here/icon/ApkInstaller.icns" "$here/icon/Files.icns" \
    "$app/Contents/Resources/"
cp "$here/icon/MenuBarTemplate.png" "$here/icon/MenuBarTemplate@2x.png" "$app/Contents/Resources/"
# The same picture as a layered Icon Composer source, for the Liquid Glass look. It goes
# beside the package and the disk image.
rm -rf "$out/Pixel.icon"
cp -R "$here/icon/Pixel.icon" "$out/Pixel.icon"

# The settings app's texts: its String Catalog compiled to a string table for each of the
# fourteen languages the bundle declares (CFBundleLocalizations), looked up in the user's
# language. A language the catalog left out would show its keys, so the build stops.
xcrun xcstringstool compile "$settings_package/Resources/Localizable.xcstrings" \
    --output-directory "$app/Contents/Resources"
declared="$(/usr/libexec/PlistBuddy -c "Print :CFBundleLocalizations" "$app/Contents/Info.plist")"
for language in en ko ja zh-Hans zh-Hant es fr de pt-BR ru it vi id tr; do
    if ! grep -qx "[[:space:]]*$language" <<<"$declared"; then
        echo "Info.plist does not list $language in CFBundleLocalizations" >&2
        exit 1
    fi
    table="$app/Contents/Resources/$language.lproj/Localizable.strings"
    if [[ ! -s "$table" ]]; then
        echo "the String Catalog gave no $language table ($table)" >&2
        exit 1
    fi
    plutil -lint "$table"
done

identity="${PIXEL_SIGN_IDENTITY:--}"
sign() {
    codesign --force --timestamp=none --options runtime \
        --entitlements "$here/pixel.entitlements" --sign "$identity" "$@"
}
# The Mac's passkeys for Android apps need pixel-devices signed with Apple's browser passkey
# entitlement, which only a provisioning profile that grants it allows. PIXEL_PASSKEY_PROFILE
# names that profile; it is embedded in the bundle, and its identifiers are merged into
# pixel-devices' entitlements. Without it pixel-devices is signed like the other programs, and
# Android is told the Mac's passkeys are unavailable.
devices_entitlements="$here/pixel.entitlements"
if [[ -n "${PIXEL_PASSKEY_PROFILE:-}" ]]; then
    if [[ -z "$devices_helper" ]]; then
        echo "PIXEL_PASSKEY_PROFILE is set but pixel-devices was not built" >&2
        exit 1
    fi
    # The profile belongs to the bundle that holds pixel-devices, its helper bundle.
    cp "$PIXEL_PASSKEY_PROFILE" "$devices_helper/Contents/embedded.provisionprofile"
    devices_entitlements="$out/pixel-devices.entitlements"
    cp "$here/pixel-devices-passkeys.entitlements" "$devices_entitlements"
    granted="$out/profile-entitlements.plist"
    security cms -D -i "$PIXEL_PASSKEY_PROFILE" > "$out/profile.plist"
    /usr/libexec/PlistBuddy -x -c "Print :Entitlements" "$out/profile.plist" > "$granted"
    for key in com.apple.application-identifier com.apple.developer.team-identifier; do
        if value="$(/usr/libexec/PlistBuddy -c "Print :$key" "$granted" 2>/dev/null)"; then
            /usr/libexec/PlistBuddy -c "Add :$key string $value" "$devices_entitlements"
        fi
    done
    rm -f "$out/profile.plist" "$granted"
fi
# Inside out: libraries and programs first, then the helper bundles, the app last.
for library in "$app/Contents/Frameworks"/*.dylib; do
    [[ -e "$library" ]] || continue
    codesign --force --timestamp=none --sign "$identity" "$library"
done
for program in "$app/Contents/MacOS"/*; do
    case "$(basename "$program")" in
        pixel-settings) continue ;;
        *) sign "$program" ;;
    esac
done
# Each helper bundle is signed whole (its program and its Info.plist), before the outer app.
if [[ -n "$devices_helper" ]]; then
    codesign --force --timestamp=none --options runtime \
        --entitlements "$devices_entitlements" --sign "$identity" "$devices_helper"
fi
if [[ "$devices_entitlements" == "$out/"* ]]; then
    rm -f "$devices_entitlements"
fi
if [[ -n "$wm_helper" ]]; then
    sign "$wm_helper"
fi
sign "$helper"
sign "$app"
codesign --verify --strict --verbose=2 "$app"

installer_identity=()
if [[ -n "${PIXEL_INSTALLER_IDENTITY:-}" ]]; then
    installer_identity=(--sign "$PIXEL_INSTALLER_IDENTITY")
fi
# make_package <app> <package>: the component package (the app and its postinstall) goes
# inside a product archive that carries the installer's design: the artwork, the welcome and
# conclusion pages in every language the Windows installer speaks, and the licence. Only the
# product archive is signed. The component always replaces /Applications/Pixel.app, also over a
# higher version (a development build over a release, or an older Android preset), and never
# goes into a copy of Pixel.app found elsewhere on the disk.
make_package() {
    local bundle="$1" target="$2"
    local work="$out/pkg"
    rm -rf "$work"
    mkdir -p "$work/root"
    cp -R "$bundle" "$work/root/"
    pkgbuild --analyze --root "$work/root" "$work/component.plist"
    plutil -replace 0.BundleIsVersionChecked -bool NO "$work/component.plist"
    plutil -replace 0.BundleIsRelocatable -bool NO "$work/component.plist"
    plutil -replace 0.BundleOverwriteAction -string upgrade "$work/component.plist"
    pkgbuild --root "$work/root" --component-plist "$work/component.plist" \
        --install-location /Applications \
        --scripts "$here/scripts" \
        --identifier org.guiruo.pixel --version "$version" "$work/Pixel-component.pkg"
    cp -R "$here/installer/resources" "$work/resources"
    cp "$root/LICENSE" "$work/resources/LICENSE.txt"
    sed "s/@VERSION@/$version/" "$here/installer/Distribution.xml" > "$work/Distribution.xml"
    productbuild --distribution "$work/Distribution.xml" --resources "$work/resources" \
        --package-path "$work" \
        ${installer_identity[@]+"${installer_identity[@]}"} "$target"
    rm -rf "$work"
}

# make_image <app> <image> <volume name>: the disk image with the window's design: one TIFF
# holding the 1x and 2x background, and a .DS_Store that make-dmg-store.swift writes on the
# mounted read-write image (no Finder involved), because the background's alias names the
# volume's creation date and the file's catalog ID. A placeholder of the store's size keeps
# room for it on the tightly sized image.
make_image() {
    local bundle="$1" target="$2" volume="$3"
    local staging="$out/dmg"
    local writable="${target%.dmg}-rw.dmg"
    rm -rf "$staging" "$target" "$writable"
    mkdir -p "$staging/.background"
    cp -R "$bundle" "$staging/"
    ln -s /Applications "$staging/Applications"
    tiffutil -cathidpicheck "$here/installer/dmg/dmg-background.png" \
        "$here/installer/dmg/dmg-background@2x.png" -out "$staging/.background/background.tiff"
    head -c 8196 /dev/zero > "$staging/.DS_Store"
    hdiutil create -volname "$volume" -srcfolder "$staging" -fs HFS+ -format UDRW "$writable"
    rm -rf "$staging"
    local mount
    mount="$(hdiutil attach -nobrowse -noautoopen "$writable" | awk -F '\t' '/^\/dev\/.*Apple_HFS/ { print $NF }')"
    [[ -d "$mount" ]] || { echo "could not mount $writable" >&2; exit 1; }
    swift "$here/installer/make-dmg-store.swift" "$mount" || { hdiutil detach "$mount"; exit 1; }
    hdiutil detach "$mount"
    hdiutil convert "$writable" -format UDZO -o "$target"
    rm -f "$writable"
}

package="$out/Pixel-$version.pkg"
make_package "$app" "$package"
image="$out/Pixel-$version.dmg"
make_image "$app" "$image" "Pixel $version"

echo "Built $app"
echo "Built $package"
echo "Built $image"

for major in ${PIXEL_PRESET_MAJORS:-}; do
    if [[ ! "$major" =~ ^[1-9][0-9]*$ ]]; then
        echo "PIXEL_PRESET_MAJORS names $major, which is no Android major" >&2
        exit 1
    fi
    preset_root="$out/preset-a$major"
    rm -rf "$preset_root"
    mkdir -p "$preset_root"
    cp -R "$app" "$preset_root/"
    preset_app="$preset_root/Pixel.app"
    printf '{\n  "android_major": %s\n}\n' "$major" > "$preset_app/Contents/Resources/installer-preset.json"
    sign "$preset_app"
    codesign --verify --strict --verbose=2 "$preset_app"
    preset_package="$out/Pixel-$version-a$major.pkg"
    make_package "$preset_app" "$preset_package"
    preset_image="$out/Pixel-$version-a$major.dmg"
    make_image "$preset_app" "$preset_image" "Pixel $version (Android $major)"
    rm -rf "$preset_root"
    echo "Built $preset_package"
    echo "Built $preset_image"
done
