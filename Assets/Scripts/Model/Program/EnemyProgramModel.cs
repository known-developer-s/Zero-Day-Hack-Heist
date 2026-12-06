using System;
using System.Collections.Generic;

public class EnemyProgramModel : ProgramModel
{
    /// <summary>
    /// 이번 라운드에 쓸 공격 (라운드 시작에 공개)
    /// </summary>
    public CommandModel Intent => _intent;
    private CommandModel _intent;

    private readonly List<CommandModel> _attacks = new();

    public EnemyProgramModel(EnemyData data, int sectorNum) : base(data, Team.ENEMY)
    {
        InstallEnemyModules(data);
        // TODO: 섹터별 무결성, 공격력 보정
    }

    private void InstallEnemyModules(EnemyData data)
    {
        if (data.commands == null)
            return;

        for (int i = 0, iMax = data.commands.Count; i < iMax; i++)
        {
            var entry = data.commands[i];
            var commandData = DataLoader.GetCommandData(entry.commandId);
            if (commandData == null)
                continue;

            var module = new ModuleModel(commandData);
            if (entry.patches != null)
            {
                for (int j = 0, jMax = entry.patches.Length; j < jMax; j++)
                {
                    if (!string.IsNullOrEmpty(entry.patches[j]))
                        module.InstallPatch(entry.patches[j]);
                }
            }

            InstallModule(module);

            if (commandData.type == CommandType.Attack)
                _attacks.Add(module.Command);
        }
    }

    public void DecideEnemyLayer(int maxLayer, IRandom random)
    {
        // TODO: 성향별 레이어 AI (사냥형, 수비형, 변덕형)
        PrepareRound(random.Range(GameConstants.MinLayer, maxLayer + 1));
    }

    /// <summary>
    /// 가진 공격을 순서대로 돌림
    /// </summary>
    public void DecideIntent(int round)
    {
        // TODO: 큰 공격 충전 예고, 서포트 사용
        _intent = _attacks.Count > 0 ? _attacks[(round - 1) % _attacks.Count] : null;
    }

    /// <summary>
    /// 이번 턴에 쓸 공격 (의도 먼저, 클럭이나 사거리가 안 되면 쓸 수 있는 다른 공격)
    /// 없으면 null
    /// </summary>
    public CommandModel PickAttack(Func<CommandModel, bool> canUse)
    {
        if (_intent != null && canUse(_intent))
            return _intent;

        for (int i = 0, iMax = _attacks.Count; i < iMax; i++)
        {
            if (canUse(_attacks[i]))
                return _attacks[i];
        }
        return null;
    }
}
