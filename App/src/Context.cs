/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DHKeyboard
{
    sealed class KeyboardContext : ApplicationContext
    {
        readonly Control invoker = new Control();
        readonly List<PickerForm> pickers = new List<PickerForm>();
        KeyboardForm keyboard;

        public KeyboardContext()
        {
            invoker.CreateControl();
            GC.KeepAlive(invoker.Handle);
            SystemEvents.DisplaySettingsChanged += OnDisplays;
            Application.ApplicationExit += (s, e) => { if (keyboard != null) keyboard.ReleaseAll(); };
            ListenForQuit();
            Place();
        }

        void ListenForQuit()
        {
            EventWaitHandle quit;
            try { quit = new EventWaitHandle(false, EventResetMode.AutoReset, Installer.QuitName); }
            catch { return; }
            new Thread(() =>
            {
                quit.WaitOne();
                try { invoker.BeginInvoke(new Action(Quit)); } catch { }
            }) { IsBackground = true }.Start();
        }

        void OnDisplays(object sender, EventArgs e)
        {
            try { invoker.BeginInvoke(new Action(Place)); } catch { }
        }

        void Place()
        {
            if (pickers.Count > 0) return;
            var screen = TouchScreens.Find();
            if (screen != null)
            {
                Show(screen);
                return;
            }
            if (keyboard == null) Pick();
            else keyboard.Hide();
        }

        void Show(Screen screen)
        {
            if (keyboard == null || keyboard.IsDisposed) keyboard = new KeyboardForm(this);
            keyboard.LockTo(screen);
            if (!keyboard.Visible) keyboard.Show();
        }

        public void Pick()
        {
            if (pickers.Count > 0) return;
            if (keyboard != null) keyboard.Hide();
            foreach (var s in Screen.AllScreens)
            {
                var picker = new PickerForm(this, s);
                pickers.Add(picker);
                picker.Show();
            }
        }

        public void Picked(Screen screen)
        {
            invoker.BeginInvoke(new Action(() =>
            {
                string inside = TouchScreens.InternalDevice();
                Settings.Screen = string.Equals(screen.DeviceName, inside, StringComparison.OrdinalIgnoreCase) ? "" : screen.DeviceName;
                Settings.Save();
                ClosePickers();
                Show(screen);
            }));
        }

        public void Cancel()
        {
            invoker.BeginInvoke(new Action(() =>
            {
                ClosePickers();
                var screen = TouchScreens.Find();
                if (screen != null) Show(screen);
                else Quit();
            }));
        }

        void ClosePickers()
        {
            foreach (var picker in pickers.ToArray())
            {
                picker.Close();
                picker.Dispose();
            }
            pickers.Clear();
        }

        public void Quit()
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplays;
            if (keyboard != null)
            {
                keyboard.ReleaseAll();
                keyboard.Close();
            }
            ClosePickers();
            ExitThread();
        }
    }
}