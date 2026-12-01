using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Domain.Models;
using VeterinaryClinic.Domain.Repositories;

namespace VeterinaryClinic.Infrastructure.PostgreSQL.Repositories;

/// <summary>
/// Репозиторий приёмов в PostgreSQL.
/// </summary>
/// <param name="db">Контекст текущего запроса.</param>
internal class AppointmentRepository(ClinicDbContext db)
    : PostgreSqlRepository<Appointment>(db, entity => entity.Id), IAppointmentRepository
{
    private const string PetId = "pet_id";
    private const string VeterinarianId = "veterinarian_id";

    /// <inheritdoc />
    public async Task<IReadOnlyList<AppointmentListItem>> GetListAsync(CancellationToken cancellationToken)
    {
        return await SelectFields(Entities.OrderBy(visit => visit.Id)).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<AppointmentListItem?> GetListItemAsync(int id, CancellationToken cancellationToken)
    {
        return SelectFields(Entities.Where(visit => visit.Id == id)).SingleOrDefaultAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AppointmentListItem>> GetByPetAsync(int petId, CancellationToken cancellationToken)
    {
        var visits = Entities.Where(visit => EF.Property<int>(visit, PetId) == petId).OrderBy(visit => visit.Id);
        return await SelectFields(visits).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<bool> HasAppointmentBeforeAsync(int petId, DateOnly date, CancellationToken cancellationToken)
    {
        var startOfDay = date.ToDateTime(TimeOnly.MinValue);
        return Entities.AnyAsync(visit => visit.Pet.Id == petId && visit.StartsAt < startOfDay, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AppointmentListItem>> GetByVeterinarianAsync(
        int veterinarianId,
        CancellationToken cancellationToken)
    {
        var visits = Entities.Where(visit => EF.Property<int>(visit, VeterinarianId) == veterinarianId)
            .OrderBy(visit => visit.Id);
        return await SelectFields(visits).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<AppointmentListItem>> GetForPeriodAsync(
        DateTime from,
        DateTime to,
        string roomNumber,
        CancellationToken cancellationToken)
    {
        var visits = Entities.Where(visit => visit.RoomNumber == roomNumber && visit.StartsAt >= from && visit.StartsAt < to)
            .OrderBy(visit => visit.StartsAt)
            .ThenBy(visit => visit.Id);
        return await SelectFields(visits).ToListAsync(cancellationToken);
    }

    /// <inheritdoc />
    public Task<int> CountFollowUpsByBreedAsync(int breedId, CancellationToken cancellationToken)
    {
        return Entities.CountAsync(visit => visit.IsFollowUp && visit.Pet.Breed.Id == breedId, cancellationToken);
    }

    /// <inheritdoc />
    protected override void ApplyChanges(Appointment current, Appointment updated)
    {
        current.Pet = updated.Pet;
        current.Veterinarian = updated.Veterinarian;
        current.StartsAt = updated.StartsAt;
        current.RoomNumber = updated.RoomNumber;
        current.IsFollowUp = updated.IsFollowUp;
    }

    private static IQueryable<AppointmentListItem> SelectFields(IQueryable<Appointment> visits)
    {
        return visits.Select(visit => new AppointmentListItem(
            visit.Id,
            EF.Property<int>(visit, PetId),
            EF.Property<int>(visit, VeterinarianId),
            visit.StartsAt,
            visit.RoomNumber,
            visit.IsFollowUp));
    }
}
