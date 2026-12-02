using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TaskFlow.Desktop.ViewModels;

public record CardItem(string Title);

public partial class MainViewModel : ViewModelBase
{
    public ObservableCollection<CardItem> Cards { get; } = new()
    {
        new("Підготувати макет"),
        new("Описати вимоги"),
        new("Перевірити збірку")
    };

    [ObservableProperty]
    public partial string? NewCardTitle { get; set; } = "";

    [RelayCommand]
    private void AddCard()
    {
        var title = NewCardTitle?.Trim();

        if (string.IsNullOrEmpty(title))
        {
            return;
        }

        Cards.Add(new CardItem(title));
        NewCardTitle = "";
    }
}