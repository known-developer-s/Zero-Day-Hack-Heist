public class MainMenuManager : SceneManagerBase<MainMenuView, MainMenuInputHandler>
{
    public override void EnterScene()
    {
        _view.Initialize();
        _inputHandler.enabled = true;

        // 입력 켠 다음에 재생해야 스토리 중에 입력이 꺼짐
        _view.PlayEnterStory();
    }
}
