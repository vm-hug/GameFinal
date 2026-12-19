using UnityEngine;

public class BossAreaController : SkyPatrolEnemy
{
    [SerializeField] private BossSkillEffect skillEffect;

    protected override bool IsPlayingSkill => skillEffect != null && skillEffect.IsPlaying;

    protected override void Awake()
    {
        base.Awake();
        if (skillEffect == null)
            skillEffect = GetComponentInChildren<BossSkillEffect>(true);
    }

    protected override void PlaySkill() => skillEffect?.Play();
    protected override void StopSkill() => skillEffect?.StopImmediate();
}
