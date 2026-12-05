using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 섹터 진입 화면
/// 이번 섹터 진행 위치, 방해 표시
/// </summary>
public class SectorEntryView : MonoBehaviour
{
    private const string _SECTOR = "sector";
    private const string _NODE_BATTLE = "node_battle";
    private const string _NODE_BOSS = "node_boss";
    private const string _ENTER = "enter";

    [SerializeField] private GameObject _root;

    [Header("Text")]
    [SerializeField] private TMP_Text _sectorTitle;
    [SerializeField] private TMP_Text[] _nodeTexts;     // 왼쪽부터 3개
    [SerializeField] private TMP_Text _hinderText;

    [Header("Button")]
    [SerializeField] private Button _enterButton;
    [SerializeField] private TMP_Text _enterLabel;

    private Action _onEnter;

    private void Awake()
    {
        _enterButton.onClick.AddListener(OnClickEnter);
        _root.SetActive(false);
    }

    /// <param name="hinderLabel">이번 섹터 방해 설명 (없으면 빈 문자열)</param>
    public void Show(int sector, int nodeIndex, string hinderLabel, Action onEnter)
    {
        _onEnter = onEnter;

        _sectorTitle.text = $"{UIText.Get(_SECTOR)} {sector}";
        _enterLabel.text = UIText.Get(_ENTER);

        _hinderText.gameObject.SetActive(!string.IsNullOrEmpty(hinderLabel));
        _hinderText.text = hinderLabel;

        // 지난 칸은 흐리게, 현재 칸은 하이라이트
        for (int i = 0, iMax = _nodeTexts.Length; i < iMax; i++)
        {
            var isBoss = i == RunFlow.BOSS_NODE_INDEX;
            _nodeTexts[i].text = isBoss ? UIText.Get(_NODE_BOSS) : $"{UIText.Get(_NODE_BATTLE)} {i + 1}";

            if (i < nodeIndex)
                _nodeTexts[i].color = ColorPalette.TextLabel;
            else if (i == nodeIndex)
                _nodeTexts[i].color = ColorPalette.Highlightened;
            else
                _nodeTexts[i].color = ColorPalette.DefaultText;
        }

        _root.SetActive(true);
    }

    public void Hide()
    {
        _root.SetActive(false);
        _onEnter = null;
    }

    /// <summary>
    /// 키보드 확인 키에서도 호출
    /// </summary>
    public void Confirm()
    {
        if (_root.activeSelf)
            OnClickEnter();
    }

    private void OnClickEnter()
    {
        var onEnter = _onEnter;
        Hide();
        onEnter?.Invoke();
    }
}
