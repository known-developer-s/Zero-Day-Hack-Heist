using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 빌드 씬 프로그램 탭 (이름만 크게)
/// 고른 프로그램은 크게 노랑, 아래에 무결성 | 공격력 줄
/// </summary>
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
    [SerializeField] private RectTransform _rect;

    [Header("Size")]
    [SerializeField] private float _selectedSize = 84f;
    [SerializeField] private float _normalSize = 42f;

    [Header("Color")]
    [SerializeField] private Color _selectedColor = new(0.91f, 1f, 0.23f, 1f);
    [SerializeField] private Color _focusColor = new(0.93f, 0.9f, 0.86f, 1f);
    [SerializeField] private Color _normalColor = new(0.43f, 0.39f, 0.41f, 1f);

    private ProgramData _data;
    private bool _wasSelected;

    public void Bind(ProgramData data)
    {
        _data = data;
        _name.text = data.GetName();

        var label = ColorUtility.ToHtmlStringRGB(ColorPalette.TextLabel);
        var pwr = ColorUtility.ToHtmlStringRGB(ColorPalette.TextPwr);
        _int.text = $"<color=#{label}>{UIText.Get(_INT)}</color> {data.GetInt()}    "
            + $"<color=#{label}>{UIText.Get(_PWR)}</color> <color=#{pwr}>{data.GetPayloadBonus()}</color>";
        _int.gameObject.SetActive(false);

        SetState(false, false);
    }

    // 선택: 크게 노랑 + 수치 줄, 포커스: 밝은 글자
    public void SetState(bool isSelected, bool isFocused)
    {
        _border.color = Color.clear;
        _background.color = Color.clear;

        _name.fontSize = isSelected ? _selectedSize : _normalSize;
        if (isSelected)
            _name.color = _selectedColor;
        else
            _name.color = isFocused ? _focusColor : _normalColor;

        _int.gameObject.SetActive(isSelected);
        FitWidth();

        if (isSelected && !_wasSelected)
            _punch.Play();

        _wasSelected = isSelected;
    }

    // 이름 길이에 맞춰 탭 폭 조절
    private void FitWidth()
    {
        _name.ForceMeshUpdate();
        _rect.sizeDelta = new Vector2(_name.preferredWidth, _rect.sizeDelta.y);

        // 크기만 바뀌면 탭 줄이 다시 안 맞춰져서 겹침
        if (_rect.parent is RectTransform parent)
            LayoutRebuilder.MarkLayoutForRebuild(parent);
    }
}
