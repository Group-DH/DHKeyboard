/**
    * @author Group DH Team
    * @see https://group-dh.com
    * @since 11/12/2026
**/

using System;
using System.IO;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace DHKeyboard
{
    static class Settings
    {
        public const string Key = @"Software\Group DH\DHKeyboard";

        public static string Theme = "light";
        public static string Language = "en";
        public static bool Sound = true;
        public static bool Touchpad = true;
        public static int Backlight = 1;
        public static string Screen = "";

        public static readonly string SharedFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Group DH");
        public const string SharedThemeFile = "theme.json";
        public const string SharedLanguageFile = "language.json";

        public static readonly string[] Languages = { "en", "nl", "fr", "de" };

        public static string T(string english, string dutch, string french, string german)
        {
            switch (Language)
            {
                case "nl": return dutch;
                case "fr": return french;
                case "de": return german;
                default: return english;
            }
        }

        public static void Load()
        {
            string language = null;
            using (var key = Registry.CurrentUser.OpenSubKey(Key))
            {
                if (key != null)
                {
                    language = key.GetValue("Language") as string;
                    string theme = key.GetValue("Theme") as string;
                    Theme = theme == "dark" || theme == "system" ? theme : "light";
                    Sound = ReadInt(key, "Sound", 1) != 0;
                    Touchpad = ReadInt(key, "Touchpad", 1) != 0;
                    Backlight = Math.Max(0, Math.Min(2, ReadInt(key, "Backlight", 1)));
                    Screen = key.GetValue("Screen") as string ?? "";
                }
            }
            Language = Array.IndexOf(Languages, language) >= 0 ? language : "en";
            string shared = ReadSharedTheme();
            if (shared != null) Theme = shared;
            string sharedLanguage = ReadSharedLanguage();
            if (sharedLanguage != null) Language = sharedLanguage;
            else WriteSharedLanguage();
        }

        public static void Save()
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(Key))
                {
                    key.SetValue("Theme", Theme, RegistryValueKind.String);
                    key.SetValue("Language", Language, RegistryValueKind.String);
                    key.SetValue("Sound", Sound ? 1 : 0, RegistryValueKind.DWord);
                    key.SetValue("Touchpad", Touchpad ? 1 : 0, RegistryValueKind.DWord);
                    key.SetValue("Backlight", Backlight, RegistryValueKind.DWord);
                    key.SetValue("Screen", Screen ?? "", RegistryValueKind.String);
                }
            }
            catch { }
        }

        public static string ReadSharedTheme()
        {
            return ReadShared(SharedThemeFile, "theme", "light|dark|system");
        }

        public static void WriteSharedTheme()
        {
            if (ReadSharedTheme() != Theme) WriteShared(SharedThemeFile, "theme", Theme);
        }

        public static string ReadSharedLanguage()
        {
            return ReadShared(SharedLanguageFile, "language", "en|nl|fr|de");
        }

        public static void WriteSharedLanguage()
        {
            if (ReadSharedLanguage() != Language) WriteShared(SharedLanguageFile, "language", Language);
        }

        static string ReadShared(string name, string field, string values)
        {
            try
            {
                var match = Regex.Match(File.ReadAllText(Path.Combine(SharedFolder, name)), "\"" + field + "\"\\s*:\\s*\"(" + values + ")\"");
                return match.Success ? match.Groups[1].Value : null;
            }
            catch
            {
                return null;
            }
        }

        static void WriteShared(string name, string field, string value)
        {
            try
            {
                Directory.CreateDirectory(SharedFolder);
                string file = Path.Combine(SharedFolder, name), temp = file + ".tmp";
                File.WriteAllText(temp, "{\"" + field + "\":\"" + value + "\"}");
                if (File.Exists(file)) File.Replace(temp, file, null);
                else File.Move(temp, file);
            }
            catch { }
        }

        static int ReadInt(RegistryKey key, string name, int fallback)
        {
            object value = key.GetValue(name);
            return value is int ? (int)value : fallback;
        }
    }
}