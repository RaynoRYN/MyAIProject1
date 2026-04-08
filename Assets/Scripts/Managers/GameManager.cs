using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 全局游戏管理器：控制游戏状态机、面板切换、单局数据
/// </summary>
public class GameManager : MonoBehaviour
{
    // ═══════════════════════════════════════
    // 单例
    // ═══════════════════════════════════════

    public static GameManager Instance { get; private set; }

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
    // 面板引用
    // ═══════════════════════════════════════

    [Header("面板引用")]
    [SerializeField] private GameObject _panelMainMenu;
    [SerializeField] private GameObject _panelCharSelect;
    [SerializeField] private GameObject _panelMap;
    [SerializeField] private BattlePanel _panelBattle;
    [SerializeField] private GameObject _panelReward;
    [SerializeField] private GameObject _panelShop;
    [SerializeField] private GameObject _panelCampfire;
    [SerializeField] private GameObject _panelEvent;
    [SerializeField] private GameObject _panelGameOver;
    [SerializeField] private GameObject _panelVictory;

    // ═══════════════════════════════════════
    // 数据引用
    // ═══════════════════════════════════════

    [Header("数据引用")]
    [SerializeField] private CharacterSO _warriorSO;
    [SerializeField] private List<EnemySO> _floor1Enemies;
    [SerializeField] private EnemySO _bossSO;

    // ═══════════════════════════════════════
    // 运行时状态
    // ═══════════════════════════════════════

    /// <summary> 当前游戏状态 </summary>
    public GameState CurrentState { get; private set; }

    /// <summary> 当前单局数据 </summary>
    public RunData CurrentRunData { get; private set; }

    /// <summary> 设置单局数据（外部调用） </summary>
    public void SetRunData(RunData data) => CurrentRunData = data;

    // ═══════════════════════════════════════
    // 初始化
    // ═══════════════════════════════════════

    private void Start()
    {
        SwitchState(GameState.MainMenu);
    }

    // ═══════════════════════════════════════
    // 状态切换
    // ═══════════════════════════════════════

    /// <summary>
    /// 切换游戏状态，激活对应面板
    /// </summary>
    public void SwitchState(GameState newState)
    {
        CurrentState = newState;
        Debug.Log($"[GameManager] 状态切换 → {newState}");

        // 关闭所有面板
        SetAllPanelsInactive();

        // 激活目标面板
        switch (newState)
        {
            case GameState.MainMenu:
                _panelMainMenu?.SetActive(true);
                break;

            case GameState.CharacterSelect:
                _panelCharSelect?.SetActive(true);
                break;

            case GameState.Map:
                _panelMap?.SetActive(true);
                break;

            case GameState.Battle:
                _panelBattle?.gameObject.SetActive(true);
                break;

            case GameState.Reward:
                _panelReward?.SetActive(true);
                break;

            case GameState.Shop:
                _panelShop?.SetActive(true);
                break;

            case GameState.Campfire:
                _panelCampfire?.SetActive(true);
                break;

            case GameState.Event:
                _panelEvent?.SetActive(true);
                break;

            case GameState.GameOver:
                _panelGameOver?.SetActive(true);
                break;

            case GameState.Victory:
                _panelVictory?.SetActive(true);
                break;
        }
    }

    private void SetAllPanelsInactive()
    {
        _panelMainMenu?.SetActive(false);
        _panelCharSelect?.SetActive(false);
        _panelMap?.SetActive(false);
        _panelBattle?.gameObject.SetActive(false);
        _panelReward?.SetActive(false);
        _panelShop?.SetActive(false);
        _panelCampfire?.SetActive(false);
        _panelEvent?.SetActive(false);
        _panelGameOver?.SetActive(false);
        _panelVictory?.SetActive(false);
    }

    // ═══════════════════════════════════════
    // 流程控制（由 UI 按钮调用）
    // ═══════════════════════════════════════

    /// <summary>
    /// 主菜单：点击 Start Game
    /// </summary>
    public void OnMainMenuStartClicked()
    {
        SwitchState(GameState.CharacterSelect);
    }

    /// <summary>
    /// 主菜单：点击 Quit
    /// </summary>
    public void OnQuitClicked()
    {
        Application.Quit();
        Debug.Log("[GameManager] 退出游戏");
    }

    /// <summary>
    /// 角色选择：确认选择（目前只有战士）
    /// </summary>
    public void OnCharacterSelected()
    {
        // 初始化单局数据
        CurrentRunData = new RunData(_warriorSO);
        SetRunData(CurrentRunData);

        // 初始化卡组
        DeckManager.Instance?.InitializeDeck(_warriorSO);

        // 进入地图（Day 8 实现）
        // 目前直接进入第一场战斗做测试
        StartBattleWithEnemy(_floor1Enemies);
    }

    /// <summary>
    /// 开始一场战斗
    /// </summary>
    public void StartBattleWithEnemy(List<EnemySO> enemies)
    {
        SwitchState(GameState.Battle);

        BattleManager.Instance?.StartBattle(
            _warriorSO,
            enemies,
            CurrentRunData,
            rewardGold: 15);

        // 初始化战斗面板
        _panelBattle?.InitBattle();
    }

    /// <summary>
    /// 战斗结束回调（由 BattlePanel 调用）
    /// </summary>
    public void OnBattleFinished(bool isVictory)
    {
        if (!isVictory)
        {
            SwitchState(GameState.GameOver);
            return;
        }

        // 胜利：给奖励金币
        int gold = BattleManager.Instance?.CurrentBattle?.RewardGold ?? 15;
        CurrentRunData?.AddGold(gold);

        // 进入奖励选择（Day 10 完整实现）
        // 目前直接返回主菜单做测试
        SwitchState(GameState.Reward);
    }
}