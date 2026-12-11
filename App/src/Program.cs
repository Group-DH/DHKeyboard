/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Threading;
using System.Windows.Forms;

namespace DHKeyboard
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            try
            {
                if (!Native.SetProcessDpiAwarenessContext(new IntPtr(-4))) Native.SetProcessDPIAware();
            }
            catch
            {
                try { Native.SetProcessDPIAware(); } catch { }
            }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            using (var mutex = new Mutex(false, "Group DH DHKeyboard"))
            {
                bool owned;
                try { owned = mutex.WaitOne(0); }
                catch (AbandonedMutexException) { owned = true; }
                if (!owned) return;
                Settings.Load();
                Theme.Apply();
                if (!TouchScreens.HasTouch)
                {
                    MessageBox.Show(Settings.T(
                        "No touchscreen was found. DHKeyboard only works on a touchscreen.",
                        "Er is geen touchscreen gevonden. DHKeyboard werkt alleen op een touchscreen.",
                        "Aucun écran tactile n'a été trouvé. DHKeyboard ne fonctionne que sur un écran tactile.",
                        "Es wurde kein Touchscreen gefunden. DHKeyboard funktioniert nur auf einem Touchscreen."),
                        "DHKeyboard", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                Application.Run(new KeyboardContext());
                mutex.ReleaseMutex();
            }
        }
    }
}