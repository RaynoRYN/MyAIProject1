using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 状态效果运行时实例
/// </summary>
public class StatusEffectInstance
{
    /// <summary> 状态效果类型 </summary>
    public StatusEffectType effectType;
    /// <summary> 当前层数/剩余回合数 </summary>
    public int stacks;
    /// <summary> 是否为永久状态（本场战斗不自动消退） </summary>
    public bool isPermanent;

    public StatusEffectInstance(StatusEffectType type, int stacks, bool isPermanent)
    {
        this.effectType = type;
        this.stacks = stacks;
        this.isPermanent = isPermanent;
    }
}

/// <summary>
/// 战斗实体基类：玩家和敌人共用
/// 管理 HP、护盾、护甲、状态效果
/// </summary>
public class CombatEntity
{
    // ═══════════════════════════════════════
    // 基础属性
    // ═══════════════════════════════════════

    /// <summary> 实体名称（用于日志） </summary>
    public string Name { get; protected set; }

    /// <summary> 当前 HP </summary>
    public int CurrentHP { get; protected set; }

    /// <summary> 最大 HP </summary>
    public int MaxHP { get; protected set; }

    /// <summary> 当前护盾 </summary>
    public int Shield { get; protected set; }

    /// <summary> 当前护甲（持久减伤，不清零） </summary>
    public int Armor { get; protected set; }

    /// <summary> 是否死亡 </summary>
    public bool IsDead => CurrentHP <= 0;

    // ═══════════════════════════════════════
    // 状态效果
    // ═══════════════════════════════════════

    private Dictionary<StatusEffectType, StatusEffectInstance> _statusEffects
        = new Dictionary<StatusEffectType, StatusEffectInstance>();

    public IReadOnlyDictionary<StatusEffectType, StatusEffectInstance> StatusEffects
        => _statusEffects;

    // ═══════════════════════════════════════
    // 事件
    // ═══════════════════════════════════════

    /// <summary> HP 变化时触发（当前HP，最大HP） </summary>
    public System.Action<int, int> OnHPChanged;

    /// <summary> 护盾变化时触发 </summary>
    public System.Action<int> OnShieldChanged;

    /// <summary> 护甲变化时触发 </summary>
    public System.Action<int> OnArmorChanged;

    /// <summary> 状态效果变化时触发 </summary>
    public System.Action OnStatusEffectsChanged;

    /// <summary> 死亡时触发 </summary>
    public System.Action OnDeath;

    /// <summary> 护盾被击破时触发 </summary>
    public System.Action OnShieldBreak;

    /// <summary> 受到伤害时触发（实际伤害量） </summary>
    public System.Action<int> OnDamageTaken;

    /// <summary> 受到治疗时触发（实际治疗量） </summary>
    public System.Action<int> OnHeal;

    // ═══════════════════════════════════════
    // 构造
    // ═══════════════════════════════════════

    public CombatEntity(string name, int maxHP)
    {
        Name = name;
        MaxHP = maxHP;
        CurrentHP = maxHP;
        Shield = 0;
        Armor = 0;
    }

    // ═══════════════════════════════════════
    // 伤害结算
    // ═══════════════════════════════════════

    /// <summary>
    /// 受到一次伤害（单段）
    /// 结算顺序：护甲减免 → 护盾抵消 → 扣减HP
    /// </summary>
    /// <param name="rawDamage">原始伤害值</param>
    /// <returns>实际造成的 HP 伤害</returns>
    public int TakeDamage(int rawDamage)
    {
        if (IsDead) return 0;

        int damage = Mathf.Max(0, rawDamage);

        // 步骤1：护甲减免
        int afterArmor = Mathf.Max(0, damage - Armor);
        if (Armor > 0)
        {
            Debug.Log($"[战斗] {Name} 护甲减免:{Armor} " +
                      $"({damage} → {afterArmor})");
        }

        // 步骤2：护盾抵消
        int shieldBefore = Shield;
        int afterShield;
        if (afterArmor <= Shield)
        {
            Shield -= afterArmor;
            afterShield = 0;
        }
        else
        {
            afterShield = afterArmor - Shield;
            bool shieldBroken = Shield > 0;
            Shield = 0;
            if (shieldBroken)
            {
                Debug.Log($"[战斗] {Name} 护盾被击破！");
                OnShieldBreak?.Invoke();
            }
        }

        if (shieldBefore > 0)
        {
            Debug.Log($"[战斗] {Name} 护盾抵消:{shieldBefore - Shield} " +
                      $"护盾剩余:{Shield}");
            OnShieldChanged?.Invoke(Shield);
        }

        // 步骤3：扣减 HP
        int hpDamage = afterShield;
        if (hpDamage > 0)
        {
            CurrentHP = Mathf.Max(0, CurrentHP - hpDamage);
            Debug.Log($"[战斗] {Name} 受到伤害:{hpDamage} " +
                      $"剩余HP:{CurrentHP}/{MaxHP}");
            OnHPChanged?.Invoke(CurrentHP, MaxHP);
            OnDamageTaken?.Invoke(hpDamage);

            if (IsDead)
            {
                Debug.Log($"[战斗] {Name} 已死亡");
                OnDeath?.Invoke();
            }
        }

        return hpDamage;
    }

    /// <summary>
    /// 受到无视护盾和护甲的直接 HP 伤害（毒/陷阱等）
    /// </summary>
    public int TakeDirectDamage(int amount)
    {
        if (IsDead) return 0;
        int damage = Mathf.Max(0, amount);
        CurrentHP = Mathf.Max(0, CurrentHP - damage);
        Debug.Log($"[战斗] {Name} 直接HP伤害:{damage} 剩余HP:{CurrentHP}/{MaxHP}");
        OnHPChanged?.Invoke(CurrentHP, MaxHP);
        OnDamageTaken?.Invoke(damage);
        if (IsDead) OnDeath?.Invoke();
        return damage;
    }

    // ═══════════════════════════════════════
    // 治疗
    // ═══════════════════════════════════════

    /// <summary>
    /// 恢复 HP（不超过最大值）
    /// </summary>
    public int Heal(int amount)
    {
        if (IsDead) return 0;
        int actual = Mathf.Min(amount, MaxHP - CurrentHP);
        actual = Mathf.Max(0, actual);
        CurrentHP += actual;
        if (actual > 0)
        {
            Debug.Log($"[战斗] {Name} 恢复HP:{actual} 当前:{CurrentHP}/{MaxHP}");
            OnHPChanged?.Invoke(CurrentHP, MaxHP);
            OnHeal?.Invoke(actual);
        }
        return actual;
    }

    // ═══════════════════════════════════════
    // 护盾 / 护甲
    // ═══════════════════════════════════════

    /// <summary>
    /// 增加护盾
    /// </summary>
    public void AddShield(int amount)
    {
        int actual = Mathf.Max(0, amount);
        Shield += actual;
        Debug.Log($"[战斗] {Name} 获得护盾:{actual} 当前护盾:{Shield}");
        OnShieldChanged?.Invoke(Shield);
    }

    /// <summary>
    /// 增加护甲
    /// </summary>
    public void AddArmor(int amount)
    {
        int actual = Mathf.Max(0, amount);
        Armor += actual;
        Debug.Log($"[战斗] {Name} 获得护甲:{actual} 当前护甲:{Armor}");
        OnArmorChanged?.Invoke(Armor);
    }

    /// <summary>
    /// 清零护盾
    /// 玩家在己方回合开始时调用，敌人在敌方回合开始时调用
    /// </summary>
    public void ClearShield()
    {
        if (Shield > 0)
        {
            Debug.Log($"[战斗] {Name} 护盾清零（{Shield} → 0）");
            Shield = 0;
            OnShieldChanged?.Invoke(Shield);
        }
    }

    // ═══════════════════════════════════════
    // 状态效果
    // ═══════════════════════════════════════

    /// <summary>
    /// 添加/叠加状态效果
    /// </summary>
    public void AddStatusEffect(StatusEffectType type, int stacks,
                                bool isPermanent = false)
    {
        if (_statusEffects.TryGetValue(type, out var existing))
        {
            existing.stacks += stacks;
            Debug.Log($"[状态] {Name} {type} 叠加至 {existing.stacks} 层");
        }
        else
        {
            _statusEffects[type] = new StatusEffectInstance(type, stacks, isPermanent);
            Debug.Log($"[状态] {Name} 获得 {type} {stacks} 层");
        }
        OnStatusEffectsChanged?.Invoke();
    }

    /// <summary>
    /// 移除状态效果
    /// </summary>
    public void RemoveStatusEffect(StatusEffectType type)
    {
        if (_statusEffects.Remove(type))
        {
            Debug.Log($"[状态] {Name} 移除 {type}");
            OnStatusEffectsChanged?.Invoke();
        }
    }

    /// <summary>
    /// 获取指定状态效果的层数（不存在则返回0）
    /// </summary>
    public int GetStatusStacks(StatusEffectType type)
    {
        return _statusEffects.TryGetValue(type, out var effect) ? effect.stacks : 0;
    }

    /// <summary>
    /// 是否拥有指定状态效果
    /// </summary>
    public bool HasStatusEffect(StatusEffectType type)
    {
        return _statusEffects.ContainsKey(type);
    }

    /// <summary>
    /// 回合开始时处理状态效果（毒/虚弱/易伤递减）
    /// </summary>
    public void ProcessStatusEffectsOnTurnStart()
    {
        var toRemove = new List<StatusEffectType>();

        foreach (var kvp in _statusEffects)
        {
            var effect = kvp.Value;
            switch (effect.effectType)
            {
                case StatusEffectType.Poison:
                    // 毒：受到等于层数的直接HP伤害，层数-1
                    int poisonDmg = effect.stacks;
                    Debug.Log($"[状态] {Name} 中毒发动，受到 {poisonDmg} 点伤害");
                    TakeDirectDamage(poisonDmg);
                    effect.stacks -= 1;
                    if (effect.stacks <= 0) toRemove.Add(kvp.Key);
                    break;

                case StatusEffectType.Weakness:
                    // 虚弱：回合开始递减
                    if (!effect.isPermanent)
                    {
                        effect.stacks -= 1;
                        if (effect.stacks <= 0) toRemove.Add(kvp.Key);
                    }
                    break;

                case StatusEffectType.Vulnerable:
                    // 易伤：回合开始递减
                    if (!effect.isPermanent)
                    {
                        effect.stacks -= 1;
                        if (effect.stacks <= 0) toRemove.Add(kvp.Key);
                    }
                    break;
            }
        }

        foreach (var type in toRemove)
        {
            _statusEffects.Remove(type);
            Debug.Log($"[状态] {Name} {type} 已消退");
        }

        if (toRemove.Count > 0)
            OnStatusEffectsChanged?.Invoke();
    }

    /// <summary>
    /// 回合结束时处理状态效果（幸运递减）
    /// </summary>
    public void ProcessStatusEffectsOnTurnEnd()
    {
        var toRemove = new List<StatusEffectType>();

        foreach (var kvp in _statusEffects)
        {
            var effect = kvp.Value;
            if (effect.effectType == StatusEffectType.Lucky && !effect.isPermanent)
            {
                effect.stacks -= 1;
                if (effect.stacks <= 0) toRemove.Add(kvp.Key);
            }
        }

        foreach (var type in toRemove)
        {
            _statusEffects.Remove(type);
            Debug.Log($"[状态] {Name} {type} 已消退");
        }

        if (toRemove.Count > 0)
            OnStatusEffectsChanged?.Invoke();
    }

    // ═══════════════════════════════════════
    // 数值修正查询
    // ═══════════════════════════════════════

    /// <summary>
    /// 获取攻击骰子的状态修正值（力量+N，虚弱-2）
    /// </summary>
    public int GetAttackDiceModifier()
    {
        int mod = 0;
        mod += GetStatusStacks(StatusEffectType.Strength);
        mod -= HasStatusEffect(StatusEffectType.Weakness) ? 2 : 0;
        return mod;
    }

    /// <summary>
    /// 获取防御骰子的状态修正值（敏捷+N）
    /// </summary>
    public int GetDefenseDiceModifier()
    {
        return GetStatusStacks(StatusEffectType.Dexterity);
    }

    /// <summary>
    /// 获取受到伤害的倍率修正（易伤×1.5）
    /// </summary>
    public float GetDamageReceivedMultiplier()
    {
        return HasStatusEffect(StatusEffectType.Vulnerable) ? 1.5f : 1.0f;
    }

    /// <summary>
    /// 获取幸运修正值（骰子最小值+N）
    /// </summary>
    public int GetLuckyModifier()
    {
        return GetStatusStacks(StatusEffectType.Lucky);
    }

    public override string ToString()
    {
        return $"[{Name}] HP:{CurrentHP}/{MaxHP} " +
               $"护盾:{Shield} 护甲:{Armor} " +
               $"状态:{_statusEffects.Count}个";
    }
}

/// <summary>
/// 玩家战斗实体（扩展自 CombatEntity）
/// </summary>
public class PlayerCombatEntity : CombatEntity
{
    // ═══════════════════════════════════════
    // 角色 SO 引用
    // ═══════════════════════════════════════

    /// <summary> 来源角色 SO </summary>
    public CharacterSO SourceSO { get; private set; }

    // ═══════════════════════════════════════
    // 能量
    // ═══════════════════════════════════════

    /// <summary> 当前能量 </summary>
    public int CurrentEnergy { get; private set; }

    /// <summary> 最大能量 </summary>
    public int MaxEnergy { get; private set; }

    /// <summary> 能量变化时触发 </summary>
    public System.Action<int, int> OnEnergyChanged;

    /// <summary> 是否触发过本回合首次受伤（用于战士被动 Tenacity） </summary>
    public bool HasTakenFirstDamageThisTurn { get; private set; }

    // ═══════════════════════════════════════
    // 构造
    // ═══════════════════════════════════════

    public PlayerCombatEntity(CharacterSO characterSO)
        : base(characterSO.characterName, characterSO.maxHP)
    {
        SourceSO = characterSO;
        MaxEnergy = characterSO.baseEnergy;
        CurrentEnergy = characterSO.baseEnergy;
        HasTakenFirstDamageThisTurn = false;
    }

    // ═══════════════════════════════════════
    // 能量操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 回合开始恢复能量至上限，重置首次受伤标记
    /// </summary>
    public void RestoreEnergyOnTurnStart()
    {
        CurrentEnergy = MaxEnergy;
        HasTakenFirstDamageThisTurn = false;
        Debug.Log($"[能量] 回合开始恢复能量:{CurrentEnergy}/{MaxEnergy}");
        OnEnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);
    }

    /// <summary>
    /// 消耗能量，返回是否成功
    /// </summary>
    public bool SpendEnergy(int amount)
    {
        if (CurrentEnergy < amount)
        {
            Debug.LogWarning($"[能量] 能量不足 需要:{amount} 当前:{CurrentEnergy}");
            return false;
        }
        CurrentEnergy -= amount;
        Debug.Log($"[能量] 消耗:{amount} 剩余:{CurrentEnergy}/{MaxEnergy}");
        OnEnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);
        return true;
    }

    /// <summary>
    /// 获得能量（不超过上限）
    /// </summary>
    public void GainEnergy(int amount)
    {
        CurrentEnergy = Mathf.Min(MaxEnergy, CurrentEnergy + amount);
        Debug.Log($"[能量] 获得:{amount} 当前:{CurrentEnergy}/{MaxEnergy}");
        OnEnergyChanged?.Invoke(CurrentEnergy, MaxEnergy);
    }

    // ═══════════════════════════════════════
    // 受伤重写：记录首次受伤
    // ═══════════════════════════════════════

    /// <summary>
    /// 重写受伤：记录本回合首次受伤（用于 Tenacity 被动判定）
    /// </summary>
    public new int TakeDamage(int rawDamage)
    {
        if (!HasTakenFirstDamageThisTurn)
            HasTakenFirstDamageThisTurn = true;
        return base.TakeDamage(rawDamage);
    }
}

/// <summary>
/// 敌人战斗实体（扩展自 CombatEntity）
/// </summary>
public class EnemyCombatEntity : CombatEntity
{
    /// <summary> 数据来源 SO </summary>
    public EnemySO SourceSO { get; private set; }

    /// <summary> 当前行为序列索引 </summary>
    public int BehaviorIndex { get; private set; }

    /// <summary> 是否已进入阶段2 </summary>
    public bool IsInPhaseTwo { get; private set; }

    /// <summary> 是否处于隐身状态 </summary>
    public bool IsStealthed { get; private set; }

    /// <summary> 当前回合的意图行动 </summary>
    public EnemyAction CurrentIntent { get; private set; }

    public EnemyCombatEntity(EnemySO enemySO)
        : base(enemySO.enemyName, enemySO.maxHP)
    {
        SourceSO = enemySO;
        BehaviorIndex = 0;
        IsInPhaseTwo = false;
        IsStealthed = false;

        // 初始化护甲（来自被动）
        if (enemySO.passiveAbility == EnemyPassive.Armor)
        {
            Armor = enemySO.passiveValue;
            Debug.Log($"[敌人] {Name} 初始护甲:{Armor}");
        }

        RefreshIntent();
    }

    /// <summary>
    /// 刷新当前意图
    /// </summary>
    public void RefreshIntent()
    {
        var sequence = IsInPhaseTwo && SourceSO.hasPhaseTwo
            ? SourceSO.phaseTwoActions
            : SourceSO.behaviorSequence;

        if (sequence == null || sequence.Count == 0)
        {
            CurrentIntent = null;
            return;
        }

        CurrentIntent = sequence[BehaviorIndex % sequence.Count];
        Debug.Log($"[敌人] {Name} 意图更新: {CurrentIntent?.GetIntentDisplay()}");
    }

    /// <summary>
    /// 行动完成后推进行为序列索引
    /// </summary>
    public void AdvanceBehaviorIndex()
    {
        var sequence = IsInPhaseTwo && SourceSO.hasPhaseTwo
            ? SourceSO.phaseTwoActions
            : SourceSO.behaviorSequence;

        if (sequence == null || sequence.Count == 0) return;

        BehaviorIndex = (BehaviorIndex + 1) % sequence.Count;
    }

    /// <summary>
    /// 检查并切换到阶段2
    /// </summary>
    public bool CheckPhaseTransition()
    {
        if (IsInPhaseTwo || !SourceSO.hasPhaseTwo) return false;

        float hpPercent = (float)CurrentHP / MaxHP;
        if (hpPercent <= SourceSO.phaseTwoHPThreshold)
        {
            IsInPhaseTwo = true;
            BehaviorIndex = 0;

            if (SourceSO.phaseTwoPassive == EnemyPassive.Armor)
                Armor = SourceSO.phaseTwoPassiveValue;

            Debug.Log($"[敌人] {Name} 进入阶段2！");
            RefreshIntent();
            return true;
        }
        return false;
    }

    /// <summary>
    /// 设置隐身状态
    /// </summary>
    public void SetStealth(bool value)
    {
        IsStealthed = value;
        Debug.Log($"[敌人] {Name} 隐身状态:{value}");
    }

    /// <summary>
    /// 检查是否为优势骰回合
    /// </summary>
    public bool ShouldUseAdvantageThisTurn(int turnNumber)
    {
        return turnNumber == 1 &&
               SourceSO.passiveAbility == EnemyPassive.FirstTurnAdvantage;
    }

    /// <summary>
    /// 获取护盾加成值（来自被动）
    /// </summary>
    public int GetShieldBonus()
    {
        if (SourceSO.passiveAbility == EnemyPassive.ShieldBonus)
            return SourceSO.passiveValue;
        return 0;
    }
}