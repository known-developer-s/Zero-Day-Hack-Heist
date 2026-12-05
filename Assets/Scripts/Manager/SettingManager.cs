using UnityEngine;

public class SettingManager : Singleton<SettingManager>
{
    private const string PREF_SHOW_TUTORIAL = "show_tutorial";

    public LANGUAGE Language => _currentLanguage;
    private LANGUAGE _currentLanguage = LANGUAGE.Ko;

    /// <summary>
    /// 튜토리얼 다시 보기 (한 번 보면 꺼짐)
    /// </summary>
    public bool ShowTutorial => PlayerPrefs.GetInt(PREF_SHOW_TUTORIAL, 0) == 1;

    public void SetShowTutorial(bool isOn)
    {
        PlayerPrefs.SetInt(PREF_SHOW_TUTORIAL, isOn ? 1 : 0);
        PlayerPrefs.Save();
    }
}
