using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ControllerStatusUI : MonoBehaviour
{
    [Header("Target Kontrol")]
    [SerializeField] private PlayerHoldJump player;

    [Header("Elemen UI")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private Image statusIndicator;
    [SerializeField] private Button toggleConnectionButton;

    [Header("Warna Indikator")]
    [SerializeField] private Color connectedColor = Color.green;
    [SerializeField] private Color disconnectedColor = Color.red;

    [Header("Simulasi Keyboard")]
    [SerializeField] private Key jumpButtonKey = Key.W;
    [SerializeField] private Key crouchButtonKey = Key.S;
    [SerializeField] private bool enableCrouch = true;
    [SerializeField] private Key connectionToggleKey = Key.C;
    [SerializeField] private bool startConnected = true;
    [SerializeField] private bool useKeyboardSimulation = true;

    public bool IsConnected { get; private set; }
    public int LastPower { get; private set; }
    public event Action<bool> ConnectionChanged;
    public event Action<bool> ButtonHoldStateChanged;
    public event Action<bool> CrouchStateChanged;
    public event Action<int> JumpHeightChanged;

    private bool lastHoldState;
    private bool lastCrouchState;

    private void Awake()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerHoldJump>();
        }

        if (toggleConnectionButton != null)
        {
            toggleConnectionButton.onClick.AddListener(ToggleConnection);
        }

        SetConnectionState(startConnected);
    }

    private void Update()
    {
        if (!useKeyboardSimulation)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard[connectionToggleKey].wasPressedThisFrame)
        {
            ToggleConnection();
        }

        bool isHeld = IsConnected && keyboard[jumpButtonKey].isPressed;
        if (isHeld != lastHoldState)
        {
            SetButtonHoldState(isHeld);
        }

        bool isCrouching = enableCrouch && IsConnected && keyboard[crouchButtonKey].isPressed;
        if (isCrouching != lastCrouchState)
        {
            SetCrouchState(isCrouching);
        }
    }

    public void ToggleConnection()
    {
        SetConnectionState(!IsConnected);
    }

    public void SetKeyboardSimulation(bool enabled)
    {
        useKeyboardSimulation = enabled;
    }

    public void SetJumpHeightFromAnalog(int analogValue)
    {
        LastPower = analogValue;

        if (player != null)
        {
            player.SetJumpHeightFromAnalog(analogValue);
        }

        JumpHeightChanged?.Invoke(analogValue);
    }

    // TITIK INTEGRASI SERIAL PORT (status koneksi):
    // Terima sinyal '1' = connected, '0' = disconnected dari Arduino, lalu panggil
    // SetConnectionState(sinyal == '1'). Logika UI dan karakter otomatis mengikuti.
    public void SetConnectionState(bool connected)
    {
        IsConnected = connected;

        if (!connected)
        {
            SetButtonHoldState(false);
            SetCrouchState(false);
        }

        RefreshUI();

        if (player != null)
        {
            player.SetConnectionState(connected);
        }

        ConnectionChanged?.Invoke(connected);
    }

    // TITIK INTEGRASI SERIAL PORT (push button):
    // Terima sinyal '1' = tombol ditahan, '0' = tombol dilepas, lalu panggil
    // SetButtonHoldState(sinyal == '1'). Cukup untuk menggerakkan karakter nanti.
    public void SetButtonHoldState(bool isHeld)
    {
        lastHoldState = isHeld;

        if (player != null)
        {
            player.SetButtonHoldState(isHeld);
        }

        ButtonHoldStateChanged?.Invoke(isHeld);
    }

    // TITIK INTEGRASI SERIAL PORT (push button kedua / crouch):
    // Terima '1' = tombol ditekan, '0' = dilepas, lalu panggil SetCrouchState(...).
    public void SetCrouchState(bool isCrouching)
    {
        lastCrouchState = isCrouching;

        if (player != null)
        {
            player.SetCrouchState(isCrouching);
        }

        CrouchStateChanged?.Invoke(isCrouching);
    }

    private void RefreshUI()
    {
        if (statusText != null)
        {
            statusText.text = IsConnected ? "Controller: Connected" : "Controller: Disconnected";
        }

        if (statusIndicator != null)
        {
            statusIndicator.color = IsConnected ? connectedColor : disconnectedColor;
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            RefreshUI();
        }
    }
}
