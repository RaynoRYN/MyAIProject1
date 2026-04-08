using System.Collections.Generic;

/// <summary>
/// 单场战斗的运行时数据容器
/// BattleManager 持有此对象，战斗开始时创建，结束后读取结果
/// </summary>
public class BattleData
{
    // ═══════════════════════════════════════
    // 战斗参与者
    // ═══════════════════════════════════════

    /// <summary> 玩家战斗实体 </summary>
    public PlayerCombatEntity Player { get; private set; }

    /// <summary> 所有敌人战斗实体 </summary>
    public List<EnemyCombatEntity> Enemies { get; private set; }
        = new List<EnemyCombatEntity>();

    /// <summary> 存活的敌人列表 </summary>
    public List<EnemyCombatEntity> AliveEnemies
    {
        get
        {
            var alive = new List<EnemyCombatEntity>();
            foreach (var e in Enemies)
            {
                if (!e.IsDead) alive.Add(e);
            }
            return alive;
        }
    }

    // ═══════════════════════════════════════
    // 战斗状态
    // ═══════════════════════════════════════

    /// <summary> 当前回合数（1-based） </summary>
    public int TurnNumber { get; private set; }

    /// <summary> 战斗是否结束 </summary>
    public bool IsOver { get; private set; }

    /// <summary> 玩家是否胜利（IsOver=true 时有效） </summary>
    public bool IsVictory { get; private set; }

    // ═══════════════════════════════════════
    // 回合内临时数据
    // ═══════════════════════════════════════

    /// <summary> 本回合攻击骰子全局加成（War Cry / Sharpen 等） </summary>
    public int AttackDiceBonusThisTurn { get; private set; }

    /// <summary> 本回合是否已使用免费重投（Dice Mastery 等） </summary>
    public bool UsedFreeRerollThisTurn { get; private set; }

    // ═══════════════════════════════════════
    // 战斗奖励
    // ═══════════════════════════════════════

    /// <summary> 战斗结束后奖励的金币 </summary>
    public int RewardGold { get; private set; }

    // ═══════════════════════════════════════
    // 初始化
    // ═══════════════════════════════════════

    public BattleData(PlayerCombatEntity player, List<EnemyCombatEntity> enemies,
                      int rewardGold = 15)
    {
        Player = player;
        Enemies = enemies;
        TurnNumber = 0;
        IsOver = false;
        IsVictory = false;
        RewardGold = rewardGold;
    }

    // ═══════════════════════════════════════
    // 回合推进
    // ═══════════════════════════════════════

    /// <summary>
    /// 推进到下一回合，清除回合内临时数据
    /// </summary>
    public void AdvanceTurn()
    {
        TurnNumber++;
        AttackDiceBonusThisTurn = 0;
        UsedFreeRerollThisTurn = false;
    }

    // ═══════════════════════════════════════
    // 回合内加成
    // ═══════════════════════════════════════

    /// <summary>
    /// 增加本回合攻击骰子加成
    /// </summary>
    public void AddAttackDiceBonusThisTurn(int bonus)
    {
        AttackDiceBonusThisTurn += bonus;
    }

    /// <summary>
    /// 标记本回合已使用免费重投
    /// </summary>
    public void MarkFreeRerollUsed()
    {
        UsedFreeRerollThisTurn = true;
    }

    // ═══════════════════════════════════════
    // 战斗结束
    // ═══════════════════════════════════════

    /// <summary>
    /// 标记战斗结束
    /// </summary>
    public void EndBattle(bool isVictory)
    {
        IsOver = true;
        IsVictory = isVictory;
    }

    // ═══════════════════════════════════════
    // 查询工具
    // ═══════════════════════════════════════

    /// <summary>
    /// 所有敌人是否全部死亡
    /// </summary>
    public bool AllEnemiesDead()
    {
        foreach (var e in Enemies)
        {
            if (!e.IsDead) return false;
        }
        return true;
    }
}