#if STEAMWORKS_NET
using Steamworks;
#endif

/// <summary>
/// 플레이어 표시 이름
/// Steamworks.NET 붙이고 STEAMWORKS_NET 심볼 켜면 스팀 이름, 아니면 unknown
/// </summary>
public static class PlayerProfile
{
    private const string UNKNOWN = "unknown";

    // 대사 데이터 nickname에 이 값을 쓰면 플레이어 이름으로 바뀜
    public const string PLAYER_TOKEN = "{player}";

    public static string GetDisplayName()
    {
#if STEAMWORKS_NET
        if (SteamManager.Initialized)
            return SteamFriends.GetPersonaName();
#endif
        return UNKNOWN;
    }

    /// <summary>
    /// 대사 화자 이름 ({player}는 플레이어 이름으로)
    /// </summary>
    public static string ResolveSpeaker(string nickname)
    {
        if (nickname == PLAYER_TOKEN)
            return GetDisplayName();

        return nickname;
    }
}
