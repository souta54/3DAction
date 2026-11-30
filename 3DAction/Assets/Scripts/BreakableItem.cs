using UnityEngine;

public class BreakableItem : MonoBehaviour
{
    [Header("壊れた時のエフェクト（オプション）")]
    [SerializeField] GameObject breakEffectPrefab;
    [Header("壊れた時の音（オプション）")]
    [SerializeField] AudioClip breakSoundClip;

    private AudioSource audioSource;
    private bool isDestroyed = false;
    private Collider itemCollider;
    private Rigidbody itemRigidbody;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }

        itemCollider = GetComponent<Collider>();
        if (itemCollider == null)
        {
            itemCollider = gameObject.AddComponent<BoxCollider>();
        }
        itemCollider.isTrigger = true;

        // Rigidbodyを追加（トリガー用）
        itemRigidbody = GetComponent<Rigidbody>();
        if (itemRigidbody == null)
        {
            itemRigidbody = gameObject.AddComponent<Rigidbody>();
            itemRigidbody.isKinematic = true;  // 物理演算を無効化
            itemRigidbody.constraints = RigidbodyConstraints.FreezeAll;  // 動かない
        }

        Debug.Log($"=== {gameObject.name} 初期化 ===");
        Debug.Log($"Tag: {gameObject.tag}");
        Debug.Log($"Collider: {itemCollider.GetType().Name}");
        Debug.Log($"Is Trigger: {itemCollider.isTrigger}");
        Debug.Log($"Rigidbody Is Kinematic: {itemRigidbody.isKinematic}");
        Debug.Log($"========================");
    }

    private void OnTriggerEnter(Collider collision)
    {
        Debug.Log($"◆ OnTriggerEnter発火");
        Debug.Log($"  接触相手: {collision.gameObject.name}");
        Debug.Log($"  接触相手Tag: {collision.gameObject.tag}");
        Debug.Log($"  isDestroyed: {isDestroyed}");
        Debug.Log($"  タグ一致: {collision.gameObject.CompareTag("Player")}");

        if (collision.gameObject.CompareTag("Player") && !isDestroyed)
        {
            Debug.Log($"★ 条件満たす → Break()呼び出し");
            Break();
        }
        else
        {
            Debug.Log($"★ 条件満たさない");
        }
    }

    private void Break()
    {
        Debug.Log($"? Break()開始 - {gameObject.name}");
        isDestroyed = true;

        // 当たり判定を無効化
        if (itemCollider != null)
        {
            itemCollider.enabled = false;
            Debug.Log($"  当たり判定を無効化");
        }

        // エフェクトを再生
        if (breakEffectPrefab != null)
        {
            Instantiate(breakEffectPrefab, transform.position, Quaternion.identity);
            Debug.Log($"  エフェクト再生");
        }

        // 音を再生
        if (breakSoundClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(breakSoundClip);
            Debug.Log($"  音声再生");
        }

        // ゲームマネージャーに報告
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnItemBroken();
            Debug.Log($"  GameManagerに報告");
        }
        else
        {
            Debug.LogError($"  GameManager.Instanceがnull！");
        }

        Debug.Log($"  Destroy()実行");
        Destroy(gameObject);
    }
}