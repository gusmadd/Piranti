using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private PlayerHoldJump player;
    [SerializeField] private ObstacleSpawner obstacleSpawner;
    [SerializeField] private ParallaxGround parallaxGround;
    [SerializeField] private ControllerStatusUI controllerStatus;
    [SerializeField] private ArduinoSerialController serialController;

    [Header("UI")]
    [SerializeField] private TextMeshProUGUI powerText;
    [SerializeField] private TextMeshProUGUI jumpText;
    [SerializeField] private TextMeshProUGUI crouchText;
    [SerializeField] private TextMeshProUGUI gameOverText;

    [Header("Input")]
    [SerializeField] private Key restartKey = Key.R;

    public bool IsGameOver { get; private set; }
    public event Action GameOver;
    public event Action Restarted;

    private void Awake()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerHoldJump>();
        }

        if (obstacleSpawner == null)
        {
            obstacleSpawner = FindFirstObjectByType<ObstacleSpawner>();
        }

        if (parallaxGround == null)
        {
            parallaxGround = FindFirstObjectByType<ParallaxGround>();
        }

        if (controllerStatus == null)
        {
            controllerStatus = FindFirstObjectByType<ControllerStatusUI>();
        }

        if (serialController == null)
        {
            serialController = FindFirstObjectByType<ArduinoSerialController>();
        }
    }

    private void Start()
    {
        if (player != null)
        {
            player.ObstacleHit += OnObstacleHit;
        }

        if (controllerStatus != null)
        {
            controllerStatus.JumpHeightChanged += OnJumpHeightChanged;
            controllerStatus.ButtonHoldStateChanged += OnButtonHoldChanged;
            controllerStatus.CrouchStateChanged += OnCrouchStateChanged;
            UpdatePowerText(controllerStatus.LastPower);
        }

        UpdateJumpText(player != null && player.IsButtonHeld);
        UpdateCrouchText(player != null && player.IsCrouching);

        if (gameOverText != null)
        {
            gameOverText.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (player != null)
        {
            player.ObstacleHit -= OnObstacleHit;
        }

        if (controllerStatus != null)
        {
            controllerStatus.JumpHeightChanged -= OnJumpHeightChanged;
            controllerStatus.ButtonHoldStateChanged -= OnButtonHoldChanged;
            controllerStatus.CrouchStateChanged -= OnCrouchStateChanged;
        }
    }

    private void Update()
    {
        if (!IsGameOver || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current[restartKey].wasPressedThisFrame)
        {
            Restart();
        }
    }

    public void TriggerGameOver()
    {
        if (IsGameOver)
        {
            return;
        }

        IsGameOver = true;

        if (player != null)
        {
            player.SetConnectionState(false);
        }

        if (obstacleSpawner != null)
        {
            obstacleSpawner.SetRunning(false);
        }

        if (parallaxGround != null)
        {
            parallaxGround.SetSpeed(0f);
        }

        if (serialController != null)
        {
            serialController.SendBuzzerTrigger();
        }

        UpdateJumpText(false);
        UpdateCrouchText(false);

        if (gameOverText != null)
        {
            gameOverText.text = "GAME OVER\nTekan R untuk restart";
            gameOverText.gameObject.SetActive(true);
        }

        GameOver?.Invoke();
    }

    public void Restart()
    {
        Restarted?.Invoke();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnObstacleHit(Collision2D collision)
    {
        TriggerGameOver();
    }

    private void OnJumpHeightChanged(int power)
    {
        UpdatePowerText(power);
    }

    private void OnButtonHoldChanged(bool held)
    {
        UpdateJumpText(held);
    }

    private void OnCrouchStateChanged(bool crouching)
    {
        UpdateCrouchText(crouching);
    }

    private void UpdatePowerText(int power)
    {
        if (powerText != null)
        {
            powerText.text = "Power: " + power;
        }
    }

    private void UpdateJumpText(bool held)
    {
        if (jumpText != null)
        {
            jumpText.text = "Jump: " + (held ? "TRUE" : "FALSE");
        }
    }

    private void UpdateCrouchText(bool crouching)
    {
        if (crouchText != null)
        {
            crouchText.text = "Crouch: " + (crouching ? "TRUE" : "FALSE");
        }
    }
}
