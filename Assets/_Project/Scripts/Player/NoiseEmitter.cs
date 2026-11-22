using System;
using UnityEngine;

/// <summary>Publishes player-generated noise for nearby listeners such as monster hearing sensors.</summary>
[DisallowMultipleComponent]
public sealed class NoiseEmitter : MonoBehaviour
{
    [Header("Footstep Noise")]
    [SerializeField, Range(0f, 1f)] private float walkingIntensity = 0.42f;
    [SerializeField, Range(0f, 1f)] private float runningIntensity = 1f;
    [SerializeField, Range(0f, 1f)] private float crouchingIntensity = 0.12f;
    [SerializeField, Min(0f)] private float minimumRepeatInterval = 0.08f;

    private float lastNoiseTime = float.NegativeInfinity;

    /// <summary>Raised with the world position and normalized intensity of a player noise.</summary>
    public event Action<Vector3, float> NoiseEmitted;

    /// <summary>Publishes the noise made by one player footstep.</summary>
    public void EmitFootstep(bool running, bool crouching)
    {
        float intensity = crouching ? crouchingIntensity : running ? runningIntensity : walkingIntensity;
        EmitNoise(intensity);
    }

    /// <summary>Publishes a configurable sound for future interactions such as heavy doors.</summary>
    public void EmitNoise(float intensity)
    {
        if (intensity <= 0f || Time.time - lastNoiseTime < minimumRepeatInterval) return;
        lastNoiseTime = Time.time;
        NoiseEmitted?.Invoke(transform.position, Mathf.Clamp01(intensity));
    }

    /// <summary>Publishes an important event sound from a supplied, possibly imprecise, world position.</summary>
    public void EmitNoiseAt(Vector3 sourcePosition, float intensity)
    {
        if (intensity <= 0f) return;
        lastNoiseTime = Time.time;
        NoiseEmitted?.Invoke(sourcePosition, Mathf.Clamp01(intensity));
    }
}
