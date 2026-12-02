using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerHoldJump : MonoBehaviour
{
    [Header("Jump Settings")]
    public float jumpForce = 8f;
    public LayerMask groundLayer;

    [Header("Jump Height (Potentiometer)")]
    [SerializeField] private float minJumpForce = 5f;
    [SerializeField] private float maxJumpForce = 14f;
    [SerializeField] private int analogMin = 1;
    [SerializeField] private int analogMax = 100;

    [Header("Ground Check")]
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField] private float groundCheckRadius = 0.15f;

    [Header("Crouch")]
    [SerializeField] private bool enableCrouch = true;
    [SerializeField] private float crouchScaleY = 0.5f;

    [Header("Runtime State")]
    [SerializeField] private bool isGrounded;

    private Rigidbody2D body;
    private float normalScaleY;
    private bool isButtonHeld;
    private bool isCrouchHeld;
    private bool isCrouching;
    private bool isConnected;

    public bool IsGrounded => isGrounded;
    public bool IsButtonHeld => isButtonHeld;
    public bool IsCrouching => isCrouching;
    public bool IsConnected => isConnected;
    public float CurrentJumpForce => jumpForce;
    public event Action<Collision2D> ObstacleHit;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        normalScaleY = transform.localScale.y;

        if (groundCheckPoint == null)
        {
            groundCheckPoint = transform;
        }
    }

    private void FixedUpdate()
    {
        ApplyCrouch();

        isGrounded = Physics2D.OverlapCircle(
            groundCheckPoint.position,
            groundCheckRadius,
            groundLayer
        ) != null;

        bool canJump = isConnected && isButtonHeld && isGrounded &&
                       !isCrouching && body.linearVelocity.y <= 0f;

        if (canJump)
        {
            body.linearVelocity = new Vector2(body.linearVelocity.x, jumpForce);
        }
    }

    private void ApplyCrouch()
    {
        isCrouching = enableCrouch && isConnected && isCrouchHeld;
        float targetScaleY = isCrouching ? crouchScaleY : normalScaleY;

        if (!Mathf.Approximately(transform.localScale.y, targetScaleY))
        {
            Vector3 scale = transform.localScale;
            scale.y = targetScaleY;
            transform.localScale = scale;
        }
    }

    public void SetJumpHeightFromAnalog(int analogValue)
    {
        int low = Mathf.Min(analogMin, analogMax);
        int high = Mathf.Max(analogMin, analogMax);
        float normalized = high > low ? Mathf.InverseLerp(low, high, analogValue) : 0f;
        jumpForce = Mathf.Lerp(minJumpForce, maxJumpForce, normalized);
    }

    // TITIK INTEGRASI HARDWARE:
    // Script Serial Port nanti memanggil ini dengan nilai '1' (held) atau '0' (released)
    // dari push button. Logika lompat di atas tidak perlu diubah.
    public void SetButtonHoldState(bool isHeld)
    {
        isButtonHeld = isHeld;
    }

    // TITIK INTEGRASI HARDWARE (crouch):
    // Push button kedua bisa memanggil ini dengan '1' = menunduk, '0' = berdiri.
    public void SetCrouchState(bool isCrouchingInput)
    {
        isCrouchHeld = isCrouchingInput;
    }

    // Karakter hanya bisa dikontrol ketika koneksi controller aktif.
    // Script Serial Port nanti memanggil ini dengan true/false sesuai status koneksi.
    public void SetConnectionState(bool connected)
    {
        isConnected = connected;

        if (!connected)
        {
            isButtonHeld = false;
            isCrouchHeld = false;
            ApplyCrouch();
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("Obstacle"))
        {
            ObstacleHit?.Invoke(collision);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 point = groundCheckPoint != null ? groundCheckPoint.position : transform.position;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(point, groundCheckRadius);
    }
}
