using Npgsql;
using VeterinaryClinic.Infrastructure.PostgreSQL;

namespace VeterinaryClinic.Api.Errors;

internal static class PostgreSqlErrors
{
    public static bool IsAppointmentSlotConflict(Exception error) =>
        error is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: ClinicDbContext.AppointmentSlotIndex
                or ClinicDbContext.AppointmentVeterinarianSlotIndex
                or ClinicDbContext.AppointmentPetSlotIndex
        };
}
