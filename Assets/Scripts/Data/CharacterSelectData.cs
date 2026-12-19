using System;
using UnityEngine;

namespace MainMenuSettings
{
    /// <summary>
    /// Stores and persists Character Select choices (1P vs 2P and selected character index).
    /// Gameplay scenes can read PlayerCount and SelectedP1Character directly.
    /// </summary>
    public static class CharacterSelectData
    {
        private const string PrefPlayerCount = "CharSelect_PlayerCount";
        private const string PrefP1Character = "CharSelect_P1Character";

        public const int DefaultPlayerCount = 2;
        public const int CharacterRedSpear = 0;
        public const int CharacterBlueHammer = 1;

        private static bool s_Loaded;

        public static int PlayerCount { get; private set; } = DefaultPlayerCount;
        public static int SelectedP1Character { get; private set; } = CharacterRedSpear;

        public static event Action OnSelectionConfirmed;

        public static void EnsureLoaded()
        {
            if (s_Loaded)
            {
                return;
            }

            int savedCount = PlayerPrefs.GetInt(PrefPlayerCount, DefaultPlayerCount);
            PlayerCount = savedCount == 1 ? 1 : 2;

            int savedChar = PlayerPrefs.GetInt(PrefP1Character, CharacterRedSpear);
            SelectedP1Character = savedChar == CharacterBlueHammer ? CharacterBlueHammer : CharacterRedSpear;
            s_Loaded = true;
        }

        public static void Save(int playerCount, int p1CharacterIndex)
        {
            PlayerCount = playerCount == 1 ? 1 : 2;
            SelectedP1Character = p1CharacterIndex == CharacterBlueHammer ? CharacterBlueHammer : CharacterRedSpear;
            s_Loaded = true;

            PlayerPrefs.SetInt(PrefPlayerCount, PlayerCount);
            PlayerPrefs.SetInt(PrefP1Character, SelectedP1Character);
            PlayerPrefs.Save();

            OnSelectionConfirmed?.Invoke();
        }
    }
}
