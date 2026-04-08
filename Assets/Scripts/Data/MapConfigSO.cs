using UnityEngine;

/// <summary>
/// 地图层级配置（ScriptableObject）
/// </summary>
[CreateAssetMenu(fileName = "NewMapConfig", menuName = "DiceAndDestiny/MapConfig")]
public class MapConfigSO : ScriptableObject
{
    [Header("地图尺寸")]
    public int gridWidth = 5;
    public int gridHeight = 5;

    [Header("行动点")]
    public int maxAP = 20;

    [Header("格子数量分配（起点和Boss各1个，自动放置）")]
    [Tooltip("普通战斗格数量")]
    public int battleCount = 5;
    [Tooltip("精英战格数量")]
    public int eliteCount = 1;
    [Tooltip("事件格数量")]
    public int eventCount = 2;
    [Tooltip("宝箱格数量")]
    public int chestCount = 1;
    [Tooltip("火堆格数量")]
    public int campfireCount = 2;
    [Tooltip("商店格数量")]
    public int shopCount = 1;
    [Tooltip("陷阱格数量")]
    public int trapCount = 2;
    // 剩余格子自动填充为 Empty
}