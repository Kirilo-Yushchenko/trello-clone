var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapGet("/api/dev/boards/demo", () => new
    {
        id = "demo",
        title = "Курсова робота",
        columns = new[]
        {
            new { id = "todo", title = "До виконання" },
            new { id = "in-progress", title = "У роботі" },
            new { id = "done", title = "Готово" }
        },
        cards = new[]
        {
            new
            {
                id = "demo-card-1",
                columnId = "todo",
                title = "Підготувати макет",
                dueAtUtc = (DateTimeOffset?)null,
                position = 0,
                version = 1
            }
        }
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

record WeatherForecast(DateOnly Date, int TemperatureC, string? Summary)
{
    public int TemperatureF => 32 + (int)(TemperatureC / 0.5556);
}
