using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 새 게임 팝업 (보안 등급 선택, 터미널 창)
/// 좌우로 등급 변경, 잠긴 등급은 볼 수만 있고 시작 불가
/// </summary>
public class NewRunPopup : MonoBehaviour
{
    private const string WINDOW_TITLE = "root@null: ~/zeroday";
    private const string PROMPT = "$ ./zeroday --new-run";
    private const string _NEW_RUN = "new_run";
    private const string _SECURITY = "security";
    private const string _SECURITY_LOCKED = "security_locked";
    private const string _START = "start";
    private const string _BACK = "back";

    [SerializeField] private TerminalPopup _popup;

    [Header("Text")]
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _levelTitle;
    [SerializeField] private TMP_Text _levelDesc;
    [SerializeField] private TMP_Text _lockedText;

    [Header("Arrow")]
    [SerializeField] private GameObject _prevArrow;
    [SerializeField] private GameObject _nextArrow;

    [Header("Menu")]
    [SerializeField] private MenuItemView _startItem;
    [SerializeField] private MenuItemView _backItem;

    public bool IsOpen => _popup.IsOpen;

    private int _level;
    private int _maxUnlocked;

    // 0: 시작 1: 뒤로
    private int _focusIndex;

    private Action<int> _onStart;
    private Action _onBack;

    private void Awake()
    {
        _popup.OnCloseRequested += Back;
        PointerInput.GetOrAdd(_prevArrow).OnClick += () => ChangeLevel(-1);
        PointerInput.GetOrAdd(_nextArrow).OnClick += () => ChangeLevel(1);

        _startItem.Initialize(onHover: () => SetFocus(0), onClick: StartRun);
        _backItem.Initialize(onHover: () => SetFocus(1), onClick: Back);
    }

    public void Open(int selectedLevel, int maxUnlocked, Action<int> onStart, Action onBack)
    {
        _maxUnlocked = maxUnlocked;
        _level = Mathf.Clamp(selectedLevel, GameConstants.MinSecurityLevel, maxUnlocked);
        _onStart = onStart;
        _onBack = onBack;

        _title.text = UIText.Get(_NEW_RUN);
        _startItem.SetText(UIText.Get(_START));
        _backItem.SetText(UIText.Get(_BACK));

        _popup.Open(WINDOW_TITLE, PROMPT);
        SetFocus(0);
        RefreshLevel();
    }

    public void Close()
    {
        _popup.Close();
        _onStart = null;
        _onBack = null;
    }

    public void OnNavigate(int direction)
    {
        SetFocus(Mathf.Clamp(_focusIndex + direction, 0, 1));
    }

    public void ChangeLevel(int direction)
    {
        var level = Mathf.Clamp(_level + direction, GameConstants.MinSecurityLevel, GameConstants.MaxSecurityLevel);
        if (level == _level)
            return;

        _level = level;
        RefreshLevel();
        SoundPlayer.Play(SoundPlayer.SELECT);
    }

    public void OnConfirm()
    {
        SoundPlayer.Play(SoundPlayer.SELECT);

        if (_focusIndex == 0)
            StartRun();
        else
            Back();
    }

    public void Back()
    {
        var onBack = _onBack;
        Close();
        onBack?.Invoke();
    }

    private void StartRun()
    {
        if (_level > _maxUnlocked)
            return;

        var onStart = _onStart;
        var level = _level;
        Close();
        onStart?.Invoke(level);
    }

    private void SetFocus(int index)
    {
        _focusIndex = index;
        _startItem.SetFocus(index == 0);
        _backItem.SetFocus(index == 1);
    }

    private void RefreshLevel()
    {
        var stage = DataLoader.GetStageData(_level);
        var isLocked = _level > _maxUnlocked;

        _levelTitle.text = $"{UIText.Get(_SECURITY)} {_level}  {stage?.GetName()}";
        _levelDesc.text = stage?.GetDesc();
        _levelTitle.color = isLocked ? ColorPalette.TextLabel : ColorPalette.DefaultText;

        _lockedText.gameObject.SetActive(isLocked);
        _lockedText.text = UIText.Get(_SECURITY_LOCKED);

        _prevArrow.SetActive(_level > GameConstants.MinSecurityLevel);
        _nextArrow.SetActive(_level < GameConstants.MaxSecurityLevel);

        _startItem.SetInteractable(!isLocked);
    }
}
