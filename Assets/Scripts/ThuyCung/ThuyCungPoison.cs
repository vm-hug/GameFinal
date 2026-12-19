using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ThuyCungPoison : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out NatraController player)) player.KillFromHazard();
    }
}
