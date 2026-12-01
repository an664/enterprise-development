namespace VeterinaryClinic.Domain.Exceptions;

/// <summary>
/// Кабинет, ветеринар или питомец занят другим приёмом в указанное время.
/// </summary>
public class AppointmentConflictException()
    : Exception("Кабинет, ветеринар или питомец уже занят на это время.");
