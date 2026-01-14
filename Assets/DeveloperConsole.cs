using UnityEngine;
using TMPro;
using System.Collections.Generic;
using UnityEngine.UI;

public class DeveloperConsole : MonoBehaviour
{
    [System.Serializable]
    public class ConsoleCommand
    {
        public string commandName;
        public List<GameObject> targetObjects = new List<GameObject>();
        public List<Camera> targetCameras = new List<Camera>();
        public int cameraDepth = 100;
    }

    [System.Serializable]
    public class ParameterCommand
    {
        public string commandName;
        public string parameterPath;
        public ParameterType parameterType = ParameterType.Float;
    }

    public enum ParameterType
    {
        Float,
        Int
    }

    [SerializeField] private List<ConsoleCommand> commands = new List<ConsoleCommand>();
    [SerializeField] private List<ParameterCommand> parameterCommands = new List<ParameterCommand>();
    [SerializeField] private TMP_InputField externalInputField;
    [SerializeField] private WebcamGridController webcamGridController;

    private TMP_InputField consoleInputField;
    private GameObject consolePanel;
    private bool consoleActive = false;
    private Dictionary<string, ConsoleCommand> commandDictionary = new Dictionary<string, ConsoleCommand>();
    private string lastCommand = "";
    private float lastValue = 0f;

    void Start()
    {
        if (externalInputField != null)
        {
            consoleInputField = externalInputField;
            consolePanel = externalInputField.gameObject.transform.parent.gameObject;
        }
        else
        {
            SetupConsoleUI();
        }

        // Build command dictionary for faster lookup
        foreach (var cmd in commands)
        {
            commandDictionary[cmd.commandName.ToLower()] = cmd;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.BackQuote))
        {
            ToggleConsole();
        }

        if (consoleActive)
        {
            if (Input.GetKeyDown(KeyCode.Return))
            {
                ProcessCommand(consoleInputField.text);
                consoleInputField.text = "";
            }
            else if (Input.GetKeyDown(KeyCode.Escape))
            {
                ToggleConsole();
            }
        }

        // Check for adjustment keys globally (not just when console is active)
        if (Input.GetKeyDown(KeyCode.Minus))
        {
            AdjustLastCommand(-1);
        }

        if (Input.GetKeyDown(KeyCode.Equals))
        {
            AdjustLastCommand(1);
        }
    }

    void SetupConsoleUI()
    {
        // Create Canvas
        GameObject canvasObj = new GameObject("DeveloperConsole");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;

        // Create Panel
        consolePanel = new GameObject("ConsolePanel");
        consolePanel.transform.SetParent(canvasObj.transform, false);

        Image panelImage = consolePanel.AddComponent<Image>();
        panelImage.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);

        RectTransform panelRect = consolePanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0, 1);
        panelRect.anchorMax = new Vector2(1, 1);
        panelRect.offsetMin = Vector2.zero;
        panelRect.offsetMax = new Vector2(0, -20);
        panelRect.sizeDelta = new Vector2(0, 80);

        // Create TextMeshPro text for label
        GameObject labelObj = new GameObject("Label");
        labelObj.transform.SetParent(consolePanel.transform, false);

        TextMeshProUGUI label = labelObj.AddComponent<TextMeshProUGUI>();
        label.text = "> ";
        label.fontSize = 40;
        label.color = Color.green;

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0, 0.5f);
        labelRect.anchorMax = new Vector2(0, 0.5f);
        labelRect.offsetMin = new Vector2(15, -20);
        labelRect.offsetMax = new Vector2(40, 20);

        // Create Input Field
        GameObject inputObj = new GameObject("InputField");
        inputObj.transform.SetParent(consolePanel.transform, false);

        consoleInputField = inputObj.AddComponent<TMP_InputField>();
        TextMeshProUGUI inputText = inputObj.AddComponent<TextMeshProUGUI>();
        inputText.fontSize = 40;
        inputText.color = Color.white;

        RectTransform inputRect = inputObj.GetComponent<RectTransform>();
        inputRect.anchorMin = new Vector2(0, 0);
        inputRect.anchorMax = new Vector2(1, 1);
        inputRect.offsetMin = new Vector2(60, 10);
        inputRect.offsetMax = new Vector2(-10, -10);

        consoleInputField.textComponent = inputText;
        consoleInputField.contentType = TMP_InputField.ContentType.Standard;
        consoleInputField.lineType = TMP_InputField.LineType.SingleLine;
        consoleInputField.characterLimit = 100;

        // Create caret
        GameObject caretObj = new GameObject("Caret");
        caretObj.transform.SetParent(inputObj.transform, false);

        Image caretImage = caretObj.AddComponent<Image>();
        caretImage.color = Color.white;

        RectTransform caretRect = caretObj.GetComponent<RectTransform>();
        caretRect.sizeDelta = new Vector2(2, 50);

        // Initially hide panel
        consolePanel.SetActive(false);
    }

    void ToggleConsole()
    {
        consoleActive = !consoleActive;
        consolePanel.SetActive(consoleActive);

        if (consoleActive)
        {
            consoleInputField.text = "";
            consoleInputField.ActivateInputField();
            consoleInputField.Select();
        }
        else
        {
            consoleInputField.DeactivateInputField();
        }
    }

    void ProcessCommand(string input)
    {
        string command = input.Trim().ToLower();

        if (string.IsNullOrEmpty(command))
        {
            ToggleConsole();
            return;
        }

        if (command == "help")
        {
            Debug.Log("=== Available Commands ===");
            foreach (var cmd in commands)
            {
                Debug.Log($"  {cmd.commandName}");
            }
            Debug.Log("\n=== Parameter Commands ===");
            foreach (var paramCmd in parameterCommands)
            {
                Debug.Log($"  {paramCmd.commandName}=value");
            }
            ToggleConsole();
            return;
        }

        if (command == "clear")
        {
            Debug.ClearDeveloperConsole();
            ToggleConsole();
            return;
        }

        // Check for parameter commands (key=value)
        if (command.Contains("="))
        {
            HandleParameterCommand(command);
            ToggleConsole();
            return;
        }

        if (commandDictionary.ContainsKey(command))
        {
            ConsoleCommand cmd = commandDictionary[command];
            foreach (GameObject obj in cmd.targetObjects)
            {
                if (obj != null)
                {
                    obj.SetActive(!obj.activeSelf);
                    Debug.Log($"<color=cyan>[Console] {cmd.commandName}: {obj.name} is now {(obj.activeSelf ? "ENABLED" : "DISABLED")}</color>");
                }
            }
            foreach (Camera cam in cmd.targetCameras)
            {
                if (cam != null)
                {
                    cam.depth = cam.depth == cmd.cameraDepth ? 0 : cmd.cameraDepth;
                    Debug.Log($"<color=cyan>[Console] {cmd.commandName}: {cam.gameObject.name} depth set to {cam.depth}</color>");
                }
            }
            ToggleConsole();
        }
        else
        {
            Debug.Log($"<color=red>[Console] Unknown command: '{command}'</color>");
            Debug.Log("<color=yellow>Type 'help' for available commands</color>");
            ToggleConsole();
        }
    }

    void HandleParameterCommand(string command)
    {
        if (webcamGridController == null)
        {
            Debug.Log("<color=red>[Console] WebcamGridController not assigned!</color>");
            return;
        }

        string[] parts = command.Split('=');
        if (parts.Length != 2)
        {
            Debug.Log("<color=red>[Console] Invalid format! Use: parameter=value</color>");
            return;
        }

        string paramName = parts[0].Trim().ToLower();
        string valueStr = parts[1].Trim();

        ParameterCommand paramCmd = parameterCommands.Find(p => p.commandName.ToLower() == paramName);

        if (paramCmd == null)
        {
            Debug.Log($"<color=red>[Console] Unknown parameter: '{paramName}'</color>");
            return;
        }

        try
        {
            lastCommand = paramCmd.commandName.ToLower();

            if (paramCmd.parameterPath == "blackThreshold")
            {
                float value = float.Parse(valueStr);
                lastValue = value;
                webcamGridController.blackThreshold = value;
                Debug.Log($"<color=cyan>[Console] {paramCmd.commandName} set to {value}</color>");
            }
            else if (paramCmd.parameterPath == "zoneSize.x")
            {
                float value = float.Parse(valueStr);
                lastValue = value;
                webcamGridController.zoneSize = new Vector2(value, webcamGridController.zoneSize.y);
                Debug.Log($"<color=cyan>[Console] {paramCmd.commandName} set to {value}</color>");
            }
            else if (paramCmd.parameterPath == "zoneSize.y")
            {
                float value = float.Parse(valueStr);
                lastValue = value;
                webcamGridController.zoneSize = new Vector2(webcamGridController.zoneSize.x, value);
                Debug.Log($"<color=cyan>[Console] {paramCmd.commandName} set to {value}</color>");
            }
            else if (paramCmd.parameterPath == "decisionInterval")
            {
                float value = float.Parse(valueStr);
                lastValue = value;
                webcamGridController.decisionInterval = value;
                Debug.Log($"<color=cyan>[Console] {paramCmd.commandName} set to {value}</color>");
            }
            else if (paramCmd.parameterPath == "moveTime")
            {
                float value = float.Parse(valueStr);
                lastValue = value;
                webcamGridController.moveTime = value;
                Debug.Log($"<color=cyan>[Console] {paramCmd.commandName} set to {value}</color>");
            }
            else if (paramCmd.parameterPath == "turnTime")
            {
                float value = float.Parse(valueStr);
                lastValue = value;
                webcamGridController.turnTime = value;
                Debug.Log($"<color=cyan>[Console] {paramCmd.commandName} set to {value}</color>");
            }
            else if (paramCmd.parameterPath == "samplingResolution")
            {
                int value = int.Parse(valueStr);
                lastValue = value;
                webcamGridController.samplingResolution = value;
                Debug.Log($"<color=cyan>[Console] {paramCmd.commandName} set to {value}</color>");
            }
            else if (paramCmd.parameterPath == "webcamDownscale")
            {
                int value = int.Parse(valueStr);
                lastValue = value;
                webcamGridController.webcamDownscale = value;
                Debug.Log($"<color=cyan>[Console] {paramCmd.commandName} set to {value}</color>");
            }
            else
            {
                Debug.Log($"<color=red>[Console] Parameter path not recognized: {paramCmd.parameterPath}</color>");
            }
        }
        catch
        {
            Debug.Log($"<color=red>[Console] Invalid value: '{valueStr}'</color>");
        }
    }

    void AdjustLastCommand(int direction)
    {
        if (string.IsNullOrEmpty(lastCommand))
        {
            Debug.Log("<color=yellow>[Console] No previous command to adjust</color>");
            return;
        }

        Debug.Log($"<color=yellow>[Console] Adjusting: lastCommand='{lastCommand}', lastValue={lastValue}, direction={direction}</color>");

        ParameterCommand paramCmd = parameterCommands.Find(p => p.commandName.ToLower() == lastCommand);

        if (paramCmd == null)
        {
            Debug.Log($"<color=red>[Console] Could not find parameter command for: '{lastCommand}'</color>");
            Debug.Log($"<color=yellow>[Console] Available commands: {string.Join(", ", parameterCommands.ConvertAll(p => p.commandName))}</color>");
            return;
        }

        float increment = paramCmd.parameterType == ParameterType.Float ? 0.1f : 1f;
        float newValue = lastValue + (increment * direction);

        Debug.Log($"<color=yellow>[Console] New value: {newValue}</color>");

        string adjustedCommand = $"{paramCmd.commandName}={newValue}";
        HandleParameterCommand(adjustedCommand);
    }
}