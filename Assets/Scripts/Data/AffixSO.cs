using UnityEngine;

/// <summary>
/// 词缀数据定义（ScriptableObject）
/// </summary>
[CreateAssetMenu(fileName = "NewAffix", menuName = "DiceAndDestiny/Affix")]
public class AffixSO : ScriptableObject
{
    [Header("基础信息")]
    public string affixId;
    public string affixName;
    public CardRarity rarity;

    [Header("触发条件")]
    public AffixTrigger trigger = AffixTrigger.Always;
    [Tooltip("当 trigger=OnRollBelow 时，低于此值触发")]
    public int triggerThreshold;

    [Header("作用目标")]
    public AffixTargetDice targetDice = AffixTargetDice.All;
    [Tooltip("当 targetDice=SpecificType 时指定骰子类型")]
    public DiceType specificDiceType;
    [Tooltip("当 targetDice=SpecificPosition 时指定骰子位置（从0开始）")]
    public int specificPosition;

    [Header("效果")]
    public AffixEffectType effectType;
    [Tooltip("效果数值参数")]
    public float effectValue;

    [Header("描述")]
    [TextArea(2, 4)]
    public string description;
}