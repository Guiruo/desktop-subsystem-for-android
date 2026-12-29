//! `pixel-wm` on macOS: the window manager of 归若的Pixel For Windows.
//!
//! Runs as the user, from its launchd agent (installed by `pixel-hostd install-agent` beside
//! the service's own) or started by `pixel-hostd` when there is no agent. It starts the graphics
//! renderer (`pixel-gfx`), which serves the guest's graphics streams, shows each Android task
//! in a window of the app's own window host, shows the widgets placed on the desktop as panels
//! of its own (its main thread runs AppKit for them), and exits cleanly on SIGTERM, which
//! launchd sends at logout.
//!
//! `PIXEL_RENDERER` names the renderer library to load instead of the one in Pixel.app.

/// The program's Info.plist, the same one its helper bundle (`Pixel Window Manager.app` in
/// Pixel.app's `Contents/Helpers`) carries. In Pixel.app macOS reads the bundle's copy; this one
/// gives a development build run outside the bundle the same identity and `LSUIElement`, so it
/// has no Dock icon and no menu bar either.
#[cfg(target_os = "macos")]
#[used]
#[link_section = "__TEXT,__info_plist"]
static INFO_PLIST: [u8; include_bytes!("../../packaging/pixel-wm-Info.plist").len()] =
    *include_bytes!("../../packaging/pixel-wm-Info.plist");

#[cfg(not(target_os = "macos"))]
fn main() -> std::process::ExitCode {
    eprintln!("pixel-wm: this build is the macOS window manager and runs on macOS only");
    std::process::ExitCode::FAILURE
}

#[cfg(target_os = "macos")]
fn main() -> std::process::ExitCode {
    use std::path::PathBuf;
    use std::sync::atomic::{AtomicBool, Ordering};
    use std::sync::{Arc, OnceLock};

    use pixel_host_macos::wm::run::{run, Places};

    pixel_host_macos::app_service::log_to_agent_file();

    static STOP: OnceLock<Arc<AtomicBool>> = OnceLock::new();
    extern "C" fn on_signal(_: libc::c_int) {
        if let Some(stop) = STOP.get() {
            stop.store(true, Ordering::Relaxed);
        }
    }

    if std::env::args().any(|arg| arg == "version") {
        println!("pixel-wm {}", pixel_host_macos::VERSION);
        return std::process::ExitCode::SUCCESS;
    }
    let Some(home) = std::env::var_os("HOME").map(PathBuf::from) else {
        eprintln!("pixel-wm: HOME is not set, so Pixel's folder cannot be found");
        return std::process::ExitCode::FAILURE;
    };
    let stop = Arc::new(AtomicBool::new(false));
    let _ = STOP.set(Arc::clone(&stop));
    // SAFETY: the handler only stores to an atomic.
    unsafe {
        libc::signal(
            libc::SIGTERM,
            on_signal as extern "C" fn(libc::c_int) as libc::sighandler_t,
        );
        libc::signal(
            libc::SIGINT,
            on_signal as extern "C" fn(libc::c_int) as libc::sighandler_t,
        );
        // A window host that goes away mid-write must not end the window manager.
        libc::signal(libc::SIGPIPE, libc::SIG_IGN);
    }
    match run(Places::for_home(&home), stop) {
        Ok(()) => std::process::ExitCode::SUCCESS,
        Err(why) => {
            eprintln!("pixel-wm: {why}");
            std::process::ExitCode::FAILURE
        }
    }
}
