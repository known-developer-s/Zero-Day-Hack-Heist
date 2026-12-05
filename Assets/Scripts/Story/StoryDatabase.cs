using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스토리 데이터 로드 및 조회
/// </summary>
public class StoryDatabase
{
    private const string DIALOGUE_PATH = "StoryData/DialogueData";
    private const string STORY_EVENT_PATH = "StoryData/StoryEventData";

    public DialogueManager Dialogues => _dialogues;
    private DialogueManager _dialogues;

    public StoryEventSelector Events => _events;
    private StoryEventSelector _events;

    /// <summary>
    /// 스토리용 난수
    /// </summary>
    public IRandom Random => _random;
    private IRandom _random;

    public void Load(ulong seed)
    {
        _random = new SeededRandom(seed);

        var errors = new List<ParseError>();

        var table = DialogueCsvParser.Parse(LoadText(DIALOGUE_PATH), errors);
        LogErrors(DIALOGUE_PATH, errors);

        errors.Clear();
        var rules = StoryEventCsvParser.Parse(LoadText(STORY_EVENT_PATH), errors);

        _dialogues = new DialogueManager(table, _random);
        _events = new StoryEventSelector(rules);

        _events.FindMissingGroups(_dialogues, errors);
        LogErrors(STORY_EVENT_PATH, errors);

        Debug.Log($"[Story] Loaded: 대사 그룹 {table.GroupCount}개, 스토리 규칙 {_events.RuleCount}개");
    }

    private static string LoadText(string path)
    {
        var asset = Resources.Load<TextAsset>(path);
        if (asset == null)
        {
            Debug.LogError($"[Story] 파일 없음: Resources/{path}.csv");
            return string.Empty;
        }

        return asset.text;
    }

    private static void LogErrors(string path, List<ParseError> errors)
    {
        for (int i = 0, iMax = errors.Count; i < iMax; i++)
        {
            if (errors[i].IsWarning)
                Debug.LogWarning($"[Story] {path} {errors[i]}");
            else
                Debug.LogError($"[Story] {path} {errors[i]}");
        }
    }
}
