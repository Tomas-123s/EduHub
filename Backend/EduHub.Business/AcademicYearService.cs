using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Validates and manages Egyptian academic years.
/// </summary>
public class AcademicYearService
{
    /// <summary>
    /// Returns all academic years ordered by AcademicYearId.
    /// </summary>
    public async Task<List<AcademicYear>> GetAllAsync(DatabaseConnectionFactory connectionFactory, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await AcademicYear.GetAllAsync(connectionFactory, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Returns one academic year by its identifier, or null when it does not exist.
    /// </summary>
    public async Task<AcademicYear?> GetByIdAsync(DatabaseConnectionFactory connectionFactory, long academicYearId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (academicYearId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(academicYearId), "AcademicYearId must be positive.");
        }

        return await AcademicYear.GetByIdAsync(connectionFactory, academicYearId, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Validates and creates an academic year, returning its generated AcademicYearId.
    /// </summary>
    public async Task<long> CreateAsync(
        DatabaseConnectionFactory connectionFactory,
        string name,
        DateTime startDate,
        DateTime endDate,
        short preservationGracePeriodDays,
        decimal? preservationPrice,
        bool isPreservationActive,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AcademicYear academicYear = new AcademicYear
        {
            Name = InputValidator.RequireText(name, nameof(name), 50),
            StartDate = startDate.Date,
            EndDate = endDate.Date,
            PreservationGracePeriodDays = preservationGracePeriodDays,
            PreservationPrice = preservationPrice,
            IsPreservationActive = isPreservationActive,
            IsActive = isActive
        };

        Validate(academicYear);
        return await AcademicYear.InsertAsync(connectionFactory, academicYear, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Validates and updates an existing academic year using explicit editable fields.
    /// Returns true when a row was updated, or false when the AcademicYearId was not found.
    /// </summary>
    public async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        long academicYearId,
        string name,
        DateTime startDate,
        DateTime endDate,
        short preservationGracePeriodDays,
        decimal? preservationPrice,
        bool isPreservationActive,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (academicYearId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(academicYearId), "AcademicYearId must be positive.");
        }

        AcademicYear normalized = new AcademicYear
        {
            AcademicYearId = academicYearId,
            Name = InputValidator.RequireText(name, nameof(name), 50),
            StartDate = startDate.Date,
            EndDate = endDate.Date,
            PreservationGracePeriodDays = preservationGracePeriodDays,
            PreservationPrice = preservationPrice,
            IsPreservationActive = isPreservationActive,
            IsActive = isActive
        };

        Validate(normalized);
        return await AcademicYear.UpdateAsync(connectionFactory, normalized, cancellationToken: cancellationToken);
    }

    private static void Validate(AcademicYear academicYear)
    {
        if (academicYear.StartDate >= academicYear.EndDate)
        {
            throw new ArgumentException("Academic year start date must be before its end date.", nameof(academicYear));
        }

        if (academicYear.PreservationGracePeriodDays < 0)
        {
            throw new ArgumentException("Preservation grace period cannot be negative.", nameof(academicYear));
        }

        if (academicYear.PreservationPrice is < 0)
        {
            throw new ArgumentException("Preservation price cannot be negative.", nameof(academicYear));
        }

        if (academicYear.IsPreservationActive && academicYear.PreservationPrice is null)
        {
            throw new ArgumentException(
                "Preservation price is required when preservation is active.",
                nameof(academicYear));
        }
    }
}
