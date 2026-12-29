//! Where Pixel keeps its files on Windows. Every path the host makes at run time comes from here.
//!
//! There are two roots and nothing else:
//!
//! ```text
//! %ProgramData%\Pixel                  the machine's (SYSTEM and Administrators write)
//!   pixel-hostd.json                   the service's configuration, from the installer
//!   images\                          the Android image store
//!   updates\                         downloaded setup files and the update state
//!   settings\                        machine.json, users\<SID>.json, widget placements
//!   logs\                            pixel-hostd.log, android-<SID>.log (the guest console)
//!   tmp\                             files that cannot be avoided, such as each boot's initrd
//!   direct-mapped\                   the direct-mapped mode's uncompressed system disks, one
//!                                    per image (only SYSTEM writes there)
//!   users\<SID>\                     the disks the service makes for each user, which only
//!                                    SYSTEM and Administrators write and the user may read:
//!     addons.vhd                     the user's add-ons (Google Play, an ARM translator), a
//!                                    fixed disk the VM attaches read only; addons.vhd.next is
//!                                    the one the next start puts in its place, and
//!                                    addons.vhd.sha256 holds its images' digests
//!     pstore.vhd                     the guest kernel's last log, a fixed 4 MiB disk
//!     zram-backing.vhd               what the guest's zram writes back, a dynamic disk made
//!                                    new at each start, encrypted by the guest with a key
//!                                    that lasts one boot
//!
//! %LOCALAPPDATA%\Pixel                 each user's (the user, SYSTEM and Administrators)
//!   android.vhdx                     the user's Android disk, which uninstalling keeps
//!   android.image-version            the image version that disk holds, kept with it
//!   apps\<package>\                  each app's own window program
//!   notifications\                   the icons notifications show
//!   logs\                            pixel-wm.log, pixel-app-window.log
//!   compositor.json                  the render GPU chosen before the settings app existed
//!   monitors.txt                     the user's monitors, for sizing the guest display
//!   monitor-refresh.txt              their fastest monitor's refresh rate, for the guest's
//!   monitor-density.txt              their main monitor's DPI, for the density Android starts at
//!   start-menu.json                 the Start menu shortcuts the window manager made
//!   keys\                            the sealed backup and KeyMint root keys, which uninstalling keeps
//!   tmp\                             files that cannot be avoided, in user processes
//! ```
//!
//! The machine root is the folder the installer chose for data (the configuration file's
//! folder), `%ProgramData%\Pixel` unless the user chose another.
//!
//! Temporary files are avoided; data goes through memory or pipes where it can. When one cannot
//! be avoided it goes in its root's `tmp` folder under a name no other process uses
//! ([`unique_name`]), and the writer removes it. The service clears what earlier runs left in
//! the machine's `tmp` when it starts ([`clear_tmp`]).
//!
//! Some files used to be elsewhere; [`migrate`] moves them, and never removes or replaces a
//! user's Android disk. The add-on disk and the pstore disk were kept in the user's own folder
//! until the service, which writes them as SYSTEM, moved them into the machine's folder, where
//! the user cannot change what the service writes; [`UserRoot::old_addon_disk`] and
//! [`UserRoot::old_pstore_disk`] are where they were.

use std::path::{Path, PathBuf};

use pixel_host_core::host_paths::HostPaths;

/// The folder below each root that is Pixel's: `%ProgramData%\Pixel` and
/// `%LOCALAPPDATA%\Pixel`. The settings app and the installer use the same name.
pub const PIXEL_FOLDER: &str = "Pixel";
/// The folder the old DSA releases used below each root, kept only so the first run can
/// migrate its data into [`PIXEL_FOLDER`] (see [`migrate_legacy_user_data`] and
/// [`migrate_legacy_machine_data`]).
pub const LEGACY_DSA_FOLDER: &str = "DSA";
/// The registry key (under HKLM) the installer records the data folder in, as `DataFolder`.
pub const REGISTRY_KEY: &str = r"SOFTWARE\Guiruo\PixelForWindows";
/// The registry key the old DSA installer recorded its data folder in.
pub const LEGACY_REGISTRY_KEY: &str = r"SOFTWARE\thisisthepy\DSA";
/// The service configuration file in the machine folder.
pub const CONFIG_FILE_NAME: &str = "pixel-hostd.json";
/// The old DSA service configuration file name.
pub const LEGACY_CONFIG_FILE_NAME: &str = "dsa-hostd.json";
/// The Windows service name the installer registers.
pub const SERVICE_NAME: &str = "PixelHost";
/// The Windows service name the old DSA installer registered.
pub const LEGACY_SERVICE_NAME: &str = "DsaHost";

/// `base` with `parts` added, written as text with the separator `base` uses, so a Windows path
/// stays one on every platform the tests run on and a test's own folder stays usable.
fn join(base: &Path, parts: &[&str]) -> PathBuf {
    let mut text = base
        .to_string_lossy()
        .trim_end_matches(['\\', '/'])
        .to_string();
    let separator = if text.contains('\\') {
        '\\'
    } else {
        std::path::MAIN_SEPARATOR
    };
    for part in parts {
        text.push(separator);
        text.push_str(part);
    }
    PathBuf::from(text)
}

/// The `DataFolder` recorded under the HKLM key `key`, when the installer recorded one.
#[cfg(windows)]
fn registry_data_folder(key: &str) -> Option<PathBuf> {
    use windows_sys::Win32::System::Registry::{
        RegGetValueW, HKEY_LOCAL_MACHINE, RRF_RT_REG_SZ,
    };
    let wide = |text: &str| text.encode_utf16().chain(Some(0)).collect::<Vec<u16>>();
    let key = wide(key);
    let value = wide("DataFolder");
    let mut buffer = vec![0u16; 1024];
    let mut size = (buffer.len() * 2) as u32;
    // SAFETY: NUL-terminated names and a buffer of the size given.
    let status = unsafe {
        RegGetValueW(
            HKEY_LOCAL_MACHINE,
            key.as_ptr(),
            value.as_ptr(),
            RRF_RT_REG_SZ,
            std::ptr::null_mut(),
            buffer.as_mut_ptr().cast(),
            &mut size,
        )
    };
    if status != 0 {
        return None;
    }
    let end = buffer.iter().position(|c| *c == 0).unwrap_or(buffer.len());
    let text = String::from_utf16_lossy(&buffer[..end]);
    let text = text.trim().trim_end_matches(['\\', '/']);
    (!text.is_empty()).then(|| PathBuf::from(text))
}

/// The machine's Pixel folder.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct MachineRoot(PathBuf);

impl MachineRoot {
    /// The machine root at `dir`, the folder the installer chose for data.
    pub fn at(dir: impl Into<PathBuf>) -> MachineRoot {
        MachineRoot(dir.into())
    }

    /// `%ProgramData%\Pixel`, for when no configuration file says where the data folder is.
    pub fn default_location() -> MachineRoot {
        let program_data = std::env::var_os("ProgramData")
            .map(PathBuf::from)
            .unwrap_or_else(|| PathBuf::from(r"C:\ProgramData"));
        MachineRoot(join(&program_data, &[PIXEL_FOLDER]))
    }

    /// The data folder the installer recorded in the registry
    /// (`HKLM\SOFTWARE\Guiruo\PixelForWindows`, `DataFolder`), or
    /// [`MachineRoot::default_location`] when it recorded none. When only the old DSA
    /// installer recorded a folder (`HKLM\SOFTWARE\thisisthepy\DSA`), its configuration
    /// and settings are first migrated into the Pixel folder
    /// ([`migrate_legacy_machine_data`]); the old folder is left in place.
    #[cfg(windows)]
    pub fn installed() -> MachineRoot {
        if let Some(dir) = registry_data_folder(REGISTRY_KEY) {
            return MachineRoot(dir);
        }
        let root = MachineRoot::default_location();
        if let Some(legacy) = registry_data_folder(LEGACY_REGISTRY_KEY) {
            let report = migrate_legacy_machine_data(&MachineRoot::at(legacy), &root);
            for note in report.notes.iter().chain(&report.problems) {
                eprintln!("pixel-hostd: {note}");
            }
        }
        root
    }

    /// The machine root of a configuration file: the folder it is in.
    pub fn of_config_file(config: &Path) -> MachineRoot {
        let text = config.to_string_lossy();
        match text.rfind(['\\', '/']) {
            Some(end) => MachineRoot(PathBuf::from(&text[..end])),
            None => MachineRoot::default_location(),
        }
    }

    pub fn dir(&self) -> &Path {
        &self.0
    }
    pub fn config_file(&self) -> PathBuf {
        join(&self.0, &[CONFIG_FILE_NAME])
    }
    pub fn images(&self) -> PathBuf {
        join(&self.0, &["images"])
    }
    pub fn updates(&self) -> PathBuf {
        join(&self.0, &["updates"])
    }
    pub fn settings(&self) -> PathBuf {
        join(&self.0, &["settings"])
    }
    pub fn logs(&self) -> PathBuf {
        join(&self.0, &["logs"])
    }
    pub fn service_log(&self) -> PathBuf {
        join(&self.0, &["logs", "pixel-hostd.log"])
    }
    pub fn tmp(&self) -> PathBuf {
        join(&self.0, &["tmp"])
    }
    /// Where the direct-mapped mode's uncompressed copies of the system disk are kept.
    pub fn direct_mapped(&self) -> PathBuf {
        join(&self.0, &["direct-mapped"])
    }
    /// Where each user's installed Google apps package is kept, so a later Pixel can make its
    /// image again; `tmp` is cleared at every start of the service.
    pub fn gapps(&self) -> PathBuf {
        join(&self.0, &["gapps"])
    }
    /// Where each user's disk was kept before it moved into their profile:
    /// `users\<SID>\data.vhdx`.
    pub fn old_user_disk(&self, sid: &str) -> PathBuf {
        join(&self.0, &["users", sid, "data.vhdx"])
    }
    /// The folder of the disks the service makes for the user with SID `sid`:
    /// `users\<SID>`, which only SYSTEM and Administrators write.
    pub fn user_dir(&self, sid: &str) -> PathBuf {
        join(&self.0, &["users", sid])
    }
    /// The user's add-on disk, which the VM attaches read only.
    pub fn user_addon_disk(&self, sid: &str) -> PathBuf {
        join(&self.0, &["users", sid, "addons.vhd"])
    }
    /// The disk the guest kernel of the user's Android keeps its last log on.
    pub fn user_pstore_disk(&self, sid: &str) -> PathBuf {
        join(&self.0, &["users", sid, "pstore.vhd"])
    }
    /// The disk the guest's zram of the user's Android writes its coldest pages to.
    pub fn user_zram_disk(&self, sid: &str) -> PathBuf {
        join(&self.0, &["users", sid, "zram-backing.vhd"])
    }
    /// The empty files that turned traces on before they were settings.
    pub fn old_trace_markers(&self) -> [PathBuf; 2] {
        [
            join(&self.0, &["input-trace"]),
            join(&self.0, &["resize-trace"]),
        ]
    }
}

/// One user's Pixel folder.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct UserRoot(PathBuf);

impl UserRoot {
    /// The user root below a user's local application data folder.
    pub fn in_local_app_data(local_app_data: &Path) -> UserRoot {
        UserRoot(join(local_app_data, &[PIXEL_FOLDER]))
    }

    /// The user root that is the folder `dir` itself, as the folder of a user's disk is.
    pub fn from_dir(dir: &Path) -> UserRoot {
        UserRoot(dir.to_path_buf())
    }

    /// The user root of a profile folder (`C:\Users\<name>`), for an account whose local
    /// application data was not moved.
    pub fn in_profile(profile: &Path) -> UserRoot {
        UserRoot::in_local_app_data(&default_local_app_data(profile))
    }

    /// The user root of the user this process runs as: `%LOCALAPPDATA%\Pixel`, or
    /// `%USERPROFILE%\AppData\Local\Pixel` when that is not set. `None` with neither.
    pub fn current() -> Option<UserRoot> {
        if let Some(local) = std::env::var_os("LOCALAPPDATA") {
            return Some(UserRoot::in_local_app_data(Path::new(&local)));
        }
        std::env::var_os("USERPROFILE").map(|profile| UserRoot::in_profile(Path::new(&profile)))
    }

    pub fn dir(&self) -> &Path {
        &self.0
    }
    pub fn android_disk(&self) -> PathBuf {
        join(&self.0, &["android.vhdx"])
    }
    /// Where releases before the machine's `users\<SID>` folder kept the pstore disk; the
    /// service moves it from here, and uninstalling removes one that is left.
    pub fn old_pstore_disk(&self) -> PathBuf {
        pstore_disk_beside(&self.android_disk())
    }
    /// Where releases before the machine's `users\<SID>` folder kept the add-on disk, with
    /// `.next` after it for the pending one; the service moves them from here once.
    pub fn old_addon_disk(&self) -> PathBuf {
        addon_disk_beside(&self.android_disk())
    }
    /// The image version the Android disk holds, kept beside it and with it.
    pub fn android_disk_version(&self) -> PathBuf {
        join(&self.0, &["android.image-version"])
    }
    pub fn apps(&self) -> PathBuf {
        join(&self.0, &["apps"])
    }
    pub fn notifications(&self) -> PathBuf {
        join(&self.0, &["notifications"])
    }
    pub fn logs(&self) -> PathBuf {
        join(&self.0, &["logs"])
    }
    pub fn window_manager_log(&self) -> PathBuf {
        join(&self.0, &["logs", "pixel-wm.log"])
    }
    pub fn app_window_log(&self) -> PathBuf {
        join(&self.0, &["logs", "pixel-app-window.log"])
    }
    /// The graphics renderer's latest list of its color buffers.
    pub fn renderer_color_buffers(&self) -> PathBuf {
        join(&self.0, &["logs", "renderer-color-buffers.txt"])
    }
    pub fn compositor_settings(&self) -> PathBuf {
        join(&self.0, &["compositor.json"])
    }
    pub fn monitors(&self) -> PathBuf {
        join(&self.0, &["monitors.txt"])
    }
    pub fn monitor_refresh(&self) -> PathBuf {
        join(&self.0, &["monitor-refresh.txt"])
    }
    pub fn monitor_density(&self) -> PathBuf {
        join(&self.0, &["monitor-density.txt"])
    }
    pub fn start_menu_note(&self) -> PathBuf {
        join(&self.0, &["start-menu.json"])
    }
    /// The note of the desktop shortcuts the window manager and `pixel` made for the apps.
    pub fn desktop_shortcuts_note(&self) -> PathBuf {
        join(&self.0, &["desktop-shortcuts.json"])
    }
    /// The note of the jump lists the window manager committed for the apps.
    pub fn jump_lists_note(&self) -> PathBuf {
        join(&self.0, &["jump-lists.json"])
    }
    pub fn tmp(&self) -> PathBuf {
        join(&self.0, &["tmp"])
    }
    /// Where the window manager keeps the document it is printing, for as long as it prints.
    pub fn print_spool(&self) -> PathBuf {
        join(&self.0, &["tmp", "print"])
    }
    /// Where the window manager copies the files apps in Android share with the PC, for the
    /// app the user shares them with to read.
    pub fn share_spool(&self) -> PathBuf {
        join(&self.0, &["tmp", "share"])
    }
    /// The empty files that turned traces on before they were settings.
    pub fn old_trace_markers(&self) -> [PathBuf; 2] {
        [
            join(&self.0, &["input-trace"]),
            join(&self.0, &["resize-trace"]),
        ]
    }

    /// Where the user's backup key and KeyMint root key are kept, each sealed in a file.
    pub fn keys(&self) -> PathBuf {
        join(&self.0, &["keys"])
    }

    /// Whether uninstalling keeps the entry named `name` in this root: the Android disk and the
    /// image version recorded with it, which is the user's data, and the sealed keys, without
    /// which Android's keys on that disk and the backup folder could not be read again.
    pub fn kept_on_uninstall(name: &str) -> bool {
        let name = name.to_ascii_lowercase();
        name == "android.vhdx" || name == "android.image-version" || name == "keys"
    }
}

/// The pstore disk of the VM whose Android disk is `android_disk`: `pstore.vhd` in the same
/// folder. A VM whose disk is in a folder only the service writes (a configured `data_dir`)
/// keeps its pstore disk beside it; one whose disk is in the user's profile keeps it in the
/// machine's `users\<SID>` folder ([`MachineRoot::user_pstore_disk`]).
pub fn pstore_disk_beside(android_disk: &Path) -> PathBuf {
    // By the text, so a Windows path splits the same on every platform the tests run on.
    let text = android_disk.to_string_lossy();
    match text.rfind(['\\', '/']) {
        Some(end) => join(Path::new(&text[..end]), &["pstore.vhd"]),
        None => PathBuf::from("pstore.vhd"),
    }
}

/// The zram backing disk of the VM whose Android disk is `android_disk`: `zram-backing.vhd`
/// in the same folder, as [`pstore_disk_beside`] places the pstore disk. The service deletes
/// and writes it at every start, so it is kept only where the service alone writes.
pub fn zram_disk_beside(android_disk: &Path) -> PathBuf {
    let text = android_disk.to_string_lossy();
    match text.rfind(['\\', '/']) {
        Some(end) => join(Path::new(&text[..end]), &["zram-backing.vhd"]),
        None => PathBuf::from("zram-backing.vhd"),
    }
}

/// The add-on disk of the VM whose Android disk is `android_disk`: `addons.vhd` in the same
/// folder, as [`pstore_disk_beside`] places the pstore disk.
pub fn addon_disk_beside(android_disk: &Path) -> PathBuf {
    let text = android_disk.to_string_lossy();
    match text.rfind(['\\', '/']) {
        Some(end) => join(Path::new(&text[..end]), &["addons.vhd"]),
        None => PathBuf::from("addons.vhd"),
    }
}

/// The one place outside the Pixel folders where files are made at run time: the user's Start
/// menu `Programs` folder, for each app's shortcut. `%APPDATA%\Microsoft\Windows\Start
/// Menu\Programs` for this process's user.
pub fn start_menu_programs() -> Option<PathBuf> {
    std::env::var_os("APPDATA").map(|dir| {
        join(
            Path::new(&dir),
            &["Microsoft", "Windows", "Start Menu", "Programs"],
        )
    })
}

/// The folders where Windows keeps the copies of shortcuts it makes when the user pins an app
/// to the taskbar: `%APPDATA%\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar`,
/// and `ImplicitAppShortcuts` beside it. Nothing is made there; a copy of an app's shortcut is
/// only pointed at the app's program when it runs one of the app's older names.
pub fn taskbar_pins() -> Vec<PathBuf> {
    let Some(dir) = std::env::var_os("APPDATA") else {
        return Vec::new();
    };
    let pinned = join(
        Path::new(&dir),
        &[
            "Microsoft",
            "Internet Explorer",
            "Quick Launch",
            "User Pinned",
        ],
    );
    vec![
        join(&pinned, &["TaskBar"]),
        join(&pinned, &["ImplicitAppShortcuts"]),
    ]
}

/// The key in a user's registry where Windows' list of installed apps (Settings > Apps >
/// Installed apps) finds the apps installed for that user. The window manager puts one key
/// under it for each Android app; nothing else of Pixel goes there.
pub const INSTALLED_APPS_KEY: &str = "Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall";

/// The registry hive of the profile at `profile` (`<profile>\NTUSER.DAT`), which the
/// uninstaller loads to remove Pixel's keys of a user who is not signed in.
pub fn user_hive_in_profile(profile: &Path) -> PathBuf {
    join(profile, &["NTUSER.DAT"])
}

/// The local application data folder of the profile at `profile`, where Windows puts it unless
/// the user moved it: `<profile>\AppData\Local`.
pub fn default_local_app_data(profile: &Path) -> PathBuf {
    join(profile, &["AppData", "Local"])
}

/// The Start menu `Programs` folder of the profile at `profile`, as the uninstaller finds it.
pub fn start_menu_programs_in_profile(profile: &Path) -> PathBuf {
    join(
        profile,
        &[
            "AppData",
            "Roaming",
            "Microsoft",
            "Windows",
            "Start Menu",
            "Programs",
        ],
    )
}

pub use pixel_host_core::host_paths::unique_name;

/// Removes everything in the `tmp` folder `dir` that earlier runs left: all but this process's
/// own files ([`unique_name`] puts its ID in their names). Returns what could not be removed,
/// with why, to log.
pub fn clear_tmp(dir: &Path) -> Vec<String> {
    let own = format!("-{}-", std::process::id());
    let mut problems = Vec::new();
    let entries = match std::fs::read_dir(dir) {
        Ok(entries) => entries,
        Err(error) if error.kind() == std::io::ErrorKind::NotFound => return problems,
        Err(error) => return vec![format!("reading {}: {error}", dir.display())],
    };
    for entry in entries.filter_map(Result::ok) {
        if entry.file_name().to_string_lossy().contains(&own) {
            continue;
        }
        let path = entry.path();
        let removed = if path.is_dir() {
            std::fs::remove_dir_all(&path)
        } else {
            std::fs::remove_file(&path)
        };
        if let Err(error) = removed {
            problems.push(format!("removing {}: {error}", path.display()));
        }
    }
    problems
}

/// What moving one file from an old location did.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Moved {
    /// There was nothing at the old location.
    Nothing,
    /// The file is at its new location now.
    Moved,
    /// The file stays at the old location, for the reason given.
    Left(String),
}

/// Moves the file at `old` to `new`, where it belongs now. It never replaces anything: when
/// `new` exists the old file stays, and so it does when the move fails (a different volume, a
/// file in use). Nothing is copied and then removed, so a failure cannot lose either file.
pub fn migrate(old: &Path, new: &Path) -> Moved {
    if !old.exists() {
        return Moved::Nothing;
    }
    if new.exists() {
        return Moved::Left(format!(
            "{} stays where it is: {} already exists",
            old.display(),
            new.display()
        ));
    }
    if let Some(parent) = new.parent() {
        if let Err(error) = std::fs::create_dir_all(parent) {
            return Moved::Left(format!(
                "{} stays where it is: creating {}: {error}",
                old.display(),
                parent.display()
            ));
        }
    }
    match std::fs::rename(old, new) {
        Ok(()) => Moved::Moved,
        Err(error) => Moved::Left(format!(
            "{} stays where it is: moving it to {}: {error}",
            old.display(),
            new.display()
        )),
    }
}

/// Moves a user's Android disk from where the first releases kept it
/// (`<machine root>\users\<SID>\data.vhdx`) into their own root as `android.vhdx`, with the
/// image version recorded beside it. A disk already in the user's root is never replaced: the
/// old one then stays where it is, and so it does when the move fails. Returns what to log.
pub fn migrate_user_disk(machine: &MachineRoot, user: &UserRoot, sid: &str) -> Vec<String> {
    let old = machine.old_user_disk(sid);
    let mut notes = Vec::new();
    match migrate(&old, &user.android_disk()) {
        Moved::Nothing => return notes,
        Moved::Left(why) => {
            notes.push(why);
            return notes;
        }
        Moved::Moved => notes.push(format!(
            "moved {sid}'s Android disk from {} to {}",
            old.display(),
            user.android_disk().display()
        )),
    }
    if let Moved::Left(why) = migrate(
        &old.with_extension("image-version"),
        &user.android_disk_version(),
    ) {
        notes.push(why);
    }
    // The user's old folder, when nothing else is left in it.
    if let Some(folder) = old.parent() {
        let _ = std::fs::remove_dir(folder);
    }
    notes
}

/// What a legacy migration did: notes to log, and problems that mean some old data was not
/// brought over (it stays where it was; nothing is deleted or overwritten).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct MigrationReport {
    pub notes: Vec<String>,
    pub problems: Vec<String>,
}

impl MigrationReport {
    pub fn absorb(&mut self, other: MigrationReport) {
        self.notes.extend(other.notes);
        self.problems.extend(other.problems);
    }
}

/// The SHA-256 of the file at `path`, read in chunks so a multi-gigabyte disk is hashed
/// without being held in memory.
fn file_sha256(path: &Path) -> std::io::Result<[u8; 32]> {
    use sha2::{Digest, Sha256};
    use std::io::Read;
    let mut file = std::fs::File::open(path)?;
    let mut hasher = Sha256::new();
    let mut buffer = [0u8; 1024 * 1024];
    loop {
        let read = file.read(&mut buffer)?;
        if read == 0 {
            break;
        }
        hasher.update(&buffer[..read]);
    }
    Ok(hasher.finalize().into())
}

/// Copies `old` to `new` and verifies the copy (size and SHA-256) before it takes the new
/// name, so a failed or interrupted copy never leaves a partial file where the real one
/// belongs. An existing `new` is never replaced, and `old` is never removed.
pub fn copy_verified(old: &Path, new: &Path, report: &mut MigrationReport) {
    if !old.is_file() {
        return;
    }
    if new.exists() {
        report.notes.push(format!(
            "{} stays where it is: {} already exists",
            old.display(),
            new.display()
        ));
        return;
    }
    if let Some(parent) = new.parent() {
        if let Err(error) = std::fs::create_dir_all(parent) {
            report.problems.push(format!(
                "{} was not migrated: creating {}: {error}",
                old.display(),
                parent.display()
            ));
            return;
        }
    }
    // The partial copy sits beside its destination under a name no other process uses;
    // only a verified copy is renamed into place.
    let partial = {
        let mut name = new.file_name().unwrap_or_default().to_os_string();
        name.push(format!(".migrating-{}", std::process::id()));
        new.with_file_name(name)
    };
    let copied = std::fs::copy(old, &partial).and_then(|size| {
        let old_size = std::fs::metadata(old)?.len();
        if size != old_size {
            return Err(std::io::Error::new(
                std::io::ErrorKind::InvalidData,
                format!("copied {size} of {old_size} bytes"),
            ));
        }
        if file_sha256(old)? != file_sha256(&partial)? {
            return Err(std::io::Error::new(
                std::io::ErrorKind::InvalidData,
                "the copy does not hash to the same value as the original",
            ));
        }
        // The destination may have appeared while the copy ran; never replace it.
        if new.exists() {
            return Err(std::io::Error::new(
                std::io::ErrorKind::AlreadyExists,
                format!("{} already exists", new.display()),
            ));
        }
        std::fs::rename(&partial, new)
    });
    match copied {
        Ok(()) => report.notes.push(format!(
            "migrated {} to {} (verified by size and SHA-256)",
            old.display(),
            new.display()
        )),
        Err(error) => {
            let _ = std::fs::remove_file(&partial);
            report.problems.push(format!(
                "{} was not migrated to {}: {error}; the old file is kept",
                old.display(),
                new.display()
            ));
        }
    }
}

/// Copies every file below `old_dir` to the same place below `new_dir`, each verified as
/// [`copy_verified`] does. Existing files in `new_dir` are kept as they are.
pub fn copy_tree_verified(old_dir: &Path, new_dir: &Path, report: &mut MigrationReport) {
    let entries = match std::fs::read_dir(old_dir) {
        Ok(entries) => entries,
        Err(error) if error.kind() == std::io::ErrorKind::NotFound => return,
        Err(error) => {
            report.problems.push(format!(
                "{} was not migrated: reading it: {error}",
                old_dir.display()
            ));
            return;
        }
    };
    for entry in entries.filter_map(Result::ok) {
        let path = entry.path();
        let target = new_dir.join(entry.file_name());
        if path.is_dir() {
            copy_tree_verified(&path, &target, report);
        } else {
            copy_verified(&path, &target, report);
        }
    }
}

/// The old DSA user root beside a Pixel user root: `%LOCALAPPDATA%\DSA` next to
/// `%LOCALAPPDATA%\Pixel`.
pub fn legacy_user_root(user: &UserRoot) -> Option<UserRoot> {
    user.dir()
        .parent()
        .map(|parent| UserRoot(join(parent, &[LEGACY_DSA_FOLDER])))
}

/// The names in a user root the migration does not copy: what the window manager makes
/// again on its next start (`apps`, `notifications`), what is only a record (`logs`), what
/// is thrown away (`tmp`), and the notes naming the old version's shortcuts, which the
/// migration removes instead of carrying over.
const USER_NOT_MIGRATED: [&str; 7] = [
    "apps",
    "notifications",
    "logs",
    "tmp",
    "start-menu.json",
    "desktop-shortcuts.json",
    "jump-lists.json",
];

/// Brings one user's old DSA data into their Pixel root: the Android disk (`android.vhdx`,
/// verified by SHA-256), the image version recorded with it, the sealed `keys`, and every
/// other file the old root holds except [`USER_NOT_MIGRATED`]. Existing Pixel files are
/// never overwritten (a Pixel disk already there stays, and the old one is left where it
/// is), and the old folder is left in place, so a failure loses nothing; the caller must
/// not create a fresh disk over a failed migration. Nothing runs when there is no old
/// root beside the Pixel root.
pub fn migrate_legacy_user_data(user: &UserRoot) -> MigrationReport {
    let mut report = MigrationReport::default();
    let Some(legacy) = legacy_user_root(user) else {
        return report;
    };
    if !legacy.dir().is_dir() {
        return report;
    }
    if legacy.android_disk().is_file() && !user.android_disk().exists() {
        copy_verified(&legacy.android_disk(), &user.android_disk(), &mut report);
        if !report.problems.is_empty() {
            return report;
        }
    }
    copy_verified(
        &legacy.android_disk_version(),
        &user.android_disk_version(),
        &mut report,
    );
    copy_tree_verified(&legacy.keys(), &user.keys(), &mut report);
    let entries = match std::fs::read_dir(legacy.dir()) {
        Ok(entries) => entries,
        Err(error) => {
            report.problems.push(format!(
                "{} was not migrated: reading it: {error}",
                legacy.dir().display()
            ));
            return report;
        }
    };
    for entry in entries.filter_map(Result::ok) {
        let name = entry.file_name().to_string_lossy().into_owned();
        if USER_NOT_MIGRATED.contains(&name.as_str())
            || name == "android.vhdx"
            || name == "android.image-version"
            || name == "keys"
        {
            continue;
        }
        let path = entry.path();
        let target = user.dir().join(entry.file_name());
        if path.is_dir() {
            copy_tree_verified(&path, &target, &mut report);
        } else {
            copy_verified(&path, &target, &mut report);
        }
    }
    report
}

/// Brings the old DSA machine data into the Pixel machine root: the service configuration
/// (`dsa-hostd.json` becomes `pixel-hostd.json`), the `settings`, the Android `images`,
/// each user's service disks under `users`, and the kept Google apps packages under
/// `gapps`, every file verified by size and SHA-256. What is not copied: `logs` and `tmp`
/// (records and throwaways), `updates` (setup files of the old version), and
/// `direct-mapped` (copies the service makes again from the images). Existing Pixel files
/// are never replaced and the old folder is left in place.
pub fn migrate_legacy_machine_data(legacy: &MachineRoot, machine: &MachineRoot) -> MigrationReport {
    let mut report = MigrationReport::default();
    if legacy.dir() == machine.dir() {
        return report;
    }
    copy_verified(
        &join(legacy.dir(), &[LEGACY_CONFIG_FILE_NAME]),
        &machine.config_file(),
        &mut report,
    );
    copy_tree_verified(&legacy.settings(), &machine.settings(), &mut report);
    copy_tree_verified(&legacy.images(), &machine.images(), &mut report);
    copy_tree_verified(
        &join(legacy.dir(), &["users"]),
        &join(machine.dir(), &["users"]),
        &mut report,
    );
    copy_tree_verified(&legacy.gapps(), &machine.gapps(), &mut report);
    report
}

/// The trace switches the empty files of earlier releases (`input-trace`, `resize-trace` in
/// either root) turn on, and the files that are there. The settings take them over; the files
/// go once the settings are saved.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct OldTraceMarkers {
    pub input_trace: bool,
    pub resize_trace: bool,
    pub found: Vec<PathBuf>,
}

/// Looks for the trace switch files among `markers`.
pub fn old_trace_markers(markers: &[PathBuf]) -> OldTraceMarkers {
    let mut old = OldTraceMarkers::default();
    for marker in markers.iter().filter(|marker| marker.is_file()) {
        let name = marker
            .to_string_lossy()
            .rsplit(['\\', '/'])
            .next()
            .unwrap_or_default()
            .to_ascii_lowercase();
        match name.as_str() {
            "input-trace" => old.input_trace = true,
            "resize-trace" => old.resize_trace = true,
            _ => continue,
        }
        old.found.push(marker.clone());
    }
    old
}

/// Where Windows put each boot's initrd before it was kept in the machine's `tmp` folder: the
/// temporary folder of the account the service runs as.
pub fn old_boot_initrd(vm_name: &str) -> PathBuf {
    std::env::temp_dir().join(format!("{vm_name}.initrd"))
}

/// Finds the user root of a user from their SID.
pub type FindUserRoot = Box<dyn Fn(&str) -> Result<UserRoot, String> + Send + Sync>;

/// The Windows [`HostPaths`]: the machine root and each user's root as above.
pub struct WindowsHostPaths {
    machine: MachineRoot,
    find_user: FindUserRoot,
}

impl WindowsHostPaths {
    /// The paths below `machine`, finding each user's root with `find_user`.
    pub fn new(machine: MachineRoot, find_user: FindUserRoot) -> WindowsHostPaths {
        WindowsHostPaths { machine, find_user }
    }

    /// The paths below `machine`, finding each user's root from their profile in the
    /// registry.
    pub fn with_profiles(machine: MachineRoot) -> WindowsHostPaths {
        WindowsHostPaths::new(
            machine,
            Box::new(|sid| {
                crate::host_config::local_app_data(sid)
                    .map(|local| UserRoot::in_local_app_data(&local))
            }),
        )
    }

    pub fn machine(&self) -> &MachineRoot {
        &self.machine
    }

    /// The root of the user with SID `sid`.
    pub fn user_root(&self, sid: &str) -> Result<UserRoot, String> {
        (self.find_user)(sid)
    }
}

impl HostPaths for WindowsHostPaths {
    fn machine_data(&self) -> PathBuf {
        self.machine.dir().to_path_buf()
    }
    fn images(&self) -> PathBuf {
        self.machine.images()
    }
    fn updates(&self) -> PathBuf {
        self.machine.updates()
    }
    fn settings(&self) -> PathBuf {
        self.machine.settings()
    }
    fn machine_logs(&self) -> PathBuf {
        self.machine.logs()
    }
    fn machine_tmp(&self) -> PathBuf {
        self.machine.tmp()
    }
    fn user_data(&self, user: &str) -> Result<PathBuf, String> {
        Ok(self.user_root(user)?.dir().to_path_buf())
    }
    fn apps(&self, user: &str) -> Result<PathBuf, String> {
        Ok(self.user_root(user)?.apps())
    }
    fn user_logs(&self, user: &str) -> Result<PathBuf, String> {
        Ok(self.user_root(user)?.logs())
    }
    fn user_tmp(&self, user: &str) -> Result<PathBuf, String> {
        Ok(self.user_root(user)?.tmp())
    }
}
