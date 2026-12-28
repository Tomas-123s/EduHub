using Microsoft.Data.SqlClient;

namespace EduHub.Data;

/// <summary>
/// Owns one open SQL Server connection and transaction so related Data operations
/// can commit or roll back together. Dispose rolls back an uncommitted transaction.
/// </summary>
public sealed class DatabaseTransaction : IAsyncDisposable
{
    private bool _finished;

    private DatabaseTransaction(SqlConnection connection, SqlTransaction transaction)
    {
        Connection = connection;
        Transaction = transaction;
    }

    internal SqlConnection Connection { get; }

    internal SqlTransaction Transaction { get; }

    /// <summary>
    /// Opens a connection and starts a SQL transaction.
    /// </summary>
    public static async Task<DatabaseTransaction> BeginAsync(
        DatabaseConnectionFactory connectionFactory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        SqlConnection connection = connectionFactory.CreateConnection();
        try
        {
            await connection.OpenAsync(cancellationToken);
            SqlTransaction transaction =
                (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
            return new DatabaseTransaction(connection, transaction);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    /// <summary>
    /// Commits all changes made in this transaction.
    /// </summary>
    public async Task CommitAsync(CancellationToken cancellationToken = default)
    {
        await Transaction.CommitAsync(cancellationToken);
        _finished = true;
    }

    /// <summary>
    /// Rolls back all changes made in this transaction.
    /// </summary>
    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        await Transaction.RollbackAsync(cancellationToken);
        _finished = true;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (!_finished)
            {
                await Transaction.RollbackAsync();
            }
        }
        catch
        {
            // The connection may already be broken; disposal below still releases resources.
        }
        finally
        {
            await Transaction.DisposeAsync();
            await Connection.DisposeAsync();
        }
    }
}
