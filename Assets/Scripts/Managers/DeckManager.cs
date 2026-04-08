using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 卡组管理器：管理抽牌堆、手牌、弃牌堆
/// 单局内全程存在，战斗结束后重置到抽牌堆状态
/// </summary>
public class DeckManager : MonoBehaviour
{
    // ═══════════════════════════════════════
    // 单例
    // ═══════════════════════════════════════

    public static DeckManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    // ═══════════════════════════════════════
    // 卡组状态
    // ═══════════════════════════════════════

    /// <summary> 抽牌堆（顶部为 index 0） </summary>
    private List<CardInstance> _drawPile = new List<CardInstance>();

    /// <summary> 手牌 </summary>
    private List<CardInstance> _hand = new List<CardInstance>();

    /// <summary> 弃牌堆 </summary>
    private List<CardInstance> _discardPile = new List<CardInstance>();

    /// <summary> 完整卡组（单局内所有卡牌的主列表，含新获取的卡） </summary>
    private List<CardInstance> _fullDeck = new List<CardInstance>();

    // ═══════════════════════════════════════
    // 对外只读属性
    // ═══════════════════════════════════════

    public IReadOnlyList<CardInstance> Hand => _hand;
    public IReadOnlyList<CardInstance> DrawPile => _drawPile;
    public IReadOnlyList<CardInstance> DiscardPile => _discardPile;
    public IReadOnlyList<CardInstance> FullDeck => _fullDeck;

    // ═══════════════════════════════════════
    // 事件（供 UI 监听）
    // ═══════════════════════════════════════

    /// <summary> 手牌变化时触发（抽牌/弃牌/出牌） </summary>
    public System.Action OnHandChanged;

    /// <summary> 抽牌堆/弃牌堆数量变化时触发 </summary>
    public System.Action OnPileChanged;

    // ═══════════════════════════════════════
    // 初始化
    // ═══════════════════════════════════════

    /// <summary>
    /// 用角色初始卡组初始化，战斗开始前调用
    /// </summary>
    /// <param name="characterSO">角色数据</param>
    public void InitializeDeck(CharacterSO characterSO)
    {
        _fullDeck.Clear();
        _drawPile.Clear();
        _hand.Clear();
        _discardPile.Clear();

        // 展开初始卡组，每张卡创建独立的运行时实例
        var expandedDeck = characterSO.GetStartingDeckExpanded();
        foreach (var cardSO in expandedDeck)
        {
            _fullDeck.Add(new CardInstance(cardSO));
        }

        // 将全部卡牌放入抽牌堆并洗牌
        _drawPile.AddRange(_fullDeck);
        Shuffle(_drawPile);

        Debug.Log($"[卡组] 初始化完成，共 {_fullDeck.Count} 张卡");
        OnPileChanged?.Invoke();
    }

    // ═══════════════════════════════════════
    // 抽牌操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 抽指定数量的牌到手牌区
    /// 若抽牌堆不足，自动将弃牌堆洗回抽牌堆（洗牌）
    /// </summary>
    /// <param name="count">抽牌数量</param>
    public void DrawCards(int count)
    {
        for (int i = 0; i < count; i++)
        {
            // 抽牌堆空了，尝试从弃牌堆洗回
            if (_drawPile.Count == 0)
            {
                if (_discardPile.Count == 0)
                {
                    // 抽牌堆和弃牌堆都空，停止抽牌
                    Debug.Log("[卡组] 抽牌堆和弃牌堆均为空，停止抽牌");
                    break;
                }
                ReshuffleDiscardIntoDraw();
            }

            // 从抽牌堆顶部取一张
            var card = _drawPile[0];
            _drawPile.RemoveAt(0);
            _hand.Add(card);

            Debug.Log($"[卡组] 抽牌: {card.SourceSO.cardName} | 手牌:{_hand.Count} 抽牌堆:{_drawPile.Count}");
        }

        OnHandChanged?.Invoke();
        OnPileChanged?.Invoke();
    }

    // ═══════════════════════════════════════
    // 弃牌操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 将手牌中的指定卡牌弃置
    /// </summary>
    /// <param name="card">要弃置的卡牌实例</param>
    public void DiscardCard(CardInstance card)
    {
        if (!_hand.Contains(card))
        {
            Debug.LogWarning($"[卡组] 尝试弃置不在手牌中的卡牌: {card.SourceSO.cardName}");
            return;
        }

        _hand.Remove(card);
        _discardPile.Add(card);

        Debug.Log($"[卡组] 弃牌: {card.SourceSO.cardName} | 手牌:{_hand.Count} 弃牌堆:{_discardPile.Count}");

        OnHandChanged?.Invoke();
        OnPileChanged?.Invoke();
    }

    /// <summary>
    /// 将所有手牌弃置（回合结束时调用）
    /// </summary>
    public void DiscardHand()
    {
        int count = _hand.Count;
        _discardPile.AddRange(_hand);
        _hand.Clear();

        Debug.Log($"[卡组] 弃置全部手牌，共 {count} 张");

        // 重置所有卡牌的本回合费用修改
        foreach (var card in _discardPile)
        {
            card.ResetTurnCostModifier();
        }

        OnHandChanged?.Invoke();
        OnPileChanged?.Invoke();
    }

    // ═══════════════════════════════════════
    // 出牌操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 从手牌中打出一张卡（能量校验由 BattleManager 负责）
    /// Power 类型卡牌打出后移除（不进弃牌堆），其余进弃牌堆
    /// </summary>
    /// <param name="card">要打出的卡牌实例</param>
    public void PlayCard(CardInstance card)
    {
        if (!_hand.Contains(card))
        {
            Debug.LogWarning($"[卡组] 尝试打出不在手牌中的卡牌: {card.SourceSO.cardName}");
            return;
        }

        _hand.Remove(card);

        if (card.SourceSO.cardType == CardType.Power)
        {
            // Power 卡打出后从游戏中移除（本局不再回来）
            _fullDeck.Remove(card);
            Debug.Log($"[卡组] 打出 Power 卡: {card.SourceSO.cardName}（已从卡组移除）");
        }
        else
        {
            _discardPile.Add(card);
            Debug.Log($"[卡组] 打出: {card.SourceSO.cardName} | 手牌:{_hand.Count} 弃牌堆:{_discardPile.Count}");
        }

        OnHandChanged?.Invoke();
        OnPileChanged?.Invoke();
    }

    // ═══════════════════════════════════════
    // 卡组管理操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 获得一张新卡并加入弃牌堆（战斗奖励/事件获得时调用）
    /// </summary>
    /// <param name="cardSO">获得的卡牌SO</param>
    public CardInstance AddCard(CardSO cardSO)
    {
        var instance = new CardInstance(cardSO);
        _fullDeck.Add(instance);
        _discardPile.Add(instance);

        Debug.Log($"[卡组] 获得新卡: {cardSO.cardName} | 卡组总数:{_fullDeck.Count}");

        OnPileChanged?.Invoke();
        return instance;
    }

    /// <summary>
    /// 从卡组中永久移除一张卡（商店移除服务）
    /// 会从所有区域查找并移除
    /// </summary>
    /// <param name="card">要移除的卡牌实例</param>
    public bool RemoveCard(CardInstance card)
    {
        bool removed = false;

        if (_hand.Remove(card)) removed = true;
        if (_drawPile.Remove(card)) removed = true;
        if (_discardPile.Remove(card)) removed = true;
        if (_fullDeck.Remove(card)) removed = true;

        if (removed)
        {
            Debug.Log($"[卡组] 永久移除卡牌: {card.SourceSO.cardName} | 卡组总数:{_fullDeck.Count}");
            OnHandChanged?.Invoke();
            OnPileChanged?.Invoke();
        }
        else
        {
            Debug.LogWarning($"[卡组] 未找到要移除的卡牌: {card.SourceSO.cardName}");
        }

        return removed;
    }

    // ═══════════════════════════════════════
    // 战斗边界操作
    // ═══════════════════════════════════════

    /// <summary>
    /// 战斗开始前重置：将所有手牌和弃牌堆洗回抽牌堆
    /// 在新战斗开始时调用（不是初始化，保留已获得的卡）
    /// </summary>
    public void ResetForNewBattle()
    {
        // 手牌全部放回抽牌堆
        _drawPile.AddRange(_hand);
        _hand.Clear();

        // 弃牌堆全部放回抽牌堆
        _drawPile.AddRange(_discardPile);
        _discardPile.Clear();

        // 重置所有卡牌的费用修改
        foreach (var card in _drawPile)
        {
            card.ResetTurnCostModifier();
        }

        // 洗牌
        Shuffle(_drawPile);

        Debug.Log($"[卡组] 新战斗重置完成，抽牌堆共 {_drawPile.Count} 张");

        OnHandChanged?.Invoke();
        OnPileChanged?.Invoke();
    }

    // ═══════════════════════════════════════
    // 内部工具
    // ═══════════════════════════════════════

    /// <summary>
    /// 将弃牌堆洗回抽牌堆（Fisher-Yates 洗牌）
    /// </summary>
    private void ReshuffleDiscardIntoDraw()
    {
        Debug.Log($"[卡组] 弃牌堆洗回抽牌堆，共 {_discardPile.Count} 张");
        _drawPile.AddRange(_discardPile);
        _discardPile.Clear();
        Shuffle(_drawPile);
        OnPileChanged?.Invoke();
    }

    /// <summary>
    /// Fisher-Yates 洗牌算法
    /// </summary>
    private void Shuffle(List<CardInstance> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        Debug.Log($"[卡组] 洗牌完成");
    }
}