using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    [Header("転がり ーー 力の強さ")]
    [SerializeField] float moveForce = 12f;
    [Header("転がり ーー 速さの上限（抜け防止にも効く）")]
    [SerializeField] float maxSpeed = 10f;
    [Header("ジャンプ ーー 一瞬の力（使わないなら0）")]
    [SerializeField] float jumpImpulse = 5f;
    [Header("接地判定 ーー 足元からの距離（ボール半径よりすこしだけ大きい）")]
    [SerializeField] float groundCheckDistance = 0.6f;
    [Header("接地判定 ーー 接地判定用のレイヤー")]
    [SerializeField] LayerMask groundLayer;
    [Header("カメラ（力を加える前方向の準備。未設定なら Main Camera）")]
    [SerializeField] Transform cameraTransform;

    [Header("壁登り ーー 登れる最大の高さ（メートル）")]
    [SerializeField] float maxClimbHeight = 3f;
    [Header("壁登り ーー 登る速さ")]
    [SerializeField] float climbSpeed = 4f;
    [Header("壁登り ーー 壁に吸い付く力")]
    [SerializeField] float wallStickForce = 15f;
    [Header("壁登り ーー 登れる壁のレイヤー（未指定ならすべて）")]
    [SerializeField] LayerMask wallLayer = ~0;

    Rigidbody rigidBody;
    InputAction moveAction;
    InputAction jumpAction;
    Vector2 moveInput;
    bool isGrounded;

    // 壁登り用変数
    bool isTouchingWall;
    bool isClimbing;
    Vector3 wallNormal;
    float climbStartY;
    bool canClimb = true;

    private void Awake()
    {
        rigidBody = GetComponent<Rigidbody>();
        moveAction = InputSystem.actions.FindAction("Player/Move");
        jumpAction = InputSystem.actions.FindAction("Player/Jump");
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }
    }

    private void OnEnable()
    {
        moveAction.Enable();
        if (jumpAction != null)
        {
            jumpAction.Enable();
        }
    }

    void Update()
    {
        moveInput = moveAction.ReadValue<Vector2>();
        UpdateGrounded();
        TryJump();
    }

    void FixedUpdate()
    {
        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 forceDir = forward * moveInput.y + right * moveInput.x;
        if (forceDir.sqrMagnitude > 1f)
        {
            forceDir.Normalize();
        }

        // 壁登りの処理
        HandleWallClimb(forceDir);

        // 壁登り中でなければ通常の横移動
        if (!isClimbing)
        {
            rigidBody.AddForce(forceDir * moveForce, ForceMode.Force);

            Vector3 velocity = rigidBody.linearVelocity;
            Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
            if (horizontalVelocity.magnitude > maxSpeed)
            {
                horizontalVelocity = horizontalVelocity.normalized * maxSpeed;
                rigidBody.linearVelocity = new Vector3(horizontalVelocity.x, velocity.y, horizontalVelocity.z);
            }
        }

        // 毎フレームリセット（OnCollisionStayで再検出される）
        isTouchingWall = false;
    }

    void HandleWallClimb(Vector3 inputDir)
    {
        // 壁に接触しており、登れる権利があり、壁に向かってスティックを倒しているか
        bool pushingTowardWall = isTouchingWall && Vector3.Dot(inputDir, -wallNormal) > 0.2f;

        if (pushingTowardWall && canClimb)
        {
            if (!isClimbing)
            {
                // 登り開始時の高さを記録
                isClimbing = true;
                climbStartY = transform.position.y;
            }

            float climbedDistance = transform.position.y - climbStartY;

            if (climbedDistance < maxClimbHeight)
            {
                // 重力を打ち消しつつ、壁に押し付けながら上昇
                rigidBody.useGravity = false;
                rigidBody.AddForce(-wallNormal * wallStickForce, ForceMode.Force);

                Vector3 vel = rigidBody.linearVelocity;
                rigidBody.linearVelocity = new Vector3(vel.x * 0.5f, climbSpeed, vel.z * 0.5f);
                return;
            }
            else
            {
                // 上限の高さに達したら今回の壁登りは終了（着地するまで再使用不可）
                canClimb = false;
            }
        }

        // 壁登り解除時のリセット
        if (isClimbing)
        {
            isClimbing = false;
            rigidBody.useGravity = true;
        }
    }

    void UpdateGrounded()
    {
        Vector3 origin = transform.position + Vector3.up * 0.05f;
        isGrounded = Physics.Raycast(origin, Vector3.down, groundCheckDistance, groundLayer);

        // 地面に着地したら再び壁を登れるようにリセット
        if (isGrounded && !isClimbing)
        {
            canClimb = true;
        }
    }

    void TryJump()
    {
        if (jumpAction == null || jumpImpulse <= 0f)
        {
            return;
        }
        if (!jumpAction.WasPerformedThisFrame())
        {
            return;
        }

        // 地面にいる時、または壁登り中（壁キック）にジャンプ可能
        if (!isGrounded && !isClimbing)
        {
            return;
        }

        if (isClimbing)
        {
            // 壁から離れる方向＋上方向にジャンプ
            isClimbing = false;
            rigidBody.useGravity = true;
            rigidBody.AddForce((wallNormal + Vector3.up).normalized * jumpImpulse, ForceMode.Impulse);
        }
        else
        {
            rigidBody.AddForce(Vector3.up * jumpImpulse, ForceMode.Impulse);
        }
    }

    private void OnCollisionStay(Collision collision)
    {
        // 指定レイヤー以外の壁は無視
        if (((1 << collision.gameObject.layer) & wallLayer) == 0) return;

        foreach (ContactPoint contact in collision.contacts)
        {
            // 法線のY成分が小さい（ほぼ垂直な面）なら壁とみなす
            if (Mathf.Abs(contact.normal.y) < 0.3f)
            {
                isTouchingWall = true;
                wallNormal = contact.normal;
                break;
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Vector3 origin = transform.position + Vector3.up * 0.05f;
        Gizmos.DrawLine(origin, origin + Vector3.down * groundCheckDistance);
    }
}