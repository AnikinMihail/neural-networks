using System;
using UnityEngine;

/// <summary>
/// Counts checkpoints and laps for the car it is attached to. Checkpoints only count in order,
/// and the finish line only counts once every checkpoint has been passed.
/// </summary>
public class LapTracker : MonoBehaviour
{
    public Collider2D[] checkpoints; // in driving order
    public Collider2D finish;

    // Visible in the Inspector, so you can watch them in Play mode.
    [field: SerializeField] public int NextCheckpoint { get; private set; }
    [field: SerializeField] public int Laps { get; private set; }

    // Give the agent its rewards from these.
    public event Action CheckpointPassed;
    public event Action LapCompleted;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (NextCheckpoint < checkpoints.Length)
        {
            if (other != checkpoints[NextCheckpoint])
                return;

            NextCheckpoint++;
            CheckpointPassed?.Invoke();
        }
        else if (other == finish)
        {
            NextCheckpoint = 0;
            Laps++;
            LapCompleted?.Invoke();
        }
    }
}
