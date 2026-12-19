using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class ThuyCungLiftSwitch : MonoBehaviour
{
    [SerializeField] private ThuyCungMovingPlatform lift;

    private Collider2D deck;
    private NatraController player;

    private void Start()
    {
        deck = GetComponent<BoxCollider2D>();
        player = FindAnyObjectByType<NatraController>();
    }

    private void FixedUpdate()
    {
        if (player == null || lift == null || !player.IsStandingOn(deck)) return;
        lift.Activate();
        enabled = false;
    }
}
