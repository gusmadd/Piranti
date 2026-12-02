using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

[InitializeOnLoad]
public class SceneSetup
{
    private const string ScenePath = "Assets/Scenes/SampleScene.unity";
    private const string SetupPrefKey = "Piranti_SceneSetup_Applied_v5";

    static SceneSetup()
    {
        EditorApplication.delayCall += RunOnce;
    }

    private static void RunOnce()
    {
        if (EditorPrefs.GetBool(SetupPrefKey, false) && AllTmpFontsAssigned())
        {
            return;
        }

        try
        {
            Setup();
            EditorPrefs.SetBool(SetupPrefKey, true);
        }
        catch (Exception exception)
        {
            Debug.LogError("[Piranti] scene setup failed: " + exception.Message);
        }
    }

    private static bool AllTmpFontsAssigned()
    {
        TextMeshProUGUI[] texts = UnityEngine.Object.FindObjectsByType<TextMeshProUGUI>(
            FindObjectsSortMode.None
        );

        if (texts.Length == 0)
        {
            return false;
        }

        foreach (TextMeshProUGUI text in texts)
        {
            if (text.font == null)
            {
                return false;
            }
        }

        return true;
    }

    private static TMP_FontAsset GetDefaultFont()
    {
        return TMP_Settings.defaultFontAsset;
    }

    [MenuItem("Tools/Piranti/Setup Scene")]
    public static void Setup()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        int groundLayer = EnsureGroundLayer();
        GameObject player = GameObject.Find("Player");
        GameObject ground = GameObject.Find("Ground");

        if (player == null || ground == null)
        {
            throw new InvalidOperationException("Player atau Ground tidak ditemukan di scene.");
        }

        SetLayerRecursive(ground, groundLayer);

        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null)
        {
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        Transform groundCheck = SetupGroundCheck(player);
        PlayerHoldJump controller = player.GetComponent<PlayerHoldJump>();
        if (controller == null)
        {
            controller = player.AddComponent<PlayerHoldJump>();
        }

        SerializedObject playerSettings = new SerializedObject(controller);
        playerSettings.FindProperty("jumpForce").floatValue = 10f;
        playerSettings.FindProperty("minJumpForce").floatValue = 5f;
        playerSettings.FindProperty("maxJumpForce").floatValue = 14f;
        playerSettings.FindProperty("analogMin").intValue = 1;
        playerSettings.FindProperty("analogMax").intValue = 100;
        playerSettings.FindProperty("groundLayer").intValue = 1 << groundLayer;
        playerSettings.FindProperty("groundCheckPoint").objectReferenceValue = groundCheck;
        playerSettings.FindProperty("groundCheckRadius").floatValue = 0.15f;
        playerSettings.FindProperty("enableCrouch").boolValue = true;
        playerSettings.FindProperty("crouchScaleY").floatValue = 0.5f;
        playerSettings.ApplyModifiedPropertiesWithoutUndo();

        EnsureTMPResources();
        Canvas canvas = SetupCanvas();
        TextMeshProUGUI statusText = SetupStatusText(canvas.transform);
        Image statusIndicator = SetupStatusIndicator(canvas.transform);
        Button toggleButton = SetupToggleButton(canvas.transform);
        TextMeshProUGUI powerText = SetupPowerText(canvas.transform);
        TextMeshProUGUI jumpText = SetupJumpText(canvas.transform);
        TextMeshProUGUI crouchText = SetupCrouchText(canvas.transform);
        TextMeshProUGUI gameOverText = SetupGameOverText(canvas.transform);
        SetupEventSystem();

        ControllerStatusUI status = SetupControllerManager(
            controller,
            statusText,
            statusIndicator,
            toggleButton
        );
        ArduinoSerialController serial = SetupSerialController(status);

        ParallaxGround parallax = SetupParallax(ground);
        ObstacleSpawner spawner = SetupObstacleSpawner(parallax);
        SetupGameManager(
            controller,
            spawner,
            parallax,
            status,
            serial,
            powerText,
            jumpText,
            crouchText,
            gameOverText
        );

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("PIRANTI_SETUP_DONE");
    }

    private static int EnsureGroundLayer()
    {
        SerializedObject tagManager = new SerializedObject(
            AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]
        );
        SerializedProperty layers = tagManager.FindProperty("layers");

        for (int i = 0; i < layers.arraySize; i++)
        {
            if (layers.GetArrayElementAtIndex(i).stringValue == "Ground")
            {
                return i;
            }
        }

        for (int i = 8; i < layers.arraySize; i++)
        {
            SerializedProperty layer = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(layer.stringValue))
            {
                layer.stringValue = "Ground";
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                return i;
            }
        }

        throw new InvalidOperationException("Tidak ada layer kosong untuk 'Ground'.");
    }

    private static void SetLayerRecursive(GameObject root, int layer)
    {
        root.layer = layer;

        foreach (Transform child in root.transform)
        {
            SetLayerRecursive(child.gameObject, layer);
        }
    }

    private static Transform SetupGroundCheck(GameObject player)
    {
        Transform groundCheck = player.transform.Find("GroundCheck");

        if (groundCheck == null)
        {
            GameObject child = new GameObject("GroundCheck");
            child.transform.SetParent(player.transform, false);
            child.transform.localPosition = new Vector3(0f, -1.05f, 0f);
            groundCheck = child.transform;
        }

        return groundCheck;
    }

    private static void EnsureTMPResources()
    {
        string fontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fontPath) != null)
        {
            return;
        }

        string package = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        AssetDatabase.ImportPackage(package, false);
        AssetDatabase.Refresh();
    }

    private static Canvas SetupCanvas()
    {
        Canvas canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();

        if (canvas == null)
        {
            GameObject canvasObject = new GameObject(
                "Canvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster)
            );
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
        }

        return canvas;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject uiObject = new GameObject(name, typeof(RectTransform));
        uiObject.transform.SetParent(parent, false);
        return uiObject;
    }

    private static TextMeshProUGUI SetupStatusText(Transform parent)
    {
        GameObject textObject = CreateUIObject("StatusText", parent);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(30f, -30f);
        rect.sizeDelta = new Vector2(700f, 80f);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = GetDefaultFont();
        if (font != null)
        {
            text.font = font;
        }
        text.text = "Controller: Connected";
        text.fontSize = 36f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;

        return text;
    }

    private static TextMeshProUGUI SetupPowerText(Transform parent)
    {
        GameObject textObject = CreateUIObject("PowerText", parent);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(30f, -120f);
        rect.sizeDelta = new Vector2(500f, 70f);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = GetDefaultFont();
        if (font != null)
        {
            text.font = font;
        }
        text.text = "Power: 0";
        text.fontSize = 32f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;

        return text;
    }

    private static TextMeshProUGUI SetupJumpText(Transform parent)
    {
        GameObject textObject = CreateUIObject("JumpText", parent);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(30f, -190f);
        rect.sizeDelta = new Vector2(500f, 70f);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = GetDefaultFont();
        if (font != null)
        {
            text.font = font;
        }
        text.text = "Jump: FALSE";
        text.fontSize = 32f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;

        return text;
    }

    private static TextMeshProUGUI SetupCrouchText(Transform parent)
    {
        GameObject textObject = CreateUIObject("CrouchText", parent);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(30f, -260f);
        rect.sizeDelta = new Vector2(500f, 70f);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = GetDefaultFont();
        if (font != null)
        {
            text.font = font;
        }
        text.text = "Crouch: FALSE";
        text.fontSize = 32f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;

        return text;
    }

    private static TextMeshProUGUI SetupGameOverText(Transform parent)
    {
        GameObject textObject = CreateUIObject("GameOverText", parent);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(1000f, 300f);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = GetDefaultFont();
        if (font != null)
        {
            text.font = font;
        }
        text.text = "GAME OVER\nTekan R untuk restart";
        text.fontSize = 64f;
        text.color = new Color(1f, 0.3f, 0.3f, 1f);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        return text;
    }

    private static Image SetupStatusIndicator(Transform parent)
    {
        GameObject imageObject = CreateUIObject("StatusIndicator", parent);
        RectTransform rect = imageObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-30f, -30f);
        rect.sizeDelta = new Vector2(48f, 48f);

        Sprite circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        if (circle == null)
        {
            circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        }

        Image image = imageObject.AddComponent<Image>();
        image.sprite = circle;
        image.color = new Color(0.2f, 1f, 0.2f, 1f);
        image.raycastTarget = false;

        return image;
    }

    private static Button SetupToggleButton(Transform parent)
    {
        GameObject buttonObject = CreateUIObject("ToggleConnectionButton", parent);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(30f, 30f);
        rect.sizeDelta = new Vector2(300f, 70f);

        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.15f, 0.15f, 0.15f, 0.85f);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;

        GameObject label = CreateUIObject("Label", buttonObject.transform);
        RectTransform labelRect = label.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = label.AddComponent<TextMeshProUGUI>();
        TMP_FontAsset font = GetDefaultFont();
        if (font != null)
        {
            text.font = font;
        }
        text.text = "Toggle Connection (C)";
        text.fontSize = 24f;
        text.color = Color.white;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;

        return button;
    }

    private static void SetupEventSystem()
    {
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null)
        {
            return;
        }

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    private static ControllerStatusUI SetupControllerManager(
        PlayerHoldJump player,
        TextMeshProUGUI statusText,
        Image statusIndicator,
        Button toggleButton
    )
    {
        ControllerStatusUI status = UnityEngine.Object.FindFirstObjectByType<ControllerStatusUI>();
        if (status == null)
        {
            GameObject manager = GameObject.Find("ControllerManager");
            if (manager == null)
            {
                manager = new GameObject("ControllerManager");
            }

            status = manager.AddComponent<ControllerStatusUI>();
        }

        SerializedObject settings = new SerializedObject(status);
        settings.FindProperty("player").objectReferenceValue = player;
        settings.FindProperty("statusText").objectReferenceValue = statusText;
        settings.FindProperty("statusIndicator").objectReferenceValue = statusIndicator;
        settings.FindProperty("toggleConnectionButton").objectReferenceValue = toggleButton;
        settings.FindProperty("connectedColor").colorValue = new Color(0.2f, 1f, 0.2f, 1f);
        settings.FindProperty("disconnectedColor").colorValue = new Color(1f, 0.25f, 0.25f, 1f);
        settings.FindProperty("jumpButtonKey").enumValueIndex = (int)Key.W;
        settings.FindProperty("crouchButtonKey").enumValueIndex = (int)Key.S;
        settings.FindProperty("enableCrouch").boolValue = true;
        settings.FindProperty("connectionToggleKey").enumValueIndex = (int)Key.C;
        settings.FindProperty("startConnected").boolValue = true;
        settings.FindProperty("useKeyboardSimulation").boolValue = true;
        settings.ApplyModifiedPropertiesWithoutUndo();

        return status;
    }

    private static ArduinoSerialController SetupSerialController(ControllerStatusUI status)
    {
        GameObject serialObject = GameObject.Find("ArduinoSerialController");
        if (serialObject == null)
        {
            serialObject = new GameObject("ArduinoSerialController");
        }

        ArduinoSerialController serial = serialObject.GetComponent<ArduinoSerialController>();
        if (serial == null)
        {
            serial = serialObject.AddComponent<ArduinoSerialController>();
        }

        SerializedObject settings = new SerializedObject(serial);
        settings.FindProperty("controllerStatus").objectReferenceValue = status;
        settings.FindProperty("portName").stringValue = "COM3";
        settings.FindProperty("baudRate").intValue = 9600;
        settings.FindProperty("connectOnStart").boolValue = true;
        settings.FindProperty("autoDisableKeyboard").boolValue = true;
        settings.FindProperty("logIncoming").boolValue = true;
        settings.ApplyModifiedPropertiesWithoutUndo();

        return serial;
    }

    private static ParallaxGround SetupParallax(GameObject ground)
    {
        GameObject parallaxObject = GameObject.Find("ParallaxGround");
        if (parallaxObject == null)
        {
            parallaxObject = new GameObject("ParallaxGround");
            parallaxObject.transform.position = ground.transform.position;
        }

        SpriteRenderer groundRenderer = ground.GetComponent<SpriteRenderer>();
        if (groundRenderer != null)
        {
            groundRenderer.sortingOrder = -2;
        }

        ParallaxGround parallax = parallaxObject.GetComponent<ParallaxGround>();
        if (parallax == null)
        {
            parallax = parallaxObject.AddComponent<ParallaxGround>();
        }

        SerializedObject settings = new SerializedObject(parallax);
        settings.FindProperty("sourceGround").objectReferenceValue = groundRenderer;
        settings.FindProperty("scrollSpeed").floatValue = 2f;
        settings.FindProperty("tileWidth").floatValue = 20f;
        settings.FindProperty("tileHeight").floatValue = ground.transform.localScale.y;
        settings.FindProperty("tileCount").intValue = 3;
        settings.FindProperty("sortingOrder").intValue = -1;
        settings.ApplyModifiedPropertiesWithoutUndo();

        return parallax;
    }

    private static ObstacleSpawner SetupObstacleSpawner(ParallaxGround parallax)
    {
        GameObject spawnerObject = GameObject.Find("ObstacleSpawner");
        if (spawnerObject == null)
        {
            spawnerObject = new GameObject("ObstacleSpawner");
        }

        ObstacleSpawner spawner = spawnerObject.GetComponent<ObstacleSpawner>();
        if (spawner == null)
        {
            spawner = spawnerObject.AddComponent<ObstacleSpawner>();
        }

        GameObject obstacle2 = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Obstacle 2.prefab");

        SerializedObject settings = new SerializedObject(spawner);
        SerializedProperty prefabs = settings.FindProperty("obstaclePrefabs");
        prefabs.arraySize = 1;
        prefabs.GetArrayElementAtIndex(0).objectReferenceValue = obstacle2;
        settings.FindProperty("spawnX").floatValue = 12f;
        settings.FindProperty("despawnX").floatValue = -14f;
        settings.FindProperty("spawnY").floatValue = -1.2f;
        settings.FindProperty("obstacleBottomOffset").floatValue = 1.45f;
        settings.FindProperty("randomYRange").floatValue = 0f;
        settings.FindProperty("baseSpawnInterval").floatValue = 2.5f;
        settings.FindProperty("minSpawnInterval").floatValue = 0.65f;
        settings.FindProperty("intervalDecreasePerSecond").floatValue = 0.03f;
        settings.FindProperty("baseObstacleSpeed").floatValue = 3f;
        settings.FindProperty("maxObstacleSpeed").floatValue = 9f;
        settings.FindProperty("speedIncreasePerSecond").floatValue = 0.12f;
        settings.FindProperty("secondsPerLevel").floatValue = 12f;
        settings.FindProperty("parallaxGround").objectReferenceValue = parallax;
        settings.ApplyModifiedPropertiesWithoutUndo();

        return spawner;
    }

    private static void SetupGameManager(
        PlayerHoldJump player,
        ObstacleSpawner spawner,
        ParallaxGround parallax,
        ControllerStatusUI status,
        ArduinoSerialController serial,
        TextMeshProUGUI powerText,
        TextMeshProUGUI jumpText,
        TextMeshProUGUI crouchText,
        TextMeshProUGUI gameOverText
    )
    {
        GameObject managerObject = GameObject.Find("GameManager");
        if (managerObject == null)
        {
            managerObject = new GameObject("GameManager");
        }

        GameManager gameManager = managerObject.GetComponent<GameManager>();
        if (gameManager == null)
        {
            gameManager = managerObject.AddComponent<GameManager>();
        }

        SerializedObject settings = new SerializedObject(gameManager);
        settings.FindProperty("player").objectReferenceValue = player;
        settings.FindProperty("obstacleSpawner").objectReferenceValue = spawner;
        settings.FindProperty("parallaxGround").objectReferenceValue = parallax;
        settings.FindProperty("controllerStatus").objectReferenceValue = status;
        settings.FindProperty("serialController").objectReferenceValue = serial;
        settings.FindProperty("powerText").objectReferenceValue = powerText;
        settings.FindProperty("jumpText").objectReferenceValue = jumpText;
        settings.FindProperty("crouchText").objectReferenceValue = crouchText;
        settings.FindProperty("gameOverText").objectReferenceValue = gameOverText;
        settings.FindProperty("restartKey").enumValueIndex = (int)Key.R;
        settings.ApplyModifiedPropertiesWithoutUndo();
    }
}
