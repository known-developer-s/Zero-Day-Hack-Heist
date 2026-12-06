using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 명중 판정 연출 (왼쪽 아군, 오른쪽 적군)
/// 공격자가 굴리고, 성공하면 방어자가 회피 주사위
/// 내 주사위는 Space, Enter, 클릭으로 굴릴 때까지 대기
/// </summary>
public class DiceRollView : MonoBehaviour
{
    private const float ROLL_TIME = 0.5f;
    private const float FACE_INTERVAL = 0.05f;
    private const float ENEMY_DELAY = 0.45f;
    private const float HOLD_TIME = 1f;

    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _hint;
    [SerializeField] private DiceSideView _left;
    [SerializeField] private DiceSideView _right;
    [SerializeField] private TMP_Text _result;
    [SerializeField] private TMP_Text _middle;
    [SerializeField] private GameObject _supportArrow;
    [SerializeField] private TMP_Text _supportTarget;

    [Header("Header")]
    [SerializeField] private RectTransform _cardHolder;
    [SerializeField] private Outline _leftUnit;
    [SerializeField] private TMP_Text _leftUnitName;
    [SerializeField] private TMP_Text _leftUnitTag;
    [SerializeField] private Outline _rightUnit;
    [SerializeField] private TMP_Text _rightUnitName;
    [SerializeField] private TMP_Text _rightUnitTag;

    [Header("Color")]
    [SerializeField] private Color _allyColor = new(0.478f, 0.655f, 0.851f, 1f);
    [SerializeField] private Color _enemyColor = new(0.878f, 0.353f, 0.275f, 1f);
    [SerializeField] private Color _neutralColor = new(0.925f, 0.902f, 0.863f, 1f);
    [SerializeField] private Color _successColor = new(0.91f, 1f, 0.227f, 1f);
    [SerializeField] private Color _failColor = new(0.427f, 0.392f, 0.412f, 1f);

    public bool IsPlaying => _isPlaying;
    private bool _isPlaying;

    /// <summary>
    /// 굴리기 입력 기다리는 중
    /// </summary>
    public bool IsWaiting => _isWaiting;
    private bool _isWaiting;

    private void Awake()
    {
        _root.SetActive(false);
    }

    /// <summary>
    /// 판정 한 번에 필요한 값
    /// </summary>
    public struct Request
    {
        public HitResult hit;
        public string attacker;
        public string defender;
        public bool isAttackerAlly;
        public bool isDefenderAlly;
        public string attackRole;
        public string dodgeRole;
        public string attackTarget;
        public string dodgeTarget;
        public string resultLabel;
        // 가운데 글자 (VS, 서포트면 적용 대상 화살표)
        public string middle;
        // 서포트면 오른쪽은 대상 이름만
        public bool isSupport;
        // 펌블로 행동 불가면 회피 대신 표시
        public bool isDefenderStunned;
        public string stunText;
        public string waitHint;
        // 적이 공격할 때 첫 주사위 전 안내 (모듈 보고 넘기기)
        public string enemyWaitHint;
        // 위에 띄울 모듈, 양옆 네모 위 공격자, 피격자
        public CommandModel command;
        public string attackerTag;
        public string defenderTag;
    }

    private ModuleCardView _card;

    public void Play(Request request, Action onDone = null)
    {
        StopAllCoroutines();
        StartCoroutine(Roll(request, onDone));
    }

    // 모듈 카드, 양옆 네모 (왼쪽 아군, 오른쪽 적군)
    private void SetHeader(Request req, bool attackerOnLeft)
    {
        ReleaseCard();
        if (req.command != null)
        {
            _card = PoolManager.Instance.GetModuleCard();
            _card.transform.SetParent(_cardHolder, false);
            _card.Bind(req.command.Data);
            _card.SetState(isSelected: false, isFocused: false);
        }

        var attackerColor = req.isAttackerAlly ? _allyColor : _enemyColor;
        var defenderColor = req.isDefenderAlly ? _allyColor : _enemyColor;
        if (attackerOnLeft)
        {
            SetUnit(_leftUnit, _leftUnitName, _leftUnitTag, req.attacker, req.attackerTag, attackerColor);
            SetUnit(_rightUnit, _rightUnitName, _rightUnitTag, req.defender, req.defenderTag, defenderColor);
        }
        else
        {
            SetUnit(_leftUnit, _leftUnitName, _leftUnitTag, req.defender, req.defenderTag, defenderColor);
            SetUnit(_rightUnit, _rightUnitName, _rightUnitTag, req.attacker, req.attackerTag, attackerColor);
        }
    }

    private static void SetUnit(Outline frame, TMP_Text name, TMP_Text tag, string unitName, string unitTag, Color color)
    {
        name.text = unitName;
        name.color = color;
        tag.text = unitTag;
        tag.color = color;
        frame.effectColor = color;
    }

    private void ReleaseCard()
    {
        if (_card == null)
            return;

        PoolManager.Instance.ReleaseModuleCard(_card);
        _card = null;
    }

    /// <summary>
    /// Space, Enter, 클릭
    /// </summary>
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

    private IEnumerator Roll(Request req, Action onDone)
    {
        _isPlaying = true;
        _root.SetActive(true);
        _result.text = string.Empty;
        _hint.text = string.Empty;

        // 아군은 왼쪽, 적군은 오른쪽 (같은 편끼리면 공격자 왼쪽)
        var attackerOnLeft = req.isAttackerAlly || !req.isDefenderAlly;
        var attackerSide = attackerOnLeft ? _left : _right;
        var defenderSide = attackerOnLeft ? _right : _left;

        attackerSide.Setup(req.attacker, req.attackRole, req.attackTarget, req.isAttackerAlly ? _allyColor : _enemyColor);
        defenderSide.Setup(req.defender, req.dodgeRole, req.dodgeTarget, req.isDefenderAlly ? _allyColor : _enemyColor);
        _middle.text = req.middle;
        _supportArrow.SetActive(req.isSupport);
        _supportTarget.text = req.isSupport ? req.defender : string.Empty;
        _supportTarget.color = req.isDefenderAlly ? _allyColor : _enemyColor;
        defenderSide.gameObject.SetActive(!req.isSupport);
        attackerSide.gameObject.SetActive(true);
        SetHeader(req, attackerOnLeft);

        if (req.isSupport)
            defenderSide.SetNameOnly();
        else if (req.isDefenderStunned)
            defenderSide.SetStunned(req.stunText);
        attackerSide.ResetColor(_neutralColor);
        defenderSide.ResetColor(_neutralColor);

        var hit = req.hit;

        // 공격 주사위 (적 공격도 모듈 보고 넘기도록 한 번 기다림)
        yield return WaitTurn(true, req.isAttackerAlly ? req.waitHint : req.enemyWaitHint);
        yield return Shake(attackerSide);
        var attackOk = hit.IsHit || hit.hasDodgeRoll;
        attackerSide.SetResult(hit.dieA, hit.dieB, attackOk ? _successColor : _failColor);

        // 회피 주사위 (공격 성공했을 때만)
        if (hit.hasDodgeRoll)
        {
            yield return WaitTurn(req.isDefenderAlly, req.waitHint);
            yield return Shake(defenderSide);
            defenderSide.SetResult(hit.dodgeA, hit.dodgeB, hit.isDodged ? _successColor : _failColor);
        }
        else if (!req.isSupport && !req.isDefenderStunned)
        {
            defenderSide.SetSkipped();
        }

        _result.text = req.resultLabel;
        _result.color = hit.IsHit ? _successColor : _failColor;
        SoundPlayer.Play(hit.IsHit ? SoundPlayer.SELECT : SoundPlayer.ERROR);

        yield return new WaitForSeconds(HOLD_TIME);

        _root.SetActive(false);
        ReleaseCard();
        _isPlaying = false;
        onDone?.Invoke();
    }

    // 아군 주사위면 입력 대기, 적이면 잠깐 쉬고 굴림
    private IEnumerator WaitTurn(bool isAlly, string waitHint)
    {
        if (!isAlly || string.IsNullOrEmpty(waitHint))
        {
            yield return new WaitForSeconds(ENEMY_DELAY);
            yield break;
        }

        _isWaiting = true;
        _hint.text = waitHint;
        while (_isWaiting)
            yield return null;
        _hint.text = string.Empty;
    }

    // 눈 바꾸기는 연출용이라 UnityEngine.Random 사용
    private IEnumerator Shake(DiceSideView side)
    {
        var time = 0f;
        while (time < ROLL_TIME)
        {
            side.SetFaces(UnityEngine.Random.Range(1, GameConstants.DICE_SIDES + 1), UnityEngine.Random.Range(1, GameConstants.DICE_SIDES + 1));
            yield return new WaitForSeconds(FACE_INTERVAL);
            time += FACE_INTERVAL;
        }
    }
}
