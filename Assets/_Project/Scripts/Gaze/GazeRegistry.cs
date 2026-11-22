using System.Collections.Generic;
using UnityEngine;

/// <summary>Central list of active objects that can react to player gaze.</summary>
public static class GazeRegistry
{
    private static readonly List<IGazeReactive> RegisteredTargets = new List<IGazeReactive>();

    public static int Count => RegisteredTargets.Count;

    public static IGazeReactive GetAt(int index)
    {
        return RegisteredTargets[index];
    }

    public static void Register(IGazeReactive target)
    {
        if (target != null && !RegisteredTargets.Contains(target))
        {
            RegisteredTargets.Add(target);
        }
    }

    public static void Unregister(IGazeReactive target)
    {
        if (target != null)
        {
            RegisteredTargets.Remove(target);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearForNewPlaySession()
    {
        RegisteredTargets.Clear();
    }
}
