public class MainMenuManager : SceneManagerBase<MainMenuView, MainMenuInputHandler>
{
    public override void EnterScene()
    {
        _view.Initialize();
        _inputHandler.enabled = true;
    }
}
