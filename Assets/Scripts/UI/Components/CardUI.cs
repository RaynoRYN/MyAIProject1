using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// 单张手牌的 UI 控制组件
/// 挂在 Prefab_Card 根物体上
/// </summary>
public class CardUI : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler,
                      IPointerExitHandler
{
    // ═══════════════════════════════════════
    // UI 组件引用
    // ═══════════════════════════════════════

    [Header("UI 组件")]
    [SerializeField] private TextMeshProUGUI _costText;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private TextMeshProUGUI _typeBadgeText;
    [SerializeField] private Image _typeBadgeImage;
    [SerializeField] private TextMeshProUGUI _formulaText;
    [SerializeField] private TextMeshProUGUI _hitCountText;
    [SerializeField] private Image _selectionHighlight;
    [SerializeField] private Image _backgroundImage;

    // ═══════════════════════════════════════
    // 颜色配置
    // ═══════════════════════════════════════

    [Header("卡牌类型颜色")]
    [SerializeField] private Color _attackColor = new Color(0.8f, 0.2f, 0.2f);
    [SerializeField] private Color _defenseColor = new Color(0.2f, 0.4f, 0.8f);
    [SerializeField] private Color _skillColor = new Color(0.2f, 0.7f, 0.3f);
    [SerializeField] private Color _powerColor = new Color(0.7f, 0.3f, 0.8f);
    [SerializeField] private Color _curseColor = new Color(0.4f, 0.4f, 0.4f);

    [Header("公式类型颜色")]
    [SerializeField] private Color _standardColor = new Color(0.9f, 0.9f, 0.9f);
    [SerializeField] private Color _gambleColor = new Color(1.0f, 0.7f, 0.2f);
    [SerializeField] private Color _hybridColor = new Color(0.4f, 0.9f, 0.9f);

    [Header("选中高亮颜色")]
    [SerializeField] private Color _selectedColor = new Color(1f, 1f, 0f, 0.6f);
    [SerializeField] private Color _hoverColor = new Color(1f, 1f, 1f, 0.3f);
    [SerializeField] private Color _unavailableColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);

    [Header("悬浮缩放")]
    [SerializeField] private float _hoverScale = 1.1f;

    // ═══════════════════════════════════════
    // 运行时数据
    // ═══════════════════════════════════════

    /// <summary> 绑定的卡牌实例 </summary>
    public CardInstance BoundCard { get; private set; }

    private bool _isSelected;
    private bool _isAffordable;
    private bool _isHovered;

    // ═══════════════════════════════════════
    // 绑定
    // ═══════════════════════════════════════

    /// <summary>
    /// 绑定卡牌实例，刷新所有显示
    /// </summary>
    public void Bind(CardInstance card)
    {
        BoundCard = card;
        _isSelected = false;
        _isHovered = false;

        // 确保缩放归位（销毁重建时的安全重置）
        transform.localScale = Vector3.one;

        Refresh();
    }

    /// <summary>
    /// 刷新 UI 显示
    /// </summary>
    public void Refresh()
    {
        if (BoundCard == null) return;

        var so = BoundCard.SourceSO;

        _costText.text = BoundCard.CurrentCost.ToString();
        _nameText.text = so.cardName;

        if (_typeBadgeText != null)
            _typeBadgeText.text = so.GetTypeLabel();

        if (_typeBadgeImage != null)
            _typeBadgeImage.color = GetFormulaColor(so.formulaType);

        _formulaText.text = so.GetFormulaDisplay();

        if (_hitCountText != null)
        {
            _hitCountText.gameObject.SetActive(so.hitCount > 1);
            _hitCountText.text = $"×{so.hitCount}";
        }

        if (_backgroundImage != null)
        {
            var baseColor = GetCardTypeColor(so.cardType);
            _backgroundImage.color = baseColor * 0.4f + Color.black * 0.6f;
        }

        UpdateAffordability();
    }

    /// <summary>
    /// 更新是否可支付
    /// </summary>
    public void UpdateAffordability()
    {
        if (BoundCard == null) return;

        var battle = BattleManager.Instance?.CurrentBattle;
        if (battle == null) return;

        _isAffordable = BoundCard.CurrentCost <= battle.Player.CurrentEnergy;

        RefreshHighlight();
    }

    // ═══════════════════════════════════════
    // 高亮状态（统一管理，避免状态冲突）
    // ═══════════════════════════════════════

    private void RefreshHighlight()
    {
        if (_selectionHighlight == null) return;

        if (_isSelected)
        {
            _selectionHighlight.gameObject.SetActive(true);
            _selectionHighlight.color = _selectedColor;
        }
        else if (!_isAffordable)
        {
            _selectionHighlight.gameObject.SetActive(true);
            _selectionHighlight.color = _unavailableColor;
        }
        else if (_isHovered)
        {
            _selectionHighlight.gameObject.SetActive(true);
            _selectionHighlight.color = _hoverColor;
        }
        else
        {
            _selectionHighlight.gameObject.SetActive(false);
        }
    }

    // ═══════════════════════════════════════
    // 选中状态
    // ═══════════════════════════════════════

    /// <summary>
    /// 设置选中状态
    /// </summary>
    public void SetSelected(bool selected)
    {
        _isSelected = selected;
        RefreshHighlight();
    }

    // ═══════════════════════════════════════
    // 交互
    // ═══════════════════════════════════════

    public void OnPointerClick(PointerEventData eventData)
    {
        if (BoundCard == null) return;

        if (!_isAffordable)
        {
            Debug.Log($"[CardUI] 能量不足:{BoundCard.SourceSO.cardName}");
            return;
        }

        BattleManager.Instance?.SelectCard(BoundCard);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_isSelected || !_isAffordable) return;

        _isHovered = true;

        // 用 Scale 代替 localPosition 修改，不干扰 LayoutGroup
        transform.localScale = Vector3.one * _hoverScale;

        RefreshHighlight();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;

        // 恢复 Scale
        transform.localScale = Vector3.one;

        RefreshHighlight();
    }

    private void OnDisable()
    {
        // 物体被禁用/销毁时确保 Scale 归位，防止预制体状态污染
        _isHovered = false;
        transform.localScale = Vector3.one;
    }

    // ═══════════════════════════════════════
    // 颜色工具
    // ═══════════════════════════════════════

    private Color GetCardTypeColor(CardType type)
    {
        return type switch
        {
            CardType.Attack => _attackColor,
            CardType.Defense => _defenseColor,
            CardType.Skill => _skillColor,
            CardType.Power => _powerColor,
            CardType.Curse => _curseColor,
            _ => Color.gray
        };
    }

    private Color GetFormulaColor(CardFormulaType type)
    {
        return type switch
        {
            CardFormulaType.Standard => _standardColor,
            CardFormulaType.Gamble => _gambleColor,
            CardFormulaType.Hybrid => _hybridColor,
            _ => Color.white
        };
    }
}