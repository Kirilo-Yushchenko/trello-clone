var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    var cardsLock = new object();
    var demoCards = new List<DemoCard>
    {
        new("demo-card-1", "todo", "Підготувати макет", null, 0, 1)
    };

    app.MapGet("/api/dev/boards/demo", () =>
    {
        DemoCard[] cards;

        lock (cardsLock)
        {
            cards = demoCards.ToArray();
        }

        return new
        {
            id = "demo",
            title = "Курсова робота",
            columns = new[]
            {
                new { id = "todo", title = "До виконання" },
                new { id = "in-progress", title = "У роботі" },
                new { id = "done", title = "Готово" }
            },
            cards
        };
    });

    app.MapPost("/api/dev/boards/demo/cards", IResult (CreateDemoCardRequest request) =>
    {
        var title = request.Title?.Trim();

        if (string.IsNullOrEmpty(title))
        {
            return Results.BadRequest(new { message = "Введіть назву картки." });
        }

        if (request.ColumnId != "todo")
        {
            return Results.BadRequest(new { message = "Виберіть колонку «До виконання»." });
        }

        DemoCard card;

        lock (cardsLock)
        {
            card = new DemoCard(
                Guid.NewGuid().ToString(),
                "todo",
                title,
                request.DueAtUtc?.ToUniversalTime(),
                demoCards.Count,
                1);

            demoCards.Add(card);
        }

        return Results.Json(card, statusCode: StatusCodes.Status201Created);
    });
}

app.UseHttpsRedirection();

var summaries = new[]
{
    "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy",
    "Hot", "Sweltering", "Scorching"
};

app.MapGet("/weatherforecast", () =>
    Enumerable.Range(1, 5)
        .Select(index => new WeatherForecast(
            DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
            Random.Shared.Next(-20, 55),
            summaries[Random.Shared.Next(summaries.Length)]))
        .ToArray())
    .WithName("GetWeatherForecast");

app.Run();

record CreateDemoCardRequest(string? Title, string? ColumnId, DateTimeOffset? DueAtUtc);

record DemoCard(
    string Id,
    string ColumnId,
    string Title,
    DateTimeOffset? DueAtUtc,
    int Position,
    int Version);

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}