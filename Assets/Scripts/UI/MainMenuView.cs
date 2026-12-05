using TMPro;
using UnityEngine;

/// <summary>
/// 메인 메뉴 화면
/// 새 게임: 보안 등급 팝업 후 빌드 씬, 종료: 게임 종료
/// </summary>
public class MainMenuView : MonoBehaviour
{
    private const string _GAME_TITLE = "game_title";
    private const string _NEW_GAME = "menu_new_game";
    private const string _QUIT = "menu_quit";

    [Header("Text")]
    [SerializeField] private TMP_Text _title;

    [Header("Menu")]
    [SerializeField] private MenuItemView _newGameItem;
    [SerializeField] private MenuItemView _quitItem;

    [Header("Popup")]
    [SerializeField] private NewRunPopup _newRunPopup;

    private MenuItemView[] _items;
    private int _focusIndex;

    public void Initialize()
    {
        _items = new[] { _newGameItem, _quitItem };

        _title.text = UIText.Get(_GAME_TITLE);
        _newGameItem.SetText(UIText.Get(_NEW_GAME));
        _quitItem.SetText(UIText.Get(_QUIT));

        _newGameItem.Initialize(onHover: () => SetFocus(0), onClick: OpenNewRun);
        _quitItem.Initialize(onHover: () => SetFocus(1), onClick: Quit);

        SetFocus(0);
    }

    public void OnNavigate(int direction)
    {
        if (_newRunPopup.IsOpen)
        {
            _newRunPopup.OnNavigate(direction);
            return;
        }

        SetFocus(Mathf.Clamp(_focusIndex + direction, 0, _items.Length - 1));
    }

    public void OnSwitch(int direction)
    {
        if (_newRunPopup.IsOpen)
            _newRunPopup.ChangeLevel(direction);
    }

    public void OnConfirm()
    {
        if (_newRunPopup.IsOpen)
        {
            _newRunPopup.OnConfirm();
            return;
        }

        if (_focusIndex == 0)
            OpenNewRun();
        else
            Quit();
    }

    public void OnCancel()
    {
        if (_newRunPopup.IsOpen)
            _newRunPopup.Back();
    }

    private void SetFocus(int index)
    {
        _focusIndex = index;
        for (int i = 0, iMax = _items.Length; i < iMax; i++)
            _items[i].SetFocus(i == index);
    }

    private void OpenNewRun()
    {
        var gameManager = GameManager.Instance;
        var maxUnlocked = gameManager.SaveManager.GetMaxUnlockedSecurity();

        _newRunPopup.Open(gameManager.SelectedSecurityLevel, maxUnlocked, onStart: StartRun, onBack: null);
    }

    private void StartRun(int securityLevel)
    {
        GameManager.Instance.SelectSecurityLevel(securityLevel);
        SceneLoader.Load(SceneLoader.BUILD);
    }

    private void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
