using System.Text.Json;
using Npgsql;
using RabbitMQ.Client;
using RabbitMQ.Client.Exceptions;
using VeterinaryClinic.Contracts.Appointments;

namespace VeterinaryClinic.IntegrationTests;

public partial class PostgresApiTests
{
    /// <summary>
    /// Проверяет, что ошибочное сообщение не мешает сохранять следующие,
    /// а повторная доставка не создаёт второй приём.
    /// </summary>
    [Fact]
    public async Task AppointmentQueue_SavesValidMessagesWithoutDuplicates()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        var token = timeout.Token;
        var startsAt = new DateTime(2028, 4, 15, 10, 0, 0);
        var firstAppointment = new AppointmentRequest
        {
            PetId = 4,
            VeterinarianId = 3,
            RoomNumber = "401",
            StartsAt = startsAt,
            IsFollowUp = true
        };
        var nextAppointment = new AppointmentRequest
        {
            PetId = 6,
            VeterinarianId = 5,
            RoomNumber = "402",
            StartsAt = startsAt
        };

        (string RoomNumber, int PetId, int VeterinarianId, bool IsFollowUp)[] expectedRows =
        [
            (firstAppointment.RoomNumber, firstAppointment.PetId, firstAppointment.VeterinarianId, true),
            (nextAppointment.RoomNumber, nextAppointment.PetId, nextAppointment.VeterinarianId, false)
        ];

        var factory = new ConnectionFactory { Uri = new Uri(clinic.BrokerConnectionString) };
        await using var connection = await factory.CreateConnectionAsync(token);
        await using var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            token);
        await channel.QueueDeclareAsync(AppointmentQueue.Name, durable: true, exclusive: false, autoDelete: false,
            cancellationToken: token);

        await PublishAsync(channel, "{"u8.ToArray(), token);
        var invalidRoom = new
        {
            firstAppointment.PetId,
            firstAppointment.VeterinarianId,
            firstAppointment.StartsAt,
            RoomNumber = 401
        };
        await PublishAsync(channel, JsonSerializer.SerializeToUtf8Bytes(invalidRoom, JsonSerializerOptions.Web), token);
        var quotedPetId = new
        {
            PetId = firstAppointment.PetId.ToString(),
            firstAppointment.VeterinarianId,
            firstAppointment.RoomNumber,
            firstAppointment.StartsAt
        };
        await PublishAsync(channel, JsonSerializer.SerializeToUtf8Bytes(quotedPetId, JsonSerializerOptions.Web), token);

        var firstBody = JsonSerializer.SerializeToUtf8Bytes(firstAppointment, JsonSerializerOptions.Web);
        await PublishAsync(channel, firstBody, token);
        await PublishAsync(channel, firstBody, token);
        await PublishAsync(channel, JsonSerializer.SerializeToUtf8Bytes(nextAppointment, JsonSerializerOptions.Web), token);

        await using var database = new NpgsqlConnection(clinic.ConnectionString);
        await database.OpenAsync(token);

        var rows = await ReadAppointmentsAsync(database, startsAt, token);
        while (!rows.Any(row => row.RoomNumber == nextAppointment.RoomNumber))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(200), token);
            rows = await ReadAppointmentsAsync(database, startsAt, token);
        }

        await using var cleanup = new NpgsqlCommand("""
            DELETE FROM appointments
            WHERE starts_at = @startsAt AND room_number IN ('401', '402')
            """, database);
        cleanup.Parameters.AddWithValue("startsAt", startsAt);
        await cleanup.ExecuteNonQueryAsync(token);

        Assert.Equal(expectedRows, rows);
    }

    /// <summary>
    /// Проверяет, что после удаления очереди сервер создаёт её и подписывается заново.
    /// </summary>
    [Fact]
    public async Task AppointmentQueue_ResubscribesAfterQueueDeletion()
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        var token = timeout.Token;
        var factory = new ConnectionFactory { Uri = new Uri(clinic.BrokerConnectionString) };
        await using var connection = await factory.CreateConnectionAsync(token);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: token);

        await WaitForAppointmentConsumerAsync(connection, token);
        await channel.QueueDeleteAsync(AppointmentQueue.Name, ifUnused: false, ifEmpty: false, cancellationToken: token);
        await WaitForAppointmentConsumerAsync(connection, token);
    }

    private static async Task WaitForAppointmentConsumerAsync(IConnection connection, CancellationToken token)
    {
        while (true)
        {
            try
            {
                await using var channel = await connection.CreateChannelAsync(cancellationToken: token);
                var queue = await channel.QueueDeclarePassiveAsync(AppointmentQueue.Name, token);
                if (queue.ConsumerCount > 0)
                {
                    return;
                }
            }
            catch (OperationInterruptedException error) when (error.ShutdownReason?.ReplyCode == Constants.NotFound)
            {
            }

            await Task.Delay(TimeSpan.FromMilliseconds(200), token);
        }
    }

    private static ValueTask PublishAsync(IChannel channel, ReadOnlyMemory<byte> body, CancellationToken token) =>
        channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: AppointmentQueue.Name,
            mandatory: true,
            basicProperties: new BasicProperties { DeliveryMode = DeliveryModes.Persistent },
            body: body,
            cancellationToken: token);

    private static async Task<List<(string RoomNumber, int PetId, int VeterinarianId, bool IsFollowUp)>>
        ReadAppointmentsAsync(NpgsqlConnection database, DateTime startsAt, CancellationToken token)
    {
        await using var query = new NpgsqlCommand("""
            SELECT room_number, pet_id, veterinarian_id, is_follow_up
            FROM appointments
            WHERE starts_at = @startsAt AND room_number IN ('401', '402')
            ORDER BY room_number
            """, database);
        query.Parameters.AddWithValue("startsAt", startsAt);

        await using var result = await query.ExecuteReaderAsync(token);
        List<(string, int, int, bool)> rows = [];
        while (await result.ReadAsync(token))
        {
            rows.Add((result.GetString(0), result.GetInt32(1), result.GetInt32(2), result.GetBoolean(3)));
        }

        return rows;
    }
}
