using System;
using UnityEngine;

public enum BuildTutorialStep
{
    NONE,
    PROGRAM,    // 프로그램 선택
    MODULE,     // 모듈 선택
    DEPLOY,     // 배포
}

/// <summary>
/// 빌드 씬 튜토리얼
/// 선택 상태로 단계를 정하고 단계마다 힌트 한 줄씩 띄움
/// 패널 잠금은 LobbyView가 Step 보고 처리
/// </summary>
public class BuildTutorial : MonoBehaviour
{
    [SerializeField] private HintView _hint;

    [Header("Anchor (말풍선이 덮을 라벨)")]
    [SerializeField] private RectTransform _programAnchor;
    [SerializeField] private RectTransform _moduleAnchor;
    [SerializeField] private RectTransform _deployAnchor;

    public BuildTutorialStep Step { get; private set; } = BuildTutorialStep.NONE;
    public bool IsActive => _entry != null;

    // 배포 전까지는 잠금 (설정, 종료, 패널 이동)
    public bool IsLocked => IsActive && Step != BuildTutorialStep.DEPLOY;

    public event Action<BuildTutorialStep> OnStepChanged;

    private DialogueEntry _entry;

    // 모듈 단계에서 공격형 없이 슬롯 다 찼을 때
    private bool _needAttack;
    private string _needAttackLine;

    public void Begin(DialogueEntry entry)
    {
        _entry = entry;
        Step = BuildTutorialStep.NONE;
    }

    /// <summary>
    /// 선택이 바뀔 때마다 호출
    /// </summary>
    public void Refresh(bool hasProgram, bool isDeployable, bool needAttack, string needAttackLine)
    {
        if (!IsActive)
            return;

        var next = !hasProgram ? BuildTutorialStep.PROGRAM
            : !isDeployable ? BuildTutorialStep.MODULE
            : BuildTutorialStep.DEPLOY;

        var nextNeedAttack = needAttack && next == BuildTutorialStep.MODULE;
        if (next == Step && nextNeedAttack == _needAttack)
            return;

        var isStepChanged = next != Step;
        Step = next;
        _needAttack = nextNeedAttack;
        _needAttackLine = needAttackLine;
        ShowStep();

        if (isStepChanged)
            OnStepChanged?.Invoke(Step);
    }

    public void Finish()
    {
        _entry = null;
        Step = BuildTutorialStep.NONE;
        _needAttack = false;
        _hint.Hide();
    }

    private void ShowStep()
    {
        // 단계 순서대로 대사 한 줄씩 (모자라면 마지막 줄)
        var index = Mathf.Min((int)Step - 1, _entry.LineCount - 1);
        var language = SettingManager.Instance.Language;

        var speaker = _entry.GetLineColor(index);

        // 공격형 빠졌으면 모듈 단계 대사 대신 경고
        var line = _needAttack ? _needAttackLine : _entry.GetLine(index, language);
        _hint.Show(line, speaker, GetAnchor(Step));
    }

    private RectTransform GetAnchor(BuildTutorialStep step)
    {
        return step switch
        {
            BuildTutorialStep.PROGRAM => _programAnchor,
            BuildTutorialStep.MODULE => _moduleAnchor,
            _ => _deployAnchor,
        };
    }
}
