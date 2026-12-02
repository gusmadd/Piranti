using System;
using System.Collections.Concurrent;
using System.IO.Ports;
using System.Text;
using UnityEngine;

public class ArduinoSerialController : MonoBehaviour
{
    [Header("Referensi")]
    [SerializeField] private ControllerStatusUI controllerStatus;

    [Header("Serial Port")]
    [SerializeField] private string portName = "COM3";
    [SerializeField] private int baudRate = 9600;
    [SerializeField] private bool connectOnStart = true;
    [SerializeField] private float reconnectDelay = 2f;
    [SerializeField] private bool autoDisableKeyboard = true;

    [Header("Debug")]
    [SerializeField] private bool logIncoming = true;

    private readonly ConcurrentQueue<string> receivedLines = new ConcurrentQueue<string>();
    private readonly ConcurrentQueue<string> pendingErrors = new ConcurrentQueue<string>();
    private readonly StringBuilder lineBuffer = new StringBuilder();
    private readonly object bufferLock = new object();
    private SerialPort serialPort;
    private bool keyboardDisabled;
    private float nextConnectAttempt;
    private float lastDataAt;
    private bool warnedNoData;

    public bool IsPortOpen => serialPort != null && serialPort.IsOpen;

    private void Awake()
    {
        if (controllerStatus == null)
        {
            controllerStatus = FindFirstObjectByType<ControllerStatusUI>();
        }
    }

    private void Start()
    {
        if (connectOnStart)
        {
            Connect();
        }
    }

    private void Update()
    {
        if (!IsPortOpen && connectOnStart && Time.realtimeSinceStartup >= nextConnectAttempt)
        {
            Connect();
        }

        if (IsPortOpen)
        {
            ReadSerial();

            if (!warnedNoData && Time.realtimeSinceStartup - lastDataAt > 5f)
            {
                warnedNoData = true;
                pendingErrors.Enqueue(
                    "[Arduino] Port terbuka tapi belum ada data. Cek Port Name & Baud Rate, dan tutup Serial Monitor."
                );
            }
        }

        while (receivedLines.TryDequeue(out string line))
        {
            ParseLine(line);
        }

        while (pendingErrors.TryDequeue(out string error))
        {
            Debug.LogWarning(error);
        }
    }

    public void Connect()
    {
        if (IsPortOpen)
        {
            return;
        }

        try
        {
            serialPort = new SerialPort(portName, baudRate);
            serialPort.NewLine = "\n";
            serialPort.ReadTimeout = 1;
            serialPort.Open();
            lastDataAt = Time.realtimeSinceStartup;
            warnedNoData = false;
            Debug.Log("[Arduino] Terhubung ke " + portName + " @" + baudRate);
        }
        catch (Exception exception)
        {
            pendingErrors.Enqueue("[Arduino] Gagal membuka " + portName + ": " + exception.Message);

            if (serialPort != null)
            {
                serialPort.Dispose();
                serialPort = null;
            }

            nextConnectAttempt = Time.realtimeSinceStartup + reconnectDelay;
        }
    }

    public void SendBuzzerTrigger()
    {
        if (!IsPortOpen)
        {
            return;
        }

        try
        {
            serialPort.Write("1");
        }
        catch (Exception exception)
        {
            pendingErrors.Enqueue("[Arduino] Gagal kirim buzzer: " + exception.Message);
        }
    }

    public void Disconnect()
    {
        if (serialPort == null)
        {
            return;
        }

        if (serialPort.IsOpen)
        {
            serialPort.Close();
        }

        serialPort.Dispose();
        serialPort = null;

        if (controllerStatus != null)
        {
            controllerStatus.SetKeyboardSimulation(true);
        }

        keyboardDisabled = false;
    }

    private void OnDestroy()
    {
        Disconnect();
    }

    private void ReadSerial()
    {
        try
        {
            if (serialPort.BytesToRead <= 0)
            {
                return;
            }

            string chunk = serialPort.ReadExisting();
            lastDataAt = Time.realtimeSinceStartup;

            lock (bufferLock)
            {
                lineBuffer.Append(chunk);

                int newlineIndex;
                while ((newlineIndex = FindNewline()) >= 0)
                {
                    string line = lineBuffer.ToString(0, newlineIndex).Trim();
                    lineBuffer.Remove(0, newlineIndex + 1);

                    if (line.Length > 0)
                    {
                        receivedLines.Enqueue(line);
                    }
                }
            }
        }
        catch (Exception exception)
        {
            pendingErrors.Enqueue("[Arduino] Gagal membaca serial: " + exception.Message);
        }
    }

    private int FindNewline()
    {
        for (int i = 0; i < lineBuffer.Length; i++)
        {
            if (lineBuffer[i] == '\n')
            {
                return i;
            }
        }

        return -1;
    }

    private void ParseLine(string rawLine)
    {
        if (logIncoming)
        {
            Debug.Log("[Arduino RX] " + rawLine);
        }

        string[] tokens = rawLine.Split(',');
        foreach (string token in tokens)
        {
            ParseToken(token);
        }
    }

    private void ParseToken(string rawToken)
    {
        string line = rawToken.Replace(" ", string.Empty);
        int separator = line.IndexOf(':');
        if (separator <= 0 || separator >= line.Length - 1)
        {
            return;
        }

        string key = line.Substring(0, separator).ToUpperInvariant();
        if (!int.TryParse(line.Substring(separator + 1), out int value))
        {
            return;
        }

        if (autoDisableKeyboard && !keyboardDisabled && controllerStatus != null)
        {
            keyboardDisabled = true;
            controllerStatus.SetKeyboardSimulation(false);
        }

        switch (key)
        {
            case "P":
            case "POWER":
                controllerStatus?.SetJumpHeightFromAnalog(value);
                break;
            case "J":
                controllerStatus?.SetButtonHoldState(value == 1);
                break;
            case "JUMP":
                if (value > 0)
                {
                    controllerStatus?.SetJumpHeightFromAnalog(value);
                }

                controllerStatus?.SetButtonHoldState(value > 0);
                break;
            case "C":
            case "CONNECT":
            case "CONNECTED":
                controllerStatus?.SetConnectionState(value == 1);
                break;
            case "S":
            case "CROUCH":
                controllerStatus?.SetCrouchState(value == 1);
                break;
        }
    }
}
