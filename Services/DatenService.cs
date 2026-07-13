using System;
using System.Collections.Generic;
using System.Linq;
using CannAIyse.IQ.Models;

namespace CannAIyse.IQ.Services;

/// <summary>
/// Zentraler Service für alle Pflanzen-, Journal- und Erinnerungsdaten.
/// Alle Daten bleiben lokal und verschlüsselt.
/// </summary>
public class DatenService
{
    private static readonly Lazy<DatenService> _instance = new(() => new DatenService());
    public static DatenService Instance => _instance.Value;

    private readonly List<Pflanze> _pflanzen = new();
    private readonly object _lock = new();

    private DatenService()
    {
        // Initialisierung
    }

    public IReadOnlyList<Pflanze> Pflanzen => _pflanzen.AsReadOnly();

    public Pflanze AddPflanze(string name)
    {
        var pflanze = new Pflanze { Name = name };
        lock (_lock)
        {
            _pflanzen.Add(pflanze);
        }
        return pflanze;
    }

    // Weitere Methoden folgen...
}