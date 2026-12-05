using UnityEngine.SceneManagement;

/// <summary>
/// 씬 이름, 씬 전환
/// Build Settings 순서랑 맞출 것
/// </summary>
public static class SceneLoader
{
    public const string MAIN_MENU = "0.MainMenu";
    public const string BUILD = "1.BuildScene";
    public const string RUN = "2.RunScene";

    public static void Load(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }
}
