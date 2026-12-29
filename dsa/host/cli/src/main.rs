//! pixel: asks the Pixel service about the Android of the user who runs it. See the library
//! documentation for the commands.

use std::process::ExitCode;

fn main() -> ExitCode {
    let args: Vec<String> = std::env::args().skip(1).collect();
    let invocation = match pixel_cli::parse(&args) {
        Ok(invocation) => invocation,
        Err(error) => {
            eprintln!("{error}");
            return ExitCode::from(2);
        }
    };
    // The settings app reads how the change went from the exit code, since an elevated run
    // has no output it can read.
    if invocation.command == pixel_cli::Command::VirtualizationFix {
        let (said, code) = pixel_cli::virtualization_fix(&invocation);
        if code == 0 {
            println!("{said}");
        } else {
            eprintln!("pixel: {said}");
        }
        return ExitCode::from(code);
    }
    let result = pixel_cli::connector(invocation.endpoint.as_deref())
        .and_then(|mut connector| pixel_cli::run(&invocation, &mut *connector));
    match result {
        Ok(line) => {
            // `pixel logcat` has printed its records as they came, and has nothing to add.
            if !line.is_empty() {
                println!("{line}");
            }
            ExitCode::SUCCESS
        }
        Err(error) => {
            eprintln!("pixel: {error}");
            ExitCode::FAILURE
        }
    }
}
