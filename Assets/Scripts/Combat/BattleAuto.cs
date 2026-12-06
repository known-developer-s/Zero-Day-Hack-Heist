using System;
using System.Collections.Generic;

/// <summary>
/// AUTO 버튼 추천 (레이어, 모듈과 대상)
/// </summary>
public static class BattleAuto
{
    /// <summary>
    /// 지금은 가장 높은 레이어 (클럭 많고 먼저 행동)
    /// </summary>
    public static int RecommendLayer(ProgramModel player, int maxLayer)
    {
        // TODO: 적 사거리와 내 기대 피해로 레이어 점수 매기기
        return maxLayer;
    }

    /// <summary>
    /// 기대 피해가 가장 큰 공격 + 남은 클럭으로 쓸 수 있는 서포트
    /// </summary>
    /// <param name="getTargets">대상 타입별 고를 수 있는 대상</param>
    /// <param name="isReady">쿨타임 끝난 서포트인지</param>
    public static void RecommendModules(ProgramModel player, Func<TargetType, List<ProgramModel>> getTargets, Func<CommandModel, bool> isReady, List<ModulePick> picks)
    {
        picks.Clear();

        var commands = player.GetAllCommands();
        var left = player.Combat.RemainingClock;
        var adder = player.GetClockCostAdder();

        ModulePick bestAttack = null;
        var bestScore = 0f;

        for (int i = 0, iMax = commands.Count; i < iMax; i++)
        {
            var command = commands[i];
            if (command.Data.type != CommandType.Attack || command.GetClockCost(adder) > left)
                continue;

            var pick = CreatePick(player, command, getTargets);
            if (pick.targets.Count == 0)
                continue;

            var score = 0f;
            for (int t = 0, tMax = pick.targets.Count; t < tMax; t++)
            {
                score += GetHitChance(player, pick.targets[t], command) * GetDamage(player, command, false);
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestAttack = pick;
            }
        }

        if (bestAttack != null)
        {
            picks.Add(bestAttack);
            left -= bestAttack.command.GetClockCost(adder);
        }

        // TODO: 상황별 서포트 고르기 (체력 낮으면 회복, 적 공격 크면 방화벽)
        for (int i = 0, iMax = commands.Count; i < iMax; i++)
        {
            var command = commands[i];
            var cost = command.GetClockCost(adder);
            if (command.Data.type != CommandType.Support || cost > left || !isReady(command))
                continue;

            var pick = CreatePick(player, command, getTargets);
            if (pick.targets.Count == 0)
                continue;

            picks.Add(pick);
            left -= cost;
        }
    }

    // 사거리 안 대상부터 정해진 수만큼
    private static ModulePick CreatePick(ProgramModel player, CommandModel command, Func<TargetType, List<ProgramModel>> getTargets)
    {
        var pick = new ModulePick(command);
        var candidates = getTargets(command.Data.targetType);
        var count = command.Data.GetTargetCount();

        for (int i = 0, iMax = candidates.Count; i < iMax && pick.targets.Count < count; i++)
        {
            var target = candidates[i];
            if (command.Data.type == CommandType.Attack && !command.IsInRange(CombatStatus.GetDistance(player, target)))
                continue;

            pick.targets.Add(target);
        }
        return pick;
    }

    public static float GetHitChance(ProgramModel attacker, ProgramModel target, CommandModel command)
    {
        var number = DamageCalculator.GetTargetNumber(attacker.Combat.Layer, target.Combat.Layer, command.GetPenModifier());
        return DamageCalculator.GetHitChance(number, attacker.Combat.Layer, target.Combat.Layer);
    }

    public static int GetDamage(ProgramModel player, CommandModel command, bool isCrit)
    {
        var payload = command.GetPayload(player.GetPayloadAdder());
        var crit = command.GetCritMultiplier(player.GetCritMultAdder());
        return DamageCalculator.CalculateDamage(payload, player.Combat.ChainCount, crit, isCrit);
    }
}
