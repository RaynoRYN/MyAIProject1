using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// 单个敌人的 UI 控制组件
/// 挂在 Prefab_Enemy 根物体上
/// </summary>
public class EnemyUI : MonoBehaviour, IPointerClickHandler
{
    // ═══════════════════════════════════════
    // UI 组件引用
    // ═══════════════════════════════════════

    [Header("UI 组件")]
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Slider _hpBar;
    [SerializeField] private TextMeshProUGUI _hpText;
    [SerializeField] private TextMeshProUGUI _shieldText;
    [SerializeField] private TextMeshProUGUI _intentText;
    [SerializeField] private TextMeshProUGUI _phaseText;
    [SerializeField] private Image _backgroundImage;
    [SerializeField] private Image _selectionRing;

    [Header("颜色")]
    [SerializeField] private Color _normalColor = new Color(0.5f, 0.15f, 0.15f);
    [SerializeField] private Color _eliteColor = new Color(0.4f, 0.1f, 0.5f);
    [SerializeField] private Color _bossColor = new Color(0.15f, 0.15f, 0.5f);
    [SerializeField] private Color _targetableColor = new Color(1f, 0.5f, 0f, 0.7f);
    [SerializeField] private Color _stealthColor = new Color(0.3f, 0.3f, 0.3f, 0.5f);

    // ═══════════════════════════════════════
    // 运行时数据
    // ═══════════════════════════════════════

    /// <summary> 绑定的敌人战斗实体 </summary>
    public EnemyCombatEntity BoundEnemy { get; private set; }

    // ═══════════════════════════════════════
    // 绑定
    // ═══════════════════════════════════════

    /// <summary>
    /// 绑定敌人实体，注册事件监听，刷新显示
    /// </summary>
    public void Bind(EnemyCombatEntity enemy)
    {
        // 取消旧绑定
        if (BoundEnemy != null)
        {
            BoundEnemy.OnHPChanged -= OnHPChanged;
            BoundEnemy.OnShieldChanged -= OnShieldChanged;
            BoundEnemy.OnDeath -= OnEnemyDeath;
        }

        BoundEnemy = enemy;

        // 注册新监听
        enemy.OnHPChanged += OnHPChanged;
        enemy.OnShieldChanged += OnShieldChanged;
        enemy.OnDeath += OnEnemyDeath;

        // 设置背景颜色
        if (_backgroundImage != null)
        {
            _backgroundImage.color = enemy.SourceSO.rarity switch
            {
                EnemyRarity.Normal => _normalColor,
                EnemyRarity.Elite => _eliteColor,
                EnemyRarity.Boss => _bossColor,
                _ => _normalColor
            };
        }

        RefreshAll();
    }

    // ═══════════════════════════════════════
    // 刷新
    // ═══════════════════════════════════════

    public void RefreshAll()
    {
        if (BoundEnemy == null) return;

        RefreshHP();
        RefreshShield();
        RefreshIntent();
        RefreshPhase();
        RefreshStealth();

        if (_nameText != null)
            _nameText.text = BoundEnemy.Name;
    }

    private void RefreshHP()
    {
        if (_hpBar != null)
            _hpBar.value = (float)BoundEnemy.CurrentHP / BoundEnemy.MaxHP;

        if (_hpText != null)
            _hpText.text = $"{BoundEnemy.CurrentHP} / {BoundEnemy.MaxHP}";
    }

    private void RefreshShield()
    {
        if (_shieldText != null)
        {
            bool hasShield = BoundEnemy.Shield > 0;
            _shieldText.gameObject.SetActive(hasShield);
            _shieldText.text = $"Shield: {BoundEnemy.Shield}";
        }
    }

    public void RefreshIntent()
    {
        if (_intentText == null || BoundEnemy == null) return;

        if (BoundEnemy.CurrentIntent == null)
        {
            _intentText.text = "—";
            return;
        }

        _intentText.text = BoundEnemy.CurrentIntent.GetIntentDisplay();
    }

    private void RefreshPhase()
    {
        if (_phaseText != null)
            _phaseText.gameObject.SetActive(BoundEnemy.IsInPhaseTwo);
    }

    private void RefreshStealth()
    {
        if (_backgroundImage != null && BoundEnemy.IsStealthed)
            _backgroundImage.color = _stealthColor;
    }

    /// <summary>
    /// 设置是否显示"可被选为目标"高亮（玩家选了攻击卡时调用）
    /// </summary>
    public void SetTargetable(bool targetable)
    {
        if (_selectionRing == null) return;
        _selectionRing.gameObject.SetActive(targetable && !BoundEnemy.IsStealthed);
        _selectionRing.color = _targetableColor;
    }

    // ═══════════════════════════════════════
    // 事件回调
    // ═══════════════════════════════════════

    private void OnHPChanged(int current, int max)
    {
        RefreshHP();
    }

    private void OnShieldChanged(int shield)
    {
        RefreshShield();
    }

    private void OnEnemyDeath()
    {
        // 死亡后淡出（白盒阶段直接隐藏）
        gameObject.SetActive(false);
        Debug.Log($"[EnemyUI] {BoundEnemy.Name} UI 隐藏");
    }

    // ═══════════════════════════════════════
    // 点击交互
    // ═══════════════════════════════════════

    public void OnPointerClick(PointerEventData eventData)
    {
        if (BoundEnemy == null || BoundEnemy.IsDead || BoundEnemy.IsStealthed)
            return;

        BattleManager.Instance?.SelectTarget(BoundEnemy);
    }

    private void OnDestroy()
    {
        if (BoundEnemy != null)
        {
            BoundEnemy.OnHPChanged -= OnHPChanged;
            BoundEnemy.OnShieldChanged -= OnShieldChanged;
            BoundEnemy.OnDeath -= OnEnemyDeath;
        }
    }
}