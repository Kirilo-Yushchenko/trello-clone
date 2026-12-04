using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TaskFlow.Desktop.ViewModels;

public sealed class CardItem(string title, DateTimeOffset? dueAtUtc = null)
{
    public string Title { get; } = title;
    public DateTimeOffset? DueAtUtc { get; } = dueAtUtc;
    public bool HasDueDate => DueAtUtc.HasValue;

    public string DueDateLabel => DueAtUtc is { } dueAt
        ? $"До {dueAt.ToLocalTime():dd.MM.yyyy HH:mm}"
        : "";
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

    [ObservableProperty]
    public partial bool SetDueDate { get; set; }

    [ObservableProperty]
    public partial DateTimeOffset? NewDueDate { get; set; }

    [ObservableProperty]
    public partial TimeSpan? NewDueTime { get; set; }

    [ObservableProperty]
    public partial string FormError { get; set; } = "";

    [RelayCommand]
    private void AddCard()
    {
        FormError = "";
        var title = NewCardTitle?.Trim();

        if (string.IsNullOrEmpty(title))
        {
            FormError = "Введіть назву картки.";
            return;
        }

        DateTimeOffset? dueAtUtc = null;

        if (SetDueDate)
        {
            if (NewDueDate is not { } date || NewDueTime is not { } time)
            {
                FormError = "Виберіть дату й час виконання.";
                return;
            }

            var localDeadline = date.Date.Add(time);
            var localZone = TimeZoneInfo.Local;

            if (localZone.IsInvalidTime(localDeadline) ||
                localZone.IsAmbiguousTime(localDeadline))
            {
                FormError = "Цей час припадає на переведення годинника. Виберіть інший.";
                return;
            }

            dueAtUtc = new DateTimeOffset(
                TimeZoneInfo.ConvertTimeToUtc(localDeadline, localZone));
        }

        Cards.Add(new CardItem(title, dueAtUtc));

        NewCardTitle = "";
        SetDueDate = false;
        NewDueDate = null;
        NewDueTime = null;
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