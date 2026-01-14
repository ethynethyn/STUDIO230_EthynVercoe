using UnityEngine;
using System.Collections;
using TMPro;

public class CameraGridMovement : MonoBehaviour
{
    public float gridSize = 1f;
    public float moveTime = 0.15f;
    public float turnTime = 0.1f;
    public LayerMask blockMask;

    [Header("Turn Behaviour")]
    public bool moveForwardAfterTurn = true;

    [Header("Queued Movement")]
    public bool useQueuedMovement = true;
    public float queueInterval = 3f;

    [Header("Forward Movement")]
    public int maxForwardSteps = 3;

    public TMP_Text countdownText;
    public TMP_Text queuedDirectionText;

    bool isMoving;
    float timer;

    enum QueuedAction
    {
        None,
        Forward,
        TurnLeft,
        TurnRight
    }

    QueuedAction queuedAction = QueuedAction.None;

    void Start()
    {
        SnapToGrid();
        timer = queueInterval;
        UpdateQueuedUI();
    }

    void Update()
    {
        HandleInput();

        if (!useQueuedMovement || isMoving)
            return;

        UpdateQueueTimer();
    }

    // ---------- INPUT ----------

    void HandleInput()
    {
        if (isMoving) return;

        if (Input.GetKeyDown(KeyCode.W))
            TryQueueAction(QueuedAction.Forward);

        if (Input.GetKeyDown(KeyCode.A))
            TryQueueAction(QueuedAction.TurnLeft);

        if (Input.GetKeyDown(KeyCode.D))
            TryQueueAction(QueuedAction.TurnRight);
    }

    void TryQueueAction(QueuedAction action)
    {
        if (!IsActionValid(action))
            return;

        if (useQueuedMovement)
        {
            queuedAction = action;
            UpdateQueuedUI();
        }
        else
        {
            ExecuteAction(action);
        }
    }

    // ---------- QUEUE TIMER ----------

    void UpdateQueueTimer()
    {
        timer -= Time.deltaTime;

        if (countdownText != null)
            countdownText.text = $"Moving in {Mathf.CeilToInt(timer)}";

        if (timer <= 0f)
        {
            timer = queueInterval;
            ExecuteQueuedAction();
        }
    }

    void ExecuteQueuedAction()
    {
        if (queuedAction == QueuedAction.None)
            return;

        ExecuteAction(queuedAction);
        queuedAction = QueuedAction.None;
        UpdateQueuedUI();
    }

    // ---------- VALIDATION ----------

    bool IsActionValid(QueuedAction action)
    {
        if (action == QueuedAction.Forward)
            return GetForwardSteps() > 0;

        if (action == QueuedAction.TurnLeft || action == QueuedAction.TurnRight)
        {
            if (!moveForwardAfterTurn)
                return true;

            Vector3 dir = GetTurnedDirection(action);
            return !IsBlocked(dir);
        }

        return false;
    }

    int GetForwardSteps()
    {
        int steps = 0;
        Vector3 dir = transform.forward;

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
        return Quaternion.Euler(0, angle, 0) * transform.forward;
    }

    // ---------- EXECUTION ----------

    void ExecuteAction(QueuedAction action)
    {
        if (action == QueuedAction.Forward)
        {
            int steps = GetForwardSteps();
            if (steps > 0)
                StartCoroutine(MoveMultiple(transform.forward, steps));
        }

        if (action == QueuedAction.TurnLeft)
            StartCoroutine(Turn(-90));

        if (action == QueuedAction.TurnRight)
            StartCoroutine(Turn(90));
    }

    // ---------- MOVEMENT ----------

    bool IsBlocked(Vector3 dir)
    {
        Vector3 checkPos = transform.position + dir * gridSize;

        return Physics.CheckBox(
            checkPos,
            Vector3.one * 0.45f,
            Quaternion.identity,
            blockMask
        );
    }

    IEnumerator Turn(float angle)
    {
        isMoving = true;

        Quaternion startRot = transform.rotation;
        Quaternion endRot = startRot * Quaternion.Euler(0, angle, 0);

        float t = 0;
        while (t < 1)
        {
            t += Time.deltaTime / turnTime;
            transform.rotation = Quaternion.Slerp(startRot, endRot, t);
            yield return null;
        }

        transform.rotation = endRot;

        if (moveForwardAfterTurn)
        {
            Vector3 dir = transform.forward;
            if (!IsBlocked(dir))
                yield return Move(dir);
        }

        isMoving = false;
    }

    IEnumerator MoveMultiple(Vector3 dir, int steps)
    {
        isMoving = true;

        for (int i = 0; i < steps; i++)
        {
            Vector3 start = transform.position;
            Vector3 end = start + dir * gridSize;

            float t = 0;
            while (t < 1)
            {
                t += Time.deltaTime / moveTime;
                transform.position = Vector3.Lerp(start, end, t);
                yield return null;
            }

            transform.position = end;
            SnapToGrid();
        }

        isMoving = false;
    }

    IEnumerator Move(Vector3 dir)
    {
        yield return MoveMultiple(dir, 1);
    }

    // ---------- UTILS ----------

    void SnapToGrid()
    {
        Vector3 p = transform.position;
        transform.position = new Vector3(
            Mathf.Round(p.x / gridSize) * gridSize,
            p.y,
            Mathf.Round(p.z / gridSize) * gridSize
        );
    }

    void UpdateQueuedUI()
    {
        if (queuedDirectionText == null) return;

        queuedDirectionText.text =
            queuedAction == QueuedAction.None
            ? "Queued: None"
            : $"Queued: {queuedAction}";
    }
}
