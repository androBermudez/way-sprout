using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using WaySprout.Application.Enums;
using WaySprout.Application.Ports;
using WaySprout.Application.Services;
using WaySprout.Application.UseCases.CreateJobApplication;
using WaySprout.Application.UseCases.GetJobApplicationById;
using WaySprout.Application.UseCases.GetJobApplications;
using WaySprout.Application.UseCases.UpdateJobApplication;
using WaySprout.Domain.Entities;
using WaySprout.Domain.Enums;
using WaySprout.Domain.Exceptions;
using WaySprout.Infrastructure.Persistence;
using WaySprout.Infrastructure.Repositories;




var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
  options.AddPolicy("Frontend", policy =>
      policy.WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod());
});

builder.Services.AddProblemDetails();

builder.Services.ConfigureHttpJsonOptions(options =>
  options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<DateRangePresetResolver>();
builder.Services.AddDbContext<WaySproutDbContext>(options =>
  options.UseSqlite(builder.Configuration.GetConnectionString("WaySprout")));
builder.Services.AddScoped<IJobApplicationRepository, SqliteJobApplicationRepository>();
builder.Services.AddScoped<GetJobApplicationsHandler>();
builder.Services.AddScoped<GetJobApplicationByIdHandler>();
builder.Services.AddScoped<CreateJobApplicationHandler>();
builder.Services.AddScoped<UpdateJobApplicationHandler>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
  var context = scope.ServiceProvider.GetRequiredService<WaySproutDbContext>();
  context.Database.Migrate();
  await SeedIfEmptyAsync(context);
}

app.UseCors("Frontend");

var apiGroup = app.MapGroup("/api/v1");

apiGroup.MapGet("/applications", async (
    string? q,
    string[]? status,
    [FromQuery(Name = "applied-range")] string? appliedRange,
    [FromQuery(Name = "sort-by")] string? sortBy,
    string? direction,
    GetJobApplicationsHandler handler) =>
{
  var statuses = new HashSet<ApplicationStatus>();

  if (status is not null)
  {
    foreach (var value in status)
    {
      if (!TryParseEnum<ApplicationStatus>(value, out var parsedStatus))
      {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
          ["status"] = [$"Invalid status value: '{value}'."],
        });
      }

      statuses.Add(parsedStatus!.Value);
    }
  }

  if (!TryParseEnum<DateRangePreset>(appliedRange, out var parsedAppliedRange))
  {
    return Results.ValidationProblem(new Dictionary<string, string[]>
    {
      ["applied-range"] = [$"Invalid applied-range value: '{appliedRange}'."],
    });
  }

  if (!TryParseEnum<JobApplicationSortCriteria>(sortBy, out var parsedSortBy))
  {
    return Results.ValidationProblem(new Dictionary<string, string[]>
    {
      ["sort-by"] = [$"Invalid sort-by value: '{sortBy}'."],
    });
  }

  if (!TryParseEnum<SortDirection>(direction, out var parsedDirection))
  {
    return Results.ValidationProblem(new Dictionary<string, string[]>
    {
      ["direction"] = [$"Invalid direction value: '{direction}'."],
    });
  }

  var query = new JobApplicationQuery(q, statuses, parsedAppliedRange, parsedSortBy, parsedDirection);
  var result = await handler.HandleAsync(query);
  return Results.Ok(result);
});

apiGroup.MapGet("/applications/{id:guid}", async (Guid id, GetJobApplicationByIdHandler handler) =>
{
  var result = await handler.HandleAsync(id);
  return result is not null ? Results.Ok(result) : Results.NotFound();
});

apiGroup.MapPost("/applications", async (
    CreateJobApplicationCommand command,
    CreateJobApplicationHandler handler) =>
{
  try
  {
    var id = await handler.HandleAsync(command);
    return Results.Created($"/api/v1/applications/{id}", new { id });
  }
  catch (DomainException ex)
  {
    return Results.ValidationProblem(new Dictionary<string, string[]>
    {
      ["general"] = [ex.Message],
    });
  }
});

apiGroup.MapPut("/applications/{id:guid}", async (
    Guid id,
    UpdateJobApplicationCommand command,
    UpdateJobApplicationHandler handler) =>
{
  try
  {
    var found = await handler.HandleAsync(command with { Id = id });
    return found ? Results.NoContent() : Results.NotFound();
  }
  catch (DomainException ex)
  {
    return Results.ValidationProblem(new Dictionary<string, string[]>
    {
      ["general"] = [ex.Message],
    });
  }
});

app.Run();

// Absent (null/empty) input parses to `null` successfully. An unrecognized value fails.
static bool TryParseEnum<TEnum>(string? value, out TEnum? result) where TEnum : struct, Enum
{
  if (string.IsNullOrEmpty(value))
  {
    result = null;
    return true;
  }

  if (Enum.TryParse<TEnum>(value, ignoreCase: true, out var parsed))
  {
    result = parsed;
    return true;
  }

  result = null;
  return false;
}

static async Task SeedIfEmptyAsync(WaySproutDbContext context)
{
  if (await context.JobApplications.AnyAsync())
  {
    return;
  }

  var seedUserId = Guid.Parse("11111111-1111-1111-1111-111111111111");

  context.JobApplications.AddRange(
    JobApplication.Create(
      Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"),
      seedUserId,
      "Nébula Soft",
      "Backend Engineer",
      """
      We're looking for someone to join the platform team, focused on designing
      internal APIs and evolving our billing core. You'll work with hexagonal
      architecture, message queues, and relational databases.
      """,
      new DateOnly(2026, 5, 12)),
    JobApplication.Create(
      Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002"),
      seedUserId,
      "Cronos Digital",
      "Frontend Engineer",
      """
      Product team looking to strengthen the frontend of our analytics suite.
      Main stack is React and TypeScript, with a focus on accessibility and
      reusable components.
      """,
      new DateOnly(2026, 6, 2)),
    JobApplication.Create(
      Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003"),
      seedUserId,
      "Vertice Labs",
      "Data Analyst",
      """
      Role focused on building dashboards and reporting models for the
      commercial team. Experience with advanced SQL and data visualization
      tools is valued.
      """,
      new DateOnly(2026, 6, 20)));

  await context.SaveChangesAsync();
}
