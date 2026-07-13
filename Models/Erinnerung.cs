using System;

namespace CannAIyse.IQ.Models;

/// <summary>
/// Erinnerung / Alarm für eine Pflanze.
/// </summary>
public class Erinnerung
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? PflanzeId { get; set; }
    public string? PflanzenName { get; set; }
    public string Typ { get; set; } = string.Empty;
    public string Nachricht { get; set; } = string.Empty;
    public DateTime FaelligkeitsDatum { get; set; }
    public bool IstErledigt { get; set; }
}