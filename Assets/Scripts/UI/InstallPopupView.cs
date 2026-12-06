using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// 설치 중 팝업 (진행바 채우고 설치 완료, 효과음)
/// Enter/Space/클릭으로 바로 채움
/// </summary>
public class InstallPopupView : MonoBehaviour
{
    private const string _INSTALLING = "installing";
    private const string _INSTALLED = "installed";

    private const int BAR_CELLS = 14;
    private const char FILLED = '■';
    private const char EMPTY = '□';
    private const float FILL_DURATION = 1.1f;
    private const float DONE_HOLD = 0.5f;

    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _item;
    [SerializeField] private TMP_Text _bar;
    [SerializeField] private PointerInput _dim;

    public bool IsOpen => _root.activeSelf;

    private bool _isSkipped;
    private int _filled;

    private void Awake()
    {
        _dim.OnClick += Skip;
        _root.SetActive(false);
    }

    public void Play(string itemName, Action onDone)
    {
        StopAllCoroutines();
        StartCoroutine(Run(itemName, onDone));
    }

    public void Skip()
    {
        _isSkipped = true;
    }

    private IEnumerator Run(string itemName, Action onDone)
    {
        _isSkipped = false;
        _filled = 0;
        _root.SetActive(true);
        _title.text = UIText.Get(_INSTALLING);
        _title.color = ColorPalette.Highlightened;
        _item.text = itemName;

        for (var t = 0f; t < FILL_DURATION && !_isSkipped; t += Time.unscaledDeltaTime)
        {
            SetBar(t / FILL_DURATION);
            yield return null;
        }

        SetBar(1f);
        _title.text = UIText.Get(_INSTALLED);
        _title.color = ColorPalette.Selected;
        SoundPlayer.Play(SoundPlayer.INSTALL);

        yield return new WaitForSecondsRealtime(DONE_HOLD);

        _root.SetActive(false);
        onDone?.Invoke();
    }

    private void SetBar(float ratio)
    {
        var filled = Mathf.RoundToInt(Mathf.Clamp01(ratio) * BAR_CELLS);

        // 칸 찰 때마다 틱 (건너뛰면 한 번만)
        if (filled > _filled)
            SoundPlayer.Play(SoundPlayer.INSTALL_TICK);
        _filled = filled;
        var dim = ColorUtility.ToHtmlStringRGB(ColorPalette.TextLabel);
        _bar.text = $"{new string(FILLED, filled)}<color=#{dim}>{new string(EMPTY, BAR_CELLS - filled)}</color>  {Mathf.RoundToInt(ratio * 100f)}%";
    }
}
