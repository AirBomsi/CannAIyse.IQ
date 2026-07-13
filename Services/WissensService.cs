using System;
using System.Collections.Generic;
using CannAIyse.IQ.Models;

namespace CannAIyse.IQ.Services;

/// <summary>
/// Service für die CannaBible und das Wissensmanagement.
/// </summary>
public class WissensService
{
    public List<string> GetAllStrains() => new();
    public List<string> GetAllSymptoms() => new();
    public List<string> GetRandomSuggestions(int count = 5) => new();
    public List<string> LookupByName(string name) => new();
    public List<string> PerformMultiCriteriaMatch(string[] criteria) => new();
}