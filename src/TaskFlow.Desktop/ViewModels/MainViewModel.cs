using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TaskFlow.Desktop.ViewModels;

public sealed class CardItem(string title, DateTimeOffset? dueAtUtc = null)
    : ObservableObject
{
    private bool _isOverdue;

    public string Title { get; } = title;
    public DateTimeOffset? DueAtUtc { get; } = dueAtUtc;
    public bool HasDueDate => DueAtUtc.HasValue;

    public string DueDateLabel => DueAtUtc is { } dueAt
        ? $"До {dueAt.ToLocalTime():dd.MM.yyyy HH:mm}"
        : "";

    public bool IsOverdue
    {
        get => _isOverdue;
        private set => SetProperty(ref _isOverdue, value);
    }

    internal void UpdateOverdueStatus(DateTimeOffset now, bool isCompleted = false)
    {
        IsOverdue = !isCompleted && DueAtUtc is { } dueAt && dueAt < now;
    }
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

    internal void RefreshOverdueStatuses()
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var card in Cards)
        {
            card.UpdateOverdueStatus(now);
        }

        foreach (var card in InProgressCards)
        {
            card.UpdateOverdueStatus(now);
        }
    }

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

        var card = new CardItem(title, dueAtUtc);
        card.UpdateOverdueStatus(DateTimeOffset.UtcNow);
        Cards.Add(card);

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
            card.UpdateOverdueStatus(DateTimeOffset.UtcNow, isCompleted: true);
            DoneCards.Add(card);
        }
    }
}