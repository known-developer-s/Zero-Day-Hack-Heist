using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 공격 연출 (돌진, 패킷 발사, 피격 흔들림, 데미지 숫자)
/// </summary>
public class AttackFxView : MonoBehaviour
{
    private const float WINDUP_TIME = 0.1f;
    private const float LUNGE_TIME = 0.12f;
    private const float LUNGE_RATIO = 0.45f;
    private const float RETURN_TIME = 0.18f;
    private const float WINDUP_SCALE = 1.15f;

    private const int PACKET_COUNT = 6;
    private const float PACKET_GAP = 0.03f;
    private const float PACKET_TIME = 0.18f;
    private const float PACKET_SPREAD = 26f;

    private const float SHAKE_TIME = 0.25f;
    private const float SHAKE_POWER = 18f;
    private const float CRIT_SHAKE_POWER = 34f;
    private const float FIELD_SHAKE_POWER = 12f;
    private const float GLITCH_INTERVAL = 0.04f;

    private const float POPUP_TIME = 0.8f;
    private const float POPUP_RISE = 70f;
    private const float CRIT_POPUP_SCALE = 1.5f;

    private const string HEX = "0123456789ABCDEF";
    private const string GLITCH = "#@$%&?!/<>01";

    [SerializeField] private RectTransform _field;
    [SerializeField] private TMP_Text _packetTemplate;
    [SerializeField] private TMP_Text _popupTemplate;

    [Header("Color")]
    [SerializeField] private Color _allyPacketColor = new(0.478f, 0.655f, 0.851f, 1f);
    [SerializeField] private Color _enemyPacketColor = new(0.878f, 0.353f, 0.275f, 1f);
    [SerializeField] private Color _damageColor = new(0.878f, 0.353f, 0.275f, 1f);
    [SerializeField] private Color _critColor = new(0.91f, 1f, 0.227f, 1f);
    [SerializeField] private Color _missColor = new(0.427f, 0.392f, 0.412f, 1f);

    public bool IsPlaying => _isPlaying;
    private bool _isPlaying;

    private readonly List<TMP_Text> _packets = new();
    private readonly List<TMP_Text> _popups = new();
    private readonly System.Text.StringBuilder _builder = new();

    public struct Request
    {
        public NodeView attacker;
        public NodeView target;
        public bool isAttackerAlly;
        public bool isHit;
        public bool isCrit;
        public int damage;
        // 빗나감, 회피 같은 글자
        public string missText;
        public string critText;
    }

    private void Awake()
    {
        _packetTemplate.gameObject.SetActive(false);
        _popupTemplate.gameObject.SetActive(false);
    }

    // 전투 끝나서 꺼지면 남은 숫자, 패킷 정리
    private void OnDisable()
    {
        StopAllCoroutines();
        _isPlaying = false;

        for (int i = 0, iMax = _popups.Count; i < iMax; i++)
        {
            if (_popups[i] != null)
                Destroy(_popups[i].gameObject);
        }
        _popups.Clear();

        for (int i = 0, iMax = _packets.Count; i < iMax; i++)
        {
            _packets[i].gameObject.SetActive(false);
        }
    }

    public void Play(Request req, Action onDone = null)
    {
        // 노드가 없으면 연출 없이 끝
        if (req.attacker == null || req.target == null)
        {
            onDone?.Invoke();
            return;
        }

        _isPlaying = true;
        StartCoroutine(Run(req, onDone));
    }

    private IEnumerator Run(Request req, Action onDone)
    {
        var attacker = req.attacker.Rect;
        var target = req.target.Rect;
        var from = attacker.anchoredPosition;
        var to = target.anchoredPosition;
        var lungeTo = Vector2.Lerp(from, to, LUNGE_RATIO);

        attacker.SetAsLastSibling();

        // 1. 기 모으기
        yield return Tween(WINDUP_TIME, t => attacker.localScale = Vector3.one * Mathf.Lerp(1f, WINDUP_SCALE, t));

        // 2. 돌진 + 패킷 발사
        var color = req.isAttackerAlly ? _allyPacketColor : _enemyPacketColor;
        StartCoroutine(FirePackets(from, to, color, req.isHit));
        yield return Tween(LUNGE_TIME, t =>
        {
            attacker.anchoredPosition = Vector2.Lerp(from, lungeTo, t * t);
            attacker.localScale = Vector3.one * Mathf.Lerp(WINDUP_SCALE, 1f, t);
        });

        yield return new WaitForSeconds(PACKET_TIME);

        // 3. 피격
        if (req.isHit)
        {
            SoundPlayer.Play(SoundPlayer.ERROR);
            var power = req.isCrit ? CRIT_SHAKE_POWER : SHAKE_POWER;
            StartCoroutine(Glitch(req.target));
            StartCoroutine(ShowPopup(to, req.isCrit ? $"{req.critText} -{req.damage}" : $"-{req.damage}", req.isCrit ? _critColor : _damageColor, req.isCrit ? CRIT_POPUP_SCALE : 1f));
            if (req.isCrit)
                StartCoroutine(Shake(_field, FIELD_SHAKE_POWER));
            StartCoroutine(Return(attacker, lungeTo, from));
            yield return Shake(target, power);
        }
        else
        {
            // 빗겨나가는 느낌으로 살짝 비킴
            StartCoroutine(ShowPopup(to, req.missText, _missColor, 1f));
            StartCoroutine(Return(attacker, lungeTo, from));
            var side = to + new Vector2(0f, 30f);
            yield return Tween(SHAKE_TIME * 0.5f, t => target.anchoredPosition = Vector2.Lerp(to, side, t));
            yield return Tween(SHAKE_TIME * 0.5f, t => target.anchoredPosition = Vector2.Lerp(side, to, t));
        }

        yield return new WaitForSeconds(RETURN_TIME);

        attacker.anchoredPosition = from;
        attacker.localScale = Vector3.one;
        target.anchoredPosition = to;

        _isPlaying = false;
        onDone?.Invoke();
    }

    private IEnumerator Return(RectTransform node, Vector2 from, Vector2 to)
    {
        yield return Tween(RETURN_TIME, t => node.anchoredPosition = Vector2.Lerp(from, to, 1f - (1f - t) * (1f - t)));
    }

    // 16진수 패킷이 대상으로 날아감 (빗나가면 지나쳐감)
    private IEnumerator FirePackets(Vector2 from, Vector2 to, Color color, bool isHit)
    {
        for (int i = 0; i < PACKET_COUNT; i++)
        {
            var packet = GetPacket();
            packet.text = GetHex();
            packet.color = color;
            var offset = new Vector2(0f, UnityEngine.Random.Range(-PACKET_SPREAD, PACKET_SPREAD));
            var end = isHit ? to + offset * 0.3f : to + (to - from).normalized * 160f + offset * 3f;
            StartCoroutine(MovePacket(packet, from + offset, end));
            yield return new WaitForSeconds(PACKET_GAP);
        }
    }

    private IEnumerator MovePacket(TMP_Text packet, Vector2 from, Vector2 to)
    {
        var rect = packet.rectTransform;
        packet.gameObject.SetActive(true);
        rect.SetAsLastSibling();

        yield return Tween(PACKET_TIME, t =>
        {
            rect.anchoredPosition = Vector2.Lerp(from, to, t);
            packet.alpha = 1f - t * 0.5f;
        });

        packet.gameObject.SetActive(false);
    }

    private TMP_Text GetPacket()
    {
        for (int i = 0, iMax = _packets.Count; i < iMax; i++)
        {
            if (!_packets[i].gameObject.activeSelf)
                return _packets[i];
        }

        var packet = Instantiate(_packetTemplate, _field);
        _packets.Add(packet);
        return packet;
    }

    private string GetHex()
    {
        _builder.Clear();
        _builder.Append("0x");
        for (int i = 0; i < 2; i++)
        {
            _builder.Append(HEX[UnityEngine.Random.Range(0, HEX.Length)]);
        }
        return _builder.ToString();
    }

    // 맞으면 이름이 잠깐 깨짐
    private IEnumerator Glitch(NodeView node)
    {
        node.Flash(true);
        var time = 0f;
        while (time < SHAKE_TIME)
        {
            _builder.Clear();
            for (int i = 0; i < 5; i++)
            {
                _builder.Append(GLITCH[UnityEngine.Random.Range(0, GLITCH.Length)]);
            }
            node.SetGlitch(_builder.ToString());
            yield return new WaitForSeconds(GLITCH_INTERVAL);
            time += GLITCH_INTERVAL;
        }
        node.SetGlitch(null);
        node.Flash(false);
    }

    private IEnumerator Shake(RectTransform rect, float power)
    {
        var origin = rect.anchoredPosition;
        yield return Tween(SHAKE_TIME, t =>
        {
            var amount = power * (1f - t);
            rect.anchoredPosition = origin + new Vector2(UnityEngine.Random.Range(-amount, amount), UnityEngine.Random.Range(-amount, amount) * 0.5f);
        });
        rect.anchoredPosition = origin;
    }

    private IEnumerator ShowPopup(Vector2 position, string text, Color color, float scale)
    {
        var popup = Instantiate(_popupTemplate, _field);
        _popups.Add(popup);
        var rect = popup.rectTransform;
        popup.gameObject.SetActive(true);
        popup.text = text;
        popup.color = color;
        rect.SetAsLastSibling();

        yield return Tween(POPUP_TIME, t =>
        {
            rect.anchoredPosition = position + new Vector2(0f, POPUP_RISE * (1f - (1f - t) * (1f - t)));
            // 처음엔 크게 튀었다가 줄어듦
            rect.localScale = Vector3.one * scale * (t < 0.15f ? Mathf.Lerp(1.6f, 1f, t / 0.15f) : 1f);
            popup.alpha = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        });

        _popups.Remove(popup);
        Destroy(popup.gameObject);
    }

    private static IEnumerator Tween(float duration, Action<float> step)
    {
        var time = 0f;
        while (time < duration)
        {
            step(time / duration);
            yield return null;
            time += Time.deltaTime;
        }
        step(1f);
    }
}
