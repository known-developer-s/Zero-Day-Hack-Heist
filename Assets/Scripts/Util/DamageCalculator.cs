using System;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 전투의 명중 판정과 데미지 계산 담당
/// </summary>
public static class DamageCalculator
{
    /// <summary>
    /// 주사위를 굴려 공격이 명중했는지 판정
    /// </summary>
    /// <param name="penModifier">커맨드 등에서 오는 관통 보정값</param>
    /// <param name="attackerLayer">공격자의 레이어 위치</param>
    /// <param name="defenderLayer">방어자의 레이어 위치</param>
    /// <param name="rollCount">굴릴 주사위 개수. 최소 2 (2 미만은 2로 보정)</param>
    /// <param name="keepHighest">주사위를 3개 이상 굴릴 때 높은 2개를 쓸지 낮은 2개를 쓸지 결정</param>
    /// <param name="randomFunc">테스트용 랜덤 함수 (선택)</param>
    public static HitResult RollHitCheck(int penModifier, int attackerLayer, int defenderLayer, int rollCount, Func<int, int, int> randomFunc = null)
    {
        var diceResult = RollDiceForHitCheck(rollCount, randomFunc);
        var targetNumber = CalculateTargetNumberForHitCheck(attackerLayer, defenderLayer);
        var resultType = GetResultOfHitCheck(diceResult, targetNumber, penModifier);

        return new HitResult(resultType, diceResult, penModifier);
    }

    /// <summary>
    /// 공격자와 방어자의 레이어로 목표값 계산
    /// </summary>
    private static int CalculateTargetNumberForHitCheck(int attackerLayer, int defenderLayer)
    {
        var defaultTarget = GameConstants.DEFAULT_TARGET;
        var acc = CalculateAcc(attackerLayer);
        var dodge = CalculateDodge(defenderLayer);
        var distance = Mathf.Abs(attackerLayer - defenderLayer);
        var divide = GameConstants.DIVIDE_NUMBER;
        var distancePenalty = (distance + 1) / divide;
        return defaultTarget + acc - dodge - distancePenalty;
    }

    /// <summary>
    /// 명중 보정
    /// </summary>
    private static int CalculateAcc(int attackerLayer)
    {
        // 1,2 => 2
        // 3,4 => 1
        // 5,6 => 0
        return 2 - (attackerLayer - 1) / 2;
    }

    /// <summary>
    /// 회피 보정
    /// </summary>
    private static int CalculateDodge(int defenderLayer)
    {
        // 1,2 => 0
        // 3,4 => 1
        // 5,6 => 2
        return (defenderLayer - 1) / 2;
    }

    /// <summary>
    /// 명중 판정용 주사위 굴림
    /// </summary>
    /// <param name="rollCount">굴릴 주사위 개수. 최소 2 (2 미만은 2로 보정)</param>
    /// <param name="keepHighest">주사위를 3개 이상 굴릴 때 높은 2개를 쓸지 낮은 2개를 쓸지 결정</param>
    /// <param name="randomFunc">테스트용 랜덤 함수 (선택)</param>
    private static int RollDiceForHitCheck(int rollCount, Func<int, int, int> randomFunc)
    {
        if (rollCount < 2)
            rollCount = 2;

        randomFunc ??= UnityEngine.Random.Range;
        int sides = GameConstants.DICE_SIDES + 1;

        // 주사위가 2개보다 많으면
        if(rollCount > 2)
        {
            // 정렬용 리스트 생성
            var rolls = new List<int>(rollCount);
            for (int i = 0; i < rollCount; i++)
            {
                rolls.Add(randomFunc(1, sides));
            }

            rolls.Sort();

            return rolls[0] + rolls[1];
        }

        return randomFunc(1, sides) + randomFunc(1, sides);
    }

    private static HitResultType GetResultOfHitCheck(int diceResult, int targetNumber, int modifier)
    {
        return diceResult switch
        {
            // 크리티컬/펌블은 주사위 눈만으로 판정
            GameConstants.CRITICAL => HitResultType.Critical,
            GameConstants.FUMBLE => HitResultType.Fumble,

            // 크리티컬/펌블이 아니면 보정값을 더해서 명중 판정
            _ when diceResult + modifier <= targetNumber => HitResultType.Hit,
            _ => HitResultType.Miss
        };
    }

    public static int CalculateDamage(int commandPayload, int payloadModifier, float critMultiplier, bool isCrit)
    {
        if (isCrit)
        {
            return Mathf.FloorToInt(commandPayload * critMultiplier) + payloadModifier;
        }

        return commandPayload + payloadModifier;
    }

    /// <summary>
    /// 2d6을 굴려 합계 리턴
    /// </summary>
    public static int RollDice()
    {
        int sides = GameConstants.DICE_SIDES + 1;
        return UnityEngine.Random.Range(1, sides) + UnityEngine.Random.Range(1, sides);
    }
}

public struct HitResult
{
    public HitResultType type;
    public int diceResult;
    public int modifier;

    public HitResult(HitResultType type, int diceResult, int modifier)
    {
        this.type = type;
        this.diceResult = diceResult;
        this.modifier = modifier;
    }
}
