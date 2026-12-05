using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 패배 화면 (프로그램 강제 종료)
/// </summary>
public class RunFailView : MonoBehaviour
{
    private const string _SEG_FAULT = "seg_fault";
    private const string _FORCE_QUIT = "force_quit";
    private const string _REACHED = "reached";
    private const string _KILLS = "kills";
    private const string ENTER_FORMAT = "[Enter] {0}";

    [SerializeField] private GameObject _root;

    [Header("Text")]
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _summary;

    [Header("Button")]
    [SerializeField] private Button _quitButton;
    [SerializeField] private TMP_Text _quitLabel;

    public bool IsOpen => _root.activeSelf;

    private Action _onQuit;

    private void Awake()
    {
        _quitButton.onClick.AddListener(Confirm);
        _root.SetActive(false);
    }

    public void Show(int sector, int nodeIndex, RunState run, Action onQuit)
    {
        _onQuit = onQuit;

        _title.text = $"<color=#FF5A5A>{UIText.Get(_SEG_FAULT)}</color>";
        _summary.text = $"core dumped at /aegis/sector_{sector:00}/node_{nodeIndex + 1}\n\n"
            + $"{UIText.Get(_REACHED)}  sector {sector:00}    {UIText.Get(_KILLS)}  {run.Kills}    +{run.EarnedChips} CR";
        _quitLabel.text = string.Format(ENTER_FORMAT, UIText.Get(_FORCE_QUIT));

        _root.SetActive(true);
    }

    public void Confirm()
    {
        if (!_root.activeSelf)
            return;

        // 확인 창에서 아니오 누르면 이 화면으로 돌아와야 해서 닫지 않음
        _onQuit?.Invoke();
    }
}
