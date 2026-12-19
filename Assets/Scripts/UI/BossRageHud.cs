using UnityEngine;
using UnityEngine.UI;

public sealed class BossRageHud : MonoBehaviour
{
    [SerializeField] private BossController boss;
    [SerializeField] private Image[] segments;
    [SerializeField] private Text status;

    private int previous = -1;
    private bool wasDead;

    private void LateUpdate()
    {
        int rage = boss.NormalAttackCount;
        if (rage == previous && boss.IsDead == wasDead) return;
        previous = rage;
        wasDead = boss.IsDead;
        for (int i = 0; i < segments.Length; i++)
            segments[i].fillAmount = i < rage ? 1f : 0f;

        if (boss.IsDead)
            status.text = "Đã hạ gục";
        else if (rage == boss.MaxRage)
            status.text = $"{rage} / {boss.MaxRage} nộ  ·  Sẵn sàng tung skill";
        else
            status.text = $"{rage} / {boss.MaxRage} nộ";
    }
}
