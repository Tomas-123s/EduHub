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
    public List<AcademicYear> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return AcademicYear.GetAll(connectionFactory);
    }

    /// <summary>
    /// Returns one academic year by its identifier, or null when it does not exist.
    /// </summary>
    public AcademicYear? GetById(DatabaseConnectionFactory connectionFactory, long academicYearId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (academicYearId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(academicYearId), "AcademicYearId must be positive.");
        }

        return AcademicYear.GetById(connectionFactory, academicYearId);
    }

    /// <summary>
    /// Validates and creates an academic year, returning its generated AcademicYearId.
    /// </summary>
    public long Create(
        DatabaseConnectionFactory connectionFactory,
        string name,
        DateTime startDate,
        DateTime endDate,
        short preservationGracePeriodDays,
        decimal? preservationPrice,
        bool isPreservationActive,
        bool isActive)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AcademicYear academicYear = new AcademicYear
        {
            Name = name?.Trim() ?? string.Empty,
            StartDate = startDate.Date,
            EndDate = endDate.Date,
            PreservationGracePeriodDays = preservationGracePeriodDays,
            PreservationPrice = preservationPrice,
            IsPreservationActive = isPreservationActive,
            IsActive = isActive
        };

        Validate(academicYear);
        return AcademicYear.Insert(connectionFactory, academicYear);
    }

    /// <summary>
    /// Validates and updates an existing academic year.
    /// Returns true when a row was updated, or false when the AcademicYearId was not found.
    /// </summary>
    public bool Update(DatabaseConnectionFactory connectionFactory, AcademicYear academicYear)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(academicYear);

        if (academicYear.AcademicYearId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(academicYear), "AcademicYearId must be positive.");
        }

        AcademicYear normalized = new AcademicYear
        {
            AcademicYearId = academicYear.AcademicYearId,
            Name = academicYear.Name?.Trim() ?? string.Empty,
            StartDate = academicYear.StartDate.Date,
            EndDate = academicYear.EndDate.Date,
            PreservationGracePeriodDays = academicYear.PreservationGracePeriodDays,
            PreservationPrice = academicYear.PreservationPrice,
            IsPreservationActive = academicYear.IsPreservationActive,
            IsActive = academicYear.IsActive
        };

        Validate(normalized);
        return AcademicYear.Update(connectionFactory, normalized);
    }

    private static void Validate(AcademicYear academicYear)
    {
        if (string.IsNullOrWhiteSpace(academicYear.Name))
        {
            throw new ArgumentException("Academic year name is required.", nameof(academicYear));
        }

        if (academicYear.Name.Length > 50)
        {
            throw new ArgumentException("Academic year name must be 50 characters or fewer.", nameof(academicYear));
        }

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
