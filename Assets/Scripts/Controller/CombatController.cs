using UnityEngine;

public class CombatController
{
    private readonly IRandom _hitRandom;

    public CombatController(IRandom hitRandom)
    {
        _hitRandom = hitRandom;
    }

    public bool IsInRange(ProgramModel actor, ProgramModel target, CommandModel command)
    {
        var distance = CombatStatus.GetDistance(actor, target);
        return command.IsInRange(distance);
    }

    public bool TryExecuteAttack(ProgramModel actor, ProgramModel target, CommandModel command)
    {
        if (UseClock(actor, command))
        {
            ExecuteAttack(actor, target, command);
            return true;
        }

        return false;
    }

    public bool CheckSufficient(ProgramModel actor, CommandModel command)
    {
        return actor.IsSufficient(command);
    }

    public bool UseClock(ProgramModel actor, CommandModel command)
    {
        return actor.UseClock(command);
    }

    public void ExecuteAttack(ProgramModel actor, ProgramModel target, CommandModel command)
    {
        var diceCount = GameConstants.DICE_COUNT;
        var penModifier = command.GetPenModifier();

        var hitResult = DamageCalculator.RollHitCheck(
            penModifier,
            actor.Combat.Layer,
            target.Combat.Layer,
            diceCount,
            _hitRandom
        );

        // 공격 전에 커맨드 효과 적용
        command.ApplyEffects(actor, target);

        // 공격 실행
        actor.TryAttack(target, command, hitResult);

        // 공격 후 정리
        actor.OnEndTryAttack(actor);
    }
}
