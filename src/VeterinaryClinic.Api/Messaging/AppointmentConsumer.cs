using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using RabbitMQ.Client.Exceptions;
using VeterinaryClinic.Api.Errors;
using VeterinaryClinic.Application.Services;
using VeterinaryClinic.Contracts.Appointments;
using VeterinaryClinic.Domain.Exceptions;
using VeterinaryClinic.Infrastructure.PostgreSQL;

namespace VeterinaryClinic.Api.Messaging;

internal class AppointmentConsumer(
    IConnectionFactory broker,
    IServiceScopeFactory scopes,
    ILogger<AppointmentConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception error) when (error is BrokerUnreachableException or OperationInterruptedException
                or IOException or TimeoutException)
            {
                logger.LogWarning(error, "Не удалось подключиться к RabbitMQ, повторим через 5 секунд");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }

    private async Task ConsumeAsync(CancellationToken cancellationToken)
    {
        await using var connection = await broker.CreateConnectionAsync(cancellationToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(AppointmentQueue.Name, durable: true, exclusive: false,
            autoDelete: false, arguments: null, cancellationToken: cancellationToken);
        await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: 1, global: false, cancellationToken);
        var consumer = new AsyncEventingBasicConsumer(channel);
        var subscriptionEnded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        consumer.UnregisteredAsync += (_, _) =>
        {
            subscriptionEnded.TrySetResult();
            return Task.CompletedTask;
        };
        consumer.ReceivedAsync += (_, message) =>
            HandleDeliveryAsync(channel, message, subscriptionEnded, cancellationToken);
        await channel.BasicConsumeAsync(AppointmentQueue.Name, autoAck: false, consumer, cancellationToken);
        await subscriptionEnded.Task.WaitAsync(cancellationToken);
    }

    private async Task HandleDeliveryAsync(
        IChannel channel,
        BasicDeliverEventArgs message,
        TaskCompletionSource subscriptionEnded,
        CancellationToken cancellationToken)
    {
        try
        {
            if (await TrySaveAppointmentAsync(message.Body, cancellationToken))
            {
                await channel.BasicAckAsync(message.DeliveryTag, multiple: false, cancellationToken);
            }
            else
            {
                await channel.BasicRejectAsync(message.DeliveryTag, requeue: false, cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return;
        }
        catch (Exception error)
        {
            logger.LogWarning(error, "Обработка приёма прервана. Повторим доставку после переподключения");
            subscriptionEnded.TrySetResult();
        }
    }

    private async Task<bool> TrySaveAppointmentAsync(ReadOnlyMemory<byte> body, CancellationToken cancellationToken)
    {
        try
        {
            var request = JsonSerializer.Deserialize<AppointmentRequest>(body.Span, JsonSerializerOptions.Web)
                ?? throw new ValidationException("Пустой запрос на запись приёма.");
            Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

            await using var scope = scopes.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
            await using var transaction = await database.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, cancellationToken);
            var service = scope.ServiceProvider.GetRequiredService<IAppointmentService>();
            var appointment = await service.CreateAsync(request, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            logger.LogInformation("Сохранён сгенерированный приём {Id}", appointment.Id);
            return true;
        }
        catch (Exception error) when (error is JsonException || IsInvalidAppointment(error.GetBaseException()))
        {
            logger.LogWarning("Приём из очереди отклонён: {Reason}", error.Message);
            return false;
        }
    }

    private static bool IsInvalidAppointment(Exception error) =>
        error is ValidationException or EntityNotFoundException or AppointmentConflictException
            or PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation }
        || PostgreSqlErrors.IsAppointmentSlotConflict(error);
}
