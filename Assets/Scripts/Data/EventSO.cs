using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 事件选项数据
/// </summary>
[Serializable]
public class EventOptionData
{
    [TextArea(1, 3)]
    public string optionText;

    [Header("前置条件（0表示无条件）")]
    [Tooltip("需要消耗的金币（0=无需金币）")]
    public int goldCost;
    [Tooltip("需要消耗的HP（0=无需HP）")]
    public int hpCost;

    [Header("结果")]
    public EventOutcomeType outcomeType;
    [Tooltip("结果数值（正=获得，负=失去，具体含义取决于outcomeType）")]
    public int value;
    [Tooltip("若结果为获得卡牌/词缀，指定稀有度")]
    public CardRarity rewardRarity;
}

/// <summary>
/// 事件数据定义（ScriptableObject）
/// </summary>
[CreateAssetMenu(fileName = "NewEvent", menuName = "DiceAndDestiny/Event")]
public class EventSO : ScriptableObject
{
    [Header("基础信息")]
    public string eventId;
    public string eventName;
    [TextArea(3, 6)]
    public string description;

    [Header("选项列表")]
    public List<EventOptionData> options = new List<EventOptionData>();
}