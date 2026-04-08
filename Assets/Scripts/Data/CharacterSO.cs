using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 卡组条目：一张卡牌及其数量
/// </summary>
[Serializable]
public class DeckEntry
{
    public CardSO card;
    [Range(1, 10)]
    public int count = 1;
}

/// <summary>
/// 角色数据定义（ScriptableObject）
/// </summary>
[CreateAssetMenu(fileName = "NewCharacter", menuName = "DiceAndDestiny/Character")]
public class CharacterSO : ScriptableObject
{
    [Header("基础信息")]
    public string characterId;
    public string characterName;
    public int maxHP;
    public int baseEnergy = 3;
    public int handSize = 5;

    [Header("初始卡组")]
    public List<DeckEntry> startingDeck = new List<DeckEntry>();

    [Header("专属卡池（战斗奖励/商店可获取的卡）")]
    public List<CardSO> cardPool = new List<CardSO>();

    [Header("被动技能")]
    public string passiveName;
    [TextArea(2, 4)]
    public string passiveDescription;

    [Header("主动技能")]
    public string activeName;
    [TextArea(2, 4)]
    public string activeDescription;
    public int activeCooldown = 3;

    /// <summary>
    /// 将初始卡组展开为完整卡牌列表（含重复）
    /// </summary>
    public List<CardSO> GetStartingDeckExpanded()
    {
        var result = new List<CardSO>();
        foreach (var entry in startingDeck)
        {
            if (entry.card == null) continue;
            for (int i = 0; i < entry.count; i++)
            {
                result.Add(entry.card);
            }
        }
        return result;
    }
}