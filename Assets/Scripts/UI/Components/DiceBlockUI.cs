using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// 单颗骰子结果方块的 UI 控制组件
/// 挂在 Prefab_DiceBlock 根物体上
/// </summary>
public class DiceBlockUI : MonoBehaviour, IPointerClickHandler
{
    // ═══════════════════════════════════════
    // UI 组件引用
    // ═══════════════════════════════════════

    [Header("UI 组件")]
    [SerializeField] private TextMeshProUGUI _diceTypeText;
    [SerializeField] private TextMeshProUGUI _valueText;
    [SerializeField] private Image _backgroundImage;
    [SerializeField] private Image _modifiedIndicator;

    [Header("颜色")]
    [SerializeField] private Color _normalColor = new Color(0.15f, 0.25f, 0.5f);
    [SerializeField] private Color _naturalMinColor = new Color(0.5f, 0.15f, 0.15f);
    [SerializeField] private Color _naturalMaxColor = new Color(0.15f, 0.5f, 0.2f);
    [SerializeField] private Color _modifiedColor = new Color(0.5f, 0.4f, 0.1f);

    // ═══════════════════════════════════════
    // 运行时数据
    // ═══════════════════════════════════════

    /// <summary> 绑定的骰子结果 </summary>
    public DiceRollResult BoundResult { get; private set; }

    /// <summary> 在 CardRollResult 中的全局索引 </summary>
    public int GlobalIndex { get; private set; }

    // ═══════════════════════════════════════
    // 绑定
    // ═══════════════════════════════════════

    /// <summary>
    /// 绑定骰子结果并刷新显示
    /// </summary>
    public void Bind(DiceRollResult result, int globalIndex)
    {
        BoundResult = result;
        GlobalIndex = globalIndex;
        Refresh();
    }

    /// <summary>
    /// 刷新显示（决心值修改后调用）
    /// </summary>
    public void Refresh()
    {
        if (BoundResult == null) return;

        // 骰子类型
        if (_diceTypeText != null)
            _diceTypeText.text = BoundResult.diceType.ToString();

        // 数值：直接显示 modifiedValue，不使用富文本
        if (_valueText != null)
            _valueText.text = BoundResult.modifiedValue.ToString();

        // 背景颜色优先级：已修改 > 自然最大 > 自然最小 > 普通
        if (_backgroundImage != null)
        {
            if (BoundResult.wasModified)
                _backgroundImage.color = _modifiedColor;
            else if (BoundResult.IsNaturalMax)
                _backgroundImage.color = _naturalMaxColor;
            else if (BoundResult.IsNaturalMin)
                _backgroundImage.color = _naturalMinColor;
            else
                _backgroundImage.color = _normalColor;
        }

        // 金色角标（被修改时显示）
        if (_modifiedIndicator != null)
            _modifiedIndicator.gameObject.SetActive(BoundResult.wasModified);
    }

    // ═══════════════════════════════════════
    // 点击
    // ═══════════════════════════════════════

    public void OnPointerClick(PointerEventData eventData)
    {
        if (BoundResult == null) return;

        var battlePanel = FindFirstObjectByType<BattlePanel>();
        battlePanel?.OnDiceBlockClicked(this);
    }
}