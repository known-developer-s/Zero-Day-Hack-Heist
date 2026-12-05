using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 승리 후 성장 화면
/// TODO: 모듈/패치/회복 3택 1
/// </summary>
public class RewardView : MonoBehaviour
{
    private const string _CONTINUE = "continue";

    [SerializeField] private GameObject _root;

    [Header("Button")]
    [SerializeField] private Button _continueButton;
    [SerializeField] private TMP_Text _continueLabel;

    private Action _onContinue;

    private void Awake()
    {
        _continueButton.onClick.AddListener(OnClickContinue);
        _root.SetActive(false);
    }

    public void Show(Action onContinue)
    {
        _onContinue = onContinue;
        _continueLabel.text = UIText.Get(_CONTINUE);
        _root.SetActive(true);
    }

    public void Hide()
    {
        _root.SetActive(false);
        _onContinue = null;
    }

    public void Confirm()
    {
        if (_root.activeSelf)
            OnClickContinue();
    }

    private void OnClickContinue()
    {
        var onContinue = _onContinue;
        Hide();
        onContinue?.Invoke();
    }
}
