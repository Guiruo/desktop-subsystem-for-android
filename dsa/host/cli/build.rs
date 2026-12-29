//! Gives `pixel.exe` its name, version and icon.

fn main() {
    pixel_exe_resources::embed(
        "pixel",
        pixel_exe_resources::names::CLI,
        None,
        "../platform/windows/installer/setup-ui/assets/logo.ico",
    );
}
