using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Generates immutable monthly commission snapshots and manages due-date changes and waivers.
/// Counted students come only from lifetime first-enrollment commission rows.
/// </summary>
public class CommissionBillingService
{
    private readonly AuthorizationService _authorizationService;

    public CommissionBillingService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Generates one monthly statement for a TeacherSpace and all course dues for that month.
    /// Throws when the statement already exists to prevent duplicate financial records.
    /// </summary>
    public long GenerateMonthlyStatement(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        int billingYear,
        int billingMonth,
        DateTime? generatedAtUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (billingMonth < 1 || billingMonth > 12)
        {
            throw new ArgumentOutOfRangeException(nameof(billingMonth), "Billing month must be between 1 and 12.");
        }

        if (billingYear < 1 || billingYear > 9999)
        {
            throw new ArgumentOutOfRangeException(nameof(billingYear), "Billing year is invalid.");
        }

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, teacherSpaceId);
        if (space is null)
        {
            throw new InvalidOperationException("The TeacherSpace does not exist.");
        }

        Person? teacher = Person.GetById(connectionFactory, space.OwnerPersonId);
        if (teacher is null)
        {
            throw new InvalidOperationException("The TeacherSpace owner does not exist.");
        }

        bool exists = MonthlyCommissionStatement.GetAll(connectionFactory).Any(statement =>
            statement.TeacherSpaceIdSnapshot == teacherSpaceId &&
            statement.BillingYear == billingYear &&
            statement.BillingMonth == billingMonth);
        if (exists)
        {
            throw new InvalidOperationException("A monthly statement already exists for this space and month.");
        }

        DateTime periodStart = new DateTime(billingYear, billingMonth, 1);
        DateTime periodEnd = periodStart.AddMonths(1).AddDays(-1);
        DateTime dueAt = periodEnd.Date.AddDays(7);
        DateTime generatedAt = (generatedAtUtc ?? DateTime.UtcNow).ToUniversalTime();

        long statementId = MonthlyCommissionStatement.Insert(
            connectionFactory,
            new MonthlyCommissionStatement
            {
                TeacherSpaceId = space.TeacherSpaceId,
                TeacherSpaceIdSnapshot = space.TeacherSpaceId,
                TeacherSpaceNameSnapshot = space.Name,
                TeacherPersonIdSnapshot = teacher.PersonId,
                TeacherNameSnapshot = teacher.FullName,
                TeacherPhoneSnapshot = teacher.Phone,
                BillingYear = (short)billingYear,
                BillingMonth = (byte)billingMonth,
                PeriodStart = periodStart,
                PeriodEnd = periodEnd,
                DueAt = dueAt,
                CurrentDueAt = dueAt,
                Status = "Generated",
                TotalAmountDue = 0m
            });

        List<CourseCommissionStudent> countedStudents = CourseCommissionStudent.GetAll(connectionFactory)
            .Where(item =>
                item.MonthlyCourseDueId is null &&
                item.FirstEnrolledAt.Year == billingYear &&
                item.FirstEnrolledAt.Month == billingMonth)
            .Where(item =>
            {
                Course? course = Course.GetById(connectionFactory, item.CourseIdSnapshot);
                return course is not null && course.TeacherSpaceId == teacherSpaceId;
            })
            .ToList();

        decimal totalDue = 0m;
        foreach (IGrouping<long, CourseCommissionStudent> group in countedStudents.GroupBy(item => item.CourseIdSnapshot))
        {
            CourseCommissionStudent first = group.First();
            Course? course = Course.GetById(connectionFactory, first.CourseIdSnapshot);
            int counted = group.Count();
            decimal amount = group.Sum(item => item.CommissionAmountSnapshot);

            long courseDueId = MonthlyCourseDue.Insert(
                connectionFactory,
                new MonthlyCourseDue
                {
                    MonthlyCommissionStatementId = statementId,
                    CourseId = course?.CourseId,
                    CourseIdSnapshot = first.CourseIdSnapshot,
                    CourseTitleSnapshot = first.CourseTitleSnapshot,
                    CountedStudentCount = counted,
                    AmountDue = amount
                });

            foreach (CourseCommissionStudent item in group)
            {
                item.MonthlyCourseDueId = courseDueId;
                CourseCommissionStudent.Update(connectionFactory, item);
            }

            totalDue += amount;
        }

        MonthlyCommissionStatement? statement =
            MonthlyCommissionStatement.GetById(connectionFactory, statementId)
            ?? throw new InvalidOperationException("The generated statement could not be loaded.");

        statement.TotalAmountDue = totalDue;
        statement.GeneratedAt = generatedAt;
        MonthlyCommissionStatement.Update(connectionFactory, statement);
        return statementId;
    }

    /// <summary>
    /// Extends an exception or sets a new due date as PlatformAdmin and preserves an audit row.
    /// </summary>
    public long ChangeDueDate(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        string changeType,
        DateTime newDueAt,
        string reason,
        long actorPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (changeType != "Extension" && changeType != "Exception")
        {
            throw new ArgumentException("Change type must be Extension or Exception.", nameof(changeType));
        }

        if (!_authorizationService.IsPlatformAdmin(connectionFactory, actorPersonId))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can change a commission due date.");
        }

        MonthlyCommissionStatement? statement =
            MonthlyCommissionStatement.GetById(connectionFactory, statementId);
        if (statement is null)
        {
            throw new InvalidOperationException("The commission statement does not exist.");
        }

        if (statement.Status == "Confirmed" || statement.Status == "Waived")
        {
            throw new InvalidOperationException("A Confirmed or Waived statement cannot change its due date.");
        }

        DateTime newDue = newDueAt.ToUniversalTime();
        if (newDue <= statement.CurrentDueAt)
        {
            throw new ArgumentException("The new due date must be after the current due date.", nameof(newDueAt));
        }

        string cleanReason = ValidateReason(reason);
        Person actor = GetActor(connectionFactory, actorPersonId);

        long changeId = CommissionDueDateChange.Insert(
            connectionFactory,
            new CommissionDueDateChange
            {
                MonthlyCommissionStatementId = statementId,
                ChangeType = changeType,
                PreviousDueAt = statement.CurrentDueAt,
                NewDueAt = newDue,
                Reason = cleanReason,
                ChangedByPersonId = actor.PersonId,
                ChangedByNameSnapshot = actor.FullName
            });

        statement.CurrentDueAt = newDue;
        statement.Status = changeType == "Exception" ? "PendingPayment" : statement.Status;
        MonthlyCommissionStatement.Update(connectionFactory, statement);
        return changeId;
    }

    /// <summary>
    /// Waives a statement as PlatformAdmin and records the previous due date.
    /// </summary>
    public long Waive(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        string reason,
        long actorPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!_authorizationService.IsPlatformAdmin(connectionFactory, actorPersonId))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can waive a commission statement.");
        }

        MonthlyCommissionStatement? statement =
            MonthlyCommissionStatement.GetById(connectionFactory, statementId);
        if (statement is null)
        {
            throw new InvalidOperationException("The commission statement does not exist.");
        }

        if (statement.Status == "Confirmed")
        {
            throw new InvalidOperationException("A Confirmed statement cannot be waived.");
        }

        string cleanReason = ValidateReason(reason);
        Person actor = GetActor(connectionFactory, actorPersonId);

        long changeId = CommissionDueDateChange.Insert(
            connectionFactory,
            new CommissionDueDateChange
            {
                MonthlyCommissionStatementId = statementId,
                ChangeType = "Waiver",
                PreviousDueAt = statement.CurrentDueAt,
                NewDueAt = null,
                Reason = cleanReason,
                ChangedByPersonId = actor.PersonId,
                ChangedByNameSnapshot = actor.FullName
            });

        statement.Status = "Waived";
        MonthlyCommissionStatement.Update(connectionFactory, statement);
        return changeId;
    }

    public bool MarkOverdueIfNeeded(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        MonthlyCommissionStatement? statement =
            MonthlyCommissionStatement.GetById(connectionFactory, statementId);
        if (statement is null)
        {
            return false;
        }

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        if (statement.Status != "Generated" && statement.Status != "PendingPayment")
        {
            return false;
        }

        if (now <= statement.CurrentDueAt)
        {
            return false;
        }

        statement.Status = "Overdue";
        return MonthlyCommissionStatement.Update(connectionFactory, statement);
    }

    public MonthlyCommissionStatement? GetStatement(
        DatabaseConnectionFactory connectionFactory,
        long statementId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return MonthlyCommissionStatement.GetById(connectionFactory, statementId);
    }

    public List<MonthlyCourseDue> GetCourseDues(
        DatabaseConnectionFactory connectionFactory,
        long statementId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return MonthlyCourseDue.GetAll(connectionFactory)
            .Where(due => due.MonthlyCommissionStatementId == statementId)
            .ToList();
    }

    private static string ValidateReason(string? reason)
    {
        string clean = reason?.Trim() ?? string.Empty;
        if (clean.Length == 0 || clean.Length > 1000)
        {
            throw new ArgumentException("Reason is required and must be 1000 characters or fewer.", nameof(reason));
        }

        return clean;
    }

    private static Person GetActor(DatabaseConnectionFactory connectionFactory, long actorPersonId)
    {
        return Person.GetById(connectionFactory, actorPersonId)
            ?? throw new InvalidOperationException("The actor person does not exist.");
    }
}
