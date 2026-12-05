using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 바탕화면 상단 바 (사용자@OS, 시계, 전원)
/// </summary>
public class TopBarView : MonoBehaviour
{
    private const string OS_NAME = "null-os";
    private const string CLOCK_FORMAT = "HH:mm";

    [SerializeField] private TMP_Text _userName;
    [SerializeField] private TMP_Text _clock;
    [SerializeField] private DesktopIconView _power;

    public DesktopIconView Power => _power;

    private int _lastMinute = -1;

    private void Awake()
    {
        _userName.text = $"{PlayerProfile.GetDisplayName()}@{OS_NAME}";
    }

    private void Update()
    {
        // 분이 바뀔 때만 갱신
        var now = DateTime.Now;
        if (now.Minute == _lastMinute)
            return;

        _lastMinute = now.Minute;
        _clock.text = now.ToString(CLOCK_FORMAT);
    }
}
