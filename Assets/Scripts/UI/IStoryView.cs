using System;

/// <summary>
/// 스토리 출력 창 공통
/// </summary>
public interface IStoryView
{
    bool IsPlaying { get; }

    void Play(DialogueEntry entry, Action onFinished);
}
