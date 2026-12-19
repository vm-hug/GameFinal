using MainMenuSettings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Displays character heal-charge logos (logo_natra, logo_ngaobinh) next to the player Health HUD.
/// - 1P: shows only the selected character's logo next to P1's Health Bar.
/// - 2P: shows both logos side-by-side next to P2's Health Bar.
/// - Opening a chest adds +1 charge (in 2P, both characters receive +1).
/// - Pressing H consumes -1 charge and restores full HP to each active alive character with charges > 0.
/// </summary>
public sealed class HealChargeHud : MonoBehaviour
{
    public static HealChargeHud Instance { get; private set; }

    public static int NatraCharges { get; private set; }
    public static int NgaoBinhCharges { get; private set; }

    [Header("Logo Slots (anchored top-left of GlobalGameUI Canvas)")]
    [SerializeField] private RectTransform natraSlot;
    [SerializeField] private Text natraCountText;

    [SerializeField] private RectTransform ngaoBinhSlot;
    [SerializeField] private Text ngaoBinhCountText;

    [Header("Layout Positions (1920x1080 Reference)")]
    [SerializeField] private Vector2 singlePlayerPos = new Vector2(468f, -18f);
    [SerializeField] private Vector2 twoPlayerNatraPos = new Vector2(915f, -18f);
    [SerializeField] private Vector2 twoPlayerNgaoBinhPos = new Vector2(1090f, -18f);

    public static void ResetCharges()
    {
        NatraCharges = 0;
        NgaoBinhCharges = 0;
        if (Instance != null) Instance.RefreshUI();
    }

    public static void AddChestCharge()
    {
        CharacterSelectData.EnsureLoaded();
        if (CharacterSelectData.PlayerCount == 2)
        {
            NatraCharges++;
            NgaoBinhCharges++;
        }
        else if (CharacterSelectData.SelectedP1Character == CharacterSelectData.CharacterBlueHammer)
        {
            NgaoBinhCharges++;
        }
        else
        {
            NatraCharges++;
        }

        if (Instance != null) Instance.RefreshUI();
    }

    private void Awake()
    {
        Instance = this;
        CharacterSelectData.EnsureLoaded();
        ApplyLayoutAndVisibility();
        RefreshUI();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        var kb = Keyboard.current;
        if (kb != null && kb.hKey.wasPressedThisFrame)
            TryUseHealKey();
    }

    public void TryUseHealKey()
    {
        var players = FindObjectsByType<NatraController>();
        if (players == null || players.Length == 0) return;

        bool changed = false;
        bool is2P = CharacterSelectData.PlayerCount == 2;

        foreach (var p in players)
        {
            if (p == null || !p.gameObject.activeInHierarchy || p.IsDead) continue;

            bool isNgaoBinh = is2P
                ? p.PlayerIndex == 1
                : CharacterSelectData.SelectedP1Character == CharacterSelectData.CharacterBlueHammer;

            if (isNgaoBinh)
            {
                if (NgaoBinhCharges > 0)
                {
                    NgaoBinhCharges--;
                    p.RestoreHealth(p.MaxHealth);
                    changed = true;
                }
            }
            else
            {
                if (NatraCharges > 0)
                {
                    NatraCharges--;
                    p.RestoreHealth(p.MaxHealth);
                    changed = true;
                }
            }
        }

        if (changed) RefreshUI();
    }

    private void ApplyLayoutAndVisibility()
    {
        bool is2P = CharacterSelectData.PlayerCount == 2;
        if (is2P)
        {
            if (natraSlot != null)
            {
                natraSlot.gameObject.SetActive(true);
                natraSlot.anchoredPosition = twoPlayerNatraPos;
            }
            if (ngaoBinhSlot != null)
            {
                ngaoBinhSlot.gameObject.SetActive(true);
                ngaoBinhSlot.anchoredPosition = twoPlayerNgaoBinhPos;
            }
        }
        else
        {
            bool showNgaoBinh = CharacterSelectData.SelectedP1Character == CharacterSelectData.CharacterBlueHammer;
            if (natraSlot != null)
            {
                natraSlot.gameObject.SetActive(!showNgaoBinh);
                natraSlot.anchoredPosition = singlePlayerPos;
            }
            if (ngaoBinhSlot != null)
            {
                ngaoBinhSlot.gameObject.SetActive(showNgaoBinh);
                ngaoBinhSlot.anchoredPosition = singlePlayerPos;
            }
        }
    }

    public void RefreshUI()
    {
        if (natraCountText != null) natraCountText.text = NatraCharges.ToString();
        if (ngaoBinhCountText != null) ngaoBinhCountText.text = NgaoBinhCharges.ToString();
    }
}
