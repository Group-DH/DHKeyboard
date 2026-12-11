/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DHKeyboard
{
    static class Installer
    {
        public const string MutexName = "Group DH DHKeyboard";
        public const string QuitName = "GroupDH.DHKeyboard.Quit";
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DHKeyboard";

        public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "dhkeyboard");
        public static readonly string Exe = Path.Combine(Dir, "DHKeyboard.exe");
        static readonly string StartMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "DHKeyboard.lnk");

        public static bool IsSetupFile
        {
            get { return Path.GetFileNameWithoutExtension(Application.ExecutablePath).IndexOf("setup", StringComparison.OrdinalIgnoreCase) >= 0; }
        }

        public static string Version
        {
            get
            {
                var v = Assembly.GetExecutingAssembly().GetName().Version;
                return v.Major + "." + v.Minor + "." + Math.Max(0, v.Build);
            }
        }

        public static void StopRunning()
        {
            try
            {
                EventWaitHandle quit;
                if (EventWaitHandle.TryOpenExisting(QuitName, out quit)) using (quit) quit.Set();
            }
            catch { }
            if (WaitForExit(6000)) return;
            int me = Process.GetCurrentProcess().Id;
            foreach (var p in Process.GetProcesses())
            {
                try
                {
                    if (p.Id != me && p.ProcessName.StartsWith("DHKeyboard", StringComparison.OrdinalIgnoreCase)) { p.Kill(); p.WaitForExit(3000); }
                }
                catch { }
                finally { p.Dispose(); }
            }
        }

        static bool WaitForExit(int ms)
        {
            Mutex mutex;
            if (!Mutex.TryOpenExisting(MutexName, out mutex)) return true;
            using (mutex)
            {
                bool owned;
                try { owned = mutex.WaitOne(ms); }
                catch (AbandonedMutexException) { owned = true; }
                if (owned) mutex.ReleaseMutex();
                return owned;
            }
        }

        public static void Install()
        {
            StopRunning();
            Directory.CreateDirectory(Dir);
            string self = Application.ExecutablePath;
            if (!string.Equals(Path.GetFullPath(self), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase))
            {
                for (int i = 0; ; i++)
                {
                    try { File.Copy(self, Exe, true); break; }
                    catch (IOException) { if (i >= 20) throw; Thread.Sleep(300); }
                }
            }
            using (var key = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                key.SetValue("DisplayName", "DHKeyboard");
                key.SetValue("DisplayVersion", Version);
                key.SetValue("Publisher", "Group DH");
                key.SetValue("DisplayIcon", Exe + ",0");
                key.SetValue("InstallLocation", Dir);
                key.SetValue("URLInfoAbout", "https://group-dh.com");
                key.SetValue("UninstallString", "\"" + Exe + "\" --uninstall");
                key.SetValue("QuietUninstallString", "\"" + Exe + "\" --uninstall --quiet");
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                key.SetValue("EstimatedSize", (int)Math.Max(1, new FileInfo(Exe).Length / 1024), RegistryValueKind.DWord);
            }
            Shortcut(StartMenu);
        }

        public static void Uninstall(bool quiet)
        {
            if (!quiet && MessageBox.Show(Settings.T("Do you want to remove DHKeyboard?", "Wil je DHKeyboard verwijderen?", "Voulez-vous supprimer DHKeyboard ?", "Möchtest du DHKeyboard entfernen?"), "DHKeyboard", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            StopRunning();
            TryDelete(StartMenu);
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }
            try { Registry.CurrentUser.DeleteSubKeyTree(Settings.Key, false); } catch { }
            Process.Start(new ProcessStartInfo("cmd.exe", "/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + Dir + "\"")
            {
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                UseShellExecute = false
            });
            if (!quiet) MessageBox.Show(Settings.T("DHKeyboard has been removed.", "DHKeyboard is verwijderd.", "DHKeyboard a été supprimé.", "DHKeyboard wurde entfernt."), "DHKeyboard", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        static void Shortcut(string path)
        {
            try
            {
                var type = Type.GetTypeFromProgID("WScript.Shell");
                object shell = Activator.CreateInstance(type);
                object link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { path });
                var lt = link.GetType();
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { Exe });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { Dir });
                lt.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { Exe + ",0" });
                lt.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { "Glass touchscreen keyboard by Group DH" });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            }
            catch { }
        }

        static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }
}