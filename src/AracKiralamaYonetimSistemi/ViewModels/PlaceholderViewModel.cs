namespace AracKiralamaYonetimSistemi.ViewModels;

/// <summary>
/// Faz 1 ve Faz 2 ekranları bağlanana kadar menü geçişlerinde gösterilen geçici yer tutucu ViewModel.
/// </summary>
public partial class PlaceholderViewModel : ViewModelBase
{
    public string Title { get; }
    public string Description { get; }
    public string BadgeText { get; }

    public PlaceholderViewModel(string title, string description, string badgeText)
    {
        Title = title;
        Description = description;
        BadgeText = badgeText;
    }
}