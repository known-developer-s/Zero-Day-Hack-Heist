using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 간단한 효과음 재생 (Resources/Sound에서 로드)
/// TODO: 볼륨 설정, 사운드 매니저로 교체
/// </summary>
public static class SoundPlayer
{
    public const string ERROR = "sfx_error";
    public const string SELECT = "sfx_select";
    public const string TYPE = "sfx_type";

    private const string SOUND_PATH = "Sound/";

    private static AudioSource _source;
    private static readonly Dictionary<string, AudioClip> _clips = new();

    public static void Play(string id)
    {
        var clip = GetClip(id);
        if (clip == null)
            return;

        GetSource().PlayOneShot(clip);
    }

    private static AudioClip GetClip(string id)
    {
        if (_clips.TryGetValue(id, out var clip))
            return clip;

        clip = Resources.Load<AudioClip>(SOUND_PATH + id);
        if (clip == null)
            Debug.LogWarning($"[Sound] 효과음 없음: Resources/{SOUND_PATH}{id}");

        _clips[id] = clip;
        return clip;
    }

    // 씬이 바뀌어도 소리가 끊기지 않게 따로 유지
    private static AudioSource GetSource()
    {
        if (_source != null)
            return _source;

        var go = new GameObject("[System]SoundPlayer");
        Object.DontDestroyOnLoad(go);
        _source = go.AddComponent<AudioSource>();
        _source.playOnAwake = false;
        return _source;
    }
}
