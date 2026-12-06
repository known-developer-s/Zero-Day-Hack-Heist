using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// 런 씬 바깥 UI 입력 (팝업, 노드 화면, 보상, 실패)
/// 방향키 칸 이동, Enter/Space 실행, I 모듈 설명
/// 전투 입력은 BattleView 쪽
/// </summary>
public class RunInputHandler : MonoBehaviour
{
    [SerializeField] private RunHudView _hud;
    [SerializeField] private RunManager _runManager;

    private GameInputActions _input;

    // 모듈 설명 키 (패드는 Select)
    private InputAction _infoAction;

    // 전투 모듈 패널 열기/닫기 (패드는 LB)
    private InputAction _panelAction;

    private void Awake()
    {
        _input = new GameInputActions();

        _infoAction = new InputAction("Info", InputActionType.Button);
        _infoAction.AddBinding("<Keyboard>/i");
        _infoAction.AddBinding("<Gamepad>/select");

        _panelAction = new InputAction("Panel", InputActionType.Button);
        _panelAction.AddBinding("<Keyboard>/tab");
        _panelAction.AddBinding("<Gamepad>/leftShoulder");
    }

    private void OnDestroy()
    {
        _infoAction.Dispose();
        _panelAction.Dispose();
    }

    private void OnEnable()
    {
        _input.Lobby.Enable();

        _input.Lobby.Navigate.performed += OnNavigate;
        _input.Lobby.SwitchPanel.performed += OnSwitch;
        _input.Lobby.Confirm.performed += OnConfirm;
        _input.Lobby.Cancel.performed += OnCancel;

        _infoAction.performed += OnInfo;
        _infoAction.Enable();

        _panelAction.performed += OnPanel;
        _panelAction.Enable();
    }

    private void OnDisable()
    {
        _input.Lobby.Navigate.performed -= OnNavigate;
        _input.Lobby.SwitchPanel.performed -= OnSwitch;
        _input.Lobby.Confirm.performed -= OnConfirm;
        _input.Lobby.Cancel.performed -= OnCancel;

        _input.Lobby.Disable();

        _infoAction.performed -= OnInfo;
        _infoAction.Disable();

        _panelAction.performed -= OnPanel;
        _panelAction.Disable();
    }

    private void OnNavigate(InputAction.CallbackContext ctx)
    {
        var value = ctx.ReadValue<Vector2>();
        if (value.y == 0)
            return;

        var direction = value.y > 0 ? -1 : 1;
        if (TerminalPopup.IsAnyOpen)
            _hud.OnNavigate(direction);
        else
            _runManager.OnVertical(direction);
    }

    private void OnSwitch(InputAction.CallbackContext ctx)
    {
        var value = ctx.ReadValue<Vector2>();
        if (value.x == 0)
            return;

        var direction = value.x > 0 ? 1 : -1;
        if (TerminalPopup.IsAnyOpen)
            _hud.OnSwitch(direction);
        else
            _runManager.OnHorizontal(direction);
    }

    private void OnConfirm(InputAction.CallbackContext ctx)
    {
        if (_hud.TryConfirm())
            return;

        // 엔터는 진행, 나머지(스페이스, 패드)는 구매/선택
        if (ctx.control is KeyControl key && (key.keyCode == Key.Enter || key.keyCode == Key.NumpadEnter))
            _runManager.OnEnterKey();
        else
            _runManager.OnSpaceKey();
    }

    private void OnInfo(InputAction.CallbackContext ctx)
    {
        if (!TerminalPopup.IsAnyOpen)
            _runManager.OnInfoKey();
    }

    private void OnPanel(InputAction.CallbackContext ctx)
    {
        if (!TerminalPopup.IsAnyOpen)
            _runManager.OnTabKey();
    }

    private void OnCancel(InputAction.CallbackContext ctx)
    {
        // 패널 안에 들어가 있으면 나오기만
        if (!TerminalPopup.IsAnyOpen && _runManager.OnCancelKey())
            return;

        _hud.OnCancel();
    }
}
