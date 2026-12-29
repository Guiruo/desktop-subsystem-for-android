namespace Pixel.Setup
{
    using System;
    using System.IO;
    using Microsoft.Win32;

    /// <summary>
    /// Whether an old DSA installation is on this computer, so setup can offer to migrate
    /// its data into Pixel's folders. The old product's names appear here and in pixel.wxs
    /// only, to find its data; nothing of Pixel's uses them. Detection only reads: the
    /// move itself is the package's MigrateFromDsa action, run as the system, which copies
    /// and verifies before anything of the old installation is touched.
    /// </summary>
    internal static class MigrationCheck
    {
        /// <summary>The bundle variable and the package property.</summary>
        internal const string Variable = "PIXEL_MIGRATE_FROM_DSA";

        internal sealed class Finding
        {
            internal bool Found;
            internal string OldInstallFolder;
            internal string OldDataFolder;
            internal bool OldService;
            internal bool UserDisk;

            public override string ToString() =>
                "found " + (this.Found ? "yes" : "no") +
                ", old program folder " + (this.OldInstallFolder ?? "not recorded") +
                ", old data folder " + (this.OldDataFolder ?? "not recorded") +
                ", old service " + (this.OldService ? "yes" : "no") +
                ", this user's Android disk " + (this.UserDisk ? "yes" : "no");
        }

        internal static Finding Read(Action<string> log)
        {
            var finding = new Finding();
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\thisisthepy\DSA"))
                {
                    finding.OldInstallFolder = key?.GetValue("InstallFolder") as string;
                    finding.OldDataFolder = key?.GetValue("DataFolder") as string;
                }
            }
            catch (Exception e)
            {
                log("old installation: registry not read: " + e.Message);
            }

            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\DsaHost"))
                {
                    finding.OldService = key != null;
                }
            }
            catch (Exception e)
            {
                log("old installation: service not read: " + e.Message);
            }

            try
            {
                var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                finding.UserDisk = File.Exists(Path.Combine(local, "DSA", "android.vhdx"));
                var common = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                finding.Found = finding.OldService
                    || !string.IsNullOrEmpty(finding.OldDataFolder)
                    || finding.UserDisk
                    || Directory.Exists(Path.Combine(common, "DSA"));
            }
            catch (Exception e)
            {
                log("old installation: folders not read: " + e.Message);
            }

            log("old installation before installing: " + finding);
            return finding;
        }
    }
}
