using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("ゲームクリア画面（UIパネル）")]
    [SerializeField] GameObject gameClearUI;

    [Header("破壊したアイテム数の表示（TextまたはTMP_Text）")]
    [SerializeField] TMP_Text itemCountDisplay;

    [Header("壊すアイテムの数")]
    [SerializeField] int itemCountToSpawn = 5;

    [Header("アイテムのプリファブ")]
    [SerializeField] GameObject itemPrefab;

    [Header("アイテム生成範囲 - 中心")]
    [SerializeField] Vector3 spawnCenter = Vector3.zero;

    [Header("アイテム生成範囲 - サイズ（XZ平面のみ使用）")]
    [SerializeField] Vector3 spawnSize = new Vector3(20f, 0f, 20f);

    [Header("地面判定用のレイヤー")]
    [SerializeField] LayerMask groundLayer;

    [Header("地面上からの高さ")]
    [SerializeField] float heightAboveGround = 0.5f;

    [Header("生成範囲を表示")]
    [SerializeField] bool showSpawnArea = true;

    [Header("レイの最大距離")]
    [SerializeField] float raycastDistance = 100f;

    private int brokenItems = 0;
    private int requiredItems = 0;
    private bool isGameClear = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        requiredItems = itemCountToSpawn;

        if (itemPrefab == null)
        {
            Debug.LogError("itemPrefab が設定されていません");
            return;
        }

        // ランダムにアイテムを生成
        SpawnRandomItems();

        if (gameClearUI != null)
        {
            gameClearUI.SetActive(false);
        }

        UpdateItemCountDisplay();
    }

    private void SpawnRandomItems()
    {
        for (int i = 0; i < requiredItems; i++)
        {
            // 指定範囲内のランダムなXZ座標を計算
            Vector3 randomPosition = new Vector3(
                Random.Range(spawnCenter.x - spawnSize.x / 2f, spawnCenter.x + spawnSize.x / 2f),
                spawnCenter.y + raycastDistance / 2f,  // 高い位置から開始
                Random.Range(spawnCenter.z - spawnSize.z / 2f, spawnCenter.z + spawnSize.z / 2f)
            );

            // その位置から下へレイキャストして地面を探す
            if (Physics.Raycast(randomPosition, Vector3.down, out RaycastHit hit, raycastDistance, groundLayer))
            {
                // 地面が見つかった場合、その上に配置
                Vector3 spawnPos = hit.point + Vector3.up * heightAboveGround;
                Instantiate(itemPrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                Debug.LogWarning($"アイテム {i + 1} の生成位置で地面が見つかりません");
            }
        }

        Debug.Log($"{requiredItems}個のアイテムを地面上にランダムに生成しました");
    }

    public void OnItemBroken()
    {
        brokenItems++;
        Debug.Log($"アイテム破壊: {brokenItems}/{requiredItems}");

        UpdateItemCountDisplay();

        // 必要な数のアイテムが壊れたかチェック
        if (brokenItems >= requiredItems)
        {
            GameClear();
        }
    }

    private void UpdateItemCountDisplay()
    {
        if (itemCountDisplay != null)
        {
            if(brokenItems >= requiredItems)
            {
                itemCountDisplay.text = "CLEAR";
            }
            else
            {
                itemCountDisplay.text = $"Targets: {brokenItems} / {requiredItems}";
            }
        }
    }

    private void GameClear()
    {
        if (isGameClear) return;

        isGameClear = true;
        Debug.Log("ゲームクリア！");

        // クリア画面を表示
        if (gameClearUI != null)
        {
            gameClearUI.SetActive(true);
        }

        if(itemCountDisplay != null)
        {
            itemCountDisplay.gameObject.SetActive(false);
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // ゲームの時間を止める（オプション）
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnDrawGizmosSelected()
    {
        if (!showSpawnArea) return;

        // Inspector上で生成範囲を可視化（XZ平面）
        Gizmos.color = Color.green;
        Vector3 size = new Vector3(spawnSize.x, 0.1f, spawnSize.z);
        Gizmos.DrawWireCube(spawnCenter, size);
    }

    public int GetBrokenItems() => brokenItems;
    public int GetRequiredItems() => requiredItems;
}