using System;
using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 전투의 명중 판정과 데미지 계산 담당
/// </summary>
public static class DamageCalculator
{
    /// <summary>
    /// 공격자가 2d6을 굴려 목표값 이상이면 공격 성공
    /// 성공하면 방어자가 2d6을 굴려 회피 (치명타는 회피 못 함)
    /// </summary>
    /// <param name="penModifier">커맨드 등에서 오는 관통 보정값</param>
    /// <param name="attackerLayer">공격자의 레이어 위치</param>
    /// <param name="defenderLayer">방어자의 레이어 위치</param>
    /// <param name="rollCount">굴릴 주사위 개수. 최소 2 (2 미만은 2로 보정)</param>
    /// <param name="keepHighest">주사위를 3개 이상 굴릴 때 높은 2개를 쓸지 낮은 2개를 쓸지 결정</param>
    /// <param name="random">난수 생성기</param>
    /// <param name="bonus">연속 실패 보정 등 추가 보정</param>
    /// <param name="canDodge">펌블로 행동 불가면 false (회피 주사위 없음)</param>
    public static HitResult RollHitCheck(int penModifier, int attackerLayer, int defenderLayer, int rollCount, IRandom random, int bonus = 0, bool canDodge = true)
    {
        RollDiceForHitCheck(rollCount, random, out var dieA, out var dieB);
        var diceResult = dieA + dieB;
        var targetNumber = GetTargetNumber(attackerLayer, defenderLayer, penModifier, bonus);
        var resultType = GetResultOfHitCheck(diceResult, targetNumber, GetFumbleMax(attackerLayer));
        var result = new HitResult(resultType, diceResult, penModifier, dieA, dieB, targetNumber);

        // 회피 판정
        if (resultType == HitResultType.Hit && canDodge)
        {
            RollDicePair(random, out var dodgeA, out var dodgeB);
            result.SetDodge(dodgeA, dodgeB, GetDodgeTarget(defenderLayer), GameConstants.FUMBLE);
        }

        return result;
    }

    /// <summary>
    /// 방어자 2d6이 이 값 이상이면 회피
    /// </summary>
    public static int GetDodgeTarget(int defenderLayer)
    {
        return GameConstants.DODGE_BASE - CalculateDodge(defenderLayer);
    }

    /// <summary>
    /// 목표값 (2d6이 이 값 이상이면 명중)
    /// </summary>
    public static int GetTargetNumber(int attackerLayer, int defenderLayer, int penModifier, int bonus = 0)
    {
        return CalculateTargetNumberForHitCheck(attackerLayer, defenderLayer) - penModifier - bonus;
    }

    /// <summary>
    /// 이 눈 이하면 펌블 (기본 2, 자기 레이어 이하)
    /// </summary>
    public static int GetFumbleMax(int layer)
    {
        return Mathf.Max(GameConstants.FUMBLE, layer);
    }

    /// <summary>
    /// 서포트 판정 (2d6이 기본 성공치 이상이면 성공)
    /// TODO: 서포트 성공치 보정
    /// </summary>
    public static HitResult RollSupportCheck(int layer, IRandom random)
    {
        RollDicePair(random, out var dieA, out var dieB);
        var targetNumber = GameConstants.DEFAULT_TARGET;
        var resultType = GetResultOfHitCheck(dieA + dieB, targetNumber, GetFumbleMax(layer));
        return new HitResult(resultType, dieA + dieB, 0, dieA, dieB, targetNumber);
    }

    /// <summary>
    /// 명중 확률 (미리보기용, 0~1)
    /// </summary>
    public static float GetHitChance(int targetNumber, int attackerLayer, int defenderLayer)
    {
        var fumbleMax = GetFumbleMax(attackerLayer);
        var hit = 0;
        var crit = 0;
        for (int a = 1; a <= GameConstants.DICE_SIDES; a++)
        {
            for (int b = 1; b <= GameConstants.DICE_SIDES; b++)
            {
                var type = GetResultOfHitCheck(a + b, targetNumber, fumbleMax);
                if (type == HitResultType.Hit)
                    hit++;
                else if (type == HitResultType.Critical)
                    crit++;
            }
        }

        var total = (float)(GameConstants.DICE_SIDES * GameConstants.DICE_SIDES);
        var dodge = GetSumChance(GetDodgeTarget(defenderLayer));
        return crit / total + hit / total * (1f - dodge);
    }

    // 2d6이 value 이상일 확률
    private static float GetSumChance(int value)
    {
        var count = 0;
        for (int a = 1; a <= GameConstants.DICE_SIDES; a++)
        {
            for (int b = 1; b <= GameConstants.DICE_SIDES; b++)
            {
                if (a + b >= value)
                    count++;
            }
        }
        return count / (float)(GameConstants.DICE_SIDES * GameConstants.DICE_SIDES);
    }

    /// <summary>
    /// 공격자와 방어자의 레이어로 목표값 계산
    /// </summary>
    private static int CalculateTargetNumberForHitCheck(int attackerLayer, int defenderLayer)
    {
        // 기본 성공치 5 고정, 특별한 효과(침투력 등)로만 바뀜
        // TODO: 레이어 명중 보정, 거리 보정 쓸지 정하기
        return GameConstants.DEFAULT_TARGET;
    }

    /// <summary>
    /// 명중 보정
    /// </summary>
    public static int CalculateAcc(int attackerLayer)
    {
        // 1,2 => 2
        // 3,4 => 1
        // 5,6 => 0
        return 2 - (attackerLayer - 1) / 2;
    }

    /// <summary>
    /// 회피 보정
    /// </summary>
    public static int CalculateDodge(int defenderLayer)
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
    /// <param name="random">난수 생성기</param>
    private static void RollDiceForHitCheck(int rollCount, IRandom random, out int dieA, out int dieB)
    {
        if (rollCount < 2)
            rollCount = 2;

        int sides = GameConstants.DICE_SIDES + 1;

        // 주사위가 2개보다 많으면
        if(rollCount > 2)
        {
            // 정렬용 리스트 생성
            var rolls = new List<int>(rollCount);
            for (int i = 0; i < rollCount; i++)
            {
                rolls.Add(random.Range(1, sides));
            }

            // 높은 2개
            rolls.Sort();

            dieA = rolls[rollCount - 1];
            dieB = rolls[rollCount - 2];
            return;
        }

        dieA = random.Range(1, sides);
        dieB = random.Range(1, sides);
    }

    private static HitResultType GetResultOfHitCheck(int diceResult, int targetNumber, int fumbleMax)
    {
        // 크리티컬/펌블은 주사위 눈만으로 판정
        if (diceResult == GameConstants.CRITICAL)
            return HitResultType.Critical;

        if (diceResult <= fumbleMax)
            return HitResultType.Fumble;

        return diceResult >= targetNumber ? HitResultType.Hit : HitResultType.Miss;
    }

    /// <summary>
    /// 피해 = 공격력 × (1 + 체인) × 치명타 배율
    /// </summary>
    public static int CalculateDamage(int payload, int chainCount, float critMultiplier, bool isCrit)
    {
        var multiplier = GetChainMultiplier(chainCount) * (isCrit ? critMultiplier : 1f);
        return Mathf.FloorToInt(payload * multiplier);
    }

    public static float GetChainMultiplier(int chainCount)
    {
        return 1f + Mathf.Clamp(chainCount, 0, GameConstants.MaxChain) * GameConstants.ChainStep;
    }

    /// <summary>
    /// 2d6을 굴려 눈 두 개 따로 (연출, 나중에 눈 조작용)
    /// </summary>
    public static void RollDicePair(IRandom random, out int dieA, out int dieB)
    {
        int sides = GameConstants.DICE_SIDES + 1;
        dieA = random.Range(1, sides);
        dieB = random.Range(1, sides);
    }

    public static int RollDice(IRandom random)
    {
        int sides = GameConstants.DICE_SIDES + 1;
        return random.Range(1, sides) + random.Range(1, sides);
    }
}

public struct HitResult
{
    public HitResultType type;
    public int diceResult;
    public int modifier;

    // 연출용 주사위 두 개와 목표값
    public int dieA;
    public int dieB;
    public int targetNumber;

    // 방어자 회피 주사위 (공격 성공했을 때만 굴림)
    public bool hasDodgeRoll;
    public int dodgeA;
    public int dodgeB;
    public int dodgeTarget;
    public bool isDodged;
    public bool isDodgeFumble;

    public HitResult(HitResultType type, int diceResult, int modifier, int dieA, int dieB, int targetNumber)
    {
        this.type = type;
        this.diceResult = diceResult;
        this.modifier = modifier;
        this.dieA = dieA;
        this.dieB = dieB;
        this.targetNumber = targetNumber;
        hasDodgeRoll = false;
        dodgeA = 0;
        dodgeB = 0;
        dodgeTarget = 0;
        isDodged = false;
        isDodgeFumble = false;
    }

    public void SetDodge(int a, int b, int target, int fumbleMax)
    {
        hasDodgeRoll = true;
        dodgeA = a;
        dodgeB = b;
        dodgeTarget = target;
        isDodgeFumble = a + b <= fumbleMax;
        isDodged = !isDodgeFumble && a + b >= target;
        if (isDodged)
            type = HitResultType.Miss;
    }

    public bool IsHit => type == HitResultType.Hit || type == HitResultType.Critical;
    public bool IsFumble => type == HitResultType.Fumble;
}
