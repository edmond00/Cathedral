using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cathedral.LLM;

namespace Cathedral.Game.Narrative;

// PlaygroundMode is in Cathedral.Game — same assembly, no extra using needed.

/// <summary>
/// Centralized manager for modusMentis-to-slot mappings.
/// Ensures that each modusMentis reuses the same LLM slot regardless of which function (observation, thinking, action) is being used.
/// </summary>
public class ModusMentisSlotManager
{
    private readonly LlamaServerManager _llmManager;
    private readonly Dictionary<string, int> _modusMentisToSlot = new(); // modusMentis ID -> slot ID
    private readonly Dictionary<int, string> _personas = new(); // slot ID -> the persona it was made with
    
    public ModusMentisSlotManager(LlamaServerManager llmManager)
    {
        _llmManager = llmManager ?? throw new ArgumentNullException(nameof(llmManager));
    }
    
    /// <summary>
    /// Gets or creates a slot for the given modusMentis.
    /// If the modusMentis already has a slot assigned, returns that slot.
    /// Otherwise creates a new slot with the modusMentis's persona prompt.
    /// In playground mode, returns a fake slot ID without touching the LLM server.
    /// </summary>
    public async Task<int> GetOrCreateSlotForModusMentisAsync(ModusMentis modusMentis)
    {
        if (PlaygroundMode.IsActive)
            return PlaygroundMode.GetOrCreateFakeSlot(modusMentis.ModusMentisId, modusMentis.DisplayName);

        // A mind of history names its event: the model is given the stand-ins of its names.
        string persona = HistoricNameFaking.Fake(modusMentis.PersonaPrompt!);

        // The persona is asked as well as the id: a mind of history's id is its event's place in the world's
        // list, and the same place in the next run's world is another event.
        if (_modusMentisToSlot.TryGetValue(modusMentis.ModusMentisId, out int existingSlot)
            && _personas.TryGetValue(existingSlot, out var held) && held == persona)
        {
            Console.WriteLine($"ModusMentisSlotManager: Reusing slot {existingSlot} for {modusMentis.DisplayName}");
            return existingSlot;
        }
        
        // Create new slot with the modusMentis's persona prompt
        int slotId = await _llmManager.CreateInstanceAsync(persona);
        _personas[slotId] = persona;
        _modusMentisToSlot[modusMentis.ModusMentisId] = slotId;
        
        Console.WriteLine($"ModusMentisSlotManager: Created slot {slotId} for {modusMentis.DisplayName}");
        
        return slotId;
    }
    
    /// <summary>
    /// Checks if a modusMentis already has a slot assigned.
    /// </summary>
    public bool HasSlot(string modusMentisId)
    {
        return _modusMentisToSlot.ContainsKey(modusMentisId);
    }
    
    /// <summary>
    /// Gets the slot ID for a modusMentis, or null if no slot is assigned.
    /// </summary>
    public int? GetSlot(string modusMentisId)
    {
        return _modusMentisToSlot.TryGetValue(modusMentisId, out int slot) ? slot : null;
    }
}
