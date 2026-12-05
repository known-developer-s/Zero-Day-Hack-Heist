using System;
using UnityEngine;

/// <summary>
/// 스토리 재생
/// 재생 중에는 PlayingChanged로 씬 입력 끔
/// </summary>
public class StoryPlayer
{
    /// <summary>
    /// true 재생 시작, false 재생 끝 (static이라 꼭 구독 해제)
    /// </summary>
    public static event Action<bool> PlayingChanged;

    private readonly StoryDatabase _database;

    // Awake 순서 때문에 쓸 때 가져옴
    private DialogueView DialogueView => UIRoot.Instance.DialogueView;
    private LogView LogView => UIRoot.Instance.LogView;

    public bool IsPlaying => (DialogueView != null && DialogueView.IsPlaying) || (LogView != null && LogView.IsPlaying);

    public StoryPlayer(StoryDatabase database)
    {
        _database = database;
    }

    /// <summary>
    /// 그룹에서 대사 하나 재생
    /// 그룹 없으면 경고 찍고 바로 onFinished
    /// </summary>
    public bool Play(string groupId, Action onFinished)
    {
        return Play(groupId, StoryViewType.DIALOGUE, onFinished);
    }

    public bool Play(string groupId, StoryViewType viewType, Action onFinished)
    {
        if (IsPlaying)
        {
            Debug.LogWarning($"[Story] 이미 재생 중이라 무시함: {groupId}");
            return false;
        }

        if (!_database.Dialogues.TryGetEntry(groupId, out var entry))
        {
            Debug.LogWarning($"[Story] 대사 그룹이 없음: {groupId}");
            onFinished?.Invoke();
            return false;
        }

        if (DialogueView == null)
        {
            Debug.LogError("[Story] UIRoot에 DialogueView가 없음 (UIRoot 프리팹이 씬에 켜져 있는지 확인)");
            onFinished?.Invoke();
            return false;
        }

        PlayingChanged?.Invoke(true);

        IStoryView view = DialogueView;
        if (viewType == StoryViewType.LOG)
        {
            if (LogView != null)
                view = LogView;
            else
                Debug.LogWarning("[Story] UIRoot에 LogView가 연결 안 돼서 대사 창으로 출력");
        }

        view.Play(entry, () =>
        {
            PlayingChanged?.Invoke(false);
            onFinished?.Invoke();
        });

        return true;
    }
}
