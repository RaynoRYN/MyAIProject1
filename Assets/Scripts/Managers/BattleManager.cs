using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 战斗管理器：控制完整战斗流程
/// 包含状态机、时序事件系统、结算管线
/// </summary>
public class BattleManager : MonoBehaviour
{
    // ═══════════════════════════════════════
    // 单例
    // ═══════════════════════════════════════

    public static BattleManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // ═══════════════════════════════════════
    // 外部依赖
    // ═══════════════════════════════════════

    private DeckManager _deckManager;
    private ResolveManager _resolveManager;

    // ═══════════════════════════════════════
    // 战斗数据
    // ═══════════════════════════════════════

    /// <summary> 当前战斗数据（战斗外为 null） </summary>
    public BattleData CurrentBattle { get; private set; }

    /// <summary> 当前战斗阶段 </summary>
    public BattlePhase CurrentPhase { get; private set; }

    /// <summary> 玩家当前选中的卡牌 </summary>
    public CardInstance SelectedCard { get; private set; }

    /// <summary> 玩家当前选中的目标敌人 </summary>
    public EnemyCombatEntity SelectedTarget { get; private set; }

    // ═══════════════════════════════════════
    // 骰子确认等待标志
    // ═══════════════════════════════════════

    /// <summary> 玩家是否已确认骰子结果 </summary>
    private bool _diceConfirmed;

    // ═══════════════════════════════════════
    // 时序事件系统
    // ═══════════════════════════════════════

    // 玩家回合
    public event Action OnTurnStart;
    public event Action<CardInstance> OnCardPlay;
    public event Action<CardInstance, CardRollResult> OnBeforeRoll;
    public event Action<CardInstance, CardRollResult> OnDiceRolled;
    public event Action<CardInstance, CardRollResult> OnBeforeResolve;
    public event Action<CardInstance, CardRollResult> OnResolve;
    public event Action<CardInstance, CardRollResult> OnBeforeEffect;
    public event Action<CardInstance, CardRollResult> OnEffectApplied;
    public event Action<CardInstance> OnCardEnd;
    public event Action OnTurnEnd;

    // 敌人回合
    public event Action OnEnemyTurnStart;
    public event Action<EnemyCombatEntity, CardRollResult> OnEnemyDiceRolled;
    public event Action<EnemyCombatEntity, CardRollResult> OnEnemyBeforeResolve;
    public event Action<EnemyCombatEntity, CardRollResult> OnEnemyResolve;
    public event Action OnEnemyTurnEnd;

    // 跨回合
    public event Action OnBattleStart;
    public event Action<bool> OnBattleEnd;
    public event Action<EnemyCombatEntity> OnEnemyKilled;

    // UI 通知
    public event Action OnBattleStateChanged;
    public event Action<CardInstance, CardRollResult> OnDiceRolledForUI;
    public event Action<EnemyCombatEntity, CardRollResult> OnEnemyDiceRolledForUI;
    public event Action<CardInstance> OnCardPlayForUI;

    // ═══════════════════════════════════════
    // 内部状态
    // ═══════════════════════════════════════

    /// <summary> 是否正在执行协程（防止重复操作） </summary>
    private bool _isProcessing;

    // ═══════════════════════════════════════
    // 初始化
    // ═══════════════════════════════════════

    private void Start()
    {
        _deckManager = DeckManager.Instance;
        _resolveManager = ResolveManager.Instance;
    }

    // ═══════════════════════════════════════
    // 战斗启动
    // ═══════════════════════════════════════

    /// <summary>
    /// 开始一场新战斗
    /// </summary>
    public void StartBattle(CharacterSO characterSO,
                            List<EnemySO> enemySOs,
                            RunData runData,
                            int rewardGold = 15)
    {
        Debug.Log("═══════════════ 战斗开始 ═══════════════");

        // 创建玩家实体，同步 RunData 中的当前 HP
        var player = new PlayerCombatEntity(characterSO);
        int hpDiff = characterSO.maxHP - runData.CurrentHP;
        if (hpDiff > 0) player.TakeDamage(hpDiff);

        // 创建敌人实体
        var enemies = new List<EnemyCombatEntity>();
        foreach (var enemySO in enemySOs)
            enemies.Add(new EnemyCombatEntity(enemySO));

        CurrentBattle = new BattleData(player, enemies, rewardGold);
        _diceConfirmed = false;

        // 准备卡组和决心值
        _deckManager.ResetForNewBattle();
        _resolveManager.ResetForNewBattle();

        // 注册死亡事件
        foreach (var enemy in enemies)
        {
            var captured = enemy;
            captured.OnDeath += () => HandleEnemyDeath(captured);
        }
        player.OnDeath += HandlePlayerDeath;

        StartCoroutine(BattleCoroutine());
    }

    // ═══════════════════════════════════════
    // 主战斗协程
    // ═══════════════════════════════════════

    private IEnumerator BattleCoroutine()
    {
        SetPhase(BattlePhase.BattleStart);
        OnBattleStart?.Invoke();
        yield return null;

        while (!CurrentBattle.IsOver)
        {
            yield return StartCoroutine(PlayerTurnCoroutine());
            if (CurrentBattle.IsOver) break;
            yield return StartCoroutine(EnemyTurnCoroutine());
        }

        SetPhase(BattlePhase.BattleEnd);
        OnBattleEnd?.Invoke(CurrentBattle.IsVictory);
        Debug.Log($"═══════════════ 战斗结束 | " +
                  $"{(CurrentBattle.IsVictory ? "胜利" : "失败")} ═══════════════");
    }

    // ═══════════════════════════════════════
    // 玩家回合协程
    // ═══════════════════════════════════════

    private IEnumerator PlayerTurnCoroutine()
    {
        CurrentBattle.AdvanceTurn();
        SetPhase(BattlePhase.PlayerTurnStart);
        Debug.Log($"─── 第 {CurrentBattle.TurnNumber} 回合 玩家回合开始 ───");

        // 回合开始：先清零护盾，再恢复能量和处理状态
        CurrentBattle.Player.ClearShield();
        CurrentBattle.Player.RestoreEnergyOnTurnStart();
        CurrentBattle.Player.ProcessStatusEffectsOnTurnStart();

        // 检查玩家是否死于毒
        if (CurrentBattle.Player.IsDead)
        {
            CurrentBattle.EndBattle(false);
            yield break;
        }

        // 刷新敌人意图
        foreach (var enemy in CurrentBattle.AliveEnemies)
            enemy.RefreshIntent();

        OnTurnStart?.Invoke();

        // 抽牌
        SetPhase(BattlePhase.PlayerDrawCards);
        _deckManager.DrawCards(CurrentBattle.Player.SourceSO.handSize);
        yield return null;

        // 进入行动阶段
        SetPhase(BattlePhase.PlayerAction);
        _isProcessing = false;

        // 等待玩家结束回合
        yield return new WaitUntil(() =>
            CurrentPhase == BattlePhase.PlayerTurnEnd ||
            CurrentBattle.IsOver);

        if (CurrentBattle.IsOver) yield break;

        // 回合结束处理
        CurrentBattle.Player.ProcessStatusEffectsOnTurnEnd();
        _deckManager.DiscardHand();

        OnTurnEnd?.Invoke();
        Debug.Log($"─── 玩家回合结束 " +
                  $"HP:{CurrentBattle.Player.CurrentHP}/{CurrentBattle.Player.MaxHP} " +
                  $"护盾:{CurrentBattle.Player.Shield} ───");
    }

    // ═══════════════════════════════════════
    // 敌人回合协程
    // ═══════════════════════════════════════

    private IEnumerator EnemyTurnCoroutine()
    {
        SetPhase(BattlePhase.EnemyTurnStart);
        Debug.Log("─── 敌人回合开始 ───");

        // 敌人回合开始：清零所有敌人的护盾
        foreach (var enemy in CurrentBattle.AliveEnemies)
            enemy.ClearShield();

        OnEnemyTurnStart?.Invoke();

        foreach (var enemy in CurrentBattle.AliveEnemies)
        {
            if (CurrentBattle.IsOver) break;
            yield return StartCoroutine(EnemyActionCoroutine(enemy));
            yield return new WaitForSeconds(0.3f);
        }

        SetPhase(BattlePhase.EnemyTurnEnd);

        // 回合结束处理状态效果
        foreach (var enemy in CurrentBattle.AliveEnemies)
            enemy.ProcessStatusEffectsOnTurnEnd();

        OnEnemyTurnEnd?.Invoke();
        Debug.Log("─── 敌人回合结束 ───");
    }

    // ═══════════════════════════════════════
    // 敌人行动协程
    // ═══════════════════════════════════════

    private IEnumerator EnemyActionCoroutine(EnemyCombatEntity enemy)
    {
        if (enemy.IsStealthed || enemy.CurrentIntent == null)
        {
            enemy.SetStealth(false);
            enemy.AdvanceBehaviorIndex();
            yield break;
        }

        var intent = enemy.CurrentIntent;
        Debug.Log($"[敌人行动] {enemy.Name}: {intent.GetIntentDisplay()}");

        enemy.ProcessStatusEffectsOnTurnStart();
        if (enemy.IsDead) yield break;

        bool useAdvantage = enemy.ShouldUseAdvantageThisTurn(CurrentBattle.TurnNumber);

        CardRollResult rollResult = null;
        if (intent.diceEntries != null && intent.diceEntries.Count > 0)
        {
            rollResult = DiceRoller.RollEnemyAction(intent, useAdvantage);
            OnEnemyDiceRolled?.Invoke(enemy, rollResult);
            OnEnemyDiceRolledForUI?.Invoke(enemy, rollResult);
        }

        // T15. 敌人结算前（玩家可介入）
        OnEnemyBeforeResolve?.Invoke(enemy, rollResult);
        yield return new WaitForSeconds(0.5f);

        // T16. 敌人结算
        switch (intent.actionType)
        {
            case EnemyActionType.Attack:
                yield return StartCoroutine(
                    ResolveEnemyAttack(enemy, intent, rollResult));
                break;
            case EnemyActionType.Defend:
                ResolveEnemyDefend(enemy, intent, rollResult);
                break;
            case EnemyActionType.Special:
                ResolveEnemySpecial(enemy, intent);
                break;
        }

        OnEnemyResolve?.Invoke(enemy, rollResult);
        enemy.AdvanceBehaviorIndex();
        enemy.CheckPhaseTransition();
    }

    // ═══════════════════════════════════════
    // 玩家出牌（由 UI 调用）
    // ═══════════════════════════════════════

    /// <summary>
    /// 玩家选择卡牌（由 CardUI 调用）
    /// </summary>
    public void SelectCard(CardInstance card)
    {
        if (CurrentPhase != BattlePhase.PlayerAction || _isProcessing) return;

        if (SelectedCard == card)
        {
            SelectedCard = null;
            SelectedTarget = null;
            Debug.Log($"[出牌] 取消选择:{card.SourceSO.cardName}");
        }
        else
        {
            SelectedCard = card;
            SelectedTarget = null;
            Debug.Log($"[出牌] 选中卡牌:{card.SourceSO.cardName}");

            // 自动选目标
            if (card.SourceSO.targetType == TargetType.Self ||
                card.SourceSO.targetType == TargetType.AllAllies ||
                card.SourceSO.targetType == TargetType.AllEnemies)
            {
                PlaySelectedCard(null);
            }
        }

        OnBattleStateChanged?.Invoke();
    }

    /// <summary>
    /// 玩家选择目标（由 EnemyUI 调用）
    /// </summary>
    public void SelectTarget(EnemyCombatEntity enemy)
    {
        if (CurrentPhase != BattlePhase.PlayerAction || _isProcessing) return;
        if (SelectedCard == null) return;
        if (enemy.IsStealthed || enemy.IsDead) return;

        SelectedTarget = enemy;
        Debug.Log($"[出牌] 选中目标:{enemy.Name}");
        PlaySelectedCard(enemy);
    }

    private void PlaySelectedCard(EnemyCombatEntity target)
    {
        if (SelectedCard == null || _isProcessing) return;
        var card = SelectedCard;
        SelectedCard = null;
        SelectedTarget = null;
        StartCoroutine(PlayCardCoroutine(card, target));
    }

    // ═══════════════════════════════════════
    // 出牌协程（含骰子确认等待）
    // ═══════════════════════════════════════

    private IEnumerator PlayCardCoroutine(CardInstance card,
                                          EnemyCombatEntity target)
    {
        _isProcessing = true;

        // 能量校验
        if (!CurrentBattle.Player.SpendEnergy(card.CurrentCost))
        {
            Debug.LogWarning($"[出牌] 能量不足:{card.SourceSO.cardName}");
            _isProcessing = false;
            yield break;
        }

        // T03. OnCardPlay
        OnCardPlay?.Invoke(card);
        OnCardPlayForUI?.Invoke(card);
        Debug.Log($"[出牌] 打出:{card.SourceSO.cardName} " +
                  $"费用:{card.CurrentCost} 目标:{target?.Name ?? "自身/全体"}");

        _deckManager.PlayCard(card);

        // 无骰子公式的特殊卡直接处理
        if (card.SourceSO.diceEntries == null ||
            card.SourceSO.diceEntries.Count == 0)
        {
            ResolveSpecialCardEffect(card);
            OnCardEnd?.Invoke(card);
            _isProcessing = false;
            yield break;
        }

        // T04. OnBeforeRoll
        OnBeforeRoll?.Invoke(card, null);

        // T05. 执行投掷
        var rollResult = DiceRoller.RollCard(card);

        // T05a. 决心值判定
        _resolveManager.CheckAndGrantResolve(rollResult);

        // T05b. 词缀触发
        ApplyAffixes(card, rollResult);

        // 通知 UI 显示骰子结果
        OnDiceRolled?.Invoke(card, rollResult);
        OnDiceRolledForUI?.Invoke(card, rollResult);

        // ★ T06. 进入等待阶段：玩家可使用决心值修改骰子 ★
        _diceConfirmed = false;
        SetPhase(BattlePhase.WaitingForDiceConfirm);
        Debug.Log("[等待] 等待玩家确认骰子结果...");

        yield return new WaitUntil(() => _diceConfirmed || CurrentBattle.IsOver);

        if (CurrentBattle.IsOver)
        {
            _isProcessing = false;
            yield break;
        }

        SetPhase(BattlePhase.PlayerAction);
        Debug.Log("[确认] 骰子已确认，开始结算");

        // T06. OnBeforeResolve
        OnBeforeResolve?.Invoke(card, rollResult);

        // T07. OnResolve
        OnResolve?.Invoke(card, rollResult);

        // T08. OnBeforeEffect
        OnBeforeEffect?.Invoke(card, rollResult);

        // 执行卡牌效果
        yield return StartCoroutine(ResolveCardEffect(card, rollResult, target));

        // T09. OnEffectApplied
        OnEffectApplied?.Invoke(card, rollResult);

        // T10. OnCardEnd
        OnCardEnd?.Invoke(card);

        CheckBattleEnd();
        _isProcessing = false;
    }

    // ═══════════════════════════════════════
    // 骰子确认（由 UI 按钮调用）
    // ═══════════════════════════════════════

    /// <summary>
    /// 玩家点击 Confirm Dice 按钮后调用
    /// </summary>
    public void ConfirmDice()
    {
        if (CurrentPhase != BattlePhase.WaitingForDiceConfirm) return;
        Debug.Log("[确认] 玩家确认骰子");
        _diceConfirmed = true;
    }

    // ═══════════════════════════════════════
    // 玩家结束回合（由 UI 按钮调用）
    // ═══════════════════════════════════════

    /// <summary>
    /// 玩家点击 End Turn 按钮
    /// </summary>
    public void PlayerEndTurn()
    {
        if (CurrentPhase != BattlePhase.PlayerAction || _isProcessing) return;
        Debug.Log("[操作] 玩家结束回合");
        SetPhase(BattlePhase.PlayerTurnEnd);
    }

    // ═══════════════════════════════════════
    // 卡牌效果结算
    // ═══════════════════════════════════════

    private IEnumerator ResolveCardEffect(CardInstance card,
                                          CardRollResult rollResult,
                                          EnemyCombatEntity target)
    {
        switch (card.SourceSO.cardType)
        {
            case CardType.Attack:
                yield return StartCoroutine(
                    ResolveAttackCard(card, rollResult, target));
                break;
            case CardType.Defense:
                ResolveDefenseCard(card, rollResult);
                break;
            case CardType.Skill:
            case CardType.Power:
                ResolveSpecialCardEffect(card);
                break;
        }
    }

    private IEnumerator ResolveAttackCard(CardInstance card,
                                          CardRollResult rollResult,
                                          EnemyCombatEntity target)
    {
        var cardSO = card.SourceSO;

        var targets = new List<EnemyCombatEntity>();
        if (cardSO.targetType == TargetType.AllEnemies)
            targets.AddRange(CurrentBattle.AliveEnemies);
        else if (target != null && !target.IsDead)
            targets.Add(target);

        if (targets.Count == 0)
        {
            Debug.LogWarning("[结算] 没有有效攻击目标");
            yield break;
        }

        for (int hit = 0; hit < rollResult.hitResults.Count; hit++)
        {
            var hitTarget = targets[0];
            if (hitTarget.IsDead) break;

            int hitValue = rollResult.GetHitValue(hit);

            // 全局攻击加成
            hitValue += CurrentBattle.AttackDiceBonusThisTurn;

            // 攻击者状态修正
            hitValue += CurrentBattle.Player.GetAttackDiceModifier();

            // 目标易伤
            float multiplier = hitTarget.GetDamageReceivedMultiplier();
            int finalDamage = Mathf.CeilToInt(hitValue * multiplier);
            finalDamage = Mathf.Max(0, finalDamage);

            int actualDamage = hitTarget.TakeDamage(finalDamage);

            // 吸血词缀
            ProcessLifesteal(card, actualDamage);

            // 毒词缀
            ProcessPoisonAffix(card, hitTarget);

            Debug.Log($"[结算] 第{hit + 1}段 → {hitTarget.Name} " +
                      $"骰子值:{hitValue} 最终伤害:{finalDamage} " +
                      $"HP剩余:{hitTarget.CurrentHP}");

            // 触底奖励
            CheckFloorBonus(card, rollResult, hit);

            yield return new WaitForSeconds(0.15f);
        }

        GameManager.Instance?.CurrentRunData?
            .RecordDamageDealt(rollResult.GetTotalValue());
    }

    private void ResolveDefenseCard(CardInstance card, CardRollResult rollResult)
    {
        int value = rollResult.GetTotalValue();
        value += CurrentBattle.Player.GetDefenseDiceModifier();
        value = Mathf.Max(0, value);

        if (card.SourceSO.effectType == CardEffectType.GainArmor)
        {
            CurrentBattle.Player.AddArmor(value);
            Debug.Log($"[结算] 获得护甲:{value}");
        }
        else
        {
            CurrentBattle.Player.AddShield(value);
            Debug.Log($"[结算] 获得护盾:{value}");
        }
    }

    private void ResolveSpecialCardEffect(CardInstance card)
    {
        switch (card.SourceSO.effectType)
        {
            case CardEffectType.Reroll:
                Debug.Log("[结算] Reroll：请选择要重投的骰子");
                break;
            case CardEffectType.BuffAttackDice:
                CurrentBattle.AddAttackDiceBonusThisTurn(card.SourceSO.effectValue);
                Debug.Log($"[结算] 本回合攻击骰子+{card.SourceSO.effectValue}");
                break;
            case CardEffectType.GainStatusEffect:
                CurrentBattle.Player.AddStatusEffect(
                    card.SourceSO.grantedStatusEffect,
                    card.SourceSO.effectValue);
                break;
            case CardEffectType.FreeReroll:
                Debug.Log("[结算] Dice Mastery 激活");
                break;
        }
    }

    // ═══════════════════════════════════════
    // 敌人行动结算
    // ═══════════════════════════════════════

    private IEnumerator ResolveEnemyAttack(EnemyCombatEntity enemy,
                                            EnemyAction intent,
                                            CardRollResult rollResult)
    {
        for (int hit = 0; hit < intent.hitCount; hit++)
        {
            if (CurrentBattle.Player.IsDead) break;

            int hitValue = rollResult != null
                ? rollResult.GetHitValue(hit)
                : intent.baseValue;

            float multiplier = CurrentBattle.Player.GetDamageReceivedMultiplier();
            int finalDamage = Mathf.CeilToInt(hitValue * multiplier);
            finalDamage = Mathf.Max(0, finalDamage);

            // 战士被动 Tenacity：首次受伤-2
            if (!CurrentBattle.Player.HasTakenFirstDamageThisTurn)
            {
                finalDamage = Mathf.Max(0, finalDamage - 2);
                Debug.Log("[被动] Tenacity 发动，本次伤害-2");
            }

            int actualDamage = CurrentBattle.Player.TakeDamage(finalDamage);
            GameManager.Instance?.CurrentRunData?.TakeDamage(actualDamage);

            Debug.Log($"[敌人结算] {enemy.Name} 第{hit + 1}段 " +
                      $"→ 玩家 伤害:{finalDamage} " +
                      $"玩家HP:{CurrentBattle.Player.CurrentHP}");

            yield return new WaitForSeconds(0.15f);
        }
    }

    private void ResolveEnemyDefend(EnemyCombatEntity enemy,
                                     EnemyAction intent,
                                     CardRollResult rollResult)
    {
        int value = rollResult != null
            ? rollResult.GetTotalValue()
            : intent.baseValue;
        value += enemy.GetShieldBonus();
        enemy.AddShield(value);
        Debug.Log($"[敌人结算] {enemy.Name} 获得护盾:{value}");
    }

    private void ResolveEnemySpecial(EnemyCombatEntity enemy, EnemyAction intent)
    {
        switch (intent.specialEffect)
        {
            case EnemySpecialEffect.GiveCurse:
                Debug.Log($"[敌人特殊] {enemy.Name} 给予玩家诅咒卡");
                break;
            case EnemySpecialEffect.Stealth:
                enemy.SetStealth(true);
                Debug.Log($"[敌人特殊] {enemy.Name} 进入隐身");
                break;
            case EnemySpecialEffect.DiceDowngrade:
                Debug.Log($"[敌人特殊] {enemy.Name} 降级玩家骰子");
                break;
        }
    }

    // ═══════════════════════════════════════
    // 词缀处理
    // ═══════════════════════════════════════

    private void ApplyAffixes(CardInstance card, CardRollResult rollResult)
    {
        if (card.Affixes == null || card.Affixes.Count == 0) return;

        var allDice = rollResult.GetAllDiceFlat();
        foreach (var affix in card.Affixes)
        {
            for (int i = 0; i < allDice.Count; i++)
            {
                var dice = allDice[i];
                if (!AffixTargetsThisDice(affix, dice, i)) continue;
                if (!AffixTriggerMet(affix, dice)) continue;
                ApplySingleAffix(affix, dice, card, rollResult);
            }
        }
    }

    private bool AffixTargetsThisDice(AffixSO affix, DiceRollResult dice, int index)
    {
        return affix.targetDice switch
        {
            AffixTargetDice.All => true,
            AffixTargetDice.SpecificType => dice.diceType == affix.specificDiceType,
            AffixTargetDice.SpecificPosition => index == affix.specificPosition,
            _ => false
        };
    }

    private bool AffixTriggerMet(AffixSO affix, DiceRollResult dice)
    {
        return affix.trigger switch
        {
            AffixTrigger.Always => true,
            AffixTrigger.OnMinRoll => dice.IsNaturalMin,
            AffixTrigger.OnMaxRoll => dice.IsNaturalMax,
            AffixTrigger.OnRollBelow => dice.rawValue < affix.triggerThreshold,
            _ => false
        };
    }

    private void ApplySingleAffix(AffixSO affix, DiceRollResult dice,
                                   CardInstance card, CardRollResult rollResult)
    {
        int intValue = Mathf.RoundToInt(affix.effectValue);
        switch (affix.effectType)
        {
            case AffixEffectType.AddFlat:
                DiceRoller.ModifyDiceValue(dice, dice.modifiedValue + intValue);
                break;
            case AffixEffectType.SetMinimum:
                if (dice.modifiedValue < intValue)
                    DiceRoller.ModifyDiceValue(dice, intValue);
                break;
            case AffixEffectType.Multiply:
                DiceRoller.ModifyDiceValue(dice,
                    Mathf.FloorToInt(dice.modifiedValue * affix.effectValue));
                break;
            case AffixEffectType.DoubleOnMax:
                DiceRoller.ModifyDiceValue(dice, dice.modifiedValue * 2);
                break;
            case AffixEffectType.SetToMax:
                DiceRoller.SetToMax(dice);
                break;
            case AffixEffectType.Reroll:
                DiceRoller.Reroll(dice);
                if (dice.IsNaturalMin) _resolveManager.AddResolve(1);
                break;
            case AffixEffectType.Lifesteal:
            case AffixEffectType.ApplyPoison:
            case AffixEffectType.IgnoreArmor:
                Debug.Log($"[词缀] {affix.affixName} 将在结算阶段生效");
                break;
        }
    }

    private void ProcessLifesteal(CardInstance card, int damageDealt)
    {
        foreach (var affix in card.Affixes)
        {
            if (affix.effectType != AffixEffectType.Lifesteal) continue;
            int heal = CurrentBattle.Player.Heal(damageDealt);
            GameManager.Instance?.CurrentRunData?.Heal(heal);
            Debug.Log($"[词缀] 吸血回复:{heal}");
        }
    }

    private void ProcessPoisonAffix(CardInstance card, EnemyCombatEntity target)
    {
        foreach (var affix in card.Affixes)
        {
            if (affix.effectType != AffixEffectType.ApplyPoison) continue;
            int stacks = Mathf.RoundToInt(affix.effectValue);
            target.AddStatusEffect(StatusEffectType.Poison, stacks);
            Debug.Log($"[词缀] 附加 {stacks} 层毒");
        }
    }

    private void CheckFloorBonus(CardInstance card, CardRollResult rollResult,
                                  int hitIndex)
    {
        if (!card.SourceSO.hasFloorBonus) return;

        var hit = rollResult.GetHit(hitIndex);
        bool anyNaturalMin = false;
        foreach (var dice in hit)
        {
            if (dice.IsNaturalMin) { anyNaturalMin = true; break; }
        }
        if (!anyNaturalMin) return;

        Debug.Log($"[触底奖励] {card.SourceSO.cardName} 触发");
        switch (card.SourceSO.floorBonusType)
        {
            case FloorBonusType.DrawCard:
                _deckManager.DrawCards(card.SourceSO.floorBonusValue);
                break;
            case FloorBonusType.GainEnergy:
                CurrentBattle.Player.GainEnergy(card.SourceSO.floorBonusValue);
                break;
            case FloorBonusType.GainArmor:
                CurrentBattle.Player.AddArmor(card.SourceSO.floorBonusValue);
                break;
            case FloorBonusType.GainResolve:
                _resolveManager.AddResolve(card.SourceSO.floorBonusValue);
                break;
            case FloorBonusType.ReduceNextCardCost:
                if (_deckManager.Hand.Count > 0)
                    _deckManager.Hand[0].ModifyCostThisTurn(
                        -card.SourceSO.floorBonusValue);
                break;
        }
    }

    // ═══════════════════════════════════════
    // 死亡处理
    // ═══════════════════════════════════════

    private void HandleEnemyDeath(EnemyCombatEntity enemy)
    {
        Debug.Log($"[战斗] {enemy.Name} 死亡");
        OnEnemyKilled?.Invoke(enemy);
        GameManager.Instance?.CurrentRunData?.RecordKill();
        CheckBattleEnd();
    }

    private void HandlePlayerDeath()
    {
        Debug.Log("[战斗] 玩家死亡");
        if (!CurrentBattle.IsOver)
            CurrentBattle.EndBattle(false);
    }

    private void CheckBattleEnd()
    {
        if (CurrentBattle.IsOver) return;

        if (CurrentBattle.Player.IsDead)
        {
            CurrentBattle.EndBattle(false);
        }
        else if (CurrentBattle.AllEnemiesDead())
        {
            CurrentBattle.EndBattle(true);
            SyncHPToRunData();
        }
    }

    private void SyncHPToRunData()
    {
        var runData = GameManager.Instance?.CurrentRunData;
        if (runData == null) return;
        int playerHP = CurrentBattle.Player.CurrentHP;
        int maxHP = CurrentBattle.Player.MaxHP;
        runData.Heal(maxHP);
        runData.TakeDamage(maxHP - playerHP);
    }

    // ═══════════════════════════════════════
    // 工具
    // ═══════════════════════════════════════

    private void SetPhase(BattlePhase phase)
    {
        CurrentPhase = phase;
        Debug.Log($"[阶段] → {phase}");
        OnBattleStateChanged?.Invoke();
    }
}