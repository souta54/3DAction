using UnityEngine;
using UnityEngine.InputSystem;

public class TpsBallCamera : MonoBehaviour
{
    [Header("追う対象（ボール）")]
    [SerializeField] Transform target;
    [Header("カメラ ーー 後ろへの距離")]
    [SerializeField] float distance = 8f;
    [Header("カメラ ーー 高さ")]
    [SerializeField] float height = 5f;
    [Header("カメラ ーー 視点の左右の速さ")]
    [SerializeField] float lookSensitivityX = 120f;
    [Header("カメラ ーー 視点の上下の速さ")]
    [SerializeField] float lookSensitivityY = 90f;
    [Header("カメラ ーー 視点の上下の下限")]
    [SerializeField] float pitchMin = 10f;
    [Header("カメラ ーー 視点の上下の上限")]
    [SerializeField] float pitchMax = 70f;
    [Header("カメラ ーー 位置の追従の滑らかさ")]
    [SerializeField] float positionSmooth = 10f;

    [Header("壁めり込み防止 ーー カメラの当たり判定の半径")]
    [SerializeField] float collisionRadius = 0.35f;
    [Header("壁めり込み防止 ーー 壁からの最小距離")]
    [SerializeField] float minDistance = 1.0f;
    [Header("壁めり込み防止 ーー 障害物とみなすレイヤー")]
    [SerializeField] LayerMask obstacleLayer = ~0;

    InputAction lookAction;
    float yaw;
    float pitch = 25f;
    float currentDistance;

    void Awake()
    {
        lookAction = InputSystem.actions.FindAction("Player/Look");
        currentDistance = distance;
    }

    void OnEnable()
    {
        if (lookAction != null)
        {
            lookAction.Enable();
        }
    }

    void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        UpdateLookAngles();

        // 注視点（ボールの少し上あたりを基準にすると地面や壁際で見やすい）
        Vector3 pivot = target.position + Vector3.up * 0.5f;

        Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 offset = orbit * new Vector3(0f, 0f, -distance) + Vector3.up * height;
        Vector3 desiredPosition = pivot + offset;

        // 基準点から理想のカメラ位置までの方向と距離を計算
        Vector3 direction = desiredPosition - pivot;
        float targetDistance = direction.magnitude;
        Vector3 dirNormalized = direction.normalized;

        // 壁にぶつかるかチェック（SphereCast）
        if (Physics.SphereCast(pivot, collisionRadius, dirNormalized, out RaycastHit hit, targetDistance, obstacleLayer, QueryTriggerInteraction.Ignore))
        {
            // 壁の手前（collisionRadius分だけ余裕を持たせる）に距離を縮める
            float safeDistance = Mathf.Max(minDistance, hit.distance - 0.1f);
            // 壁に近づく時は遅延なく即座に寄せる
            currentDistance = safeDistance;
        }
        else
        {
            // 壁がない時は元の距離へ滑らかに戻す
            currentDistance = Mathf.Lerp(
                currentDistance,
                targetDistance,
                1f - Mathf.Exp(-positionSmooth * Time.deltaTime));
        }

        Vector3 finalPosition = pivot + dirNormalized * currentDistance;

        transform.position = Vector3.Lerp(
            transform.position,
            finalPosition,
            1f - Mathf.Exp(-positionSmooth * 2f * Time.deltaTime));

        transform.LookAt(pivot, Vector3.up);
    }

    void UpdateLookAngles()
    {
        if (lookAction == null)
        {
            return;
        }

        Vector2 look = lookAction.ReadValue<Vector2>();
        yaw += look.x * lookSensitivityX * Time.deltaTime;
        pitch -= look.y * lookSensitivityY * Time.deltaTime;

        pitch = Mathf.Clamp(pitch, pitchMin, pitchMax);
    }
}