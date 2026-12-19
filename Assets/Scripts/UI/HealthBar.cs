using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public sealed class HealthBar : MonoBehaviour
{
    [SerializeField] private MonoBehaviour healthSource;
    [SerializeField] private Image fill;
    [SerializeField] private Text amount;
    [SerializeField] private Camera worldCamera;
    [SerializeField] private Vector2 worldOffset;

    private IHealthSource health;
    private RectTransform bar;
    private RectTransform canvasRect;
    private CanvasGroup worldVisibility;
    private int displayedHealth = -1;
    private int displayedMax = -1;

    internal void Bind(MonoBehaviour source)
    {
        healthSource = source;
        health = source as IHealthSource;
    }

    private void Awake()
    {
        Bind(healthSource);
        bar = (RectTransform)transform;
        if (worldCamera != null)
        {
            canvasRect = (RectTransform)GetComponentInParent<Canvas>().transform;
            worldVisibility = GetComponent<CanvasGroup>();
        }
    }

    private void LateUpdate()
    {
        if (worldVisibility != null)
            PositionOverEnemy();
        if (healthSource == null || health == null) return;

        float max = health.MaxHealth;
        fill.fillAmount = max > 0f ? Mathf.Clamp01(health.CurrentHealth / max) : 0f;
        if (amount == null) return;

        int current = Mathf.CeilToInt(health.CurrentHealth);
        int total = Mathf.CeilToInt(max);
        if (current == displayedHealth && total == displayedMax) return;
        displayedHealth = current;
        displayedMax = total;
        amount.text = $"{current} / {total}";
    }

    private void PositionOverEnemy()
    {
        if (healthSource == null || health == null || !healthSource.isActiveAndEnabled || health.CurrentHealth <= 0f)
        {
            worldVisibility.alpha = 0f;
            return;
        }

        Vector3 viewport = worldCamera.WorldToViewportPoint(healthSource.transform.position + (Vector3)worldOffset);
        bool visible = viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f &&
            viewport.y >= 0f && viewport.y <= 1.06f;
        worldVisibility.alpha = visible ? 1f : 0f;
        if (!visible) return;

        Rect area = canvasRect.rect;
        Vector2 inset = bar.rect.size * 0.5f + new Vector2(8f, 8f);
        bar.anchoredPosition = new Vector2(
            Mathf.Clamp(area.xMin + viewport.x * area.width, area.xMin + inset.x, area.xMax - inset.x),
            Mathf.Clamp(area.yMin + viewport.y * area.height, area.yMin + inset.y, area.yMax - inset.y));
    }
}
