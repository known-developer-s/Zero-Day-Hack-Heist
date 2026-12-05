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

    public static string GetDisplayName()
    {
#if STEAMWORKS_NET
        if (SteamManager.Initialized)
            return SteamFriends.GetPersonaName();
#endif
        return UNKNOWN;
    }
}
