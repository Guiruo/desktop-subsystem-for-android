// swift-tools-version:5.9
// Pixel Settings for macOS: the settings window, the menu bar item and the Dock icon of Pixel.app.
//
// The app never speaks the local API itself. It runs the pixel command that ships beside it in
// Pixel.app, which speaks the generated protocol to the per-user service socket and prints its
// answer as JSON, as the Windows settings app does. So every check, every saved value and every
// state comes from the service, and no codec is written here.
import PackageDescription

let package = Package(
    name: "PixelSettings",
    platforms: [.macOS(.v13)],
    products: [
        .executable(name: "pixel-settings", targets: ["PixelSettings"]),
    ],
    targets: [
        // The view models and the pixel client: everything the pages show, with no UI in it.
        .target(name: "PixelSettingsCore", path: "Sources/PixelSettingsCore"),
        // The SwiftUI and AppKit app.
        .executableTarget(
            name: "PixelSettings",
            dependencies: ["PixelSettingsCore"],
            path: "Sources/PixelSettings"
        ),
        .testTarget(
            name: "PixelSettingsCoreTests",
            dependencies: ["PixelSettingsCore"],
            path: "Tests/PixelSettingsCoreTests"
        ),
    ]
)
