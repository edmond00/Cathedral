using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Cathedral.Game.Scene;

/// <summary>
/// JSON-serializable delta representing all state changes on scene elements
/// compared to their initial factory state.
/// Maps element UUID → list of enum value names (string-serialized).
/// </summary>
public class StateChangeSet
{
    /// <summary>Element UUID → list of active state enum value names.</summary>
    public Dictionary<Guid, List<string>> Changes { get; set; } = new();

    /// <summary>
    /// Records the current state properties of the given element as a delta.
    /// Overwrites any previous entry for this element.
    /// </summary>
    public void Capture(Element element)
    {
        if (element.StateProperties.Count == 0)
        {
            Changes.Remove(element.Id);
            return;
        }

        Changes[element.Id] = element.StateProperties
            .Select(e => $"{e.GetType().Name}.{e}")
            .ToList();
    }

    /// <summary>Returns true if there are no recorded changes.</summary>
    public bool IsEmpty => Changes.Count == 0;

}
