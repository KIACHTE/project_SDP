using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tracks which in-game UI windows are open (pause menu, AI panels, ...).
/// While any is open the detective's input is paused and the cursor is free.
/// Each window reports itself with <see cref="Set"/>; destroyed owners are ignored.
/// </summary>
public static class UiBlocker
{
    private static readonly HashSet<Object> open = new HashSet<Object>();

    public static void Set(Object owner, bool isOpen)
    {
        if (owner == null) return;
        if (isOpen) open.Add(owner);
        else open.Remove(owner);
    }

    public static bool IsOpen
    {
        get
        {
            open.RemoveWhere(o => o == null);
            return open.Count > 0;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => open.Clear();
}
