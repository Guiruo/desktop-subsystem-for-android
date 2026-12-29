//! What the installer ends before it replaces the program's files.

use std::path::{Path, PathBuf};

use pixel_host_windows::installer_actions::is_pixel_program;

fn apps() -> Vec<PathBuf> {
    vec![
        PathBuf::from(r"C:\Users\ada\AppData\Local\Pixel\apps"),
        PathBuf::from(r"D:\Profiles\bob\Local\Pixel\apps"),
    ]
}

#[test]
fn fr1_programs_running_from_the_program_folder_are_ended_before_an_upgrade() {
    let program = Path::new(r"C:\Program Files\Pixel\");
    for image in [
        r"C:\Program Files\Pixel\pixel-wm.exe",
        r"C:\Program Files\Pixel\pixel-gfx.exe",
        r"c:\program files\pixel\Pixel-APP-WINDOW.EXE",
        r"\\?\C:\Program Files\Pixel\settings\PixelSettings.exe",
        "C:/Program Files/Pixel/pixel-wm.exe",
    ] {
        assert!(
            is_pixel_program(Path::new(image), program, &apps()),
            "{image}"
        );
    }
}

#[test]
fn fr1_each_apps_window_program_is_ended_in_every_users_profile() {
    let program = Path::new(r"C:\Program Files\Pixel");
    for image in [
        r"C:\Users\ada\AppData\Local\Pixel\apps\com.example.notes\Notes.exe",
        r"D:\Profiles\bob\Local\Pixel\apps\org.example\Example.exe",
    ] {
        assert!(
            is_pixel_program(Path::new(image), program, &apps()),
            "{image}"
        );
    }
}

#[test]
fn fr1_other_programs_are_left_running() {
    let program = Path::new(r"C:\Program Files\Pixel");
    for image in [
        r"C:\Program Files\Pixel Other\pixel-wm.exe",
        r"C:\Program Files\PixelX\tool.exe",
        r"C:\Windows\explorer.exe",
        r"C:\Users\ada\AppData\Local\Pixel\android.vhdx",
        r"C:\Program Files\Pixel",
        // The service is stopped by the installer, and pixel may be waiting for it.
        r"C:\Program Files\Pixel\pixel-hostd.exe",
        r"C:\Program Files\Pixel\pixel.exe",
    ] {
        assert!(
            !is_pixel_program(Path::new(image), program, &apps()),
            "{image}"
        );
    }
    // An empty folder from a missing argument matches nothing.
    let explorer = Path::new(r"C:\Windows\explorer.exe");
    assert!(!is_pixel_program(explorer, Path::new(""), &[]));
}
