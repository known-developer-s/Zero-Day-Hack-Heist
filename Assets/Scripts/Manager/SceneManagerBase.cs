using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class SceneManagerBase<TView, TInput> : MonoBehaviour
    where TView : MonoBehaviour
    where TInput : MonoBehaviour
{
    [Header("Core")]
    [SerializeField] protected TView _view;
    [SerializeField] protected TInput _inputHandler;

    protected virtual void Start()
    {
        // 스토리 재생 중에는 씬 입력 끔
        StoryPlayer.PlayingChanged += OnStoryPlayingChanged;
        EnterScene();
    }

    protected virtual void OnDestroy()
    {
        // static 이벤트라 꼭 해제
        StoryPlayer.PlayingChanged -= OnStoryPlayingChanged;
        ExitScene();
    }

    private void OnStoryPlayingChanged(bool isPlaying)
    {
        if (_inputHandler != null)
            _inputHandler.enabled = !isPlaying;
    }

    public virtual void EnterScene()
    {
        _inputHandler.enabled = true;
    }

    public virtual void ExitScene()
    {
        // 씬 종료 때 핸들러가 먼저 파괴될 수 있음
        if (_inputHandler != null)
            _inputHandler.enabled = false;
    }
}
