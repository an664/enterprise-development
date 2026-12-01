using VeterinaryClinic.Domain.Models;

namespace VeterinaryClinic.Domain.Repositories;

/// <summary>
/// Репозиторий приёма.
/// </summary>
public interface IAppointmentRepository : IRepository<Appointment>
{
    /// <summary>
    /// Возвращает поля списка приёмов без загрузки связанных записей.
    /// </summary>
    /// <param name="cancellationToken">Сигнал отмены запроса.</param>
    /// <returns>Приёмы в порядке идентификаторов.</returns>
    public Task<IReadOnlyList<AppointmentListItem>> GetListAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Находит поля приёма без загрузки связанных записей.
    /// </summary>
    /// <param name="id">Идентификатор приёма.</param>
    /// <param name="cancellationToken">Сигнал отмены запроса.</param>
    /// <returns>Поля приёма или null.</returns>
    public Task<AppointmentListItem?> GetListItemAsync(int id, CancellationToken cancellationToken);

    /// <summary>
    /// Приёмы питомца.
    /// </summary>
    /// <param name="petId">Идентификатор питомца.</param>
    /// <param name="cancellationToken">Сигнал отмены запроса.</param>
    /// <returns>Результат выборки.</returns>
    public Task<IReadOnlyList<AppointmentListItem>> GetByPetAsync(int petId, CancellationToken cancellationToken);

    /// <summary>
    /// Проверяет, был ли у питомца приём раньше указанной даты.
    /// </summary>
    /// <param name="petId">Идентификатор питомца.</param>
    /// <param name="date">Дата, не входящая в проверяемый интервал.</param>
    /// <param name="cancellationToken">Сигнал отмены запроса.</param>
    /// <returns>Есть ли хотя бы один более ранний приём.</returns>
    public Task<bool> HasAppointmentBeforeAsync(int petId, DateOnly date, CancellationToken cancellationToken);

    /// <summary>
    /// Приёмы врача.
    /// </summary>
    /// <param name="veterinarianId">Идентификатор ветеринара.</param>
    /// <param name="cancellationToken">Сигнал отмены запроса.</param>
    /// <returns>Результат выборки.</returns>
    public Task<IReadOnlyList<AppointmentListItem>> GetByVeterinarianAsync(
        int veterinarianId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Приёмы кабинета в интервале [from, to), отсортированные по времени.
    /// </summary>
    /// <param name="from">Начало периода включительно.</param>
    /// <param name="to">Конец периода исключительно.</param>
    /// <param name="roomNumber">Номер кабинета.</param>
    /// <param name="cancellationToken">Сигнал отмены запроса.</param>
    /// <returns>Результат выборки.</returns>
    public Task<IReadOnlyList<AppointmentListItem>> GetForPeriodAsync(
        DateTime from,
        DateTime to,
        string roomNumber,
        CancellationToken cancellationToken);

    /// <summary>
    /// Число повторных приёмов выбранной породы.
    /// </summary>
    /// <param name="breedId">Идентификатор породы.</param>
    /// <param name="cancellationToken">Сигнал отмены запроса.</param>
    /// <returns>Количество повторных приёмов.</returns>
    public Task<int> CountFollowUpsByBreedAsync(int breedId, CancellationToken cancellationToken);
}
