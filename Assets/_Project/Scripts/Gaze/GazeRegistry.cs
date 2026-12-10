using System.Collections.Generic;
using UnityEngine;

/// <summary>Central list of active objects that can react to player gaze.</summary>
public static class GazeRegistry
{
    private static readonly List<IGazeReactive> RegisteredTargets = new List<IGazeReactive>();
    private static readonly List<Monster> RegisteredMonsters = new List<Monster>();

    public static int Count => RegisteredTargets.Count;
    public static int MonsterCount => RegisteredMonsters.Count;

    public static IGazeReactive GetAt(int index)
    {
        return RegisteredTargets[index];
    }

    public static Monster GetMonsterAt(int index)
    {
        return RegisteredMonsters[index];
    }

    public static void Register(IGazeReactive target)
    {
        if (target != null && !RegisteredTargets.Contains(target))
        {
            RegisteredTargets.Add(target);
        }

        if (target is Monster monster && monster != null && !RegisteredMonsters.Contains(monster))
        {
            RegisteredMonsters.Add(monster);
        }
    }

    public static void Unregister(IGazeReactive target)
    {
        if (target != null)
        {
            RegisteredTargets.Remove(target);
        }

        if (target is Monster monster)
        {
            RegisteredMonsters.Remove(monster);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ClearForNewPlaySession()
    {
        RegisteredTargets.Clear();
        RegisteredMonsters.Clear();
    }
}
