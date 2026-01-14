using UnityEngine;
using TMPro;
using System.Collections;

public class WebcamGridController : MonoBehaviour
{
    [Header("Input Mode")]
    public bool useWebcamVoting = true;

    [Header("Player")]
    public Transform player;
    public float gridSize = 1f;
    public bool turnAndMoveOnA_D = true;
    public int maxForwardSteps = 3;

    [Header("Movement Timing")]
    public float moveTime = 0.15f;
    public float turnTime = 0.1f;
    public bool moveForwardAfterTurn = true;

    [Header("Blocking")]
    public LayerMask blockLayer;

    [Header("Webcam")]
    public Camera webcamCamera;
    public Renderer webcamQuadRenderer;
    public float blackThreshold = 0.25f;
    public bool showThresholdOverlay = true;
    public int webcamDownscale = 2;

    [Header("Vote Zones (Transforms)")]
    public Transform forwardZoneTransform;
    public Transform backZoneTransform;
    public Transform leftZoneTransform;
    public Transform rightZoneTransform;
    public Vector2 zoneSize = new Vector2(1f, 1f);
    public int samplingResolution = 16;

    [Header("Queue Timing")]
    public float decisionInterval = 3f;
    private float timer;

    [Header("UI")]
    public TextMeshProUGUI queuedDirectionText;
    public TextMeshProUGUI countdownText;

    private WebCamTexture webcamTexture;
    private Texture2D overlayTexture;
    private Texture2D readableTexture;
    private string queuedDirection = "NONE";
    private bool isMoving = false;
    private int webcamWidth;
    private int webcamHeight;
    private Color32[] pixelCache;
    private Color32[] overlayCache;

    enum QueuedAction
    {
        None,
        Forward,
        TurnLeft,
        TurnRight,
        Back
    }

    void Start()
    {
        webcamTexture = new WebCamTexture();
        webcamTexture.Play();

        int timeout = 0;
        while (webcamTexture.width < 100 && timeout < 100)
        {
            timeout++;
        }

        webcamWidth = webcamTexture.width / webcamDownscale;
        webcamHeight = webcamTexture.height / webcamDownscale;

        readableTexture = new Texture2D(webcamWidth, webcamHeight, TextureFormat.RGB24, false);
        overlayTexture = new Texture2D(webcamWidth, webcamHeight, TextureFormat.RGB24, false);

        pixelCache = new Color32[webcamWidth * webcamHeight];
        overlayCache = new Color32[webcamWidth * webcamHeight];

        if (webcamQuadRenderer)
            webcamQuadRenderer.material.mainTexture = overlayTexture;

        timer = decisionInterval;
        SnapToGrid();
    }

    void OnDestroy()
    {
        if (webcamTexture != null)
            webcamTexture.Stop();
    }

    void Update()
    {
        if (useWebcamVoting)
        {
            timer -= Time.deltaTime;
            UpdateCountdownUI();

            if (timer <= 0f && !isMoving)
            {
                ExecuteQueuedMove();
                timer = decisionInterval;
            }

            if (showThresholdOverlay)
            {
                VoteAndDrawOverlay();
            }
            else
            {
                VoteDirection();
            }
        }
        else
        {
            HandleKeyboardVoting();
        }
    }



    void VoteAndDrawOverlay()
    {
        ReadDownscaledWebcam();

        float f = IsActionValid(QueuedAction.Forward) ? SampleZoneOptimized(forwardZoneTransform, readableTexture) : 0f;
        float b = IsActionValid(QueuedAction.Back) ? SampleZoneOptimized(backZoneTransform, readableTexture) : 0f;
        float l = IsActionValid(QueuedAction.TurnLeft) ? SampleZoneOptimized(leftZoneTransform, readableTexture) : 0f;
        float r = IsActionValid(QueuedAction.TurnRight) ? SampleZoneOptimized(rightZoneTransform, readableTexture) : 0f;

        float max = Mathf.Max(f, b, l, r);

        if (max <= 0f)
            queuedDirection = "NONE";
        else if (max == f) queuedDirection = "FORWARD";
        else if (max == b) queuedDirection = "BACK";
        else if (max == l) queuedDirection = "LEFT";
        else if (max == r) queuedDirection = "RIGHT";

        if (queuedDirectionText)
            queuedDirectionText.text =  queuedDirection;

        // Only draw overlay every other frame to reduce overhead
        if (Time.frameCount % 2 == 0)
            DrawThresholdOverlay(readableTexture);
    }

    void VoteDirection()
    {
        ReadDownscaledWebcam();

        float f = IsActionValid(QueuedAction.Forward) ? SampleZoneOptimized(forwardZoneTransform, readableTexture) : 0f;
        float b = IsActionValid(QueuedAction.Back) ? SampleZoneOptimized(backZoneTransform, readableTexture) : 0f;
        float l = IsActionValid(QueuedAction.TurnLeft) ? SampleZoneOptimized(leftZoneTransform, readableTexture) : 0f;
        float r = IsActionValid(QueuedAction.TurnRight) ? SampleZoneOptimized(rightZoneTransform, readableTexture) : 0f;

        float max = Mathf.Max(f, b, l, r);

        if (max <= 0f)
            queuedDirection = "NONE";
        else if (max == f) queuedDirection = "FORWARD";
        else if (max == b) queuedDirection = "BACK";
        else if (max == l) queuedDirection = "LEFT";
        else if (max == r) queuedDirection = "RIGHT";

        if (queuedDirectionText)
            queuedDirectionText.text = "Queued: " + queuedDirection;
    }

    float SampleZoneOptimized(Transform zoneTransform, Texture2D texture)
    {
        if (zoneTransform == null) return 0f;

        int hits = 0;
        int samples = 0;
        Color32[] pixels = texture.GetPixels32();

        for (int x = 0; x < samplingResolution; x++)
        {
            for (int y = 0; y < samplingResolution; y++)
            {
                float localX = x / (float)(samplingResolution - 1);
                float localY = y / (float)(samplingResolution - 1);

                Vector3 world = zoneTransform.position + new Vector3(
                    (localX - 0.5f) * zoneSize.x,
                    (localY - 0.5f) * zoneSize.y,
                    0
                );

                Vector3 vp = webcamCamera.WorldToViewportPoint(world);

                if (vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1 || vp.z < 0)
                    continue;

                int px = Mathf.Clamp(Mathf.RoundToInt(vp.x * (webcamWidth - 1)), 0, webcamWidth - 1);
                int py = Mathf.Clamp(Mathf.RoundToInt((1f - vp.y) * (webcamHeight - 1)), 0, webcamHeight - 1);
                int index = py * webcamWidth + px;

                if (index >= 0 && index < pixels.Length)
                {
                    Color32 c32 = pixels[index];
                    float gray = (c32.r + c32.g + c32.b) * 0.00326f;
                    if (gray < blackThreshold)
                        hits++;
                    samples++;
                }
            }
        }

        return samples == 0 ? 0f : (float)hits / samples;
    }

    void ExecuteQueuedMove()
    {
        if (queuedDirection == "NONE") return;

        QueuedAction action = queuedDirection switch
        {
            "FORWARD" => QueuedAction.Forward,
            "BACK" => QueuedAction.Back,
            "LEFT" => QueuedAction.TurnLeft,
            "RIGHT" => QueuedAction.TurnRight,
            _ => QueuedAction.None
        };

        if (action != QueuedAction.None && IsActionValid(action))
            ExecuteAction(action);
    }

    bool IsActionValid(QueuedAction action)
    {
        if (action == QueuedAction.Forward)
            return GetForwardSteps(player.forward) > 0;

        if (action == QueuedAction.Back)
            return GetForwardSteps(-player.forward) > 0;

        if (action == QueuedAction.TurnLeft)
        {
            Vector3 dir = GetTurnedDirection(action);
            if (!moveForwardAfterTurn)
                return true;
            return !IsBlocked(dir);
        }

        if (action == QueuedAction.TurnRight)
        {
            Vector3 dir = GetTurnedDirection(action);
            if (!moveForwardAfterTurn)
                return true;
            return !IsBlocked(dir);
        }

        return false;
    }

    int GetForwardSteps(Vector3 dir)
    {
        int steps = 0;

        for (int i = 1; i <= maxForwardSteps; i++)
        {
            if (IsBlocked(dir * i))
                break;

            steps++;
        }

        return steps;
    }

    Vector3 GetTurnedDirection(QueuedAction action)
    {
        float angle = action == QueuedAction.TurnLeft ? -90 : 90;
        return Quaternion.Euler(0, angle, 0) * player.forward;
    }

    void ExecuteAction(QueuedAction action)
    {
        if (action == QueuedAction.Forward)
        {
            int steps = GetForwardSteps(player.forward);
            if (steps > 0)
                StartCoroutine(MoveMultiple(player.forward, steps));
        }
        else if (action == QueuedAction.Back)
        {
            int steps = GetForwardSteps(-player.forward);
            if (steps > 0)
                StartCoroutine(MoveMultiple(-player.forward, steps));
        }
        else if (action == QueuedAction.TurnLeft)
            StartCoroutine(Turn(-90));
        else if (action == QueuedAction.TurnRight)
            StartCoroutine(Turn(90));
    }

    bool IsBlocked(Vector3 dir)
    {
        Vector3 checkPos = player.position + dir * gridSize;

        return Physics.CheckBox(
            checkPos,
            Vector3.one * 0.45f,
            Quaternion.identity,
            blockLayer
        );
    }

    IEnumerator Turn(float angle)
    {
        isMoving = true;

        Quaternion startRot = player.rotation;
        Quaternion endRot = startRot * Quaternion.Euler(0, angle, 0);

        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / turnTime;
            player.rotation = Quaternion.Slerp(startRot, endRot, t);
            yield return null;
        }

        player.rotation = endRot;

        if (moveForwardAfterTurn)
        {
            Vector3 dir = player.forward;
            if (!IsBlocked(dir))
                yield return MoveMultiple(dir, 1);
        }

        isMoving = false;
    }

    IEnumerator MoveMultiple(Vector3 dir, int steps)
    {
        isMoving = true;

        for (int i = 0; i < steps; i++)
        {
            Vector3 start = player.position;
            Vector3 end = start + dir * gridSize;

            float t = 0;
            while (t < 1)
            {
                t += Time.deltaTime / moveTime;
                player.position = Vector3.Lerp(start, end, t);
                yield return null;
            }

            player.position = end;
            SnapToGrid();
        }

        isMoving = false;
    }

    void HandleKeyboardVoting()
    {
        if (isMoving) return;

        if (Input.GetKeyDown(KeyCode.W))
        {
            if (IsActionValid(QueuedAction.Forward))
                ExecuteAction(QueuedAction.Forward);
        }
        else if (Input.GetKeyDown(KeyCode.S))
        {
            if (IsActionValid(QueuedAction.Back))
                ExecuteAction(QueuedAction.Back);
        }
        else if (Input.GetKeyDown(KeyCode.A))
        {
            if (IsActionValid(QueuedAction.TurnLeft))
                ExecuteAction(QueuedAction.TurnLeft);
        }
        else if (Input.GetKeyDown(KeyCode.D))
        {
            if (IsActionValid(QueuedAction.TurnRight))
                ExecuteAction(QueuedAction.TurnRight);
        }
    }

    void UpdateCountdownUI()
    {
        if (countdownText)
            countdownText.text = "Moving in: " + Mathf.CeilToInt(timer);
    }

    void SnapToGrid()
    {
        Vector3 p = player.position;
        player.position = new Vector3(
            Mathf.Round(p.x / gridSize) * gridSize,
            p.y,
            Mathf.Round(p.z / gridSize) * gridSize
        );
    }

    void ReadDownscaledWebcam()
    {
        Color32[] fullPixels = webcamTexture.GetPixels32();
        int fullWidth = webcamTexture.width;

        for (int y = 0; y < webcamHeight; y++)
        {
            for (int x = 0; x < webcamWidth; x++)
            {
                int sourceX = x * webcamDownscale;
                int sourceY = y * webcamDownscale;
                int sourceIndex = sourceY * fullWidth + sourceX;
                int destIndex = y * webcamWidth + x;

                if (sourceIndex < fullPixels.Length)
                    pixelCache[destIndex] = fullPixels[sourceIndex];
            }
        }

        readableTexture.SetPixels32(pixelCache);
    }

    void DrawThresholdOverlay(Texture2D sourceTexture)
    {
        Color32[] pixels = sourceTexture.GetPixels32();

        for (int i = 0; i < pixels.Length; i++)
        {
            Color32 c = pixels[i];
            float gray = (c.r + c.g + c.b) * 0.00326f;
            overlayCache[i] = gray < blackThreshold ? new Color32(0, 0, 0, 255) : new Color32(255, 255, 255, 255);
        }

        DrawZoneOverlayOptimized(forwardZoneTransform, overlayCache, new Color32(255, 0, 0, 80));
        DrawZoneOverlayOptimized(backZoneTransform, overlayCache, new Color32(0, 255, 0, 80));
        DrawZoneOverlayOptimized(leftZoneTransform, overlayCache, new Color32(0, 0, 255, 80));
        DrawZoneOverlayOptimized(rightZoneTransform, overlayCache, new Color32(255, 255, 0, 80));

        DrawZoneBorder(forwardZoneTransform, overlayCache, new Color32(255, 0, 0, 255), 2);
        DrawZoneBorder(backZoneTransform, overlayCache, new Color32(0, 255, 0, 255), 2);
        DrawZoneBorder(leftZoneTransform, overlayCache, new Color32(0, 0, 255, 255), 2);
        DrawZoneBorder(rightZoneTransform, overlayCache, new Color32(255, 255, 0, 255), 2);

        overlayTexture.SetPixels32(overlayCache);
        overlayTexture.Apply();
        if (webcamQuadRenderer)
            webcamQuadRenderer.material.mainTexture = overlayTexture;
    }

    void DrawZoneBorder(Transform zoneTransform, Color32[] overlayPixels, Color32 color, int thickness)
    {
        if (zoneTransform == null) return;

        for (int x = 0; x < samplingResolution; x++)
        {
            float localX = x / (float)(samplingResolution - 1);

            Vector3 topWorld = zoneTransform.position + new Vector3(
                (localX - 0.5f) * zoneSize.x,
                0.5f * zoneSize.y,
                0
            );
            PlotPixel(topWorld, overlayPixels, color, thickness);

            Vector3 botWorld = zoneTransform.position + new Vector3(
                (localX - 0.5f) * zoneSize.x,
                -0.5f * zoneSize.y,
                0
            );
            PlotPixel(botWorld, overlayPixels, color, thickness);
        }

        for (int y = 0; y < samplingResolution; y++)
        {
            float localY = y / (float)(samplingResolution - 1);

            Vector3 leftWorld = zoneTransform.position + new Vector3(
                -0.5f * zoneSize.x,
                (localY - 0.5f) * zoneSize.y,
                0
            );
            PlotPixel(leftWorld, overlayPixels, color, thickness);

            Vector3 rightWorld = zoneTransform.position + new Vector3(
                0.5f * zoneSize.x,
                (localY - 0.5f) * zoneSize.y,
                0
            );
            PlotPixel(rightWorld, overlayPixels, color, thickness);
        }
    }

    void PlotPixel(Vector3 world, Color32[] overlayPixels, Color32 color, int thickness)
    {
        Vector3 vp = webcamCamera.WorldToViewportPoint(world);
        if (vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1 || vp.z < 0) return;

        int px = Mathf.Clamp(Mathf.RoundToInt(vp.x * (webcamWidth - 1)), 0, webcamWidth - 1);
        int py = Mathf.Clamp(Mathf.RoundToInt((1f - vp.y) * (webcamHeight - 1)), 0, webcamHeight - 1);

        for (int dx = -thickness; dx <= thickness; dx++)
        {
            for (int dy = -thickness; dy <= thickness; dy++)
            {
                int nx = px + dx;
                int ny = py + dy;
                if (nx >= 0 && nx < webcamWidth && ny >= 0 && ny < webcamHeight)
                {
                    int index = ny * webcamWidth + nx;
                    if (index >= 0 && index < overlayPixels.Length)
                    {
                        overlayPixels[index] = color;
                    }
                }
            }
        }
    }

    void DrawZoneOverlayOptimized(Transform zoneTransform, Color32[] overlayPixels, Color32 color)
    {
        if (zoneTransform == null) return;
        int resolution = samplingResolution;
        float colorAlphaFactor = color.a / 255f;

        for (int x = 0; x < resolution; x++)
        {
            for (int y = 0; y < resolution; y++)
            {
                float localX = x / (float)(resolution - 1);
                float localY = y / (float)(resolution - 1);

                Vector3 world = zoneTransform.position + new Vector3(
                    (localX - 0.5f) * zoneSize.x,
                    (localY - 0.5f) * zoneSize.y,
                    0
                );

                Vector3 vp = webcamCamera.WorldToViewportPoint(world);
                if (vp.x < 0 || vp.x > 1 || vp.y < 0 || vp.y > 1 || vp.z < 0) continue;

                int px = Mathf.Clamp(Mathf.RoundToInt(vp.x * (webcamWidth - 1)), 0, webcamWidth - 1);
                int py = Mathf.Clamp(Mathf.RoundToInt((1f - vp.y) * (webcamHeight - 1)), 0, webcamHeight - 1);
                int index = py * webcamWidth + px;

                if (index >= 0 && index < overlayPixels.Length)
                {
                    Color32 existing = overlayPixels[index];
                    overlayPixels[index] = Color32.Lerp(existing, color, colorAlphaFactor);
                }
            }
        }
    }

    void OnDrawGizmos()
    {
        // Gizmos disabled - using overlay visualization instead
    }
}