using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 敌人单次行动数据
/// </summary>
[Serializable]
public class EnemyAction
{
    [Tooltip("行动类型")]
    public EnemyActionType actionType = EnemyActionType.Attack;

    [Header("骰子公式")]
    public int baseValue;
    public List<DiceEntry> diceEntries = new List<DiceEntry>();
    [Tooltip("段数：>1时多段攻击")]
    public int hitCount = 1;

    [Header("特殊效果")]
    public EnemySpecialEffect specialEffect = EnemySpecialEffect.None;

    /// <summary>
    /// 生成意图显示文本
    /// </summary>
    public string GetIntentDisplay()
    {
        // 特殊行动
        if (specialEffect != EnemySpecialEffect.None && diceEntries.Count == 0)
        {
            return specialEffect switch
            {
                EnemySpecialEffect.GiveCurse => "💀 Curse",
                EnemySpecialEffect.Stealth => "🌑 Stealth",
                EnemySpecialEffect.DiceDowngrade => "⬇ Downgrade",
                _ => "❓ Special"
            };
        }

        // 普通行动：组装公式显示
        string icon = actionType switch
        {
            EnemyActionType.Attack => "⚔",
            EnemyActionType.Defend => "🛡",
            EnemyActionType.Buff => "⬆",
            _ => "❓"
        };

        var parts = new List<string>();
        if (baseValue > 0) parts.Add(baseValue.ToString());
        foreach (var entry in diceEntries)
        {
            string s = $"[{entry.diceType}]";
            if (entry.resultMultiplier > 1) s += $"×{entry.resultMultiplier}";
            parts.Add(s);
        }
        string formula = string.Join("+", parts);
        if (hitCount > 1) formula += $" ×{hitCount}";

        return $"{icon} {formula}";
    }
}

/// <summary>
/// 敌人数据定义（ScriptableObject）
/// </summary>
[CreateAssetMenu(fileName = "NewEnemy", menuName = "DiceAndDestiny/Enemy")]
public class EnemySO : ScriptableObject
{
    [Header("基础信息")]
    public string enemyId;
    public string enemyName;
    public int maxHP;
    public EnemyRarity rarity;

    [Header("行为序列（循环执行）")]
    public List<EnemyAction> behaviorSequence = new List<EnemyAction>();

    [Header("被动能力")]
    public EnemyPassive passiveAbility = EnemyPassive.None;
    [Tooltip("被动能力数值参数（如护甲值、护盾加成值）")]
    public int passiveValue;

    [Header("阶段2（仅Boss）")]
    public bool hasPhaseTwo;
    [Range(0f, 1f)]
    [Tooltip("切换到阶段2的HP百分比阈值")]
    public float phaseTwoHPThreshold = 0.5f;
    public List<EnemyAction> phaseTwoActions = new List<EnemyAction>();
    public EnemyPassive phaseTwoPassive = EnemyPassive.None;
    public int phaseTwoPassiveValue;
}