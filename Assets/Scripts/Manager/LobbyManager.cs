using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LobbyManager : SceneManagerBase<LobbyView, LobbyInputHandler>
{
    public override void EnterScene()
    {
        _view.Initialize();
        _inputHandler.enabled = true;
    }

    /// <summary>
    /// 로비 씬을 나갈 때 호출
    /// </summary>
    public override void ExitScene()
    {
        _inputHandler.enabled = false;
    }
}
