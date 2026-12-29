//! `pixel-gfx`, the graphics renderer of 归若的Pixel For Windows on macOS.
//!
//! The window manager (`pixel-wm`) starts it from Pixel.app with its end of a socket pair
//! (`--window-manager <descriptor>`) and starts it again whenever it ends. It loads
//! `libgfxstream_backend.dylib` from the bundle's Frameworks, serves the guest's graphics
//! streams, and copies each task's frames into the window manager's surfaces. It ends with the
//! window manager.

#[cfg(not(target_os = "macos"))]
fn main() -> std::process::ExitCode {
    eprintln!("this build of pixel-gfx runs on macOS only");
    std::process::ExitCode::FAILURE
}

#[cfg(target_os = "macos")]
fn main() {
    let args: Vec<String> = std::env::args().collect();
    pixel_host_macos::gfx::process::run(&args)
}
