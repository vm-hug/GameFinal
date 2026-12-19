using UnityEngine;

public class CraneController : SkyPatrolEnemy
{
    [SerializeField] private CraneSlashEffect slashEffect;

    protected override bool IsPlayingSkill => slashEffect != null && slashEffect.IsPlaying;

    protected override void Awake()
    {
        base.Awake();
        if (slashEffect == null)
            slashEffect = GetComponentInChildren<CraneSlashEffect>(true);
    }

    protected override void PlaySkill() => slashEffect?.Play();
    protected override void StopSkill() => slashEffect?.StopImmediate();
}
