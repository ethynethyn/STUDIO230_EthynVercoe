using UnityEngine;
using UnityEngine.UI;

public class DirectionalUIController : MonoBehaviour
{
    [Header("Source")]
    public WebcamGridController grid;

    [Header("Directional UI")]
    public Image forwardUI;
    public Image backUI;
    public Image leftUI;
    public Image rightUI;

    float timer;
    Vector3 lastPlayerPos;
    Quaternion lastPlayerRot;

    void Start()
    {
        if (!grid || !grid.player) return;

        timer = grid.decisionInterval;
        lastPlayerPos = grid.player.position;
        lastPlayerRot = grid.player.rotation;

        UpdateUI();
    }

    void Update()
    {
        if (!grid || !grid.player) return;

        // Intervalbased refresh (matches voting rhythm)
        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            timer = grid.decisionInterval;
            UpdateUI();
        }

        // Movementbased refresh (covers turns & motion)
        if (grid.player.position != lastPlayerPos ||
            grid.player.rotation != lastPlayerRot)
        {
            lastPlayerPos = grid.player.position;
            lastPlayerRot = grid.player.rotation;
            UpdateUI();
        }
    }

    void UpdateUI()
    {
        if (forwardUI) forwardUI.enabled = CanMoveForward();
        if (backUI) backUI.enabled = CanMoveBack();
        if (leftUI) leftUI.enabled = CanTurnLeft();
        if (rightUI) rightUI.enabled = CanTurnRight();
    }

    bool CanMoveForward()
    {
        return GetForwardSteps(grid.player.forward) > 0;
    }

    bool CanMoveBack()
    {
        return GetForwardSteps(-grid.player.forward) > 0;
    }

    bool CanTurnLeft()
    {
        if (!grid.moveForwardAfterTurn) return true;
        Vector3 dir = Quaternion.Euler(0, -90, 0) * grid.player.forward;
        return !IsBlocked(dir);
    }

    bool CanTurnRight()
    {
        if (!grid.moveForwardAfterTurn) return true;
        Vector3 dir = Quaternion.Euler(0, 90, 0) * grid.player.forward;
        return !IsBlocked(dir);
    }

    int GetForwardSteps(Vector3 dir)
    {
        int steps = 0;
        for (int i = 1; i <= grid.maxForwardSteps; i++)
        {
            if (IsBlocked(dir * i))
                break;
            steps++;
        }
        return steps;
    }

    bool IsBlocked(Vector3 dir)
    {
        Vector3 checkPos = grid.player.position + dir * grid.gridSize;

        return Physics.CheckBox(
            checkPos,
            Vector3.one * 0.45f,
            Quaternion.identity,
            grid.blockLayer
        );
    }
}
