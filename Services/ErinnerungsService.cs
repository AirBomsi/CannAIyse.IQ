using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CannAIyse.IQ.Models;

namespace CannAIyse.IQ.Services;

/// <summary>
/// Service für Erinnerungen und Alarme.
/// </summary>
public class ErinnerungsService
{
    private readonly List<Erinnerung> _erinnerungen = new();

    public void AddErinnerung(Erinnerung erinnerung)
    {
        _erinnerungen.Add(erinnerung);
    }

    public async Task CheckAndTriggerAsync()
    {
        // Prüft fällige Erinnerungen
        await Task.CompletedTask;
    }
}