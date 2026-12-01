using System.Reflection;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using RabbitMQ.Client;
using VeterinaryClinic.Api;
using VeterinaryClinic.Api.Errors;
using VeterinaryClinic.Api.Filters;
using VeterinaryClinic.Api.Messaging;
using VeterinaryClinic.Application;
using VeterinaryClinic.Contracts.Appointments;
using VeterinaryClinic.Infrastructure.InMemory;
using VeterinaryClinic.Infrastructure.PostgreSQL;
using VeterinaryClinic.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

var provider = builder.Configuration["Storage:Provider"] ?? "PostgreSQL";
switch (provider)
{
    case "InMemory":
        builder.Services.AddInMemoryRepositories();
        break;
    case "PostgreSQL":
        builder.AddPostgreSqlRepositories("clinic");
        builder.Services.AddScoped<WriteTransactionFilter>();
        if (builder.Configuration.GetConnectionString("rabbitmq") is { } brokerAddress)
        {
            builder.Services.AddSingleton<IConnectionFactory>(new ConnectionFactory
            {
                Uri = new Uri(brokerAddress),
                AutomaticRecoveryEnabled = false
            });
            builder.Services.AddHostedService<AppointmentConsumer>();
        }
        break;
    default:
        throw new InvalidOperationException($"Неизвестное хранилище: {provider}.");
}

builder.Services.AddClinicServices();
builder.Services.AddScoped<RequestLoggingFilter>();
builder.Services.AddControllers(options =>
    {
        options.OutputFormatters.RemoveType<StringOutputFormatter>();
        options.Filters.AddService<RequestLoggingFilter>(int.MinValue);
        if (provider == "PostgreSQL")
        {
            options.Filters.AddService<WriteTransactionFilter>();
        }
    })
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new AnimalSpeciesJsonConverter());
        options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    });
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options => options.AddSchemaTransformer((schema, context, _) =>
{
    if (context.JsonPropertyInfo?.AttributeProvider is PropertyInfo property
        && property.Name == nameof(AppointmentRequest.StartsAt)
        && (property.DeclaringType == typeof(AppointmentRequest) || property.DeclaringType == typeof(AppointmentDto)))
    {
        schema.Type = JsonSchemaType.String;
        schema.Format = null;
        schema.Examples = ["2027-04-18T10:00:00.123456"];
    }

    return Task.CompletedTask;
}));

var app = builder.Build();
if (provider == "PostgreSQL")
{
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
    await database.Database.MigrateAsync();
}

app.UseExceptionHandler();
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Veterinary Clinic API v1"));
}
app.MapControllers();
app.MapDefaultEndpoints();
app.Run();

/// <summary>
/// Точка входа API ветеринарной клиники.
/// </summary>
public partial class Program
{
}
