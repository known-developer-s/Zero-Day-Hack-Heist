using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 메인 메뉴 입력 (로비 입력 맵 같이 씀)
/// </summary>
public class MainMenuInputHandler : MonoBehaviour
{
    [SerializeField] private MainMenuView _mainMenuView;

    private GameInputActions _input;

    private void Awake()
    {
        _input = new GameInputActions();
    }

    private void OnEnable()
    {
        _input.Lobby.Enable();

        _input.Lobby.Navigate.performed += OnNavigate;
        _input.Lobby.SwitchPanel.performed += OnSwitch;
        _input.Lobby.Confirm.performed += OnConfirm;
        _input.Lobby.Cancel.performed += OnCancel;
    }

    private void OnDisable()
    {
        _input.Lobby.Navigate.performed -= OnNavigate;
        _input.Lobby.SwitchPanel.performed -= OnSwitch;
        _input.Lobby.Confirm.performed -= OnConfirm;
        _input.Lobby.Cancel.performed -= OnCancel;

        _input.Lobby.Disable();
    }

    private void OnNavigate(InputAction.CallbackContext ctx)
    {
        var value = ctx.ReadValue<Vector2>();
        if (value.y is var y && y != 0)
            _mainMenuView.OnNavigate(y > 0 ? -1 : 1);
    }

    private void OnSwitch(InputAction.CallbackContext ctx)
    {
        var value = ctx.ReadValue<Vector2>();
        if (value.x is var x && x != 0)
            _mainMenuView.OnSwitch(x > 0 ? 1 : -1);
    }

    private void OnConfirm(InputAction.CallbackContext ctx)
    {
        _mainMenuView.OnConfirm();
    }

    private void OnCancel(InputAction.CallbackContext ctx)
    {
        _mainMenuView.OnCancel();
    }
}
