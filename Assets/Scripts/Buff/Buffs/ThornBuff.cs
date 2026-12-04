[BuffType(BuffKeyword.Thorn)]
public class ThornBuff : BuffModel, IOnRoundEnd
{
    public override DurationTrigger DurationTrigger => DurationTrigger.OnRoundEnd;

    public void OnRoundEnd(ProgramModel owner)
    {
        // 도트 피해는 임시 무결성을 무시 (슬더스 독 방식)
        owner.TakeDamage(_stack, ignoreTemp: true);
    }
}
