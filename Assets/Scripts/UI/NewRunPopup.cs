using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// 새 게임 팝업 (보안 등급 선택, 터미널 창)
/// 좌우로 등급 변경, 잠긴 등급은 볼 수만 있고 시작 불가
/// 잠긴 등급은 자물쇠와 빨간 안내, 시작 누르면 창이 좌우로 흔들림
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

    private const float LOCK_GAP = 16f;
    private const float SHAKE_TIME = 0.3f;
    private const float SHAKE_POWER = 14f;
    private static readonly Color LOCK_COLOR = new(0.878f, 0.353f, 0.275f, 1f);

    [SerializeField] private TerminalPopup _popup;

    [Header("Text")]
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _levelTitle;
    [SerializeField] private TMP_Text _levelDesc;
    [SerializeField] private TMP_Text _lockedText;
    [SerializeField] private RectTransform _lockIcon;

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
    private Coroutine _shakeRoutine;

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
        {
            DenyLocked();
            return;
        }

        var onStart = _onStart;
        var level = _level;
        Close();
        onStart?.Invoke(level);
    }

    // 잠긴 등급 시작: 에러음, 시작 버튼만 흔들기
    private void DenyLocked()
    {
        SoundPlayer.Play(SoundPlayer.ERROR);
        if (_shakeRoutine != null)
            StopCoroutine(_shakeRoutine);
        _shakeRoutine = StartCoroutine(Shake((RectTransform)_startItem.transform));
    }

    private IEnumerator Shake(RectTransform rect)
    {
        var origin = rect.anchoredPosition;
        var time = 0f;
        while (time < SHAKE_TIME)
        {
            var power = SHAKE_POWER * (1f - time / SHAKE_TIME);
            rect.anchoredPosition = origin + new Vector2(Mathf.Sin(time * 80f) * power, 0f);
            time += Time.unscaledDeltaTime;
            yield return null;
        }
        rect.anchoredPosition = origin;
        _shakeRoutine = null;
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
        _lockedText.color = LOCK_COLOR;

        // 자물쇠는 등급 이름 바로 앞
        _lockIcon.gameObject.SetActive(isLocked);
        if (isLocked)
        {
            var title = _levelTitle.rectTransform.anchoredPosition;
            _lockIcon.anchoredPosition = new Vector2(title.x - _levelTitle.preferredWidth * 0.5f - LOCK_GAP, title.y);
        }

        _prevArrow.SetActive(_level > GameConstants.MinSecurityLevel);
        _nextArrow.SetActive(_level < GameConstants.MaxSecurityLevel);

        // 잠겨도 눌러야 흔들리니까 막지 않음 (자물쇠, 빨간 안내로 표시)
        _startItem.SetInteractable(true);
    }
}
