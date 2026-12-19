using UnityEngine;

public sealed class PlayerArrivalPoint : MonoBehaviour
{
    [SerializeField] private float jumpForce = 6.2f;
    [SerializeField] private float fallRespawnY = -4.8802295f;
    [SerializeField] private LayerMask groundLayers = ~0;

    internal void Place(NatraController player) => player.EnterMapAt(transform, jumpForce, fallRespawnY, groundLayers);
}
