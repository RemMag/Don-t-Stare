using System;
using UnityEngine;

/// <summary>Footstep variations assigned to one kind of floor surface.</summary>
[Serializable]
public sealed class FootstepAudioSet
{
    public AudioManager.FootstepSurface surface;
    public AudioClip[] walkingClips;
    public AudioClip[] runningClips;
}
