[EffectType("MultiHit")]
public class MultiHitEffect : NonTargetEffectAbility, IMultiHitModifier
{
    private int _hitCount;

    public override void Parse(string[] parts)
    {
        // MultiHit:3
        _hitCount = int.Parse(parts[1]);
    }

    public override void Apply(ProgramModel actor)
    {
        // 타격 횟수는 공격 실행 중에 체크
    }

    public int GetHitCount()
    {
        return _hitCount;
    }
}
