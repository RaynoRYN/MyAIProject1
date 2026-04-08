using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 单局运行时数据容器
/// 存储整局游戏的状态（角色、HP、金币、当前层等）
/// GameManager 持有此对象，单局开始时创建，结束后销毁
/// </summary>
public class RunData
{
    // ═══════════════════════════════════════
    // 角色数据
    // ═══════════════════════════════════════

    /// <summary> 选定的角色 SO </summary>
    public CharacterSO Character { get; private set; }

    // ═══════════════════════════════════════
    // 生命值
    // ═══════════════════════════════════════

    /// <summary> 当前 HP </summary>
    public int CurrentHP { get; private set; }

    /// <summary> 最大 HP </summary>
    public int MaxHP { get; private set; }

    /// <summary> HP 是否归零 </summary>
    public bool IsDead => CurrentHP <= 0;

    // ═══════════════════════════════════════
    // 经济
    // ═══════════════════════════════════════

    /// <summary> 当前金币 </summary>
    public int Gold { get; private set; }

    // ═══════════════════════════════════════
    // 地图进度
    // ═══════════════════════════════════════

    /// <summary> 当前层数（1-based） </summary>
    public int CurrentFloor { get; private set; }

    /// <summary> 当前层剩余行动点 </summary>
    public int RemainingAP { get; private set; }

    /// <summary> 当前层最大行动点（由 MapConfigSO 决定） </summary>
    public int MaxAP { get; private set; }

    // ═══════════════════════════════════════
    // 统计数据（用于结算界面）
    // ═══════════════════════════════════════

    /// <summary> 击杀敌人总数 </summary>
    public int TotalKills { get; private set; }

    /// <summary> 累计造成伤害 </summary>
    public int TotalDamageDealt { get; private set; }

    /// <summary> 累计受到伤害 </summary>
    public int TotalDamageTaken { get; private set; }

    /// <summary> 经历的战斗场数 </summary>
    public int BattlesCount { get; private set; }

    // ═══════════════════════════════════════
    // 初始化
    // ═══════════════════════════════════════

    /// <summary>
    /// 创建新的单局数据
    /// </summary>
    /// <param name="character">选择的角色</param>
    public RunData(CharacterSO character)
    {
        Character = character;
        MaxHP = character.maxHP;
        CurrentHP = character.maxHP;
        Gold = 0;
        CurrentFloor = 1;
        TotalKills = 0;
        TotalDamageDealt = 0;
        TotalDamageTaken = 0;
        BattlesCount = 0;

        Debug.Log($"[RunData] 新局开始 角色:{character.characterName} HP:{MaxHP}");
    }

    // ═══════════════════════════════════════
    // HP 操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 受到伤害（不会低于0）
    /// </summary>
    /// <param name="amount">伤害量（正数）</param>
    public void TakeDamage(int amount)
    {
        int actual = Mathf.Max(0, amount);
        CurrentHP = Mathf.Max(0, CurrentHP - actual);
        TotalDamageTaken += actual;
        Debug.Log($"[RunData] 受到伤害:{actual} 剩余HP:{CurrentHP}/{MaxHP}");
    }

    /// <summary>
    /// 恢复 HP（不超过上限）
    /// </summary>
    /// <param name="amount">恢复量（正数）</param>
    public void Heal(int amount)
    {
        int actual = Mathf.Max(0, amount);
        int before = CurrentHP;
        CurrentHP = Mathf.Min(MaxHP, CurrentHP + actual);
        Debug.Log($"[RunData] 恢复HP:{CurrentHP - before} 当前HP:{CurrentHP}/{MaxHP}");
    }

    /// <summary>
    /// 按百分比恢复 HP
    /// </summary>
    /// <param name="percent">百分比（0.0 ~ 1.0）</param>
    public void HealPercent(float percent)
    {
        int amount = Mathf.RoundToInt(MaxHP * Mathf.Clamp01(percent));
        Heal(amount);
    }

    // ═══════════════════════════════════════
    // 金币操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 获得金币
    /// </summary>
    public void AddGold(int amount)
    {
        Gold += Mathf.Max(0, amount);
        Debug.Log($"[RunData] 获得金币:{amount} 总计:{Gold}");
    }

    /// <summary>
    /// 消耗金币，返回是否成功（金币不足则失败）
    /// </summary>
    public bool SpendGold(int amount)
    {
        if (Gold < amount)
        {
            Debug.LogWarning($"[RunData] 金币不足 需要:{amount} 当前:{Gold}");
            return false;
        }
        Gold -= amount;
        Debug.Log($"[RunData] 消耗金币:{amount} 剩余:{Gold}");
        return true;
    }

    // ═══════════════════════════════════════
    // 地图/行动点操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 初始化当前层的行动点
    /// </summary>
    /// <param name="config">地图配置</param>
    public void InitFloorAP(MapConfigSO config)
    {
        MaxAP = config.maxAP;
        RemainingAP = config.maxAP;
        Debug.Log($"[RunData] 第{CurrentFloor}层 AP初始化:{MaxAP}");
    }

    /// <summary>
    /// 消耗行动点，返回是否还有剩余
    /// </summary>
    /// <param name="amount">消耗量</param>
    public bool SpendAP(int amount)
    {
        RemainingAP = Mathf.Max(0, RemainingAP - amount);
        Debug.Log($"[RunData] 消耗AP:{amount} 剩余:{RemainingAP}/{MaxAP}");
        return RemainingAP > 0;
    }

    /// <summary>
    /// 进入下一层
    /// </summary>
    public void AdvanceFloor()
    {
        CurrentFloor++;
        Debug.Log($"[RunData] 进入第{CurrentFloor}层");
    }

    // ═══════════════════════════════════════
    // 统计数据操作
    // ═══════════════════════════════════════

    /// <summary> 记录击杀 </summary>
    public void RecordKill(int count = 1)
    {
        TotalKills += count;
    }

    /// <summary> 记录造成伤害 </summary>
    public void RecordDamageDealt(int amount)
    {
        TotalDamageDealt += amount;
    }

    /// <summary> 记录一场战斗开始 </summary>
    public void RecordBattleStart()
    {
        BattlesCount++;
    }

    // ═══════════════════════════════════════
    // 结算数据
    // ═══════════════════════════════════════

    /// <summary>
    /// 计算本局获得的命运碎片（用于局外 Meta 系统）
    /// </summary>
    public int CalculateFateShards(bool isVictory)
    {
        int shards = TotalKills * 5;
        if (isVictory) shards += 200;
        Debug.Log($"[RunData] 命运碎片结算:{shards} (击杀{TotalKills} 通关:{isVictory})");
        return shards;
    }
}