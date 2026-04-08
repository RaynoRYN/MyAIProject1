using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 卡牌运行时实例
/// 卡牌 SO 是模板（不可变），CardInstance 是单局内每张卡的独立副本
/// 支持独立的词缀列表和骰子升级（局内火堆升级不影响 SO 原始数据）
/// </summary>
public class CardInstance
{
    // ═══════════════════════════════════════
    // 只读来源
    // ═══════════════════════════════════════

    /// <summary> 来源 ScriptableObject（模板数据，不可修改） </summary>
    public CardSO SourceSO { get; private set; }

    // ═══════════════════════════════════════
    // 运行时可变数据
    // ═══════════════════════════════════════

    /// <summary>
    /// 骰子升级覆盖表（Key: diceEntries中的索引, Value: 升级后的骰子类型）
    /// 局内火堆升级时写入，不影响 SourceSO
    /// </summary>
    public Dictionary<int, DiceType> DiceUpgradeOverrides { get; private set; }
        = new Dictionary<int, DiceType>();

    /// <summary>
    /// 已装配的词缀列表（运行时，局内火堆/事件附加时写入）
    /// </summary>
    public List<AffixSO> Affixes { get; private set; } = new List<AffixSO>();

    /// <summary>
    /// 当前费用（可被技能/被动临时修改）
    /// </summary>
    public int CurrentCost { get; private set; }

    /// <summary>
    /// 本回合费用修改量（回合结束清零）
    /// </summary>
    private int _costModifierThisTurn;

    // ═══════════════════════════════════════
    // 构造
    // ═══════════════════════════════════════

    /// <summary>
    /// 从 SO 创建卡牌运行时实例
    /// </summary>
    public CardInstance(CardSO source)
    {
        SourceSO = source;
        CurrentCost = source.energyCost;
        _costModifierThisTurn = 0;
    }

    // ═══════════════════════════════════════
    // 词缀操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 尝试装配词缀，返回是否成功（词缀槽不足则失败）
    /// </summary>
    public bool TryAddAffix(AffixSO affix)
    {
        if (Affixes.Count >= SourceSO.maxAffixSlots)
        {
            Debug.LogWarning($"[词缀] {SourceSO.cardName} 词缀槽已满({Affixes.Count}/{SourceSO.maxAffixSlots})");
            return false;
        }
        Affixes.Add(affix);
        Debug.Log($"[词缀] {SourceSO.cardName} 装配词缀:{affix.affixName}");
        return true;
    }

    /// <summary>
    /// 移除词缀
    /// </summary>
    public void RemoveAffix(AffixSO affix)
    {
        if (Affixes.Remove(affix))
        {
            Debug.Log($"[词缀] {SourceSO.cardName} 移除词缀:{affix.affixName}");
        }
    }

    /// <summary>
    /// 词缀槽是否还有空位
    /// </summary>
    public bool HasAffixSlot => Affixes.Count < SourceSO.maxAffixSlots;

    // ═══════════════════════════════════════
    // 骰子升级操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 升级指定索引的骰子（局内火堆行为，不影响SO）
    /// 升级路径: D4→D6→D8→D10→D12（上限D12，局内升级允许到D12）
    /// </summary>
    /// <param name="diceIndex">骰子在 diceEntries 中的索引</param>
    /// <returns>是否升级成功</returns>
    public bool TryUpgradeDice(int diceIndex)
    {
        if (SourceSO.diceEntries == null || diceIndex >= SourceSO.diceEntries.Count)
        {
            Debug.LogWarning($"[骰子升级] 无效的骰子索引:{diceIndex}");
            return false;
        }

        DiceType current = GetEffectiveDiceType(diceIndex);
        DiceType? next = GetNextDiceType(current);

        if (next == null)
        {
            Debug.LogWarning($"[骰子升级] {SourceSO.cardName} 第{diceIndex}颗骰子已达局内上限({current})");
            return false;
        }

        DiceUpgradeOverrides[diceIndex] = next.Value;
        Debug.Log($"[骰子升级] {SourceSO.cardName} 第{diceIndex}颗骰子 {current} → {next.Value}");
        return true;
    }

    /// <summary>
    /// 获取指定索引骰子的当前有效类型（考虑升级覆盖）
    /// </summary>
    public DiceType GetEffectiveDiceType(int diceIndex)
    {
        if (DiceUpgradeOverrides.TryGetValue(diceIndex, out DiceType upgraded))
        {
            return upgraded;
        }
        return SourceSO.diceEntries[diceIndex].diceType;
    }

    /// <summary>
    /// 获取所有有效 DiceEntry（考虑升级覆盖后的副本列表）
    /// </summary>
    public List<DiceEntry> GetEffectiveDiceEntries()
    {
        var result = new List<DiceEntry>();
        for (int i = 0; i < SourceSO.diceEntries.Count; i++)
        {
            result.Add(new DiceEntry
            {
                diceType = GetEffectiveDiceType(i),
                resultMultiplier = SourceSO.diceEntries[i].resultMultiplier
            });
        }
        return result;
    }

    // ═══════════════════════════════════════
    // 费用操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 本回合内临时修改费用（正数=增加，负数=降低，最低为0）
    /// </summary>
    public void ModifyCostThisTurn(int delta)
    {
        _costModifierThisTurn += delta;
        CurrentCost = Mathf.Max(0, SourceSO.energyCost + _costModifierThisTurn);
        Debug.Log($"[费用] {SourceSO.cardName} 本回合费用调整为:{CurrentCost}");
    }

    /// <summary>
    /// 回合结束时重置本回合费用修改
    /// </summary>
    public void ResetTurnCostModifier()
    {
        _costModifierThisTurn = 0;
        CurrentCost = SourceSO.energyCost;
    }

    // ═══════════════════════════════════════
    // 工具
    // ═══════════════════════════════════════

    /// <summary>
    /// 骰子升级路径（局内上限 D12）
    /// </summary>
    private static DiceType? GetNextDiceType(DiceType current)
    {
        return current switch
        {
            DiceType.D4 => DiceType.D6,
            DiceType.D6 => DiceType.D8,
            DiceType.D8 => DiceType.D10,
            DiceType.D10 => DiceType.D12,
            _ => null
        };
    }

    /// <summary>
    /// 生成简要描述（调试用）
    /// </summary>
    public override string ToString()
    {
        return $"[CardInstance] {SourceSO.cardName} " +
               $"Cost:{CurrentCost} " +
               $"Affixes:{Affixes.Count}/{SourceSO.maxAffixSlots}";
    }
}