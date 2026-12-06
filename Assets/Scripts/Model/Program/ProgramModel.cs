using System.Collections.Generic;
using UnityEngine;

public abstract class ProgramModel
{
    private readonly string _id;

    /// <summary>
    /// 현재 체력
    /// </summary>
    public int CurrentIntegrity => _currentIntegrity;
    private int _currentIntegrity;

    /// <summary>
    /// 임시 체력 (데미지를 먼저 흡수)
    /// </summary>
    public int TempIntegrity => _tempIntegrity;
    private int _tempIntegrity;

    /// <summary>
    /// 현재 최대 체력
    /// </summary>
    private int _defaultMaxIntegrity;
    private int _payloadBonus;

    public int MaxIntegrity
    {
        get
        {
            return Mathf.CeilToInt(
                _defaultMaxIntegrity * (1f + GetMaxIntegrityMultiplier())
                ) + GetMaxIntegrityAdder();
        }
    }

    private List<ModuleModel> _installedModules = new();
    public IReadOnlyList<ModuleModel> Modules => _installedModules;

    public IReadOnlyCombatStatus Combat => _combat;
    private CombatStatus _combat = new ();

    private BuffStatus _buff;

    /// <summary>
    /// 걸려 있는 버프 (화면 표시용)
    /// </summary>
    public IReadOnlyList<BuffModel> Buffs => _buff.Buffs;

    public bool IsRevealed => _isRevealed;
    private bool _isRevealed;

    public Team Team => _team;
    protected readonly Team _team;

    public ProgramModel(ProgramData data, Team team)
    {
        _id = data.id;
        _team = team;
        _defaultMaxIntegrity = data.defaultMaxIntegrity;
        _payloadBonus = data.payloadBonus;
        _currentIntegrity = MaxIntegrity;
        _buff = new BuffStatus(this);
    }

    #region Module Funcs

    public void InstallModule(ModuleModel module)
    {
        var before = MaxIntegrity;
        _installedModules.Add(module);
        SyncIntegrityWithMax(before);
    }

    public void InstallCommand(string commandId)
    {
        var data = DataLoader.GetCommandData(commandId);
        if (data != null)
            InstallModule(new ModuleModel(data));
    }

    public bool UninstallModule(ModuleModel module)
    {
        var before = MaxIntegrity;
        var isRemoved = _installedModules.Remove(module);
        SyncIntegrityWithMax(before);

        return isRemoved;
    }

    public void ClearModules()
    {
        var before = MaxIntegrity;
        _installedModules.Clear();
        SyncIntegrityWithMax(before);
    }

    /// <summary>
    /// 최대 체력 바뀐 만큼 현재 체력 맞춤
    /// </summary>
    private void SyncIntegrityWithMax(int beforeMax)
    {
        var diff = MaxIntegrity - beforeMax;
        if (diff > 0)
        {
            _currentIntegrity += diff;
        }

        _currentIntegrity = Mathf.Min(_currentIntegrity, MaxIntegrity);
    }

    #endregion

    #region Get Funcs

    public string GetID()
    {
        return _id;
    }

    public List<CommandModel> GetAllCommands()
    {
        var commands = new List<CommandModel>();

        for (int i = 0, iMax = _installedModules.Count; i < iMax; i++)
        {
            commands.Add(_installedModules[i].Command);
        }

        return commands;
    }

    /// <summary>
    /// 최대 체력 배율
    /// </summary>
    public float GetMaxIntegrityMultiplier()
    {
        var sum = 0f;
        for(int i=0, iMax = _installedModules.Count; i<iMax; i++)
        {
            sum += _installedModules[i].GetMaxIntegrityMultiplier();
        }

        return sum;
    }

    /// <summary>
    /// 최대 체력 가산값
    /// </summary>
    public int GetMaxIntegrityAdder()
    {
        var sum = 0;
        for (int i = 0, iMax = _installedModules.Count; i < iMax; i++)
        {
            sum += _installedModules[i].GetMaxIntegrityAdder();
        }

        return sum;
    }

    /// <summary>
    /// 공격력 보정값
    /// </summary>
    public int GetPayloadAdder()
    {
        var sum = _payloadBonus;
        sum += _buff.GetPayloadAdder();
        for (int i = 0, iMax = _installedModules.Count; i < iMax; i++)
        {
            // TODO
        }

        return sum;
    }

    public float GetCritMultAdder()
    {
        var sum = 0f;
        for (int i = 0, iMax = _installedModules.Count; i < iMax; i++)
        {
            sum += _installedModules[i].GetCritMultAdder();
        }

        return sum;
    }

    public int GetClockCostAdder()
    {
        var sum = 0;
        for (int i = 0, iMax = _installedModules.Count; i < iMax; i++)
        {
            sum += _installedModules[i].GetClockCostAdder();
        }

        return sum;
    }

    public bool IsSufficient(CommandModel command)
    {
        var costAdder = GetClockCostAdder();
        var cost = command.GetClockCost(costAdder);

        return _combat.IsSufficient(cost);
    }

    #endregion

    #region Set/Change/Add Funcs

    public void ChangeLayer(int layer)
    {
        _combat.SetLayer(layer);
    }

    public void AddCarriedClock(int carry)
    {
        _combat.AddCarriedClock(carry);
    }

    public bool UseClock(CommandModel command)
    {
        var costAdder = GetClockCostAdder();
        var cost = command.GetClockCost(costAdder);

        return _combat.UseClock(cost);
    }

    /// <summary>
    /// 라운드 종료 후 데이터 초기화
    /// </summary>
    public void ResetRound()
    {
        _combat.ResetUsedClock();

        // 임시 무결성은 라운드마다 초기화 (슬더스 방어도 방식)
        _tempIntegrity = 0;
    }

    #endregion

    #region Event Funcs

    /// <summary>
    /// 이번 라운드 데이터 설정
    /// </summary>
    public void PrepareRound(int selectedLayer)
    {
        _combat.SetLayer(selectedLayer);
        _combat.SetClock(selectedLayer);
    }

    public void OnRoundStart()
    {
        _buff.OnRoundStart(this);
    }

    /// <summary>
    /// 펌블: 이번 라운드 행동 불가
    /// </summary>
    public void SetFumbled()
    {
        _combat.SetFumbled();
    }

    public void OnRoundEnd()
    {
        _buff.OnRoundEnd(this);
        _combat.EndRoundChain();
    }

    public void BeforeRoundStart()
    {
        _buff.BeforeRoundStart();
        ResetRound();
    }

    public void OnAttack(ProgramModel target)
    {
        _buff.OnAttack(this, target);
    }

    public void OnMissAttack(ProgramModel target)
    {
        _buff.OnMissAttack(this, target);
    }

    public void OnHit(int damage)
    {
        _buff.OnHit(this, damage);
    }

    public void Die()
    {

    }

    #endregion

    #region Effect Funcs

    public bool TryHeal(int healAmount, out int overHeal)
    {
        var before = _currentIntegrity;
        var diff = MaxIntegrity - _currentIntegrity;

        if (diff < healAmount)
        {
            overHeal = healAmount - diff;
        }
        else
        {
            overHeal = 0;
        }

        _currentIntegrity += healAmount - overHeal;


        return _currentIntegrity > before;
    }

    public bool TryRevive()
    {
        for (int i=0, iMax = _installedModules.Count; i<iMax; i++)
        {
            if (_installedModules[i].TryRevive())
            {
                return true;
            }
        }

        return false;
    }

    public void Revive(int reviveWithHp = 1)
    {
        _currentIntegrity = reviveWithHp;
    }

    public void AddTempIntegrity(int amount)
    {
        // 같은 라운드 안에서는 누적 (슬더스 방어도 방식)
        if (amount <= 0)
            return;

        _tempIntegrity += amount;
    }

    public void SetRevealed(bool revealed)
    {
        _isRevealed = revealed;
    }

    public void AddBuff(BuffRequest request)
    {
        _buff.AddBuff(request);
    }

    #endregion

    #region Combat Funcs

    /// <summary>
    /// 피해 계산 결과 리턴 (빗나가면 damage 0)
    /// </summary>
    public DamageInfo TryAttack(ProgramModel target, CommandModel command, HitResult hitResult)
    {
        var info = new DamageInfo
        {
            payload = command.GetPayload(GetPayloadAdder()),
            chainCount = _combat.ChainCount,
            critMultiplier = command.GetCritMultiplier(GetCritMultAdder()),
        };

        if (!hitResult.IsHit)
        {
            _combat.OnAttackMiss();
            OnMissAttack(target);
            return info;
        }

        info.isCrit = hitResult.type == HitResultType.Critical;
        info.damage = DamageCalculator.CalculateDamage(info.payload, info.chainCount, info.critMultiplier, info.isCrit);

        // 임시 무결성에 막힌 양 (화면 표시용)
        info.blocked = Mathf.Min(target.TempIntegrity, info.damage);

        _combat.OnAttackHit();
        target.TakeDamage(info.damage);
        OnAttack(target);
        return info;
    }

    /// <param name="ignoreTemp">true면 임시 무결성 무시 (도트용)</param>
    public void TakeDamage(int damage, bool ignoreTemp = false)
    {
        var originalDamage = damage;

        // 임시 체력이 데미지를 먼저 흡수
        if (!ignoreTemp && damage > 0 && _tempIntegrity > 0)
        {
            int absorbed = Mathf.Min(_tempIntegrity, damage);
            _tempIntegrity -= absorbed;
            damage -= absorbed;
        }

        if (damage <= 0)
        {
            OnHit(originalDamage);
            return;
        }

        _currentIntegrity -= damage;
        if (_currentIntegrity < 0)
            _currentIntegrity = 0;

        if (_currentIntegrity > 0)
        {
            OnHit(originalDamage);
            return;
        }

        // 체력이 0이면
        // 부활 가능한지 확인
        if (TryRevive())
        {
            return;
        }

        // 아니면 사망
        Die();
    }

    public void OnEndTryAttack(ProgramModel owner)
    {
        for (int i = 0, iMax = _installedModules.Count; i < iMax; i++)
        {
            _installedModules[i].OnEndTryAttack(owner);
        }
    }

    public bool HasPriority()
    {
        for (int i = 0, iMax = _installedModules.Count; i < iMax; i++)
        {
            if (_installedModules[i].HasPriority())
                return true;
        }
        return false;
    }

    #endregion
}

public struct DamageInfo
{
    public int payload;
    public int chainCount;
    public float critMultiplier;
    public bool isCrit;
    public int damage;
    public int blocked;
}
