# Teacher Plan Discounts — Physical SQL Server Design

## Scope

This additive change adds discount offers for teacher subscription plans. Each offer is attached to one `TeacherPlan` and uses exactly one eligibility mode:

- `PerTeacherUses`: the offer can be used up to `MaxUsesPerTeacher` times by each TeacherSpace owner.
- `DateRange`: the offer can be used between `StartsAt` (inclusive) and `ExpiresAt` (exclusive), with no per-teacher count limit. The dates are UTC.

The modes cannot be combined. A subscription payment may have at most one applied offer. A pending or confirmed payment reserves/counts one use for its teacher; a cancelled payment does not count. Multiple receipt attempts for one payment do not count as extra uses.

## `dbo.TeacherPlanDiscounts`

| Column | SQL Server type | Null | Purpose / rule |
|---|---|---:|---|
| `TeacherPlanDiscountId` | `BIGINT IDENTITY` | No | Primary key. |
| `TeacherPlanId` | `BIGINT` | No | FK to `dbo.TeacherPlans`; deleting a referenced plan is restricted by the FK. |
| `Name` | `NVARCHAR(150)` | No | Admin-facing campaign name, such as New Year offer. |
| `DiscountType` | `NVARCHAR(20)` | No | `Fixed` or `Percentage`. |
| `DiscountValue` | `DECIMAL(12,2)` | No | Non-negative; percentage cannot exceed 100. |
| `UsageMode` | `NVARCHAR(20)` | No | `PerTeacherUses` or `DateRange`. |
| `MaxUsesPerTeacher` | `INT` | Yes | Required and greater than zero only for `PerTeacherUses`. |
| `StartsAt` | `DATETIME2(0)` | Yes | Required only for `DateRange`; UTC. |
| `ExpiresAt` | `DATETIME2(0)` | Yes | Required only for `DateRange`; UTC and exclusive. Must be later than `StartsAt`. |
| `IsActive` | `BIT` | No | Default `1`; permits PlatformAdmin to deactivate an offer without erasing it. |
| `CreatedAt` | `DATETIME2(0)` | No | UTC creation timestamp. |

## `dbo.TeacherSubscriptionPayments` additions

`AmountSnapshot` remains the final amount charged. The migration adds:

| Column | SQL Server type | Null | Purpose / rule |
|---|---|---:|---|
| `AppliedDiscountId` | `BIGINT` | Yes | FK to `TeacherPlanDiscounts`; null when no discount is used. |
| `OriginalAmountSnapshot` | `DECIMAL(12,2)` | Yes | Original plan price before discount. Existing rows are backfilled from `AmountSnapshot`; nullable for compatibility with the currently deployed backend until its follow-up change is approved and implemented. |
| `DiscountTypeSnapshot` | `NVARCHAR(20)` | Yes | The applied offer's type at payment creation. |
| `DiscountValueSnapshot` | `DECIMAL(12,2)` | Yes | The applied offer's value at payment creation. |
| `DiscountAmountSnapshot` | `DECIMAL(12,2)` | No | Actual discount amount, default `0`. |

For a discounted payment, the check constraint requires:

`AmountSnapshot = OriginalAmountSnapshot - DiscountAmountSnapshot`

The discount amount cannot exceed the original price. The discount identifier is retained by a non-cascading FK; offers must be deactivated instead of deleted after use. These snapshots keep old payment records understandable after plan or offer changes.

## Indexes

- `IX_TeacherPlanDiscounts_PlanActive` supports listing active offers for a plan.
- `IX_TeacherSubscriptionPayments_DiscountUsage` supports checking each TeacherSpace's pending/confirmed uses of a per-teacher offer.

The backend must perform discount validation and use-limit reservation in a SQL transaction. The database migration only creates the supporting schema and constraints.

## Script effect

`Database/Scripts/09_AddTeacherPlanDiscounts.sql`:

1. Creates `dbo.TeacherPlanDiscounts` if it does not exist.
2. Adds the five payment snapshot columns if they do not exist.
3. Backfills existing payments as undiscounted, using the already stored `AmountSnapshot` as their original amount.
4. Adds the FK, check constraint, and two indexes if they do not exist.
5. Runs read-only verification queries.

The script is additive and idempotent. It does not modify payment statuses, subscription dates, plan prices, or teacher data. **Do not run it until the physical design is approved. The user runs it in SSMS; it has not been executed against the database.**
