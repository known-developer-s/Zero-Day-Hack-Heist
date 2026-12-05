using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName= "ColorPalette", menuName ="Breach/ColorPalette")]
public class ColorPalette : ScriptableObject
{
    [Header("Card background")]
    [SerializeField] Color _cardBackground;
    [SerializeField] Color _cardSelectedBackground = new(0.07f, 0.2f, 0.11f, 1f);
    [SerializeField] Color _patchBackground;

    [Header("Border Colors")]
    [SerializeField] Color _borderDefault;
    [SerializeField] Color _borderSelected;
    [SerializeField] Color _borderHighlightened;
    [SerializeField] Color _borderLocked;

    [Header("Text Colors")]
    [SerializeField] Color _defaultText;
    [SerializeField] Color _textLabel;
    [SerializeField] Color _textMetaInfo;
    [SerializeField] Color _textInt;
    [SerializeField] Color _textPwr;

    [Header("Speaker Colors")]
    [SerializeField] Color _speakerSystem = Color.white;
    [SerializeField] Color _speakerRed = new(1f, 0.35f, 0.35f, 1f);
    [SerializeField] Color _speakerGreen = new(0.4f, 0.9f, 0.5f, 1f);

    static ColorPalette _instance;
    private static ColorPalette Instance
    {
        get
        {
            if(_instance == null)
            {
                _instance = Resources.Load<ColorPalette>("ColorPalette");
            }

            return _instance;
        }
    }

    public static Color CardBackground => Instance._cardBackground;
    public static Color CardSelectedBackground => Instance._cardSelectedBackground;
    public static Color Selected => Instance._borderSelected;
    public static Color Highlightened => Instance._borderHighlightened;
    public static Color BorderDefault => Instance._borderDefault;
    public static Color LockedBorder => Instance._borderLocked;
    public static Color DefaultText => Instance._defaultText;
    public static Color TextLabel => Instance._textLabel;

    public static Color GetSpeakerColor(SpeakerColor speaker)
    {
        return speaker switch
        {
            SpeakerColor.RED_OBSERVER => Instance._speakerRed,
            SpeakerColor.GREEN_OBSERVER => Instance._speakerGreen,
            _ => Instance._speakerSystem,
        };
    }
}
