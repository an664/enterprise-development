namespace VeterinaryClinic.Domain.Models;

/// <summary>
/// Поля приёма для списка, включая идентификаторы связанных записей.
/// </summary>
/// <param name="Id">Идентификатор приёма.</param>
/// <param name="PetId">Идентификатор питомца.</param>
/// <param name="VeterinarianId">Идентификатор врача.</param>
/// <param name="StartsAt">Начало приёма.</param>
/// <param name="RoomNumber">Номер кабинета.</param>
/// <param name="IsFollowUp">Признак повторного приёма.</param>
public record AppointmentListItem(
    int Id,
    int PetId,
    int VeterinarianId,
    DateTime StartsAt,
    string RoomNumber,
    bool IsFollowUp);
