/// <summary>
/// 대사 출력 방식 (CSV type 컬럼)
/// SEQ 순서대로, POOL 랜덤
/// </summary>
public enum DialogueType
{
    OPENING_SEQ,
    OPENING_POOL,
    FAIL_POOL,
    CLEAR_SEQ,
    CLEAR_POOL,
    OBSERVER_SEQ,
    OBSERVER_POOL,
    TUTORIAL_SEQ,
    BOOT_SEQ,
    MAIN_INTRO_SEQ,
}

public static class DialogueTypeExtensions
{
    public static bool IsSequence(this DialogueType type)
    {
        return type switch
        {
            DialogueType.OPENING_SEQ => true,
            DialogueType.CLEAR_SEQ => true,
            DialogueType.OBSERVER_SEQ => true,
            DialogueType.TUTORIAL_SEQ => true,
            DialogueType.BOOT_SEQ => true,
            DialogueType.MAIN_INTRO_SEQ => true,
            _ => false,
        };
    }
}
