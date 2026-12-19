using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MainMenuSettings
{
    /// <summary>
    /// Stores and persists game settings (music volume and player key bindings) via PlayerPrefs.
    /// Gameplay scripts can read the static properties directly or subscribe to OnSettingsApplied.
    /// </summary>
    public static class SettingsData
    {
        private const string PrefMusicVolume = "Settings_MusicVolume";
        private const string PrefP1Jump = "Settings_P1Jump";
        private const string PrefP1Attack = "Settings_P1Attack";
        private const string PrefP2Jump = "Settings_P2Jump";
        private const string PrefP2Attack = "Settings_P2Attack";

        public const float DefaultMusicVolume = 0.7f;
        public const Key DefaultP1Jump = Key.Space;
        public const Key DefaultP1Attack = Key.J;
        public const Key DefaultP2Jump = Key.Digit0;
        public const Key DefaultP2Attack = Key.Digit1;

        private static bool s_Loaded;

        public static float MusicVolume { get; private set; } = DefaultMusicVolume;
        public static Key P1JumpKey { get; private set; } = DefaultP1Jump;
        public static Key P1AttackKey { get; private set; } = DefaultP1Attack;
        public static Key P2JumpKey { get; private set; } = DefaultP2Jump;
        public static Key P2AttackKey { get; private set; } = DefaultP2Attack;

        public static event Action OnSettingsApplied;

        public static void EnsureLoaded()
        {
            if (s_Loaded)
            {
                return;
            }

            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusicVolume, DefaultMusicVolume));
            P1JumpKey = ReadKeyPref(PrefP1Jump, DefaultP1Jump);
            P1AttackKey = ReadKeyPref(PrefP1Attack, DefaultP1Attack);
            P2JumpKey = ReadKeyPref(PrefP2Jump, DefaultP2Jump);
            P2AttackKey = ReadKeyPref(PrefP2Attack, DefaultP2Attack);
            s_Loaded = true;
        }

        public static void Save(float musicVolume, Key p1Jump, Key p1Attack, Key p2Jump, Key p2Attack)
        {
            MusicVolume = Mathf.Clamp01(musicVolume);
            P1JumpKey = p1Jump;
            P1AttackKey = p1Attack;
            P2JumpKey = p2Jump;
            P2AttackKey = p2Attack;
            s_Loaded = true;

            PlayerPrefs.SetFloat(PrefMusicVolume, MusicVolume);
            PlayerPrefs.SetInt(PrefP1Jump, (int)P1JumpKey);
            PlayerPrefs.SetInt(PrefP1Attack, (int)P1AttackKey);
            PlayerPrefs.SetInt(PrefP2Jump, (int)P2JumpKey);
            PlayerPrefs.SetInt(PrefP2Attack, (int)P2AttackKey);
            PlayerPrefs.Save();

            OnSettingsApplied?.Invoke();
        }

        public static string GetKeyDisplayName(Key key)
        {
            switch (key)
            {
                case Key.Space: return "SPACE";
                case Key.Digit0: return "0";
                case Key.Digit1: return "1";
                case Key.Digit2: return "2";
                case Key.Digit3: return "3";
                case Key.Digit4: return "4";
                case Key.Digit5: return "5";
                case Key.Digit6: return "6";
                case Key.Digit7: return "7";
                case Key.Digit8: return "8";
                case Key.Digit9: return "9";
                case Key.Numpad0: return "NUM 0";
                case Key.Numpad1: return "NUM 1";
                case Key.Numpad2: return "NUM 2";
                case Key.Numpad3: return "NUM 3";
                case Key.Numpad4: return "NUM 4";
                case Key.Numpad5: return "NUM 5";
                case Key.Numpad6: return "NUM 6";
                case Key.Numpad7: return "NUM 7";
                case Key.Numpad8: return "NUM 8";
                case Key.Numpad9: return "NUM 9";
                case Key.NumpadEnter: return "NUM ENT";
                case Key.NumpadPlus: return "NUM +";
                case Key.NumpadMinus: return "NUM -";
                case Key.NumpadMultiply: return "NUM *";
                case Key.NumpadDivide: return "NUM /";
                case Key.NumpadPeriod: return "NUM .";
                case Key.LeftShift: return "L SHIFT";
                case Key.RightShift: return "R SHIFT";
                case Key.LeftCtrl: return "L CTRL";
                case Key.RightCtrl: return "R CTRL";
                case Key.LeftAlt: return "L ALT";
                case Key.RightAlt: return "R ALT";
                case Key.UpArrow: return "UP";
                case Key.DownArrow: return "DOWN";
                case Key.LeftArrow: return "LEFT";
                case Key.RightArrow: return "RIGHT";
                case Key.Enter: return "ENTER";
                case Key.Backspace: return "BACK";
                case Key.Tab: return "TAB";
                case Key.CapsLock: return "CAPS";
                case Key.Semicolon: return ";";
                case Key.Quote: return "'";
                case Key.Comma: return ",";
                case Key.Period: return ".";
                case Key.Slash: return "/";
                case Key.Backslash: return "\\";
                case Key.LeftBracket: return "[";
                case Key.RightBracket: return "]";
                case Key.Minus: return "-";
                case Key.Equals: return "=";
                case Key.Backquote: return "`";
                default: return key.ToString().ToUpperInvariant();
            }
        }

        private static Key ReadKeyPref(string prefKey, Key fallback)
        {
            int raw = PlayerPrefs.GetInt(prefKey, (int)fallback);
            if (Enum.IsDefined(typeof(Key), raw))
            {
                Key parsed = (Key)raw;
                if (parsed != Key.None)
                {
                    return parsed;
                }
            }

            return fallback;
        }
    }
}
