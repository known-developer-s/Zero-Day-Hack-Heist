using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 전투 오른쪽 적 정보 패널 (레이어 고를 때만 열림)
/// 줄 누르면 자세히 팝업
/// </summary>
public class EnemyInfoPanelView : MonoBehaviour
{
    private const string _TITLE = "enemy_info";
    private const float PANEL_SPEED = 14f;

    [SerializeField] private RectTransform _panel;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private RectTransform _rowParent;
    [SerializeField] private EnemyRowView _rowTemplate;
    [SerializeField] private EnemyDetailPopup _detail;
    [SerializeField] private float _openX = 0f;
    [SerializeField] private float _closedX = 600f;

    public bool IsDetailOpen => _detail.IsOpen;
    public bool IsOpen => _isOpen;

    private readonly List<EnemyRowView> _rows = new();
    private Func<ProgramModel, string> _getName;
    private bool _isOpen;
    private int _focus = -1;

    private void Awake()
    {
        _rowTemplate.gameObject.SetActive(false);
        _panel.anchoredPosition = new Vector2(_closedX, _panel.anchoredPosition.y);
    }

    private void Update()
    {
        var target = _isOpen ? _openX : _closedX;
        var pos = _panel.anchoredPosition;
        if (Mathf.Abs(pos.x - target) < 0.5f)
            return;

        pos.x = Mathf.Lerp(pos.x, target, Time.deltaTime * PANEL_SPEED);
        _panel.anchoredPosition = pos;
    }

    public void SetOpen(bool isOpen, bool instant = false)
    {
        _isOpen = isOpen;
        if (isOpen)
            Refresh();
        else
            SetFocus(-1);

        if (instant)
            _panel.anchoredPosition = new Vector2(isOpen ? _openX : _closedX, _panel.anchoredPosition.y);
    }

    /// <summary>
    /// 전투 시작할 때 적 목록
    /// </summary>
    public void Bind(IReadOnlyList<ProgramModel> enemies, Func<ProgramModel, string> getName)
    {
        _getName = getName;
        _title.text = UIText.Get(_TITLE);
        _detail.Close();

        while (_rows.Count < enemies.Count)
            AddRow();

        for (int i = 0, iMax = _rows.Count; i < iMax; i++)
        {
            var hasEnemy = i < enemies.Count;
            _rows[i].gameObject.SetActive(hasEnemy);
            if (hasEnemy)
                _rows[i].Bind(enemies[i], getName(enemies[i]));
        }

        SetFocus(-1);
    }

    /// <summary>
    /// 무결성, 상태이상 바뀌면 (열려 있는 팝업도 같이)
    /// </summary>
    public void Refresh()
    {
        for (int i = 0, iMax = _rows.Count; i < iMax; i++)
        {
            if (_rows[i].gameObject.activeSelf)
                _rows[i].Refresh();
        }

        if (_detail.IsOpen)
            _detail.Refresh();
    }

    public void CloseDetail()
    {
        _detail.Close();
    }

    private void AddRow()
    {
        var row = Instantiate(_rowTemplate, _rowParent);
        var index = _rows.Count;
        row.OnClick += () => OpenDetail(index);
        row.OnHover += () => SetFocus(index);
        _rows.Add(row);
    }

    private void OpenDetail(int index)
    {
        if (_rows[index].Program != null)
            OpenDetail(_rows[index].Program);
    }

    /// <summary>
    /// 적 자세히 팝업 (패널 줄, 전투 필드 적 네모 클릭)
    /// </summary>
    public void OpenDetail(ProgramModel program)
    {
        if (_getName == null)
            return;

        SoundPlayer.Play(SoundPlayer.SELECT);
        _detail.Show(program, _getName(program));
    }

    private void SetFocus(int index)
    {
        _focus = index;
        for (int i = 0, iMax = _rows.Count; i < iMax; i++)
        {
            _rows[i].SetFocus(i == _focus);
        }
    }
}
