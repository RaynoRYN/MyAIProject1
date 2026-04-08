using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 单次骰子投掷结果
/// </summary>
[System.Serializable]
public class DiceRollResult
{
    /// <summary> 骰子类型 </summary>
    public DiceType diceType;
    /// <summary> 投掷原始值（1 ~ 面数） </summary>
    public int rawValue;
    /// <summary> 结果乘数（来自 DiceEntry.resultMultiplier） </summary>
    public int multiplier;
    /// <summary> 修正后的值（词缀/决心值作用后） </summary>
    public int modifiedValue;
    /// <summary> 是否已被修改（词缀/决心值改过） </summary>
    public bool wasModified;
    /// <summary> 是否触发优势骰（投两次取高） </summary>
    public bool wasAdvantage;
    /// <summary> 优势骰的第二次原始值（wasAdvantage=true时有效） </summary>
    public int advantageSecondRoll;

    /// <summary>
    /// 该骰子最终贡献的数值（modifiedValue × multiplier）
    /// </summary>
    public int FinalContribution => modifiedValue * multiplier;

    /// <summary>
    /// 是否为自然最小值（rawValue == 1，用于决心值判定）
    /// </summary>
    public bool IsNaturalMin => rawValue == 1;

    /// <summary>
    /// 是否为自然最大值（rawValue == 面数）
    /// </summary>
    public bool IsNaturalMax => rawValue == (int)diceType;
}

/// <summary>
/// 一张卡牌一次出牌的完整投掷结果（包含所有段数）
/// </summary>
public class CardRollResult
{
    /// <summary> 所有段的骰子结果列表（每段对应一个List） </summary>
    public List<List<DiceRollResult>> hitResults = new List<List<DiceRollResult>>();

    /// <summary> 固定基础值（来自 CardSO.baseValue） </summary>
    public int baseValue;

    /// <summary> 段数 </summary>
    public int hitCount;

    /// <summary>
    /// 获取指定段的所有骰子结果
    /// </summary>
    public List<DiceRollResult> GetHit(int hitIndex)
    {
        if (hitIndex < 0 || hitIndex >= hitResults.Count) return null;
        return hitResults[hitIndex];
    }

    /// <summary>
    /// 计算指定段的最终数值（baseValue + 所有骰子 FinalContribution 之和）
    /// </summary>
    public int GetHitValue(int hitIndex)
    {
        var hit = GetHit(hitIndex);
        if (hit == null) return 0;

        int total = baseValue;
        foreach (var dice in hit)
        {
            total += dice.FinalContribution;
        }
        return Mathf.Max(0, total);
    }

    /// <summary>
    /// 计算所有段的总数值
    /// </summary>
    public int GetTotalValue()
    {
        int total = 0;
        for (int i = 0; i < hitResults.Count; i++)
        {
            total += GetHitValue(i);
        }
        return total;
    }

    /// <summary>
    /// 获取所有段中所有骰子结果的扁平列表（用于词缀/决心值遍历）
    /// </summary>
    public List<DiceRollResult> GetAllDiceFlat()
    {
        var result = new List<DiceRollResult>();
        foreach (var hit in hitResults)
        {
            result.AddRange(hit);
        }
        return result;
    }
}

/// <summary>
/// 骰子投掷器：负责执行实际的随机投掷逻辑
/// </summary>
public static class DiceRoller
{
    // ═══════════════════════════════════════
    // 核心投掷方法
    // ═══════════════════════════════════════

    /// <summary>
    /// 投掷单颗骰子，返回原始值（1 ~ 面数）
    /// </summary>
    /// <param name="diceType">骰子类型</param>
    /// <returns>投掷原始值</returns>
    public static int RollOne(DiceType diceType)
    {
        int faces = (int)diceType;
        return Random.Range(1, faces + 1);
    }

    /// <summary>
    /// 投掷单颗骰子（优势骰：投两次取高）
    /// </summary>
    /// <param name="diceType">骰子类型</param>
    /// <param name="secondRoll">输出：第二次原始值</param>
    /// <returns>两次中较高的值</returns>
    public static int RollOneAdvantage(DiceType diceType, out int secondRoll)
    {
        int roll1 = RollOne(diceType);
        int roll2 = RollOne(diceType);
        secondRoll = roll2;
        return Mathf.Max(roll1, roll2);
    }

    /// <summary>
    /// 投掷单个 DiceEntry，返回 DiceRollResult（不含词缀/决心值修正）
    /// </summary>
    /// <param name="entry">骰子条目</param>
    /// <param name="useAdvantage">是否使用优势骰</param>
    public static DiceRollResult RollEntry(DiceEntry entry, bool useAdvantage = false)
    {
        var result = new DiceRollResult
        {
            diceType = entry.diceType,
            multiplier = entry.resultMultiplier,
            wasModified = false,
            wasAdvantage = useAdvantage
        };

        if (useAdvantage)
        {
            result.rawValue = RollOneAdvantage(entry.diceType, out result.advantageSecondRoll);
        }
        else
        {
            result.rawValue = RollOne(entry.diceType);
        }

        // 初始化 modifiedValue 等于 rawValue，后续由词缀/决心值修改
        result.modifiedValue = result.rawValue;

        return result;
    }

    // ═══════════════════════════════════════
    // 卡牌级投掷方法
    // ═══════════════════════════════════════

    /// <summary>
    /// 对一张卡牌的公式执行完整投掷，返回 CardRollResult
    /// 注意：此时仅完成原始值投掷，词缀/决心值修正在 BattleManager 的后续阶段处理
    /// </summary>
    /// <param name="cardInstance">卡牌运行时实例</param>
    /// <param name="useAdvantageOnAll">是否对所有骰子使用优势骰</param>
    public static CardRollResult RollCard(CardInstance cardInstance, bool useAdvantageOnAll = false)
    {
        var cardSO = cardInstance.SourceSO;
        var rollResult = new CardRollResult
        {
            baseValue = cardSO.baseValue,
            hitCount = cardSO.hitCount
        };

        // 按段数循环投掷
        for (int hit = 0; hit < cardSO.hitCount; hit++)
        {
            var hitDiceList = new List<DiceRollResult>();

            foreach (var entry in cardSO.diceEntries)
            {
                var diceResult = RollEntry(entry, useAdvantageOnAll);
                hitDiceList.Add(diceResult);

                Debug.Log($"[投掷] 卡牌:{cardSO.cardName} 第{hit + 1}段 " +
                          $"骰子:{diceResult.diceType} " +
                          $"原始值:{diceResult.rawValue}" +
                          (useAdvantageOnAll ? $"(优势骰 另一个:{diceResult.advantageSecondRoll})" : ""));
            }

            rollResult.hitResults.Add(hitDiceList);
        }

        return rollResult;
    }

    /// <summary>
    /// 对敌人行动执行投掷，返回 CardRollResult（复用同一结构）
    /// </summary>
    /// <param name="action">敌人行动数据</param>
    /// <param name="useAdvantageOnAll">是否使用优势骰</param>
    public static CardRollResult RollEnemyAction(EnemyAction action, bool useAdvantageOnAll = false)
    {
        var rollResult = new CardRollResult
        {
            baseValue = action.baseValue,
            hitCount = action.hitCount
        };

        for (int hit = 0; hit < action.hitCount; hit++)
        {
            var hitDiceList = new List<DiceRollResult>();

            foreach (var entry in action.diceEntries)
            {
                var diceResult = RollEntry(entry, useAdvantageOnAll);
                hitDiceList.Add(diceResult);

                Debug.Log($"[敌人投掷] 第{hit + 1}段 " +
                          $"骰子:{diceResult.diceType} " +
                          $"原始值:{diceResult.rawValue}" +
                          (useAdvantageOnAll ? $"(优势骰 另一个:{diceResult.advantageSecondRoll})" : ""));
            }

            rollResult.hitResults.Add(hitDiceList);
        }

        return rollResult;
    }

    // ═══════════════════════════════════════
    // 工具方法
    // ═══════════════════════════════════════

    /// <summary>
    /// 修改一个已投出的 DiceRollResult 的 modifiedValue，并标记已修改
    /// </summary>
    /// <param name="diceResult">目标骰子结果</param>
    /// <param name="newValue">新数值（会被 Clamp 在 1 ~ 面数 之间）</param>
    public static void ModifyDiceValue(DiceRollResult diceResult, int newValue)
    {
        int faces = (int)diceResult.diceType;
        int clamped = Mathf.Clamp(newValue, 1, faces);
        Debug.Log($"[骰子修改] {diceResult.diceType} " +
                  $"{diceResult.modifiedValue} → {clamped}");
        diceResult.modifiedValue = clamped;
        diceResult.wasModified = true;
    }

    /// <summary>
    /// 将骰子结果设为该骰子的最大值
    /// </summary>
    public static void SetToMax(DiceRollResult diceResult)
    {
        ModifyDiceValue(diceResult, (int)diceResult.diceType);
    }

    /// <summary>
    /// 重投一颗骰子（保留类型和乘数，重新生成原始值）
    /// </summary>
    public static void Reroll(DiceRollResult diceResult)
    {
        int oldValue = diceResult.rawValue;
        diceResult.rawValue = RollOne(diceResult.diceType);
        diceResult.modifiedValue = diceResult.rawValue;
        diceResult.wasModified = true;
        Debug.Log($"[重投] {diceResult.diceType} {oldValue} → {diceResult.rawValue}");
    }

    /// <summary>
    /// 获取指定骰子类型的最大面数
    /// </summary>
    public static int GetFaces(DiceType diceType) => (int)diceType;

    /// <summary>
    /// 获取指定骰子类型的期望值
    /// </summary>
    public static float GetExpectedValue(DiceType diceType) => ((int)diceType + 1) / 2f;
}