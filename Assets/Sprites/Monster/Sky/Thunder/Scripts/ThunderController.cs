using UnityEngine;

public class ThunderController : SkyPatrolEnemy
{
    [SerializeField] private ThunderSlashEffect slashEffect;

    protected override bool IsPlayingSkill => slashEffect != null && slashEffect.IsPlaying;

    protected override void Awake()
    {
        base.Awake();
        if (slashEffect == null)
            slashEffect = GetComponentInChildren<ThunderSlashEffect>(true);
    }

    protected override void PlaySkill() => slashEffect?.Play();
    protected override void StopSkill() => slashEffect?.StopImmediate();
}
