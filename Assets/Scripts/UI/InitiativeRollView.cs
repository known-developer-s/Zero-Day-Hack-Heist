using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 같은 레이어 행동 순서 주사위 (전원 같이 굴리고 낮은 순으로)
/// Space, Enter, 클릭으로 굴릴 때까지 대기
/// </summary>
public class InitiativeRollView : MonoBehaviour
{
    private const float ROLL_TIME = 0.6f;
    private const float FACE_INTERVAL = 0.05f;
    private const float HOLD_TIME = 1.1f;

    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _subtitle;
    [SerializeField] private TMP_Text _hint;
    [SerializeField] private DiceRowView _rowTemplate;
    [SerializeField] private RectTransform _rowParent;

    public bool IsPlaying => _isPlaying;
    private bool _isPlaying;

    public bool IsWaiting => _isWaiting;
    private bool _isWaiting;

    private readonly List<DiceRowView> _rows = new();

    // 동점 재굴림까지 한 번에 들어와서 차례로 보여줌
    private struct Request
    {
        public string title;
        public string subtitle;
        public string waitHint;
        public List<string> names;
        public List<Color> colors;
        public List<int> dieA;
        public List<int> dieB;
    }
    private readonly Queue<Request> _queue = new();

    private void Awake()
    {
        _rowTemplate.gameObject.SetActive(false);
        _root.SetActive(false);
    }

    /// <param name="names">보여줄 순서 (번호는 합이 낮은 순, 동점은 같은 번호)</param>
    /// <param name="colors">이름, 주사위 테두리 색 (아군, 적군)</param>
    public void Play(string title, string subtitle, string waitHint, IReadOnlyList<string> names, IReadOnlyList<Color> colors, IReadOnlyList<int> dieA, IReadOnlyList<int> dieB)
    {
        _queue.Enqueue(new Request
        {
            title = title,
            subtitle = subtitle,
            waitHint = waitHint,
            names = new List<string>(names),
            colors = new List<Color>(colors),
            dieA = new List<int>(dieA),
            dieB = new List<int>(dieB),
        });

        if (!_isPlaying)
            StartCoroutine(PlayQueue());
    }

    private IEnumerator PlayQueue()
    {
        _isPlaying = true;
        _root.SetActive(true);

        while (_queue.Count > 0)
        {
            var req = _queue.Dequeue();
            _title.text = req.title;
            _subtitle.text = req.subtitle;
            yield return Roll(req.waitHint, req.names, req.colors, req.dieA, req.dieB);
        }

        _root.SetActive(false);
        _isPlaying = false;
    }

    public void RequestRoll()
    {
        _isWaiting = false;
    }

    // 패널이나 카드 위를 눌러도 굴림
    private void Update()
    {
        if (_isWaiting && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            RequestRoll();
    }

    private IEnumerator Roll(string waitHint, IReadOnlyList<string> names, IReadOnlyList<Color> colors, IReadOnlyList<int> dieA, IReadOnlyList<int> dieB)
    {
        for (int i = 0, iMax = names.Count; i < iMax; i++)
        {
            var row = GetRow(i);
            row.gameObject.SetActive(true);
            row.Set(names[i], colors[i]);
        }
        for (int i = names.Count, iMax = _rows.Count; i < iMax; i++)
        {
            _rows[i].gameObject.SetActive(false);
        }

        // 굴리기 입력 대기
        _isWaiting = true;
        _hint.text = waitHint;
        while (_isWaiting)
            yield return null;
        _hint.text = string.Empty;

        // 다 같이 굴리기
        var time = 0f;
        while (time < ROLL_TIME)
        {
            for (int i = 0, iMax = names.Count; i < iMax; i++)
            {
                _rows[i].SetFaces(Random.Range(1, GameConstants.DICE_SIDES + 1), Random.Range(1, GameConstants.DICE_SIDES + 1));
            }
            yield return new WaitForSeconds(FACE_INTERVAL);
            time += FACE_INTERVAL;
        }

        // 합이 낮을수록 앞 번호, 동점은 표시하고 다시 굴림
        for (int i = 0, iMax = names.Count; i < iMax; i++)
        {
            var sum = dieA[i] + dieB[i];
            var order = 1;
            var isTie = false;
            for (int k = 0; k < iMax; k++)
            {
                if (k == i)
                    continue;

                var other = dieA[k] + dieB[k];
                if (other < sum)
                    order++;
                else if (other == sum)
                    isTie = true;
            }
            _rows[i].SetResult(order, dieA[i], dieB[i], isTie);
        }
        SoundPlayer.Play(SoundPlayer.SELECT);

        yield return new WaitForSeconds(HOLD_TIME);
    }

    private DiceRowView GetRow(int index)
    {
        while (_rows.Count <= index)
        {
            _rows.Add(Instantiate(_rowTemplate, _rowParent));
        }
        return _rows[index];
    }
}
