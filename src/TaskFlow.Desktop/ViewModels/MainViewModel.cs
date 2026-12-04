using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TaskFlow.Desktop.ViewModels;

public sealed class CardItem(string title)
{
    public string Title { get; } = title;
}

public partial class MainViewModel : ViewModelBase
{
    public ObservableCollection<CardItem> Cards { get; } = new()
    {
        new("Підготувати макет"),
        new("Описати вимоги"),
        new("Перевірити збірку")
    };

    public ObservableCollection<CardItem> InProgressCards { get; } = new();
    public ObservableCollection<CardItem> DoneCards { get; } = new();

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

    [RelayCommand]
    private void MoveToInProgress(CardItem? card)
    {
        if (card is not null && Cards.Remove(card))
        {
            InProgressCards.Add(card);
        }
    }

    [RelayCommand]
    private void MoveToDone(CardItem? card)
    {
        if (card is not null && InProgressCards.Remove(card))
        {
            DoneCards.Add(card);
        }
    }
}