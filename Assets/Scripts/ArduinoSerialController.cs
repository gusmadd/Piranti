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
    [SerializeField] private bool autoDisableKeyboard = true;

    private readonly ConcurrentQueue<string> receivedLines = new ConcurrentQueue<string>();
    private readonly ConcurrentQueue<string> pendingErrors = new ConcurrentQueue<string>();
    private readonly StringBuilder lineBuffer = new StringBuilder();
    private readonly object bufferLock = new object();
    private SerialPort serialPort;
    private bool keyboardDisabled;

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
            serialPort.DataReceived += OnDataReceived;
            serialPort.Open();
            Debug.Log("[Arduino] Terhubung ke " + portName + " @" + baudRate);
        }
        catch (Exception exception)
        {
            pendingErrors.Enqueue("[Arduino] Gagal membuka " + portName + ": " + exception.Message);
            serialPort = null;
        }
    }

    public void Disconnect()
    {
        if (serialPort == null)
        {
            return;
        }

        serialPort.DataReceived -= OnDataReceived;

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

    private void OnDataReceived(object sender, SerialDataReceivedEventArgs eventArgs)
    {
        SerialPort port = sender as SerialPort;
        if (port == null)
        {
            return;
        }

        try
        {
            string chunk = port.ReadExisting();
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
        string line = rawLine.Replace(" ", string.Empty);
        if (line.Length < 3 || line[1] != ':')
        {
            return;
        }

        char key = char.ToUpperInvariant(line[0]);
        if (!int.TryParse(line.Substring(2), out int value))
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
            case 'P':
                controllerStatus?.SetJumpHeightFromAnalog(value);
                break;
            case 'J':
                controllerStatus?.SetButtonHoldState(value == 1);
                break;
            case 'C':
                controllerStatus?.SetConnectionState(value == 1);
                break;
        }
    }
}
