[EffectType("MaxInt")]
public class MaxIntEffect : NonTargetEffectAbility, IMaxIntegrityModifier
{
    private int _amount;

    public override void Parse(string[] parts)
    {
        // MaxInt:10
        _amount = int.Parse(parts[1]);
    }

    public override void Apply(ProgramModel actor)
    {
        // 패시브 수치 보정 - Apply 시 직접 효과 없음
    }

    public int GetMaxIntegrityAdder()
    {
        return _amount;
    }

    public float GetMaxIntegrityMultiplier()
    {
        return 0f;
    }
}
