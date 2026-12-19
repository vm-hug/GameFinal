using MainMenuSettings;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Spawns Player 1 (and Player 2 in 2-Player Co-op mode) based on CharacterSelectData,
/// applies SettingsData controls, and binds/clones Player 2's Health + 3-pip Rage HUD beside Player 1.
/// </summary>
public sealed class CoopPlayerSpawner : MonoBehaviour
{
    [Header("Character Prefabs")]
    [SerializeField] private GameObject natraPrefab;
    [SerializeField] private GameObject ngaoBinhPrefab;

    [Header("Spawn Layout")]
    [SerializeField] private Vector3 fallbackSpawnPos = new Vector3(-8.23f, 0.84f, 0f);
    [SerializeField] private float playerScale = 0.40f;
    [SerializeField] private float p2OffsetX = 0.55f;

    [Header("HUD Spacing (P2 placed right next to P1)")]
    [SerializeField] private float p2HudOffsetX = 445f;

    private void Awake()
    {
        CharacterSelectData.EnsureLoaded();
        SettingsData.EnsureLoaded();

        // Find any existing placeholder player in the scene to inherit its spawn position & scale
        NatraController existingPlayer = FindAnyObjectByType<NatraController>();
        Vector3 spawnPos = fallbackSpawnPos;
        float scale = playerScale;
        if (existingPlayer != null)
        {
            spawnPos = existingPlayer.transform.position;
            scale = Mathf.Abs(existingPlayer.transform.localScale.x);
            existingPlayer.gameObject.SetActive(false);
            Destroy(existingPlayer.gameObject);
        }

        int playerCount = CharacterSelectData.PlayerCount;
        NatraController p1 = null;
        NatraController p2 = null;

        if (playerCount == 2 && natraPrefab != null && ngaoBinhPrefab != null)
        {
            p1 = SpawnPlayer(natraPrefab, "Player1_Natra", spawnPos, scale, 0);
            p2 = SpawnPlayer(ngaoBinhPrefab, "Player2_NgaoBinh", spawnPos + new Vector3(p2OffsetX, 0f, 0f), scale, 1);
            p1.IgnoreOtherPlayers();
            p2.IgnoreOtherPlayers();
        }
        else
        {
            bool chooseNgaoBinh = CharacterSelectData.SelectedP1Character == CharacterSelectData.CharacterBlueHammer;
            GameObject prefab = (chooseNgaoBinh && ngaoBinhPrefab != null) ? ngaoBinhPrefab : natraPrefab;
            string name = chooseNgaoBinh ? "Player1_NgaoBinh" : "Player1_Natra";
            if (prefab != null)
                p1 = SpawnPlayer(prefab, name, spawnPos, scale, 0);
        }

        BindPlayerHuds(p1, p2);
    }

    private NatraController SpawnPlayer(GameObject prefab, string objName, Vector3 pos, float scale, int index)
    {
        GameObject go = Instantiate(prefab, pos, Quaternion.identity);
        go.name = objName;
        go.transform.localScale = new Vector3(scale, scale, 1f);

        var sr = go.GetComponent<SpriteRenderer>();
        if (sr != null && sr.sortingOrder < 20)
            sr.sortingOrder = 20 + index;

        var ctrl = go.GetComponent<NatraController>();
        if (ctrl != null)
            ctrl.SetPlayerIndex(index);
        return ctrl;
    }

    private void BindPlayerHuds(NatraController p1, NatraController p2)
    {
        GameObject hudRoot = GameObject.Find("Health HUD");
        if (hudRoot == null) return;

        Transform p1Hud = hudRoot.transform.Find("Player HUD");
        if (p1Hud == null) return;

        if (p1 != null)
            BindHudBlock(p1Hud, p1);

        Transform existingP2Hud = hudRoot.transform.Find("Player 2 HUD");
        if (p2 == null)
        {
            if (existingP2Hud != null)
                existingP2Hud.gameObject.SetActive(false);
            return;
        }

        Transform p2Hud = existingP2Hud;
        if (p2Hud == null)
        {
            GameObject clone = Instantiate(p1Hud.gameObject, hudRoot.transform);
            clone.name = "Player 2 HUD";
            p2Hud = clone.transform;

            var p1RT = p1Hud as RectTransform;
            var p2RT = p2Hud as RectTransform;
            if (p1RT != null && p2RT != null)
            {
                p2RT.anchoredPosition = p1RT.anchoredPosition + new Vector2(p2HudOffsetX, 0f);
            }
        }

        p2Hud.gameObject.SetActive(true);
        BindHudBlock(p2Hud, p2);
    }

    private static void BindHudBlock(Transform hudBlock, NatraController player)
    {
        var hb = hudBlock.GetComponentInChildren<HealthBar>(true);
        if (hb != null)
            hb.Bind(player);

        var combo = hudBlock.GetComponent<ComboChargeHud>();
        if (combo != null)
        {
            combo.Bind(player);
            // Re-collect Fill images from this HUD block's own Rage pips so P2 doesn't point at P1's Fill images!
            var fills = new System.Collections.Generic.List<Image>();
            for (int i = 0; i < hudBlock.childCount; i++)
            {
                Transform child = hudBlock.GetChild(i);
                if (child.name.Contains("Rage"))
                {
                    Transform fillTr = child.Find("Fill");
                    if (fillTr != null)
                    {
                        var img = fillTr.GetComponent<Image>();
                        if (img != null) fills.Add(img);
                    }
                }
            }
            if (fills.Count > 0)
                combo.SetSegments(fills.ToArray());
        }
    }
}
