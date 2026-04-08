/// <summary>
/// 全局枚举与共享数据结构定义
/// </summary>

using System;

// ═══════════════════════════════════════
// 骰子相关
// ═══════════════════════════════════════

/// <summary>
/// 骰子类型
/// </summary>
public enum DiceType
{
    D4 = 4,
    D6 = 6,
    D8 = 8,
    D10 = 10,
    D12 = 12,
    D20 = 20
}

// ═══════════════════════════════════════
// 卡牌相关
// ═══════════════════════════════════════

/// <summary>
/// 卡牌类型
/// </summary>
public enum CardType
{
    Attack,
    Defense,
    Skill,
    Power,
    Curse
}

/// <summary>
/// 卡牌稀有度
/// </summary>
public enum CardRarity
{
    Common,
    Uncommon,
    Rare,
    Legendary
}

/// <summary>
/// 卡牌公式分类（标准型有保底，赌博型纯骰子）
/// </summary>
public enum CardFormulaType
{
    Standard,
    Gamble,
    Hybrid
}

/// <summary>
/// 卡牌目标类型
/// </summary>
public enum TargetType
{
    SingleEnemy,
    AllEnemies,
    Self,
    AllAllies
}

/// <summary>
/// 卡牌特殊效果类型（非公式类卡牌的行为定义）
/// </summary>
public enum CardEffectType
{
    None,              // 默认行为（Attack=伤害，Defense=护盾）
    GainArmor,         // 防御卡变体：获得护甲而非护盾
    Reroll,            // 重投一颗骰子
    BuffAttackDice,    // 本回合攻击骰子结果+N
    GainStatusEffect,  // 获得指定状态效果
    FreeReroll         // Power：每回合免费重投一次
}

/// <summary>
/// 触底奖励类型（骰出最小值时的额外正面效果）
/// </summary>
public enum FloorBonusType
{
    None,
    DrawCard,
    GainEnergy,
    GainArmor,
    GainResolve,
    ReduceNextCardCost
}

// ═══════════════════════════════════════
// 状态效果相关
// ═══════════════════════════════════════

/// <summary>
/// 状态效果类型
/// </summary>
public enum StatusEffectType
{
    Strength,
    Dexterity,
    Lucky,
    Poison,
    Weakness,
    Vulnerable,
    Armor
}

// ═══════════════════════════════════════
// 敌人相关
// ═══════════════════════════════════════

/// <summary>
/// 敌人行动类型
/// </summary>
public enum EnemyActionType
{
    Attack,
    Defend,
    Buff,
    Special
}

/// <summary>
/// 敌人稀有度
/// </summary>
public enum EnemyRarity
{
    Normal,
    Elite,
    Boss
}

/// <summary>
/// 敌人被动能力
/// </summary>
public enum EnemyPassive
{
    None,
    Armor,               // 拥有固定护甲减伤
    ShieldBonus,         // 护盾效果额外+N
    FirstTurnAdvantage   // 首回合骰子使用优势骰
}

/// <summary>
/// 敌人特殊行动效果
/// </summary>
public enum EnemySpecialEffect
{
    None,
    GiveCurse,       // 给玩家一张诅咒卡
    Stealth,         // 进入隐身（1回合免疫）
    DiceDowngrade    // 随机降级玩家一颗骰子
}

// ═══════════════════════════════════════
// 词缀相关
// ═══════════════════════════════════════

/// <summary>
/// 词缀触发条件
/// </summary>
public enum AffixTrigger
{
    Always,
    OnMinRoll,
    OnMaxRoll,
    OnRollBelow
}

/// <summary>
/// 词缀作用目标骰子
/// </summary>
public enum AffixTargetDice
{
    All,
    SpecificType,
    SpecificPosition
}

/// <summary>
/// 词缀效果类型
/// </summary>
public enum AffixEffectType
{
    AddFlat,           // 骰子结果+N
    SetMinimum,        // 骰子结果若低于N则设为N
    Multiply,          // 骰子结果×N（向下取整）
    DoubleOnMax,       // 掷出最大值时结果翻倍
    SetToMax,          // 将结果设为该骰子最大值
    Reroll,            // 自动重投
    Lifesteal,         // 该骰子造成的伤害回复等量HP
    ApplyPoison,       // 每段命中附加N层毒
    IgnoreArmor,       // 无视护甲
    SetAllFaces,       // 所有面值变为固定值N
    ChangeDiceType,    // 骰子随机变为其他类型
    DowngradeDice      // 骰子降级一档
}

// ═══════════════════════════════════════
// 地图相关
// ═══════════════════════════════════════

/// <summary>
/// 地图格子类型
/// </summary>
public enum CellType
{
    Start,
    Empty,
    Battle,
    Elite,
    Event,
    Chest,
    Campfire,
    Shop,
    Trap,
    Boss
}

// ═══════════════════════════════════════
// 事件相关
// ═══════════════════════════════════════

/// <summary>
/// 事件结果类型
/// </summary>
public enum EventOutcomeType
{
    Nothing,
    ChangeHP,
    ChangeGold,
    GrantRandomCard,
    GrantRandomAffix,
    UpgradeDice,
    AddAffixSlot,
    RemoveCard,
    DiceCheck
}

// ═══════════════════════════════════════
// 全局游戏状态
// ═══════════════════════════════════════

/// <summary>
/// 游戏全局状态（控制当前激活的面板）
/// </summary>
public enum GameState
{
    MainMenu,
    CharacterSelect,
    Map,
    Battle,
    Reward,
    Shop,
    Campfire,
    Event,
    GameOver,
    Victory
}

/// <summary>
/// 战斗内阶段
/// </summary>
public enum BattlePhase
{
    BattleStart,
    PlayerTurnStart,
    PlayerDrawCards,
    PlayerAction,
    WaitingForDiceConfirm,
    PlayerTurnEnd,
    EnemyTurnStart,
    EnemyAction,
    EnemyTurnEnd,
    BattleEnd
}

// ═══════════════════════════════════════
// 战斗时序点
// ═══════════════════════════════════════

/// <summary>
/// 战斗时序点（用于词缀/技能的触发时机注册）
/// </summary>
public enum BattleTiming
{
    OnBattleStart,
    OnTurnStart,
    OnDraw,
    OnCardPlay,
    OnBeforeRoll,
    OnDiceRolled,
    OnResolveGain,
    OnAffixTrigger,
    OnBeforeResolve,
    OnResolve,
    OnBeforeEffect,
    OnEffectApplied,
    OnCardEnd,
    OnTurnEnd,
    OnEnemyTurnStart,
    OnEnemyBeforeRoll,
    OnEnemyDiceRolled,
    OnEnemyBeforeResolve,
    OnEnemyResolve,
    OnEnemyEffectApplied,
    OnEnemyTurnEnd,
    OnBattleEnd,
    OnDamageTaken,
    OnHeal,
    OnShieldBreak,
    OnKill
}

// ═══════════════════════════════════════
// 共享数据结构
// ═══════════════════════════════════════

/// <summary>
/// 骰子条目：表示一次骰子投掷及其结果乘数
/// 例如 [D6]*2 表示投一次D6，结果乘以2
/// </summary>
[Serializable]
public class DiceEntry
{
    public DiceType diceType = DiceType.D6;
    public int resultMultiplier = 1;
}