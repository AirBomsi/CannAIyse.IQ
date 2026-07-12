using System.Collections.ObjectModel;
using Avalonia.Controls;
using CannAlyse.Client.Views;

namespace CannAlyse.Client.ViewModels;

/// <summary>
/// Haupt-ViewModel für Sidebar-Navigation.
/// Bereitet MVVM vor: Selected Navigation + Current Content + Global Search + Status.
/// Privacy-first, 100% lokal.
/// </summary>
public class MainViewModel : ViewModelBase
{
    public class NavItem
    {
        public string Icon { get; set; } = "";
        public string Label { get; set; } = "";
        public string FullLabel => $"{Icon} {Label}";
        public int Index { get; set; }
    }

    private int _selectedIndex = 0;
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            if (SetProperty(ref _selectedIndex, value))
            {
                OnPropertyChanged(nameof(CurrentPageTitle));
            }
        }
    }

    public string CurrentPageTitle => NavItems.Count > SelectedIndex && SelectedIndex >= 0 
        ? NavItems[SelectedIndex].Label 
        : "Dashboard";

    private string _searchText = "";
    public string SearchText
    {
        get => _searchText;
        set => SetProperty(ref _searchText, value);
    }

    private string _statusText = "Letzter Scan: – | 100% lokal | Privacy: Max";
    public string StatusText
    {
        get => _statusText;
        set => SetProperty(ref _statusText, value);
    }

    private string _privacyStatus = "🔒 100% lokal • Privatsphäre zuerst";
    public string PrivacyStatus
    {
        get => _privacyStatus;
        set => SetProperty(ref _privacyStatus, value);
    }

    public ObservableCollection<NavItem> NavItems { get; } = new()
    {
        new NavItem { Icon = "📊", Label = "Dashboard", Index = 0 },
        new NavItem { Icon = "🔬", Label = "Analyse & Scan", Index = 1 },
        new NavItem { Icon = "📅", Label = "Planung", Index = 2 },
        new NavItem { Icon = "📖", Label = "Wissen/CannaBible", Index = 3 },
        new NavItem { Icon = "📝", Label = "Berichte", Index = 4 },
        new NavItem { Icon = "⚙️", Label = "Einstellungen", Index = 5 }
    };

    // Factory für Views (einfach, cached möglich)
    public Control GetViewForIndex(int index)
    {
        return index switch
        {
            0 => new DashboardView(),
            1 => new AnalyseView(),
            2 => new PlanungView(),
            3 => new CannaBibleView(),
            4 => new BerichteView(),
            5 => new EinstellungenView(),
            _ => new DashboardView()
        };
    }

    public void UpdateStatus(string newStatus)
    {
        StatusText = newStatus;
    }

    public void UpdatePrivacy(string level)
    {
        PrivacyStatus = $"🔒 {level} • 100% lokal";
    }
}
