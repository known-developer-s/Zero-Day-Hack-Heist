using System;
using System.Collections.Generic;
using UnityEngine;

public class CombatController
{
    private readonly IRandom _hitRandom;

    /// <summary>
    /// 공격 하나가 끝날 때 (연출, 로그용)
    /// </summary>
    public event Action<AttackReport> OnAttackResolved;
    public event Action<SupportReport> OnSupportResolved;

    /// <summary>
    /// 펌블로 그 라운드 행동 불가가 됐을 때
    /// </summary>
    public event Action<ProgramModel> OnFumbled;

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

    /// <summary>
    /// 서포트도 주사위 굴려서 성공하면 대상마다 효과
    /// 클럭을 못 쓰면 false (실패해도 클럭은 씀)
    /// </summary>
    public bool TryExecuteSupport(ProgramModel actor, IReadOnlyList<ProgramModel> targets, CommandModel command)
    {
        if (!UseClock(actor, command))
            return false;

        var result = DamageCalculator.RollSupportCheck(actor.Combat.Layer, _hitRandom);
        if (result.IsHit)
        {
            for (int i = 0, iMax = targets.Count; i < iMax; i++)
            {
                command.ApplyEffects(actor, targets[i]);
            }
        }

        var specialHeal = result.type == HitResultType.Critical ? HealSpecial(actor) : 0;
        OnSupportResolved?.Invoke(new SupportReport(actor, targets, command, result, specialHeal));

        if (result.IsFumble)
            SetFumbled(actor);
        return true;
    }

    /// <summary>
    /// 스페셜(12): 굴린 쪽 무결성 1~3 회복, 실제 회복량 리턴
    /// </summary>
    private int HealSpecial(ProgramModel program)
    {
        if (program.CurrentIntegrity <= 0)
            return 0;

        var amount = _hitRandom.Range(GameConstants.SpecialHealMin, GameConstants.SpecialHealMax + 1);
        program.TryHeal(amount, out var overHeal);
        return amount - overHeal;
    }

    private void SetFumbled(ProgramModel program)
    {
        program.SetFumbled();
        OnFumbled?.Invoke(program);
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
            _hitRandom,
            // TODO: 연속 실패 보정(GetMissBonus) 쓸지 정하기, 지금은 효과로만 성공치 바뀜
            0,
            !target.Combat.IsFumbled
        );

        // 공격 전에 커맨드 효과 적용
        command.ApplyEffects(actor, target);

        // 공격 실행
        var damage = actor.TryAttack(target, command, hitResult);

        // 공격 후 정리
        actor.OnEndTryAttack(actor);

        // 스페셜: 공격 12면 공격자, 회피 12면 피격자 회복
        var actorHeal = hitResult.type == HitResultType.Critical ? HealSpecial(actor) : 0;
        var targetHeal = hitResult.hasDodgeRoll && hitResult.dodgeA + hitResult.dodgeB == GameConstants.CRITICAL ? HealSpecial(target) : 0;

        OnAttackResolved?.Invoke(new AttackReport(actor, target, command, hitResult, damage, actorHeal, targetHeal));

        if (hitResult.IsFumble)
            SetFumbled(actor);
        if (hitResult.isDodgeFumble)
            SetFumbled(target);

        // TODO: 크래시면 다음 라운드 클럭 -1 (과열 버프 만들고 연결)
    }

    /// <summary>
    /// 연속 실패 보정 (플레이어만, 최대 +2)
    /// </summary>
    public static int GetMissBonus(ProgramModel actor)
    {
        if (actor.Team != Team.PLAYER)
            return 0;

        return Mathf.Min(actor.Combat.MissStreak, GameConstants.MaxMissBonus);
    }
}

public readonly struct SupportReport
{
    public readonly ProgramModel actor;
    public readonly IReadOnlyList<ProgramModel> targets;
    public readonly CommandModel command;
    public readonly HitResult check;
    public readonly int specialHeal;

    public SupportReport(ProgramModel actor, IReadOnlyList<ProgramModel> targets, CommandModel command, HitResult check, int specialHeal)
    {
        this.specialHeal = specialHeal;
        this.actor = actor;
        this.targets = targets;
        this.command = command;
        this.check = check;
    }
}

public readonly struct AttackReport
{
    public readonly ProgramModel actor;
    public readonly ProgramModel target;
    public readonly CommandModel command;
    public readonly HitResult hit;
    public readonly DamageInfo damage;
    // 스페셜 회복량 (공격자, 피격자)
    public readonly int actorHeal;
    public readonly int targetHeal;

    public AttackReport(ProgramModel actor, ProgramModel target, CommandModel command, HitResult hit, DamageInfo damage, int actorHeal, int targetHeal)
    {
        this.actorHeal = actorHeal;
        this.targetHeal = targetHeal;
        this.actor = actor;
        this.target = target;
        this.command = command;
        this.hit = hit;
        this.damage = damage;
    }
}
