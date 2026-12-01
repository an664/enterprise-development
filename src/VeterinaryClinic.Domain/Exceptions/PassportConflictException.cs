namespace VeterinaryClinic.Domain.Exceptions;

/// <summary>
/// Паспорт уже указан у другого ветеринара.
/// </summary>
public class PassportConflictException()
    : Exception("Ветеринар с таким номером паспорта уже существует.");
