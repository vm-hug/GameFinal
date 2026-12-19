using UnityEngine;
using UnityEngine.UI;

public sealed class ComboChargeHud : MonoBehaviour
{
    [SerializeField] private NatraController player;
    [SerializeField] private Image[] segments;

    public void SetSegments(Image[] newSegments)
    {
        segments = newSegments;
    }

    internal NatraController Player => player;
    private GameObject travellingCanvas;

    private void Awake() => Bind(player);

    private void Start()
    {
        if (player == null)
            Bind(System.Array.Find(FindObjectsByType<NatraController>(), candidate => candidate.gameObject.scene == gameObject.scene));
    }

    internal void Bind(NatraController target)
    {
        player = target;
        var healthBar = GetComponentInChildren<HealthBar>();
        if (healthBar != null && player != null)
            healthBar.Bind(player);
    }

    internal GameObject CarryToNextScene()
    {
        if (travellingCanvas != null)
        {
            DontDestroyOnLoad(travellingCanvas);
            return travellingCanvas;
        }

        var source = GetComponentInParent<Canvas>();
        var sourceScaler = source.GetComponent<CanvasScaler>();
        var root = new GameObject("Player HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        root.layer = source.gameObject.layer;

        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = source.sortingOrder;
        canvas.pixelPerfect = source.pixelPerfect;

        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = sourceScaler.uiScaleMode;
        scaler.referenceResolution = sourceScaler.referenceResolution;
        scaler.screenMatchMode = sourceScaler.screenMatchMode;
        scaler.matchWidthOrHeight = sourceScaler.matchWidthOrHeight;
        scaler.referencePixelsPerUnit = sourceScaler.referencePixelsPerUnit;

        transform.SetParent(root.transform, false);
        DontDestroyOnLoad(root);
        travellingCanvas = root;
        return root;
    }

    private void LateUpdate()
    {
        if (player == null) return;
        float progress = player.SkillComboCharge * segments.Length;
        for (int i = 0; i < segments.Length; i++)
            segments[i].fillAmount = Mathf.Clamp01(progress - i);
    }
}
