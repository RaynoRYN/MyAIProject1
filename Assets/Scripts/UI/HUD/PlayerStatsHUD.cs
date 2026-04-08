using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 玩家状态 HUD：HP、护盾、护甲、能量、决心值
/// </summary>
public class PlayerStatsHUD : MonoBehaviour
{
    // ═══════════════════════════════════════
    // UI 组件引用
    // ═══════════════════════════════════════

    [Header("HP")]
    [SerializeField] private Slider _hpBar;
    [SerializeField] private TextMeshProUGUI _hpText;

    [Header("护盾 / 护甲")]
    [SerializeField] private TextMeshProUGUI _shieldText;
    [SerializeField] private TextMeshProUGUI _armorText;

    [Header("能量")]
    [SerializeField] private Transform _energyContainer;
    [SerializeField] private GameObject _energyDotPrefab;
    [SerializeField] private Color _energyFullColor = new Color(0.3f, 0.8f, 1f);
    [SerializeField] private Color _energyEmptyColor = new Color(0.2f, 0.2f, 0.2f);

    [Header("决心值")]
    [SerializeField] private Slider _resolveBar;
    [SerializeField] private TextMeshProUGUI _resolveText;

    // ═══════════════════════════════════════
    // 运行时
    // ═══════════════════════════════════════

    private List<Image> _energyDots = new List<Image>();
    private PlayerCombatEntity _player;

    // ═══════════════════════════════════════
    // 绑定
    // ═══════════════════════════════════════

    /// <summary>
    /// 绑定玩家战斗实体，注册事件
    /// </summary>
    public void Bind(PlayerCombatEntity player)
    {
        // 取消旧绑定
        if (_player != null)
        {
            _player.OnHPChanged -= RefreshHP;
            _player.OnShieldChanged -= RefreshShield;
            _player.OnArmorChanged -= RefreshArmor;
            _player.OnEnergyChanged -= RefreshEnergy;
        }

        _player = player;

        // 初始化能量点
        InitEnergyDots(player.MaxEnergy);

        // 注册新监听
        player.OnHPChanged += RefreshHP;
        player.OnShieldChanged += RefreshShield;
        player.OnArmorChanged += RefreshArmor;
        player.OnEnergyChanged += RefreshEnergy;

        // 绑定决心值
        var resolveManager = ResolveManager.Instance;
        if (resolveManager != null)
            resolveManager.OnResolveChanged += RefreshResolve;

        RefreshAll(player);
    }

    // ═══════════════════════════════════════
    // 初始化
    // ═══════════════════════════════════════

    private void InitEnergyDots(int maxEnergy)
    {
        if (_energyContainer == null || _energyDotPrefab == null) return;

        // 清除旧的能量点
        foreach (var dot in _energyDots)
        {
            if (dot != null) Destroy(dot.gameObject);
        }
        _energyDots.Clear();

        // 创建新的能量点
        for (int i = 0; i < maxEnergy; i++)
        {
            var go = Instantiate(_energyDotPrefab, _energyContainer);
            var img = go.GetComponent<Image>();
            if (img != null) _energyDots.Add(img);
        }
    }

    // ═══════════════════════════════════════
    // 全量刷新
    // ═══════════════════════════════════════

    public void RefreshAll(PlayerCombatEntity player)
    {
        RefreshHP(player.CurrentHP, player.MaxHP);
        RefreshShield(player.Shield);
        RefreshArmor(player.Armor);
        RefreshEnergy(player.CurrentEnergy, player.MaxEnergy);

        var resolveManager = ResolveManager.Instance;
        if (resolveManager != null)
            RefreshResolve(resolveManager.CurrentResolve, resolveManager.MaxResolve);
    }

    // ═══════════════════════════════════════
    // 单项刷新
    // ═══════════════════════════════════════

    private void RefreshHP(int current, int max)
    {
        if (_hpBar != null)
            _hpBar.value = max > 0 ? (float)current / max : 0;

        if (_hpText != null)
            _hpText.text = $"{current} / {max}";
    }

    private void RefreshShield(int shield)
    {
        if (_shieldText != null)
        {
            _shieldText.gameObject.SetActive(shield > 0);
            _shieldText.text = $"Shield: {shield}";
        }
    }

    private void RefreshArmor(int armor)
    {
        if (_armorText != null)
        {
            _armorText.gameObject.SetActive(armor > 0);
            _armorText.text = $"Armor: {armor}";
        }
    }

    private void RefreshEnergy(int current, int max)
    {
        for (int i = 0; i < _energyDots.Count; i++)
        {
            if (_energyDots[i] != null)
                _energyDots[i].color = i < current
                    ? _energyFullColor
                    : _energyEmptyColor;
        }
    }

    private void RefreshResolve(int current, int max)
    {
        if (_resolveBar != null)
            _resolveBar.value = max > 0 ? (float)current / max : 0;

        if (_resolveText != null)
            _resolveText.text = $"Resolve: {current} / {max}";
    }

    private void OnDestroy()
    {
        if (_player != null)
        {
            _player.OnHPChanged -= RefreshHP;
            _player.OnShieldChanged -= RefreshShield;
            _player.OnArmorChanged -= RefreshArmor;
            _player.OnEnergyChanged -= RefreshEnergy;
        }

        var resolveManager = ResolveManager.Instance;
        if (resolveManager != null)
            resolveManager.OnResolveChanged -= RefreshResolve;
    }
}