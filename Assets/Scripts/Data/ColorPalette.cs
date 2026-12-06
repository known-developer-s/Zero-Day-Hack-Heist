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

    [Header("Battle Log")]
    [SerializeField] Color _logAlly = new(0.4f, 0.8f, 1f, 1f);
    [SerializeField] Color _logEnemy = new(1f, 0.45f, 0.35f, 1f);
    [SerializeField] Color _logModule = new(1f, 0.85f, 0.3f, 1f);
    [SerializeField] Color _logDamage = new(1f, 0.15f, 0.35f, 1f);
    [SerializeField] Color _logHeal = new(0.45f, 0.95f, 0.55f, 1f);

    [Header("Story Log Tag")]
    // 스토리 로그의 <red> 같은 우리 태그 색
    [SerializeField] Color _storyRed = new(1f, 0.35f, 0.3f, 1f);

    [Header("Speaker Colors")]
    [SerializeField] Color _speakerSystem = Color.white;
    [SerializeField] Color _speakerPlayer = new(0.35f, 0.85f, 1f, 1f);
    [SerializeField] Color _speakerRed = new(1f, 0.35f, 0.35f, 1f);
    [SerializeField] Color _speakerGreen = new(0.4f, 0.9f, 0.5f, 1f);

    [Header("Module Type")]
    [SerializeField] Color _moduleAttack = new(1f, 0.45f, 0.35f, 1f);
    [SerializeField] Color _moduleSupport = new(0.4f, 0.8f, 1f, 1f);

    [Header("Story Panel")]
    [SerializeField] Color _storyBackground = new(0.035f, 0.055f, 0.045f, 0.97f);
    [SerializeField] Color _outlineSystem = new(0.6f, 0.65f, 0.62f, 0.8f);
    [SerializeField] Color _outlinePlayer = new(0.35f, 0.85f, 1f, 0.8f);
    [SerializeField] Color _outlineRed = new(1f, 0.35f, 0.35f, 0.8f);
    [SerializeField] Color _outlineGreen = new(0.4f, 0.9f, 0.5f, 0.8f);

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

    public static Color StoryBackground => Instance._storyBackground;
    public static Color TextInt => Instance._textInt;
    public static Color TextPwr => Instance._textPwr;

    public static Color LogAlly => Instance._logAlly;
    public static Color LogEnemy => Instance._logEnemy;
    public static Color LogModule => Instance._logModule;
    public static Color LogDamage => Instance._logDamage;
    public static Color LogHeal => Instance._logHeal;
    public static Color StoryRed => Instance._storyRed;

    /// <summary>
    /// 모듈 아이콘 색 (공격형, 서포트형)
    /// </summary>
    public static Color GetModuleTypeColor(CommandType type)
    {
        return type == CommandType.Attack ? Instance._moduleAttack : Instance._moduleSupport;
    }

    /// <summary>
    /// 대사 창, 말풍선 테두리 (화자별)
    /// </summary>
    public static Color GetSpeakerOutlineColor(SpeakerColor speaker)
    {
        return speaker switch
        {
            SpeakerColor.PLAYER => Instance._outlinePlayer,
            SpeakerColor.RED_OBSERVER => Instance._outlineRed,
            SpeakerColor.GREEN_OBSERVER => Instance._outlineGreen,
            _ => Instance._outlineSystem,
        };
    }

    public static Color GetSpeakerColor(SpeakerColor speaker)
    {
        return speaker switch
        {
            SpeakerColor.PLAYER => Instance._speakerPlayer,
            SpeakerColor.RED_OBSERVER => Instance._speakerRed,
            SpeakerColor.GREEN_OBSERVER => Instance._speakerGreen,
            _ => Instance._speakerSystem,
        };
    }
}
