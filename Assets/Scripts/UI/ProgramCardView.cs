using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.Burst.CompilerServices;
using UnityEngine;
using UnityEngine.UI;

public class ProgramCardView : MonoBehaviour, IBindable<ProgramData>
{
    private const string _INT = "integrity";
    private const string _PWR = "payload";

    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _status;
    [SerializeField] private TMP_Text _hash;
    [SerializeField] private TMP_Text _int;
    [SerializeField] private TMP_Text _pwr;
    [SerializeField] private Image _border;
    [SerializeField] private Image _background;
    [SerializeField] private SelectPunch _punch;

    private ProgramData _data;
    private bool _locked = false;
    private bool _wasSelected;

    public void Bind(ProgramData data)
    {
        _data = data;
        _name.text = $"./{data.GetName()}";
        // 실행 전 파일이라 PID 대신 해시 (배포 후에는 런 시드로 PID 표시)
        _hash.text = $"├─ SHA: {data.id.ToShortHash()}";
        _int.text = $"├─ {UIText.Get(_INT)}: {data.GetInt()}";
        _pwr.text = $"└─ {UIText.Get(_PWR)}: {data.GetPayloadBonus()}";

        // TODO
        _locked = false;
    }

    // 선택: 배경 + 상태 글자, 포커스: 테두리 (둘이 겹쳐도 같이 보이게 나눔)
    public void SetState(bool isSelected, bool isFocused)
    {
        if (_locked)
        {
            _status.text = "[LOCKED]";
            _status.color = ColorPalette.TextLabel;
            _border.color = ColorPalette.LockedBorder;
            _background.color = ColorPalette.CardBackground;
            return;
        }

        _status.text = isSelected ? "[LOADED]" : "[IDLE]";
        _status.color = isSelected ? ColorPalette.Selected : ColorPalette.TextLabel;
        _background.color = isSelected ? ColorPalette.CardSelectedBackground : ColorPalette.CardBackground;

        if (isFocused)
            _border.color = ColorPalette.Highlightened;
        else
            _border.color = isSelected ? ColorPalette.Selected : ColorPalette.BorderDefault;

        if (isSelected && !_wasSelected)
            _punch.Play();

        _wasSelected = isSelected;
    }
}
