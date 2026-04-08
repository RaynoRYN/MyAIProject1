using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 战斗面板主控制器
/// 管理手牌、敌人、骰子结果区、按钮的显示与交互
/// </summary>
public class BattlePanel : MonoBehaviour
{
    // ═══════════════════════════════════════
    // UI 组件引用
    // ═══════════════════════════════════════

    [Header("区域引用")]
    [SerializeField] private Transform _enemyContainer;
    [SerializeField] private Transform _diceContainer;
    [SerializeField] private TextMeshProUGUI _totalValueText;
    [SerializeField] private Transform _handContainer;
    [SerializeField] private PlayerStatsHUD _playerStatsHUD;

    [Header("按钮")]
    [SerializeField] private Button _endTurnButton;
    [SerializeField] private Button _skillButton;
    [SerializeField] private TextMeshProUGUI _skillButtonText;
    [SerializeField] private Button _confirmDiceButton;

    [Header("决心值弹窗")]
    [SerializeField] private GameObject _resolvePopup;
    [SerializeField] private Button _resolveBoostButton;
    [SerializeField] private Button _resolveRerollButton;
    [SerializeField] private Button _resolveMaximizeButton;
    [SerializeField] private Button _resolveGlobalButton;
    [SerializeField] private Button _resolvePopupCloseButton;

    [Header("预制体")]
    [SerializeField] private GameObject _cardUIPrefab;
    [SerializeField] private GameObject _enemyUIPrefab;
    [SerializeField] private GameObject _diceBlockPrefab;

    // ═══════════════════════════════════════
    // 运行时状态
    // ═══════════════════════════════════════

    private List<CardUI> _cardUIs = new List<CardUI>();
    private List<EnemyUI> _enemyUIs = new List<EnemyUI>();
    private List<DiceBlockUI> _diceBlockUIs = new List<DiceBlockUI>();

    /// <summary> 当前显示的骰子结果（决心值弹窗用） </summary>
    private CardRollResult _currentRollResult;

    /// <summary> 当前点击的骰子方块（决心值弹窗用） </summary>
    private DiceBlockUI _pendingDiceBlock;

    // ═══════════════════════════════════════
    // 生命周期
    // ═══════════════════════════════════════

    private void Start()
    {
        // 注册按钮事件
        _endTurnButton?.onClick.AddListener(OnEndTurnClicked);
        _skillButton?.onClick.AddListener(OnSkillClicked);
        _confirmDiceButton?.onClick.AddListener(OnConfirmDiceClicked);

        // 注册决心值弹窗按钮
        _resolveBoostButton?.onClick.AddListener(OnResolveBoost);
        _resolveRerollButton?.onClick.AddListener(OnResolveReroll);
        _resolveMaximizeButton?.onClick.AddListener(OnResolveMaximize);
        _resolveGlobalButton?.onClick.AddListener(OnResolveGlobal);
        _resolvePopupCloseButton?.onClick.AddListener(CloseResolvePopup);

        // 注册 BattleManager 事件
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnBattleStateChanged += RefreshAll;
            BattleManager.Instance.OnDiceRolled += OnDiceRolled;
            BattleManager.Instance.OnEnemyDiceRolled += OnEnemyDiceRolled;
            BattleManager.Instance.OnCardPlay += OnCardPlay;
            BattleManager.Instance.OnBattleEnd += OnBattleEnd;
        }

        // 注册 DeckManager 事件
        if (DeckManager.Instance != null)
            DeckManager.Instance.OnHandChanged += RefreshHand;

        // 初始隐藏决心值弹窗
        _resolvePopup?.SetActive(false);
    }

    // ═══════════════════════════════════════
    // 初始化（战斗开始时由 GameManager 调用）
    // ═══════════════════════════════════════

    /// <summary>
    /// 初始化战斗面板（绑定实体、生成UI）
    /// </summary>
    public void InitBattle()
    {
        var battle = BattleManager.Instance?.CurrentBattle;
        if (battle == null) return;

        // 绑定玩家 HUD
        _playerStatsHUD?.Bind(battle.Player);

        // 生成敌人 UI
        GenerateEnemyUIs(battle.Enemies);

        // 清空骰子区
        ClearDiceArea();

        // 刷新手牌
        RefreshHand();

        // 刷新按钮状态
        RefreshButtons();
    }

    // ═══════════════════════════════════════
    // 敌人 UI
    // ═══════════════════════════════════════

    private void GenerateEnemyUIs(List<EnemyCombatEntity> enemies)
    {
        // 清除旧的
        foreach (var ui in _enemyUIs)
        {
            if (ui != null) Destroy(ui.gameObject);
        }
        _enemyUIs.Clear();

        if (_enemyContainer == null || _enemyUIPrefab == null) return;

        foreach (var enemy in enemies)
        {
            var go = Instantiate(_enemyUIPrefab, _enemyContainer);
            var enemyUI = go.GetComponent<EnemyUI>();
            if (enemyUI != null)
            {
                enemyUI.Bind(enemy);
                _enemyUIs.Add(enemyUI);
            }
        }
    }

    // ═══════════════════════════════════════
    // 手牌 UI
    // ═══════════════════════════════════════

    private void RefreshHand()
    {
        // 销毁旧卡牌 UI
        foreach (var cardUI in _cardUIs)
        {
            if (cardUI != null) Destroy(cardUI.gameObject);
        }
        _cardUIs.Clear();

        var deckManager = DeckManager.Instance;
        if (deckManager == null || _handContainer == null || _cardUIPrefab == null)
            return;

        // 获取当前选中卡牌（用于高亮还原）
        var selectedCard = BattleManager.Instance?.SelectedCard;

        foreach (var card in deckManager.Hand)
        {
            var go = Instantiate(_cardUIPrefab, _handContainer);
            var cardUI = go.GetComponent<CardUI>();
            if (cardUI != null)
            {
                cardUI.Bind(card);
                if (selectedCard != null && card == selectedCard)
                    cardUI.SetSelected(true);
                _cardUIs.Add(cardUI);
            }
        }

        // 选中了攻击牌时，高亮可选目标
        UpdateTargetHighlights();
    }

    // ═══════════════════════════════════════
    // 目标高亮
    // ═══════════════════════════════════════

    private void UpdateTargetHighlights()
    {
        var selectedCard = BattleManager.Instance?.SelectedCard;
        bool needTarget = selectedCard != null &&
                          selectedCard.SourceSO.targetType == TargetType.SingleEnemy;

        foreach (var enemyUI in _enemyUIs)
        {
            enemyUI?.SetTargetable(needTarget);
        }
    }

    // ═══════════════════════════════════════
    // 骰子结果区
    // ═══════════════════════════════════════

    /// <summary>
    /// 显示玩家出牌的骰子结果
    /// </summary>
    private void OnDiceRolled(CardInstance card, CardRollResult rollResult)
    {
        _currentRollResult = rollResult;
        DisplayDiceResult(rollResult, isEnemy: false);
    }

    /// <summary>
    /// 显示敌人行动的骰子结果
    /// </summary>
    private void OnEnemyDiceRolled(EnemyCombatEntity enemy, CardRollResult rollResult)
    {
        if (rollResult == null) return;
        _currentRollResult = null; // 敌人骰子不可被决心值修改
        DisplayDiceResult(rollResult, isEnemy: true);
    }

    private void DisplayDiceResult(CardRollResult rollResult, bool isEnemy)
    {
        ClearDiceArea();
        if (rollResult == null) return;

        int globalIndex = 0;
        for (int hit = 0; hit < rollResult.hitResults.Count; hit++)
        {
            // 多段时加分隔符
            if (hit > 0 && _totalValueText != null)
            {
                // 用一个小的"+"文本分隔段
                var sep = new GameObject("Separator", typeof(TextMeshProUGUI));
                sep.transform.SetParent(_diceContainer, false);
                sep.GetComponent<TextMeshProUGUI>().text = " | ";
            }

            var hitDice = rollResult.GetHit(hit);
            foreach (var dice in hitDice)
            {
                if (_diceBlockPrefab == null) continue;

                var go = Instantiate(_diceBlockPrefab, _diceContainer);
                var block = go.GetComponent<DiceBlockUI>();
                if (block != null)
                {
                    block.Bind(dice, globalIndex);
                    // 敌人骰子不可点击（灰色指示）
                    if (isEnemy)
                        go.GetComponent<UnityEngine.UI.Image>()
                          .color = new Color(0.3f, 0.3f, 0.3f);
                    _diceBlockUIs.Add(block);
                }
                globalIndex++;
            }
        }

        // 显示总值
        if (_totalValueText != null)
        {
            int total = rollResult.GetTotalValue();
            _totalValueText.text = isEnemy
                ? $"Enemy Total: {total}"
                : $"Total: {total}";
        }
    }

    /// <summary>
    /// 出牌时清空骰子区（等待新的投掷结果）
    /// </summary>
    private void OnCardPlay(CardInstance card)
    {
        ClearDiceArea();
        if (_totalValueText != null)
            _totalValueText.text = "Rolling...";
    }

    private void ClearDiceArea()
    {
        foreach (var block in _diceBlockUIs)
        {
            if (block != null) Destroy(block.gameObject);
        }
        _diceBlockUIs.Clear();

        // 清除分隔符
        if (_diceContainer != null)
        {
            foreach (Transform child in _diceContainer)
            {
                if (child.name == "Separator")
                    Destroy(child.gameObject);
            }
        }

        if (_totalValueText != null)
            _totalValueText.text = "";
    }

    // ═══════════════════════════════════════
    // 决心值弹窗
    // ═══════════════════════════════════════

    /// <summary>
    /// 点击骰子方块时调用（由 DiceBlockUI 回调）
    /// </summary>
    public void OnDiceBlockClicked(DiceBlockUI diceBlock)
    {
        // 仅在等待骰子确认阶段可用（此时玩家可修改骰子）
        if (BattleManager.Instance?.CurrentPhase != BattlePhase.WaitingForDiceConfirm)
        {
            Debug.Log("[DiceBlock] 当前阶段不可修改骰子");
            return;
        }

        // 必须有当前投掷结果
        if (_currentRollResult == null)
        {
            Debug.Log("[DiceBlock] 当前无骰子结果");
            return;
        }

        _pendingDiceBlock = diceBlock;
        ShowResolvePopup();
    }

    private void ShowResolvePopup()
    {
        if (_resolvePopup == null) return;

        var resolve = ResolveManager.Instance;
        if (resolve == null) return;

        // 根据当前决心值设置按钮可用性（用 interactable 而非 SetActive，避免布局跳变）
        if (_resolveBoostButton != null)
            _resolveBoostButton.interactable = resolve.CurrentResolve >= 1;

        if (_resolveRerollButton != null)
            _resolveRerollButton.interactable = resolve.CurrentResolve >= 2;

        if (_resolveMaximizeButton != null)
            _resolveMaximizeButton.interactable = resolve.CurrentResolve >= 3;

        if (_resolveGlobalButton != null)
            _resolveGlobalButton.interactable = resolve.CurrentResolve >= 5;

        _resolvePopup.SetActive(true);
    }

    private void CloseResolvePopup()
    {
        _resolvePopup?.SetActive(false);
        _pendingDiceBlock = null;
    }

    private void OnResolveBoost()
    {
        if (_pendingDiceBlock?.BoundResult == null) return;
        ResolveManager.Instance?.SpendResolveForBoost(_pendingDiceBlock.BoundResult);
        _pendingDiceBlock.Refresh();
        RefreshDiceTotal();
        CloseResolvePopup();
    }

    private void OnResolveReroll()
    {
        if (_pendingDiceBlock?.BoundResult == null) return;
        ResolveManager.Instance?.SpendResolveForReroll(_pendingDiceBlock.BoundResult);
        _pendingDiceBlock.Refresh();
        RefreshDiceTotal();
        CloseResolvePopup();
    }

    private void OnResolveMaximize()
    {
        if (_pendingDiceBlock?.BoundResult == null) return;
        ResolveManager.Instance?.SpendResolveForMaximize(_pendingDiceBlock.BoundResult);
        _pendingDiceBlock.Refresh();
        RefreshDiceTotal();
        CloseResolvePopup();
    }

    private void OnResolveGlobal()
    {
        ResolveManager.Instance?.SpendResolveForGlobalBoost();
        CloseResolvePopup();
    }

    private void RefreshDiceTotal()
    {
        if (_currentRollResult == null || _totalValueText == null) return;
        _totalValueText.text = $"Total: {_currentRollResult.GetTotalValue()}";
    }

    // ═══════════════════════════════════════
    // 按钮
    // ═══════════════════════════════════════

    private void OnEndTurnClicked()
    {
        CloseResolvePopup();
        BattleManager.Instance?.PlayerEndTurn();
    }

    /// <summary>
    /// 玩家点击"Confirm Dice"按钮
    /// </summary>
    private void OnConfirmDiceClicked()
    {
        BattleManager.Instance?.ConfirmDice();
    }

    private void OnSkillClicked()
    {
        // War Cry：本回合攻击骰子+3
        var battle = BattleManager.Instance?.CurrentBattle;
        if (battle == null) return;
        battle.AddAttackDiceBonusThisTurn(3);
        Debug.Log("[技能] War Cry 激活：本回合攻击骰子+3");
        _skillButton?.gameObject.SetActive(false);
    }

    private void RefreshButtons()
    {
        var phase = BattleManager.Instance?.CurrentPhase;

        // End Turn：仅在行动阶段可用
        bool isPlayerAction = phase == BattlePhase.PlayerAction;
        if (_endTurnButton != null)
            _endTurnButton.interactable = isPlayerAction;

        // Confirm Dice：仅在等待确认骰子阶段显示
        bool isWaitingDice = phase == BattlePhase.WaitingForDiceConfirm;
        _confirmDiceButton?.gameObject.SetActive(isWaitingDice);

        // 等待骰子确认期间禁用 End Turn（防止误触）
        if (isWaitingDice && _endTurnButton != null)
            _endTurnButton.interactable = false;
    }

    // ═══════════════════════════════════════
    // 全量刷新
    // ═══════════════════════════════════════

    private void RefreshAll()
    {
        RefreshHand();
        RefreshButtons();

        // 刷新敌人意图
        foreach (var enemyUI in _enemyUIs)
            enemyUI?.RefreshIntent();
    }

    // ═══════════════════════════════════════
    // 战斗结束
    // ═══════════════════════════════════════

    private void OnBattleEnd(bool isVictory)
    {
        // 禁用所有交互
        _endTurnButton?.gameObject.SetActive(false);
        _skillButton?.gameObject.SetActive(false);

        Debug.Log($"[BattlePanel] 战斗结束，胜利:{isVictory}");
        // GameManager 会接管后续流程（奖励/失败）
        GameManager.Instance?.OnBattleFinished(isVictory);
    }

    // ═══════════════════════════════════════
    // 清理
    // ═══════════════════════════════════════

    private void OnDestroy()
    {
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnBattleStateChanged -= RefreshAll;
            BattleManager.Instance.OnDiceRolled -= OnDiceRolled;
            BattleManager.Instance.OnEnemyDiceRolled -= OnEnemyDiceRolled;
            BattleManager.Instance.OnCardPlay -= OnCardPlay;
            BattleManager.Instance.OnBattleEnd -= OnBattleEnd;
        }

        if (DeckManager.Instance != null)
            DeckManager.Instance.OnHandChanged -= RefreshHand;
    }
}