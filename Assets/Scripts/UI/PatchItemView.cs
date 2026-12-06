using System.Collections;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PatchItemView : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _desc;
    [SerializeField] private RectTransform _rectTransform;
    [SerializeField] private LayoutElement _layoutElement;
    [SerializeField] private Image _background;

    // 풀에서 돌아올 때 원래 배경색으로
    private Color _defaultColor;
    private bool _hasDefault;

    private const float SHAKE_TIME = 0.3f;
    private const float SHAKE_POWER = 12f;

    private Coroutine _shakeRoutine;
    private Vector2 _descBasePos;

#if UNITY_EDITOR
   [SerializeField] private string _test;

    public void Awake()
    {
        SetDesc();
    }

    public void SetDesc()
    {
        _desc.text = _test;
        SetSize();
    }
#endif

    /// <summary>
    /// 좌우로 흔들기 (못 넣는 패치)
    /// </summary>
    public void Shake()
    {
        if (_shakeRoutine != null)
            StopShake();
        _shakeRoutine = StartCoroutine(ShakeRoutine());
    }

    private IEnumerator ShakeRoutine()
    {
        var rect = _desc.rectTransform;
        _descBasePos = rect.anchoredPosition;
        var time = 0f;
        while (time < SHAKE_TIME)
        {
            var power = SHAKE_POWER * (1f - time / SHAKE_TIME);
            rect.anchoredPosition = _descBasePos + new Vector2(Mathf.Sin(time * 80f) * power, 0f);
            time += Time.unscaledDeltaTime;
            yield return null;
        }
        rect.anchoredPosition = _descBasePos;
        _shakeRoutine = null;
    }

    private void StopShake()
    {
        StopCoroutine(_shakeRoutine);
        _shakeRoutine = null;
        _desc.rectTransform.anchoredPosition = _descBasePos;
    }

    // 흔들리다 풀로 돌아가도 제자리
    private void OnDisable()
    {
        if (_shakeRoutine != null)
            StopShake();
    }

    public void SetDesc(string desc)
    {
        _desc.text = desc;
        SetSize();
    }

    /// <summary>
    /// 고르기 목록에서 포커스, 선택 표시
    /// </summary>
    public void SetBackground(Color color)
    {
        CacheDefault();
        _background.color = color;
    }

    public void ResetBackground()
    {
        CacheDefault();
        _background.color = _defaultColor;
    }

    public Color GetDefaultBackground()
    {
        CacheDefault();
        return _defaultColor;
    }

    private void CacheDefault()
    {
        if (_hasDefault)
            return;

        _defaultColor = _background.color;
        _hasDefault = true;
    }

    private void SetSize()
    {
        _desc.ForceMeshUpdate();
        var height = _desc.preferredHeight + _desc.margin.y + _desc.margin.w;
        _rectTransform.sizeDelta = new Vector2(
            _rectTransform.sizeDelta.x,
            height
        );
        _layoutElement.preferredHeight = height;
    }
}