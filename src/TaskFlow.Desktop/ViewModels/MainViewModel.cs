using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TaskFlow.Desktop.ViewModels;

public sealed record DemoBoardResponse(string Title, DemoCardResponse[] Cards);

public sealed record DemoCardResponse(
    string Title,
    string ColumnId,
    DateTimeOffset? DueAtUtc,
    int Position);

public sealed record CreateDemoCardRequest(
    string Title,
    string ColumnId,
    DateTimeOffset? DueAtUtc);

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
    private const string DemoBoardUrl = "http://localhost:5239/api/dev/boards/demo";

    private static readonly HttpClient ApiClient = new()
    {
        Timeout = TimeSpan.FromSeconds(5)
    };

    private bool _demoBoardLoaded;

    public ObservableCollection<CardItem> Cards { get; } = new()
    {
        new("Підготувати макет"),
        new("Описати вимоги"),
        new("Перевірити збірку")
    };

    public ObservableCollection<CardItem> InProgressCards { get; } = new();
    public ObservableCollection<CardItem> DoneCards { get; } = new();

    [ObservableProperty]
    public partial string BoardTitle { get; set; } = "Дошка завдань";

    [ObservableProperty]
    public partial string BoardStatus { get; set; } = "";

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
    private async Task LoadDemoBoardAsync()
    {
        if (AddCardCommand.IsRunning)
        {
            BoardStatus = "Зачекайте, поки картку буде збережено.";
            return;
        }

        BoardStatus = "Завантаження…";

        try
        {
            var board = await ApiClient.GetFromJsonAsync<DemoBoardResponse>(DemoBoardUrl);

            if (board is null || string.IsNullOrWhiteSpace(board.Title) || board.Cards is null ||
                board.Cards.Any(card => card is null ||
                    string.IsNullOrWhiteSpace(card.Title) ||
                    card.ColumnId is not ("todo" or "in-progress" or "done")))
            {
                BoardStatus = "Сервер повернув некоректні дані дошки.";
                return;
            }

            Cards.Clear();
            InProgressCards.Clear();
            DoneCards.Clear();

            foreach (var card in board.Cards.OrderBy(card => card.Position))
            {
                var column = card.ColumnId switch
                {
                    "in-progress" => InProgressCards,
                    "done" => DoneCards,
                    _ => Cards
                };

                column.Add(new CardItem(card.Title, card.DueAtUtc));
            }

            _demoBoardLoaded = true;
            BoardTitle = board.Title;
            RefreshOverdueStatuses();
            BoardStatus = "Демодошку завантажено.";
        }
        catch (HttpRequestException)
        {
            BoardStatus = "Не вдалося завантажити дошку. Перевірте, чи запущено API.";
        }
        catch (TaskCanceledException)
        {
            BoardStatus = "Сервер не відповів вчасно. Спробуйте ще раз.";
        }
        catch (JsonException)
        {
            BoardStatus = "Не вдалося прочитати відповідь сервера.";
        }
    }

    [RelayCommand]
    private async Task AddCardAsync()
    {
        FormError = "";

        var enteredTitle = NewCardTitle;
        var setDueDate = SetDueDate;
        var selectedDate = NewDueDate;
        var selectedTime = NewDueTime;
        var title = enteredTitle?.Trim();

        if (string.IsNullOrEmpty(title))
        {
            FormError = "Введіть назву картки.";
            return;
        }

        DateTimeOffset? dueAtUtc = null;

        if (setDueDate)
        {
            if (selectedDate is not { } date || selectedTime is not { } time)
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

        var card = _demoBoardLoaded
            ? await CreateServerCardAsync(title, dueAtUtc)
            : new CardItem(title, dueAtUtc);

        if (card is null)
        {
            return;
        }

        card.UpdateOverdueStatus(DateTimeOffset.UtcNow);
        Cards.Add(card);

        if (NewCardTitle == enteredTitle && SetDueDate == setDueDate &&
            NewDueDate == selectedDate && NewDueTime == selectedTime)
        {
            NewCardTitle = "";
            SetDueDate = false;
            NewDueDate = null;
            NewDueTime = null;
        }
    }

    private async Task<CardItem?> CreateServerCardAsync(string title, DateTimeOffset? dueAtUtc)
    {
        try
        {
            var request = new CreateDemoCardRequest(title, "todo", dueAtUtc);
            using var response = await ApiClient.PostAsJsonAsync($"{DemoBoardUrl}/cards", request);

            if (!response.IsSuccessStatusCode)
            {
                FormError = $"Сервер повернув помилку {(int)response.StatusCode}.";
                return null;
            }

            var savedCard = await response.Content.ReadFromJsonAsync<DemoCardResponse>();

            if (savedCard is null || string.IsNullOrWhiteSpace(savedCard.Title) ||
                savedCard.ColumnId != "todo")
            {
                FormError = "Не вдалося підтвердити створення картки. Оновіть дошку перед повтором.";
                return null;
            }

            return new CardItem(savedCard.Title, savedCard.DueAtUtc);
        }
        catch (HttpRequestException)
        {
            FormError = "Перевірте, чи запущено API, й оновіть дошку перед повтором.";
        }
        catch (TaskCanceledException)
        {
            FormError = "Сервер не відповів вчасно. Оновіть дошку перед повтором.";
        }
        catch (JsonException)
        {
            FormError = "Не вдалося прочитати відповідь сервера. Оновіть дошку перед повтором.";
        }

        return null;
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