public class EnemyProgramModel : ProgramModel
{
    public EnemyProgramModel(EnemyData data, int sectorNum) : base(data, Team.ENEMY)
    {
        // TODO: modules 초기화
    }

    public void DecideEnemyLayer()
    {
        // TODO: 레이어 선택 AI 로직
        PrepareRound(GameConstants.MinLayer);
    }
}
