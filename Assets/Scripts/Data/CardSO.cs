using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// 卡牌数据定义（ScriptableObject）
/// </summary>
[CreateAssetMenu(fileName = "NewCard", menuName = "DiceAndDestiny/Card")]
public class CardSO : ScriptableObject
{
    [Header("基础信息")]
    public string cardId;
    public string cardName;
    public CardType cardType;
    public CardRarity rarity;
    public CardFormulaType formulaType;
    public int energyCost;

    [Header("骰子公式")]
    [Tooltip("固定伤害/护盾基础值")]
    public int baseValue;
    [Tooltip("骰子列表，每个条目代表投掷一颗骰子")]
    public List<DiceEntry> diceEntries = new List<DiceEntry>();
    [Tooltip("段数：>1时每段独立投骰并结算")]
    public int hitCount = 1;

    [Header("目标")]
    public TargetType targetType = TargetType.SingleEnemy;

    [Header("特殊效果")]
    [Tooltip("非公式类卡牌的行为类型")]
    public CardEffectType effectType = CardEffectType.None;
    [Tooltip("特殊效果数值参数")]
    public int effectValue;
    [Tooltip("若 effectType=GainStatusEffect，指定状态类型")]
    public StatusEffectType grantedStatusEffect;

    [Header("词缀槽")]
    [Range(0, 3)]
    public int maxAffixSlots;

    [Header("触底奖励")]
    [Tooltip("骰出最小值时是否触发额外正面效果")]
    public bool hasFloorBonus;
    public FloorBonusType floorBonusType;
    public int floorBonusValue;

    [Header("描述")]
    [TextArea(2, 5)]
    public string description;

    // ═══════════════════════════════════════
    // 工具方法
    // ═══════════════════════════════════════

    /// <summary>
    /// 生成公式显示文本，如 "3+[D6]" 或 "[D4] ×3"
    /// </summary>
    public string GetFormulaDisplay()
    {
        // 技巧/能力卡可能没有公式
        if (diceEntries == null || diceEntries.Count == 0)
        {
            return baseValue > 0 ? baseValue.ToString() : "—";
        }

        var parts = new List<string>();

        if (baseValue > 0)
        {
            parts.Add(baseValue.ToString());
        }

        foreach (var entry in diceEntries)
        {
            string diceStr = $"[{entry.diceType}]";
            if (entry.resultMultiplier > 1)
            {
                diceStr += $"×{entry.resultMultiplier}";
            }
            parts.Add(diceStr);
        }

        string formula = string.Join("+", parts);

        if (hitCount > 1)
        {
            formula += $" ×{hitCount}";
        }

        return formula;
    }

    /// <summary>
    /// 获取卡牌类型的简短标签（用于UI显示）
    /// </summary>
    public string GetTypeLabel()
    {
        return formulaType switch
        {
            CardFormulaType.Standard => "Standard",
            CardFormulaType.Gamble => "Gamble",
            CardFormulaType.Hybrid => "Hybrid",
            _ => ""
        };
    }
}