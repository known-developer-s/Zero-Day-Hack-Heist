using UnityEngine;

/// <summary>
/// 씬 넘어가도 유지되는 UI (대사 창, 로그 창 등)
/// </summary>
public class UIRoot : Singleton<UIRoot>
{
    [Header("Story")]
    [SerializeField] private DialogueView _dialogueView;

    [SerializeField] private LogView _logView;

    public DialogueView DialogueView => _dialogueView;
    public LogView LogView => _logView;
}
