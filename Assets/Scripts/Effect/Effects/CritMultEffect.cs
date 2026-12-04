[EffectType("CritMult")]
public class CritMultEffect : NonTargetEffectAbility, ICritMultModifier
{
    private float _amount;

    public override void Parse(string[] parts)
    {
        // CritMult:0.5
        _amount = float.Parse(parts[1]);
    }

    public override void Apply(ProgramModel actor)
    {
        // 패시브 수치 보정 - Apply 시 직접 효과 없음
    }

    public float GetCritMultAdder()
    {
        return _amount;
    }
}
