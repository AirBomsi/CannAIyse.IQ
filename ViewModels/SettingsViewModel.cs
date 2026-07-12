using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using CannAlyse.Client.Models;
using CannAlyse.Client.Services;

namespace CannAlyse.Client.ViewModels;

/// <summary>
/// ViewModel für die Einstellungen. Synchronisiert AppSettings mit dem DataService 
/// und benachrichtigt den LocalAiService über Modus-Wechsel.
/// </summary>
public class SettingsViewModel : ViewModelBase, INotifyPropertyChanged
{
    public SettingsViewModel()
    {
        _settings = DataService.Instance.Settings;
    }

    private AppSettings _settings;
    public AppSettings Settings
    {
        get => _settings;
        set => SetProperty(ref _settings, value);
    }

    public AiMode AiMode
    {
        get => Settings?.AiMode ?? AiMode.Auto;
        set
        {
            if (Settings == null) return;
            if (Settings.AiMode != value)
            {
                Settings.AiMode = value;
                DataService.Instance.UpdateSettings(Settings);
                // Sync with LocalAiService singleton to apply routing logic immediately
                // LocalAiService.Instance does not need restart as it reads Settings on each request.
                OnPropertyChanged(nameof(AiMode));
            }
        }
    }

    public string OllamaHost
    {
        get => Settings?.OllamaHost ?? "";
        set
        {
            if (Settings == null) return;
            Settings.OllamaHost = value;
            DataService.Instance.UpdateSettings(Settings);
            OnPropertyChanged(nameof(OllamaHost));
        }
    }

    public string PreferredVisionModel
    {
        get => Settings?.PreferredVisionModel ?? "";
        set
        {
            if (Settings == null) return;
            Settings.PreferredVisionModel = value;
            DataService.Instance.UpdateSettings(Settings);
            OnPropertyChanged(nameof(PreferredVisionModel));
        }
    }

    public int OllamaTimeoutSeconds
    {
        get => Settings?.OllamaTimeoutSeconds ?? 90;
        set
        {
            if (Settings == null) return;
            Settings.OllamaTimeoutSeconds = value;
            DataService.Instance.UpdateSettings(Settings);
            OnPropertyChanged(nameof(OllamaTimeoutSeconds));
        }
    }
}
