[EffectType("ModuleSlot")]
public class ModuleSlotEffect : NonTargetEffectAbility, IModuleSlotModifier
{
    private int _amount;

    public override void Parse(string[] parts)
    {
        // ModuleSlot:1
        _amount = int.Parse(parts[1]);
    }

    public override void Apply(ProgramModel actor)
    {
        // 패시브 수치 보정 - Apply 시 직접 효과 없음
    }

    public int GetModuleSlotAdder()
    {
        return _amount;
    }
}
