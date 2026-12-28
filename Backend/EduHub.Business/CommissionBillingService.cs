using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Generates immutable monthly commission snapshots and manages due-date changes and waivers.
/// Counted students come only from lifetime first-enrollment commission rows.
/// </summary>
public class CommissionBillingService
{
    private static readonly string[] DueDateChangeTypes = { "Extension", "Exception" };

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
    public async Task<long> GenerateMonthlyStatementAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        int billingYear,
        int billingMonth,
        DateTime? generatedAtUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        InputValidator.RequireRange(billingMonth, nameof(billingMonth), 1, 12);
        InputValidator.RequireRange(billingYear, nameof(billingYear), 1, 9999);

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
        if (space is null)
        {
            throw new InvalidOperationException("The TeacherSpace does not exist.");
        }

        Person? teacher = await Person.GetByIdAsync(connectionFactory, space.OwnerPersonId, cancellationToken: cancellationToken);
        if (teacher is null)
        {
            throw new InvalidOperationException("The TeacherSpace owner does not exist.");
        }

        DateTime periodStart = new DateTime(billingYear, billingMonth, 1, 0, 0, 0, DateTimeKind.Utc);
        DateTime nextPeriodStart = periodStart.AddMonths(1);
        DateTime periodEnd = nextPeriodStart.AddDays(-1);
        DateTime dueAt = periodEnd.Date.AddDays(7);
        DateTime generatedAt = (generatedAtUtc ?? DateTime.UtcNow).ToUniversalTime();

        try
        {
            await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);

            MonthlyCommissionStatement? existing = await MonthlyCommissionStatement.GetByTeacherSpaceAndPeriodAsync(
                transaction,
                teacherSpaceId,
                (short)billingYear,
                (byte)billingMonth,
                cancellationToken: cancellationToken);
            if (existing is not null)
            {
                throw new InvalidOperationException("A monthly statement already exists for this space and month.");
            }

            MonthlyCommissionStatement statement = new MonthlyCommissionStatement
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
            };

            long statementId = await MonthlyCommissionStatement.InsertAsync(
                transaction,
                statement,
                cancellationToken: cancellationToken);

            List<CourseCommissionStudent> candidates = await CourseCommissionStudent.GetUnbilledForTeacherSpaceInPeriodAsync(
                transaction,
                teacherSpaceId,
                periodStart,
                nextPeriodStart,
                cancellationToken: cancellationToken);

            decimal totalDue = 0m;
            foreach (IGrouping<long, CourseCommissionStudent> group in candidates.GroupBy(item => item.CourseIdSnapshot))
            {
                CourseCommissionStudent first = group.First();
                int counted = group.Count();
                decimal amount = group.Sum(item => item.CommissionAmountSnapshot);

                long courseDueId = await MonthlyCourseDue.InsertAsync(
                    transaction,
                    new MonthlyCourseDue
                    {
                        MonthlyCommissionStatementId = statementId,
                        CourseId = first.CourseIdSnapshot,
                        CourseIdSnapshot = first.CourseIdSnapshot,
                        CourseTitleSnapshot = first.CourseTitleSnapshot,
                        CountedStudentCount = counted,
                        AmountDue = amount
                    }, cancellationToken: cancellationToken);

                foreach (CourseCommissionStudent item in group)
                {
                    item.MonthlyCourseDueId = courseDueId;
                    await CourseCommissionStudent.UpdateAsync(transaction, item, cancellationToken: cancellationToken);
                }

                totalDue += amount;
            }

            statement.MonthlyCommissionStatementId = statementId;
            statement.TotalAmountDue = totalDue;
            statement.GeneratedAt = generatedAt;
            await MonthlyCommissionStatement.UpdateAsync(transaction, statement, cancellationToken: cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return statementId;
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "A monthly statement already exists for this space and month.",
                exception);
        }
    }

    /// <summary>
    /// Extends an exception or sets a new due date as PlatformAdmin and preserves an audit row.
    /// </summary>
    public async Task<long> ChangeDueDateAsync(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        string changeType,
        DateTime newDueAt,
        string reason,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanChangeType = InputValidator.RequireChoice(changeType, DueDateChangeTypes, nameof(changeType));

        if (!await _authorizationService.IsPlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can change a commission due date.");
        }

        string cleanReason = InputValidator.RequireText(reason, nameof(reason), 1000);
        Person actor = await GetActorAsync(connectionFactory, actorPersonId, cancellationToken: cancellationToken);

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        MonthlyCommissionStatement? statement =
            await MonthlyCommissionStatement.GetByIdAsync(transaction, statementId, cancellationToken: cancellationToken);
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

        long changeId = await CommissionDueDateChange.InsertAsync(
            transaction,
            new CommissionDueDateChange
            {
                MonthlyCommissionStatementId = statementId,
                ChangeType = cleanChangeType,
                PreviousDueAt = statement.CurrentDueAt,
                NewDueAt = newDue,
                Reason = cleanReason,
                ChangedByPersonId = actor.PersonId,
                ChangedByNameSnapshot = actor.FullName
            }, cancellationToken: cancellationToken);

        statement.CurrentDueAt = newDue;
        statement.Status = cleanChangeType == "Exception" ? "PendingPayment" : statement.Status;
        await MonthlyCommissionStatement.UpdateAsync(transaction, statement, cancellationToken: cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return changeId;
    }

    /// <summary>
    /// Waives a statement as PlatformAdmin and records the previous due date.
    /// </summary>
    public async Task<long> WaiveAsync(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        string reason,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!await _authorizationService.IsPlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can waive a commission statement.");
        }

        string cleanReason = InputValidator.RequireText(reason, nameof(reason), 1000);
        Person actor = await GetActorAsync(connectionFactory, actorPersonId, cancellationToken: cancellationToken);

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        MonthlyCommissionStatement? statement =
            await MonthlyCommissionStatement.GetByIdAsync(transaction, statementId, cancellationToken: cancellationToken);
        if (statement is null)
        {
            throw new InvalidOperationException("The commission statement does not exist.");
        }

        if (statement.Status == "Confirmed")
        {
            throw new InvalidOperationException("A Confirmed statement cannot be waived.");
        }

        long changeId = await CommissionDueDateChange.InsertAsync(
            transaction,
            new CommissionDueDateChange
            {
                MonthlyCommissionStatementId = statementId,
                ChangeType = "Waiver",
                PreviousDueAt = statement.CurrentDueAt,
                NewDueAt = null,
                Reason = cleanReason,
                ChangedByPersonId = actor.PersonId,
                ChangedByNameSnapshot = actor.FullName
            }, cancellationToken: cancellationToken);

        statement.Status = "Waived";
        await MonthlyCommissionStatement.UpdateAsync(transaction, statement, cancellationToken: cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return changeId;
    }

    public async Task<bool> MarkOverdueIfNeededAsync(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        MonthlyCommissionStatement? statement =
            await MonthlyCommissionStatement.GetByIdAsync(connectionFactory, statementId, cancellationToken: cancellationToken);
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
        return await MonthlyCommissionStatement.UpdateAsync(connectionFactory, statement, cancellationToken: cancellationToken);
    }

    public async Task<MonthlyCommissionStatement?> GetStatementAsync(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await MonthlyCommissionStatement.GetByIdAsync(connectionFactory, statementId, cancellationToken: cancellationToken);
    }

    public async Task<List<MonthlyCourseDue>> GetCourseDuesAsync(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await MonthlyCourseDue.GetByStatementIdAsync(
            connectionFactory,
            statementId,
            cancellationToken: cancellationToken);
    }

    private static async Task<Person> GetActorAsync(
        DatabaseConnectionFactory connectionFactory,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        return await Person.GetByIdAsync(connectionFactory, actorPersonId, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The actor person does not exist.");
    }
}
