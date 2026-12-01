namespace VeterinaryClinic.Contracts.Appointments;

/// <summary>
/// Очередь для передачи сгенерированных приёмов на сервер.
/// </summary>
public static class AppointmentQueue
{
    /// <summary>
    /// Имя очереди RabbitMQ.
    /// </summary>
    public const string Name = "clinic.appointments";
}
