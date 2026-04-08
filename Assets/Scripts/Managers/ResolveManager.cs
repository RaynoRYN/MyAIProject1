using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 决心值管理器
/// 管理战斗内决心值的获取、存储、消耗
/// </summary>
public class ResolveManager : MonoBehaviour
{
    // ═══════════════════════════════════════
    // 单例
    // ═══════════════════════════════════════

    public static ResolveManager Instance { get; private set; }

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
    // 决心值状态
    // ═══════════════════════════════════════

    private const int MAX_RESOLVE = 10;

    /// <summary> 当前决心值 </summary>
    public int CurrentResolve { get; private set; }

    /// <summary> 决心值上限 </summary>
    public int MaxResolve => MAX_RESOLVE;

    // ═══════════════════════════════════════
    // 事件
    // ═══════════════════════════════════════

    /// <summary> 决心值变化时触发（当前值，最大值） </summary>
    public System.Action<int, int> OnResolveChanged;

    /// <summary> 获得决心值时触发（获得量，触发骰子信息） </summary>
    public System.Action<int, DiceRollResult> OnResolveGained;

    // ═══════════════════════════════════════
    // 初始化
    // ═══════════════════════════════════════

    /// <summary>
    /// 新战斗开始时重置
    /// </summary>
    public void ResetForNewBattle()
    {
        CurrentResolve = 0;
        Debug.Log("[决心值] 重置为0");
        OnResolveChanged?.Invoke(CurrentResolve, MAX_RESOLVE);
    }

    // ═══════════════════════════════════════
    // 获取决心值
    // ═══════════════════════════════════════

    /// <summary>
    /// 检查投掷结果并自动发放决心值
    /// 在 T05a.OnResolveGain 时机调用
    /// </summary>
    /// <param name="rollResult">卡牌投掷结果</param>
    public void CheckAndGrantResolve(CardRollResult rollResult)
    {
        var allDice = rollResult.GetAllDiceFlat();
        foreach (var dice in allDice)
        {
            // 自然最小值（rawValue == 1）触发，在词缀修改之前判定
            if (dice.IsNaturalMin)
            {
                AddResolve(1, dice);
            }
        }
    }

    /// <summary>
    /// 直接增加决心值
    /// </summary>
    /// <param name="amount">增加量</param>
    /// <param name="sourceDice">来源骰子（可为 null）</param>
    public void AddResolve(int amount, DiceRollResult sourceDice = null)
    {
        int before = CurrentResolve;
        CurrentResolve = Mathf.Min(MAX_RESOLVE, CurrentResolve + amount);
        int actual = CurrentResolve - before;

        if (actual > 0)
        {
            Debug.Log($"[决心值] +{actual} → {CurrentResolve}/{MAX_RESOLVE}" +
                      (sourceDice != null
                          ? $"（来自 {sourceDice.diceType} 骰出1）"
                          : ""));
            OnResolveGained?.Invoke(actual, sourceDice);
            OnResolveChanged?.Invoke(CurrentResolve, MAX_RESOLVE);
        }
    }

    // ═══════════════════════════════════════
    // 消耗决心值
    // ═══════════════════════════════════════

    /// <summary>
    /// 尝试消耗决心值，返回是否成功
    /// </summary>
    private bool TrySpendResolve(int amount)
    {
        if (CurrentResolve < amount)
        {
            Debug.LogWarning($"[决心值] 不足 需要:{amount} 当前:{CurrentResolve}");
            return false;
        }
        CurrentResolve -= amount;
        Debug.Log($"[决心值] 消耗:{amount} 剩余:{CurrentResolve}/{MAX_RESOLVE}");
        OnResolveChanged?.Invoke(CurrentResolve, MAX_RESOLVE);
        return true;
    }

    /// <summary>
    /// 消耗1点决心值：目标骰子 +2
    /// </summary>
    /// <param name="targetDice">要修改的骰子结果</param>
    public bool SpendResolveForBoost(DiceRollResult targetDice)
    {
        if (!TrySpendResolve(1)) return false;
        DiceRoller.ModifyDiceValue(targetDice, targetDice.modifiedValue + 2);
        Debug.Log($"[决心值] 消耗1点：骰子+2 → {targetDice.modifiedValue}");
        return true;
    }

    /// <summary>
    /// 消耗2点决心值：重投目标骰子
    /// </summary>
    /// <param name="targetDice">要重投的骰子结果</param>
    public bool SpendResolveForReroll(DiceRollResult targetDice)
    {
        if (!TrySpendResolve(2)) return false;
        DiceRoller.Reroll(targetDice);
        // 重投后重新判定自然1（可能再次获得决心值）
        if (targetDice.IsNaturalMin) AddResolve(1, targetDice);
        Debug.Log($"[决心值] 消耗2点：重投 → {targetDice.rawValue}");
        return true;
    }

    /// <summary>
    /// 消耗3点决心值：目标骰子设为最大值
    /// </summary>
    /// <param name="targetDice">要最大化的骰子结果</param>
    public bool SpendResolveForMaximize(DiceRollResult targetDice)
    {
        if (!TrySpendResolve(3)) return false;
        DiceRoller.SetToMax(targetDice);
        Debug.Log($"[决心值] 消耗3点：设为最大值 → {targetDice.modifiedValue}");
        return true;
    }

    /// <summary>
    /// 消耗5点决心值：全骰增幅（本回合剩余所有骰子 +1）
    /// 通过 BattleManager 的 AttackDiceBonusThisTurn 实现
    /// </summary>
    public bool SpendResolveForGlobalBoost()
    {
        if (!TrySpendResolve(5)) return false;
        BattleManager.Instance?.CurrentBattle?.AddAttackDiceBonusThisTurn(1);
        Debug.Log("[决心值] 消耗5点：全骰增幅+1");
        return true;
    }
}