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
        EnterScene();
    }

    protected virtual void OnDestroy()
    {
        ExitScene();
    }

    public virtual void EnterScene()
    {
        _inputHandler.enabled = true;
    }

    public virtual void ExitScene()
    {
        // 씬 종료 시 파괴 순서가 정해져 있지 않아서 입력 핸들러가 먼저 파괴됐을 수 있음
        if (_inputHandler != null)
            _inputHandler.enabled = false;
    }
}
