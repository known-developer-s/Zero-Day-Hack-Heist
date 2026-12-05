using UnityEngine;

/// <summary>
/// 선택됐을 때 살짝 커졌다 돌아오는 연출
/// 레이아웃에 영향 없게 스케일만 씀
/// </summary>
public class SelectPunch : MonoBehaviour
{
    [SerializeField] private float _scale = 1.06f;
    [SerializeField] private float _duration = 0.15f;

    private float _timer;

    public void Play()
    {
        _timer = _duration;
        transform.localScale = Vector3.one * _scale;
    }

    private void Update()
    {
        if (_timer <= 0f)
            return;

        // timeScale 무시
        _timer -= Time.unscaledDeltaTime;

        var t = Mathf.Clamp01(1f - _timer / _duration);
        transform.localScale = Vector3.one * Mathf.Lerp(_scale, 1f, t);
    }

    private void OnDisable()
    {
        _timer = 0f;
        transform.localScale = Vector3.one;
    }
}
