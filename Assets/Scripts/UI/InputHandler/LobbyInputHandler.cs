using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class LobbyInputHandler : MonoBehaviour
{
    [SerializeField] private LobbyView _lobbyView;

    private GameInputActions _input;

    // 배포 키 (어느 패널에서든 동작, 패드는 Start)
    private InputAction _deployAction;

    private void Awake()
    {
        _input = new GameInputActions();

        _deployAction = new InputAction("Deploy", InputActionType.Button);
        _deployAction.AddBinding("<Keyboard>/enter");
        _deployAction.AddBinding("<Keyboard>/numpadEnter");
        _deployAction.AddBinding("<Gamepad>/start");
    }

    private void OnDestroy()
    {
        _deployAction.Dispose();
    }

    private void OnEnable()
    {
        _input.Lobby.Enable();

        _input.Lobby.Navigate.performed += OnNavigate;
        _input.Lobby.SwitchPanel.performed += OnSwitchPanel;
        _input.Lobby.Confirm.performed += OnConfirm;
        _input.Lobby.Cancel.performed += OnCancel;

        _deployAction.performed += OnDeploy;
        _deployAction.Enable();
    }

    private void OnDisable()
    {
        _input.Lobby.Navigate.performed -= OnNavigate;
        _input.Lobby.SwitchPanel.performed -= OnSwitchPanel;
        _input.Lobby.Confirm.performed -= OnConfirm;
        _input.Lobby.Cancel.performed -= OnCancel;

        _input.Lobby.Disable();

        _deployAction.performed -= OnDeploy;
        _deployAction.Disable();
    }

    private void OnNavigate(InputAction.CallbackContext ctx)
    {
        var value = ctx.ReadValue<Vector2>();
        if (value.y is var y && y != 0)
            _lobbyView.OnNavigate(y > 0 ? -1 : 1);
    }

    private void OnSwitchPanel(InputAction.CallbackContext ctx)
    {
        var value = ctx.ReadValue<Vector2>();
        if (value.x is var x && x != 0)
            _lobbyView.OnSwitchPanel(x > 0 ? 1 : -1);
    }

    private void OnConfirm(InputAction.CallbackContext ctx)
    {
        // 엔터는 배포 키로만 씀
        if (ctx.control is KeyControl key && (key.keyCode == Key.Enter || key.keyCode == Key.NumpadEnter))
            return;

        _lobbyView.OnConfirm();
    }

    private void OnDeploy(InputAction.CallbackContext ctx)
    {
        _lobbyView.OnDeployKey();
    }

    private void OnCancel(InputAction.CallbackContext ctx)
    {
        _lobbyView.OnCancel();
    }
}
