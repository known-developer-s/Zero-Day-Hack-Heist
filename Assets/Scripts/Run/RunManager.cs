using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 런 씬 진행 담당
/// RunFlow 단계에 맞춰 화면 전환, 스토리, 전투 연결
/// </summary>
public class RunManager : SceneManagerBase<RunHudView, RunInputHandler>
{

    // 테스트용 프로그램 (런 씬 바로 실행할 때)
    private const string DEBUG_PROGRAM_ID = "proc_ghost";

    [Header("Views")]
    [SerializeField] private SectorEntryView _sectorEntryView;
    [SerializeField] private RewardView _rewardView;
    [SerializeField] private RunFailView _failView;
    [SerializeField] private ModulePickView _modulePick;

    [Header("Battle")]
    [SerializeField] private GameObject _battleRoot;
    [SerializeField] private BattleManager _battleManager;
    [SerializeField] private BattleView _battleView;

    private RunFlow _flow;
    private RunState _run;

    private SaveManager _saveManager;
    private StoryDatabase _story;
    private StoryPlayer _storyPlayer;

    // 이번 섹터 방해 설명
    private string _hinderLabel = string.Empty;

    // 이번 섹터에 방해가 걸렸는지 (다음 타겟에 기믹 ??? 표시)
    private bool _hasGimmick;

    private RunShop _shop;

    private const string _PICK_MODULE = "pick_module";
    private const string _MODULE_PACK = "module_pack";
    private const string _PATCH_PACK = "patch_pack";
    private const string _PACK_PICK = "pack_pick";
    private const string _HACK_CONFIRM = "hack_confirm";

    // 콘솔 로그
    private const string _LOG_BATTLE_LOSE = "log_battle_lose";
    private const string _LOG_BATTLE_START = "log_battle_start";
    private const string _LOG_BATTLE_WIN = "log_battle_win";
    private const string _LOG_FULL_INTEGRITY = "log_full_integrity";
    private const string _LOG_INSTALL = "log_install";
    private const string _LOG_NO_CREDIT = "log_no_credit";
    private const string _LOG_NO_PATCH_SLOT = "log_no_patch_slot";
    private const string _LOG_NO_PATCH_TARGET = "log_no_patch_target";
    private const string _LOG_PATCH_ATTACK_ONLY = "log_patch_attack_only";
    private const string _LOG_PATCH_SUPPORT_ONLY = "log_patch_support_only";
    private const string _LOG_NODE_ENTER = "log_node_enter";
    private const string _LOG_PATCH = "log_patch";
    private const string _LOG_REPAIR = "log_repair";
    private const string _LOG_MODULE_FULL = "log_module_full";
    private const string _LOG_LAST_MODULE = "log_last_module";
    private const string _LOG_LAST_ATTACK = "log_last_attack";
    private const string _LOG_REROLL = "log_reroll";
    private const string _LOG_REROLL_NONE = "log_reroll_none";
    private const string _PICK_REPLACE = "pick_replace";
    private const string _LOG_NO_CANDIDATE = "log_no_candidate";
    private const string _LOG_SELL = "log_sell";
    private const string _LOG_PACK_OPEN = "log_pack_open";

    private readonly List<ProgramModel> _playerAgents = new();
    private readonly List<ProgramModel> _enemyAgents = new();

    #region Lifecycle

    public override void EnterScene()
    {
        var gameManager = GameManager.Instance;
        _saveManager = gameManager.SaveManager;
        _story = gameManager.Story;
        _storyPlayer = gameManager.StoryPlayer;

        _run = gameManager.CurrentRun ?? CreateDebugRun();

        _battleView.Initialize(_battleManager, _view);
        _battleManager.OnBattleVictory += HandleBattleVictory;
        _battleManager.OnBattleDefeat += HandleBattleDefeat;

        _view.Initialize(onQuitRun: QuitRun);

        _shop = new RunShop(_run);
        _sectorEntryView.OnBuy += BuyOffer;
        _sectorEntryView.OnUninstall += OpenUninstall;
        _sectorEntryView.OnReroll += Reroll;
        _sectorEntryView.OnStartRequested += ConfirmStart;

        // 입력 켠 다음에 시작해야 스토리 중에 입력이 꺼짐
        _inputHandler.enabled = true;

        _flow = new RunFlow(GameConstants.TotalSectors);
        _flow.OnPhaseChanged += HandlePhaseChanged;
        _flow.Start();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (_sectorEntryView != null)
        {
            _sectorEntryView.OnBuy -= BuyOffer;
            _sectorEntryView.OnUninstall -= OpenUninstall;
            _sectorEntryView.OnReroll -= Reroll;
            _sectorEntryView.OnStartRequested -= ConfirmStart;
        }

        if (_flow != null)
            _flow.OnPhaseChanged -= HandlePhaseChanged;

        if (_battleManager != null)
        {
            _battleManager.OnBattleVictory -= HandleBattleVictory;
            _battleManager.OnBattleDefeat -= HandleBattleDefeat;
        }
    }

    private RunState CreateDebugRun()
    {
        Debug.LogWarning($"[Run] 진행 중인 런이 없어서 테스트 런 생성 ({DEBUG_PROGRAM_ID})");
        var program = DataLoader.GetProgramData(DEBUG_PROGRAM_ID);
        return RunState.Create(program, Array.Empty<CommandData>(), BattleRandom.CreateSeed(), GameConstants.MinSecurityLevel);
    }

    #endregion

    #region Phase

    private void HandlePhaseChanged(RunPhase phase)
    {
        _battleRoot.SetActive(phase == RunPhase.BATTLE);

        // 콘솔 로그는 항상 (나중에 스토리 줄도 여기로)
        _view.SetLogVisible(true);

        switch (phase)
        {
            case RunPhase.SECTOR_ENTRY:
                EnterSector();
                break;

            case RunPhase.BATTLE:
                StartBattle();
                break;

            case RunPhase.REWARD:
                ShowVictory(isBoss: false, next: _flow.FinishReward);
                break;

            case RunPhase.SECTOR_CLEAR:
                ShowVictory(isBoss: true, next: () => PlayEvent(StoryTrigger.SECTOR_CLEAR, _flow.FinishSectorClear));
                break;

            case RunPhase.RUN_CLEAR:
                FinishRun(isClear: true);
                break;

            case RunPhase.RUN_FAIL:
                _failView.Show(_flow.Sector, _flow.NodeIndex, _run, onQuit: QuitRun);
                break;
        }
    }

    #region Input

    /// <summary>
    /// Enter: 전투는 확정/실행, 노드 화면은 포커스 칸 실행, 보상은 선택, 실패는 강제 종료
    /// </summary>
    public void OnEnterKey()
    {
        if (_battleView.IsInputActive)
            _battleView.OnEnter();
        else if (_modulePick.IsOpen)
            _modulePick.Activate();
        else if (_failView.IsOpen)
            _failView.Confirm();
        else if (_rewardView.IsOpen)
            _rewardView.PickFocused();
        else if (_sectorEntryView.IsOpen)
            _sectorEntryView.Activate(isEnter: true);
    }

    /// <summary>
    /// Space: 전투는 AUTO/카드 고르기, 노드 화면은 포커스 칸 실행, 보상은 선택
    /// </summary>
    public void OnSpaceKey()
    {
        if (_battleView.IsInputActive)
            _battleView.OnSpace();
        else if (_modulePick.IsOpen)
            _modulePick.Activate();
        else if (_failView.IsOpen)
            _failView.Confirm();
        else if (_rewardView.IsOpen)
            _rewardView.PickFocused();
        else if (_sectorEntryView.IsOpen)
            _sectorEntryView.Activate(isEnter: false);
    }

    public void OnHorizontal(int direction)
    {
        if (_battleView.IsInputActive)
        {
            _battleView.OnHorizontal(direction);
            return;
        }

        if (_modulePick.IsOpen)
            return;

        // 보상 목록은 위아래로만
        if (_rewardView.IsOpen)
            return;

        if (_sectorEntryView.IsOpen)
            _sectorEntryView.OnHorizontal(direction);
    }

    public void OnVertical(int direction)
    {
        if (_battleView.IsInputActive)
            _battleView.OnVertical(direction);
        else if (_modulePick.IsOpen)
            _modulePick.MoveFocus(direction);
        else if (_rewardView.IsOpen)
            _rewardView.MoveFocus(direction);
        else if (_sectorEntryView.IsOpen)
            _sectorEntryView.OnVertical(direction);
    }

    /// <summary>
    /// ESC를 화면이 먼저 쓰면 true (패널에서 나오기)
    /// </summary>
    public bool OnCancelKey()
    {
        if (_flow != null && _flow.Phase == RunPhase.BATTLE && _battleView.TryCancel())
            return true;

        if (_modulePick.IsOpen)
        {
            _modulePick.Back();
            return true;
        }

        // 보상은 꼭 골라야 해서 ESC 막음 (상세는 뒤로)
        if (_rewardView.IsOpen)
        {
            _rewardView.DenyCancel();
            return true;
        }

        return _sectorEntryView.IsOpen && _sectorEntryView.Cancel();
    }

    /// <summary>
    /// Tab: 전투 중 모듈 패널 열기/닫기
    /// </summary>
    public void OnTabKey()
    {
        if (_flow != null && _flow.Phase == RunPhase.BATTLE)
            _battleView.TogglePanel();
    }

    public void OnInfoKey()
    {
        if (_modulePick.IsOpen || _rewardView.IsOpen)
            return;

        if (_sectorEntryView.IsOpen)
            _sectorEntryView.ToggleInfo();
    }

    #endregion

    private void EnterSector()
    {
        _view.SetSector(_flow.Sector);
        _view.AddLog(UIText.Format(_LOG_NODE_ENTER, _flow.Sector, _flow.NodeIndex + 1));

        // 두 번째 칸부터는 스토리 없음
        if (!_flow.IsFirstNodeOfSector)
        {
            ShowSectorEntry();
            return;
        }

        // 섹터 첫 진입이면 방해꾼, 조력자 순서로 스토리 재생
        var context = _saveManager.GetStoryContext(_flow.Sector);
        var hinder = _story.Events.Evaluate(StoryTrigger.SECTOR_ENTER, StoryEventSlot.HINDER, context, _story.Random);
        var help = _story.Events.Evaluate(StoryTrigger.SECTOR_ENTER, StoryEventSlot.HELP, context, _story.Random);

        _hinderLabel = string.Empty;
        _hasGimmick = hinder.IsAppear;

        if (hinder.IsAppear)
        {
            _saveManager.MarkHindererMet();
            // TODO: HinderData에서 방해 뽑아서 효과 적용, _hinderLabel 설정
        }

        if (help.IsAppear)
            _saveManager.MarkHelperMet();

        PlayIfExists(hinder.IsAppear ? hinder.GroupId : null, () =>
            PlayIfExists(help.IsAppear ? help.GroupId : null, ShowSectorEntry));
    }

    private void ShowSectorEntry()
    {
        // 다음 전투 미리보기 (발라트로 블라인드처럼 간단히)
        var battleData = DataLoader.GetBattleData(GetBattleId(_flow.Sector, _flow.NodeIndex));
        var enemies = new List<EnemyData>();
        if (battleData != null)
        {
            for (int i = 0, iMax = battleData.enemies.Length; i < iMax; i++)
            {
                var enemy = DataLoader.GetEnemyData(battleData.enemies[i]);
                if (enemy != null)
                    enemies.Add(enemy);
            }
        }

        _shop.Restock();
        _sectorEntryView.Show(_flow.Sector, _flow.NodeIndex, enemies, GetBattleChips(_flow.IsBossNode), _hasGimmick, onEnter: _flow.EnterBattle);
        RefreshShop();
    }

    private static int GetBattleChips(bool isBoss)
    {
        return isBoss ? GameConstants.BossBattleChips : GameConstants.NormalBattleChips;
    }

    /// <summary>
    /// 실패 화면 강제 종료, ESC 메뉴 전투 종료
    /// 다시 시작할지 묻고 실패로 기록한 뒤 메인 메뉴로
    /// </summary>
    private void QuitRun()
    {
        _view.OpenRestartConfirm(onYes: () =>
        {
            // 프로그램만 닫음 (전원 끄는 소리 말고)
            SoundPlayer.Play(SoundPlayer.SELECT);
            FinishRun(isClear: false);
        });
    }

    private void FinishRun(bool isClear)
    {
        // 기록하기 전에 그룹 먼저 골라둠
        var trigger = isClear ? StoryTrigger.RUN_CLEAR : StoryTrigger.RUN_FAIL;
        if (isClear)
            SoundPlayer.Play(SoundPlayer.CLEAR);

        PlayEvent(trigger, () =>
        {
            if (isClear)
            {
                _saveManager.RecordRunClear();
                _saveManager.RecordSecurityClear(_run.SecurityLevel);
            }
            else
                _saveManager.RecordRunFail();

            GameManager.Instance.EndRun();

            // 클리어는 빌드 씬, 실패나 포기는 처음부터 (메인 메뉴)
            SceneLoader.Load(isClear ? SceneLoader.BUILD : SceneLoader.MAIN_MENU);
        });
    }

    // 전투 쪽에서 BATTLE, BATTLE_WIN, BATTLE_LOSE 부를 때도 사용
    public void PlayEvent(StoryTrigger trigger, Action next)
    {
        var context = _saveManager.GetStoryContext(_flow.Sector);
        var result = _story.Events.Evaluate(trigger, context, _story.Random);
        PlayIfExists(result.IsAppear ? result.GroupId : null, result.View, next);
    }

    // 그룹 없으면 그냥 넘어감
    private void PlayIfExists(string groupId, Action next)
    {
        PlayIfExists(groupId, StoryViewType.DIALOGUE, next);
    }

    private void PlayIfExists(string groupId, StoryViewType view, Action next)
    {
        if (string.IsNullOrEmpty(groupId) || !_story.Dialogues.HasGroup(groupId))
        {
            next?.Invoke();
            return;
        }

        _storyPlayer.Play(groupId, view, next);
    }

    #endregion

    #region Shop, Reward

    // 실수로 누르는 것 막으려고 확인 창
    private void ConfirmStart()
    {
        _view.OpenConfirm(UIText.Get(_HACK_CONFIRM), onYes: _sectorEntryView.StartBattle);
    }

    private void BuyOffer(int index)
    {
        if (index < 0 || index >= _shop.Offers.Count)
            return;

        var offer = _shop.Offers[index];
        if (offer.IsSold)
            return;

        if (_run.Chips < offer.Price)
        {
            _sectorEntryView.DenyItem(index);
            _view.AddLog(UIText.Format(_LOG_NO_CREDIT, offer.Price, _run.Chips));
            return;
        }

        if (!CanApply(offer))
        {
            _sectorEntryView.DenyItem(index);
            LogDenyReason(offer);
            return;
        }

        // 팩은 돈 내고 바로 후보 고르기 창
        if (offer.Type == RunOfferType.MODULE_PACK || offer.Type == RunOfferType.PATCH_PACK)
        {
            _run.TrySpendChips(offer.Price);
            offer.MarkSold();
            SoundPlayer.Play(SoundPlayer.SELECT);
            RefreshShop();
            OpenPack(offer.Type);
            return;
        }

        var integrityBefore = _run.Player.CurrentIntegrity;
        ApplyOffer(offer, () =>
        {
            _run.TrySpendChips(offer.Price);
            offer.MarkSold();
            SoundPlayer.Play(SoundPlayer.SELECT);
            RefreshShop();

            if (offer.Type == RunOfferType.REPAIR)
                _sectorEntryView.PlayIntegrityUp(integrityBefore);
        });
    }

    private void RefreshShop()
    {
        var hasEnoughCredit = _run.Chips >= GameConstants.ShopRerollPrice;
        _sectorEntryView.RefreshShop(_shop.Offers, _run, CanApply, hasEnoughCredit);
    }
 
    private void Reroll()
    {
        if (!_run.TrySpendChips(GameConstants.ShopRerollPrice))
        {
            _sectorEntryView.DenyReroll();
            _view.AddLog(UIText.Format(_LOG_NO_CREDIT, GameConstants.ShopRerollPrice, _run.Chips));
            return;
        }

        _shop.Restock();
        _view.AddLog(UIText.Get(_LOG_REROLL));
        SoundPlayer.Play(SoundPlayer.SELECT);
        RefreshShop();
    }

    private void OpenPack(RunOfferType packType)
    {
        var isModule = packType == RunOfferType.MODULE_PACK;
        var pack = isModule ? _shop.CreateModulePack() : _shop.CreatePatchPack();
        var title = UIText.Get(isModule ? _MODULE_PACK : _PATCH_PACK);

        _view.AddLog(UIText.Format(_LOG_PACK_OPEN, isModule ? "modules" : "patches"));
        _rewardView.ShowPack(_run, title, UIText.Get(_PACK_PICK), pack, CanApply, LogDenyReason, ApplyOffer, onDone: RefreshShop);
    }

    #region Uninstall

    // 언인스톨: 모듈 고르기 → 모듈 판매 또는 패치 판매
    private void OpenUninstall()
    {
        var modules = _run.Modules;
        if (modules.Count == 0)
        {
            _sectorEntryView.DenyUninstall();
            return;
        }

        // 왼쪽 패널에서 바로 고르고 판매
        _sectorEntryView.BeginUninstall(GetSellPrice, Sell);
    }

    // 0 모듈, 1부터 패치
    private static int GetSellPrice(ModuleModel module, int index)
    {
        return index == 0 ? GetModuleSellPrice(module) : GameConstants.PatchSellPrice;
    }

    private void Sell(ModuleModel module, int index)
    {
        if (index == 0)
        {
            SellModule(module);
            return;
        }

        var patches = module.InstalledPatches;
        if (index - 1 < patches.Count)
            SellPatch(module, patches[index - 1]);
    }

    private void SellModule(ModuleModel module)
    {
        if (!CanRemoveModule(module, null))
        {
            SoundPlayer.Play(SoundPlayer.ERROR);
            LogRemoveDeny();
            return;
        }

        RemoveAndRefund(module);
        RefreshShop();
    }

    /// <summary>
    /// 빼도 되는지 (마지막 모듈, 마지막 공격형은 남김)
    /// </summary>
    /// <param name="incoming">교체로 들어올 모듈 (판매면 null)</param>
    private bool CanRemoveModule(ModuleModel module, CommandData incoming)
    {
        if (incoming == null && _run.Modules.Count <= 1)
            return false;

        if (module.Command.Data.type != CommandType.Attack)
            return true;

        if (incoming != null && incoming.type == CommandType.Attack)
            return true;

        // 남는 공격형이 있어야 함
        for (int i = 0, iMax = _run.Modules.Count; i < iMax; i++)
        {
            var other = _run.Modules[i];
            if (other != module && other.Command.Data.type == CommandType.Attack)
                return true;
        }
        return false;
    }

    private void LogRemoveDeny()
    {
        _view.AddLog(UIText.Get(_run.Modules.Count <= 1 ? _LOG_LAST_MODULE : _LOG_LAST_ATTACK));
    }

    // 판매, 교체 공통 (판매가 돌려받음)
    // 설치된 패치 값까지 같이 돌려받음
    private static int GetModuleSellPrice(ModuleModel module)
    {
        return GameConstants.ModuleSellPrice + module.InstalledPatches.Count * GameConstants.PatchSellPrice;
    }

    private void RemoveAndRefund(ModuleModel module)
    {
        var price = GetModuleSellPrice(module);
        _run.RemoveModule(module);
        _run.AddChips(price, isEarned: false);
        _view.AddLog(UIText.Format(_LOG_SELL, $"{module.Command.Data.id}.so", price));
        SoundPlayer.Play(SoundPlayer.SELECT);
    }

    private void SellPatch(ModuleModel module, PatchModel patch)
    {
        _run.RemovePatch(module, patch);
        _run.AddChips(GameConstants.PatchSellPrice, isEarned: false);
        _view.AddLog(UIText.Format(_LOG_SELL, patch.Data.id, GameConstants.PatchSellPrice));
        SoundPlayer.Play(SoundPlayer.SELECT);
        RefreshShop();
    }

    #endregion

    private void ShowVictory(bool isBoss, Action next)
    {
        var chips = GetBattleChips(isBoss);
        _run.AddChips(chips);
        _run.RecordKill();

        _rewardView.Show(_run, isBoss, chips, _shop.CreateRewards(), CanApply, LogDenyReason, ApplyOffer, next);
    }

    /// <summary>
    /// 돈 말고 다른 이유로 못 고르는지
    /// 수리: 무결성 가득, 모듈 팩: 뽑을 모듈 없음, 패치: 자리 남은 모듈 없음
    /// 모듈이 가득 차면 막지 않고 교체할 모듈을 고르게 함
    /// </summary>
    private bool CanApply(RunOffer offer)
    {
        switch (offer.Type)
        {
            case RunOfferType.REPAIR:
                return _run.Player.CurrentIntegrity < _run.Player.MaxIntegrity;

            case RunOfferType.MODULE:
                return true;

            case RunOfferType.MODULE_PACK:
                return _shop.HasModuleCandidate();

            case RunOfferType.PATCH:
                for (int i = 0, iMax = _run.Modules.Count; i < iMax; i++)
                {
                    if (RunState.CanAddPatch(_run.Modules[i], offer.Id))
                        return true;
                }
                return false;

            case RunOfferType.PATCH_PACK:
                for (int i = 0, iMax = _run.Modules.Count; i < iMax; i++)
                {
                    if (RunState.CanAddPatch(_run.Modules[i]))
                        return true;
                }
                return false;

            default:
                return true;
        }
    }

    private void LogDenyReason(RunOffer offer)
    {
        switch (offer.Type)
        {
            case RunOfferType.REPAIR:
                _view.AddLog(UIText.Get(_LOG_FULL_INTEGRITY));
                break;

            case RunOfferType.MODULE_PACK:
                _view.AddLog(UIText.Get(_LOG_NO_CANDIDATE));
                break;

            case RunOfferType.PATCH:
            case RunOfferType.PATCH_PACK:
                _view.AddLog(UIText.Get(HasPatchSlot() ? _LOG_NO_PATCH_TARGET : _LOG_NO_PATCH_SLOT));
                break;
        }
    }

    /// <summary>
    /// 상점 구매, 보상 선택 공통
    /// 패치면 설치할 모듈 고르는 창을 띄우고, 고르면 onApplied
    /// </summary>
    private void ApplyOffer(RunOffer offer, Action onApplied)
    {
        switch (offer.Type)
        {
            case RunOfferType.MODULE:
                ApplyModule(offer.Id, onApplied);
                break;

            case RunOfferType.PATCH:
                ApplyPatch(offer.Id, onApplied);
                break;

            case RunOfferType.REPAIR:
                _run.Repair(GameConstants.RepairAmount);
                _view.AddLog(UIText.Format(_LOG_REPAIR, GameConstants.RepairAmount));
                onApplied?.Invoke();
                break;
        }
    }

    // 가득 찼으면 뺄 모듈 고르기 (판매가 돌려받고 교체)
    private void ApplyModule(string commandId, Action onApplied)
    {
        var data = DataLoader.GetCommandData(commandId);
        if (data == null)
            return;

        if (_run.IsModuleFull)
        {
            _view.AddLog(UIText.Format(_LOG_MODULE_FULL, GameConstants.MaxModuleCount));
            PickModule(UIText.Get(_PICK_REPLACE),
                canPick: module => CanRemoveModule(module, data),
                onPick: module =>
                {
                    RemoveAndRefund(module);
                    InstallModule(data, onApplied);
                },
                onDeny: _ => LogRemoveDeny());
            return;
        }

        InstallModule(data, onApplied);
    }

    private void InstallModule(CommandData data, Action onApplied)
    {
        var commandId = data.id;
        _run.AddModule(data);
        _view.AddLog(UIText.Format(_LOG_INSTALL, commandId));
        onApplied?.Invoke();
    }

    private bool HasPatchSlot()
    {
        for (int i = 0, iMax = _run.Modules.Count; i < iMax; i++)
        {
            if (RunState.CanAddPatch(_run.Modules[i]))
                return true;
        }
        return false;
    }

    private void ApplyPatch(string patchId, Action onApplied)
    {
        // 패치 자리가 남고 타입이 맞는 모듈만
        var targets = new List<ModuleModel>();
        for (int i = 0, iMax = _run.Modules.Count; i < iMax; i++)
        {
            if (RunState.CanAddPatch(_run.Modules[i], patchId))
                targets.Add(_run.Modules[i]);
        }

        if (targets.Count == 0)
        {
            SoundPlayer.Play(SoundPlayer.ERROR);
            return;
        }

        // 자리 없거나 타입 안 맞는 모듈도 보여주되 못 고름
        PickModule(UIText.Get(_PICK_MODULE),
            canPick: module => RunState.CanAddPatch(module, patchId),
            onPick: target =>
            {
                _run.AddPatch(target, patchId);
                _view.AddLog(UIText.Format(_LOG_PATCH, target.Command.Data.id, patchId));
                onApplied?.Invoke();
            },
            onDeny: target => LogPatchDeny(target, patchId));
    }

    // 자리가 없는지, 타입이 안 맞는지
    private void LogPatchDeny(ModuleModel target, string patchId)
    {
        if (!RunState.CanAddPatch(target))
        {
            _view.AddLog(UIText.Get(_LOG_NO_PATCH_SLOT));
            return;
        }

        var data = DataLoader.GetPatchData(patchId);
        if (data == null)
            return;

        var key = data.moduleType == PatchTarget.ATTACK ? _LOG_PATCH_ATTACK_ONLY : _LOG_PATCH_SUPPORT_ONLY;
        _view.AddLog(UIText.Get(key));
    }

    // 보상, 팩 화면이면 왼쪽 패널에서, 아니면 모듈 고르기 창
    private void PickModule(string title, Func<ModuleModel, bool> canPick, Action<ModuleModel> onPick, Action<ModuleModel> onDeny)
    {
        if (_rewardView.IsOpen)
        {
            _rewardView.PickModule(title, canPick, onPick, onDeny);
            return;
        }

        _modulePick.Open(title, _run.Modules, canPick, onPick, onBack: null);
    }

    #endregion

    #region Battle

    private void StartBattle()
    {
        var battleData = DataLoader.GetBattleData(GetBattleId(_flow.Sector, _flow.NodeIndex));

        _playerAgents.Clear();
        _enemyAgents.Clear();
        _playerAgents.Add(_run.Player);

        if (battleData != null)
        {
            for (int i = 0, iMax = battleData.enemies.Length; i < iMax; i++)
            {
                var enemyData = DataLoader.GetEnemyData(battleData.enemies[i]);
                if (enemyData == null)
                {
                    Debug.LogError($"[Run] 적 데이터 없음: {battleData.enemies[i]}");
                    continue;
                }

                _enemyAgents.Add(new EnemyProgramModel(enemyData, _flow.Sector));
            }
        }

        // 적이 없으면 일단 승리 처리
        if (_enemyAgents.Count == 0)
        {
            Debug.LogError($"[Run] 섹터 {_flow.Sector} 칸 {_flow.NodeIndex}: 적이 없어 전투를 건너뜀");
            _flow.WinBattle();
            return;
        }

        _view.AddLog(UIText.Format(_LOG_BATTLE_START, _enemyAgents.Count));
        _battleManager.StartBattle(_playerAgents, _enemyAgents, GameConstants.GetMaxLayerBySector(_flow.Sector), _run.NextBattleSeed());
    }

    // TODO: 전투 테이블 만들면 교체 (일반 1, 보스 2)
    private static int GetBattleId(int sector, int nodeIndex)
    {
        return nodeIndex == RunFlow.BOSS_NODE_INDEX ? 2 : 1;
    }

    private void HandleBattleVictory()
    {
        _view.AddLog(UIText.Get(_LOG_BATTLE_WIN));
        SoundPlayer.Play(SoundPlayer.CLEAR);
        _flow.WinBattle();
    }

    private void HandleBattleDefeat()
    {
        _view.AddLog(UIText.Get(_LOG_BATTLE_LOSE));
        SoundPlayer.Play(SoundPlayer.DEFEAT);
        _flow.LoseBattle();
    }

    #endregion

#if UNITY_EDITOR
    // 테스트용 F1 승리, F2 패배
    private void Update()
    {
        if (_flow == null || _flow.Phase != RunPhase.BATTLE || Keyboard.current == null)
            return;

        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            _battleManager.EndBattle();
            _flow.WinBattle();
        }
        else if (Keyboard.current.f2Key.wasPressedThisFrame)
        {
            _battleManager.EndBattle();
            _flow.LoseBattle();
        }
    }
#endif
}
