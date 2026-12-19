using UnityEngine;

[RequireComponent(typeof(BoxCollider2D), typeof(SpriteRenderer))]
public sealed class ThuyCungTreasure : MonoBehaviour
{
    [SerializeField] private Sprite opened;
    [SerializeField, Min(0f)] private float heal = 25f;

    private bool collected;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.TryGetComponent(out NatraController player)) return;
        collected = true;
        GetComponent<BoxCollider2D>().enabled = false;
        if (opened != null) GetComponent<SpriteRenderer>().sprite = opened;
        HealChargeHud.AddChestCharge();
        if (heal > 0f) player.RestoreHealth(heal);
    }
}
