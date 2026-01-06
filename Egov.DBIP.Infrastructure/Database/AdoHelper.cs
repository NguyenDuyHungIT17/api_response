using Microsoft.Data.SqlClient;
using System.Data;

namespace Egov.DBIP.Infrastructure.Database;
public class AdoHelper
{
    private readonly string _connectionString;

    public AdoHelper(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<DataTable> QueryAsync(string sql, Dictionary<string, object>? parameters, SqlTransaction? tran)
    {
        var dt = new DataTable();

        using var conn = new SqlConnection(_connectionString);
        using var cmd = new SqlCommand(sql, conn);

        if (parameters != null)
        {
            foreach (var p in parameters)
                cmd.Parameters.AddWithValue(p.Key, p.Value);
        }

        await conn.OpenAsync();
        using var reader = await cmd.ExecuteReaderAsync();
        dt.Load(reader);

        return dt;
    }

    public async Task<int> ExecuteNonQueryAsync(string sql, Dictionary<string, object>? parameters, SqlTransaction? tran)
    {
        using var cmd = new SqlCommand(sql, tran.Connection, tran);

        if (parameters != null)
        {
            foreach (var p in parameters)
                cmd.Parameters.AddWithValue(p.Key, p.Value);
        }

        return await cmd.ExecuteNonQueryAsync();
    }

    public async Task<object?> ExecuteScalarAsync(string sql, Dictionary<string, object>? parameters, SqlTransaction? tran)
    {
        using var cmd = new SqlCommand(sql, tran.Connection, tran);

        if (parameters != null)
        {
            foreach (var p in parameters)
                cmd.Parameters.AddWithValue(p.Key, p.Value);
        }

        return await cmd.ExecuteScalarAsync();
    }

    public async Task<SqlTransaction> BeginTransactionAsync()
    {
        var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync();
        return await Task.FromResult(conn.BeginTransaction());
    }
}
