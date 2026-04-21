using GroceryReorderAssistant.Application;
using GroceryReorderAssistant.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("ReorderDb") ?? "Data Source=reorder.db";
builder.Services.AddReorderInfrastructure(connectionString);
builder.Services.AddScoped<IReorderService, ReorderService>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ReorderDbContext>();
    await db.Database.MigrateAsync();
}

app.MapPost("/api/reorders/draft", async (BuildDraftCartApiRequest request, IReorderService reorderService, CancellationToken cancellationToken) =>
{
    var draft = await reorderService.BuildDraftCartAsync(new ReorderRequest(request.UserId, request.AiJsonRequest), cancellationToken);

    return Results.Ok(new
    {
        draft.Id,
        draft.UserId,
        draft.SourceRequest,
        Items = draft.Items.Select(i => new { i.ProductId, i.Quantity, i.MatchType })
    });
});

app.MapGet("/health", () => Results.Ok(new { Status = "ok" }));

app.Run();

public sealed record BuildDraftCartApiRequest(Guid UserId, string AiJsonRequest);
