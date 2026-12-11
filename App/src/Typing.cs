/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace DHKeyboard
{
    sealed class Output
    {
        public ushort Code;
        public bool Extended, IsVk, Repeat;
        public Action Run;

        public static Output Scan(ushort code, bool extended, bool repeat)
        {
            return new Output { Code = code, Extended = extended, Repeat = repeat };
        }

        public static Output Vk(ushort code, bool repeat)
        {
            return new Output { Code = code, IsVk = true, Repeat = repeat };
        }

        public static Output Do(Action run)
        {
            return new Output { Run = run };
        }
    }

    sealed partial class KeyboardForm
    {
        sealed class Contact
        {
            public Key Key;
            public bool Pad;
        }

        sealed class Hold
        {
            public int Count;
            public Output Out;
            public bool Modifier;
        }

        sealed class ModState
        {
            public bool Down, Used, Latched, Locked, ReleaseOnUp, LatchOnUp;
            public DateTime LatchedAt;
        }

        readonly Dictionary<uint, Contact> contacts = new Dictionary<uint, Contact>();
        readonly Dictionary<Key, Hold> holds = new Dictionary<Key, Hold>();
        readonly Dictionary<Key, ModState> mods = new Dictionary<Key, ModState>();
        readonly Timer repeat = new Timer();
        Key repeatKey;
        Output repeatOut;

        void PointerDown(uint id, Point pt, bool palm)
        {
            if (contacts.ContainsKey(id)) PointerUp(id);
            var contact = new Contact();
            contacts[id] = contact;
            if (palm) return;
            if (panelOpen)
            {
                PanelTap(pt);
                return;
            }
            if (gear.Contains(pt))
            {
                OpenPanel();
                return;
            }
            if (!pad.IsEmpty && pad.Contains(pt))
            {
                if (id == MouseId) return;
                contact.Pad = true;
                PadDown(id, pt);
                return;
            }
            var key = HitKey(pt);
            if (key == null) return;
            contact.Key = key;
            PressKey(key);
        }

        void PointerMove(uint id, Point pt)
        {
            Contact contact;
            if (contacts.TryGetValue(id, out contact) && contact.Pad) PadMove(id, pt);
        }

        void PointerUp(uint id)
        {
            Contact contact;
            if (!contacts.TryGetValue(id, out contact)) return;
            contacts.Remove(id);
            if (contact.Pad) PadUp(id);
            else if (contact.Key != null) ReleaseKey(contact.Key);
        }

        Key HitKey(PointF p)
        {
            Key best = null;
            float bestDistance = 0.2f * unit;
            foreach (var k in keys)
            {
                var c = Cell(k);
                if (c.Contains(p)) return k;
                float dx = Math.Max(0, Math.Max(c.Left - p.X, p.X - c.Right));
                float dy = Math.Max(0, Math.Max(c.Top - p.Y, p.Y - c.Bottom));
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = k;
                }
            }
            return best;
        }

        ModState Mod(Key k)
        {
            ModState state;
            if (!mods.TryGetValue(k, out state)) mods[k] = state = new ModState();
            return state;
        }

        bool FnActive
        {
            get { return mods.Any(pair => pair.Key.Kind == KeyKind.Fn && (pair.Value.Down || pair.Value.Latched || pair.Value.Locked)); }
        }

        int StateOf(Key k)
        {
            if (holds.ContainsKey(k)) return 1;
            ModState state;
            if (mods.TryGetValue(k, out state))
            {
                if (state.Locked) return 3;
                if (state.Latched) return 2;
            }
            return 0;
        }

        void PressKey(Key k)
        {
            Hold hold;
            if (holds.TryGetValue(k, out hold))
            {
                hold.Count++;
                return;
            }
            hold = new Hold { Count = 1 };
            holds[k] = hold;
            KeySound.Play();

            if ((k.Kind == KeyKind.Modifier || k.Kind == KeyKind.Fn) && !(k.Id == "rshift" && FnActive))
            {
                hold.Modifier = true;
                var state = Mod(k);
                state.Down = true;
                state.LatchOnUp = false;
                state.ReleaseOnUp = false;
                if (state.Locked)
                {
                    state.Locked = false;
                    state.ReleaseOnUp = true;
                }
                else if (state.Latched)
                {
                    state.Latched = false;
                    if ((DateTime.Now - state.LatchedAt).TotalMilliseconds < 450) state.Locked = true;
                    else state.ReleaseOnUp = true;
                }
                else
                {
                    ModSend(k, false);
                    state.Used = false;
                    state.LatchOnUp = true;
                }
                RedrawKey(k);
                return;
            }

            foreach (var state in mods.Values)
                if (state.Down || state.Latched || state.Locked) state.Used = true;
            hold.Out = OutputFor(k);
            Emit(hold.Out, false);
            if (hold.Out.Repeat) StartRepeat(k, hold.Out);
            RedrawKey(k);
        }

        void ReleaseKey(Key k)
        {
            Hold hold;
            if (!holds.TryGetValue(k, out hold)) return;
            if (--hold.Count > 0) return;
            holds.Remove(k);
            if (hold.Modifier)
            {
                var state = Mod(k);
                state.Down = false;
                if (state.ReleaseOnUp)
                {
                    state.ReleaseOnUp = false;
                    ModSend(k, true);
                }
                else if (state.LatchOnUp)
                {
                    state.LatchOnUp = false;
                    if (state.Used) ModSend(k, true);
                    else
                    {
                        state.Latched = true;
                        state.LatchedAt = DateTime.Now;
                    }
                }
                RedrawKey(k);
                return;
            }
            if (repeatKey == k) StopRepeat();
            Emit(hold.Out, true);
            RedrawKey(k);
            foreach (var pair in mods.ToArray())
            {
                if (!pair.Value.Latched || pair.Value.Down) continue;
                pair.Value.Latched = false;
                ModSend(pair.Key, true);
                RedrawKey(pair.Key);
            }
        }

        void ModSend(Key k, bool up)
        {
            if (k.Kind == KeyKind.Fn) return;
            if (k.Id == "altgr")
            {
                if (up)
                {
                    Inject.Scan(0x38, true, true);
                    Inject.Scan(0x1D, false, true);
                }
                else
                {
                    Inject.Scan(0x1D, false, false);
                    Inject.Scan(0x38, true, false);
                }
                return;
            }
            Inject.Scan(k.Scan, k.Ext, up);
        }

        Output OutputFor(Key k)
        {
            if (k.Id == "rshift") return Output.Vk(0x13, false);
            if (k.Kind != KeyKind.Action) return Output.Scan(k.Scan, k.Ext, !k.NoRepeat);
            if (FnActive) return Output.Scan(k.FScan, false, true);
            switch (k.Act)
            {
                case Act.Help: return Output.Scan(0x3B, false, false);
                case Act.BrightDown: return Output.Do(() => Brightness.Step(-10));
                case Act.BrightUp: return Output.Do(() => Brightness.Step(10));
                case Act.Display:
                    return Output.Do(() =>
                    {
                        Inject.Scan(0x5B, true, false);
                        Inject.Scan(0x19, false, false);
                        Inject.Scan(0x19, false, true);
                        Inject.Scan(0x5B, true, true);
                    });
                case Act.Backlight:
                    return Output.Do(() =>
                    {
                        Settings.Backlight = (Settings.Backlight + 1) % 3;
                        Settings.Save();
                        Rebuild();
                    });
                case Act.Mute: return Output.Vk(0xAD, false);
                case Act.VolDown: return Output.Vk(0xAE, true);
                case Act.VolUp: return Output.Vk(0xAF, true);
                case Act.Prev: return Output.Vk(0xB1, false);
                case Act.Play: return Output.Vk(0xB3, false);
                case Act.Next: return Output.Vk(0xB0, false);
                case Act.Mic:
                    return Output.Do(() =>
                    {
                        Audio.ToggleMicrophone();
                        SetLed("f12", ref micOn, Audio.Muted(true));
                    });
                default: return Output.Do(() => { });
            }
        }

        static void Emit(Output output, bool up)
        {
            if (output.Run != null)
            {
                if (!up) output.Run();
                return;
            }
            if (output.IsVk) Inject.Vk(output.Code, up);
            else Inject.Scan(output.Code, output.Extended, up);
        }

        void StartRepeat(Key k, Output output)
        {
            repeatKey = k;
            repeatOut = output;
            repeat.Stop();
            repeat.Interval = 250 * (SystemInformation.KeyboardDelay + 1);
            repeat.Start();
        }

        void Repeat()
        {
            if (repeatKey == null || !holds.ContainsKey(repeatKey))
            {
                StopRepeat();
                return;
            }
            Emit(repeatOut, false);
            repeat.Interval = Math.Max(15, (int)(1000 / (2.5 + SystemInformation.KeyboardSpeed * 27.5 / 31)));
        }

        void StopRepeat()
        {
            repeat.Stop();
            repeatKey = null;
            repeatOut = null;
        }

        public void ReleaseAll()
        {
            StopRepeat();
            foreach (var pair in holds.ToArray())
                if (!pair.Value.Modifier && pair.Value.Out != null) Emit(pair.Value.Out, true);
            holds.Clear();
            foreach (var pair in mods.ToArray())
            {
                var state = pair.Value;
                if (state.Down || state.Latched || state.Locked) ModSend(pair.Key, true);
            }
            mods.Clear();
            contacts.Clear();
            ResetPad();
            panelOpen = false;
            if (IsHandleCreated) Invalidate();
        }
    }
}