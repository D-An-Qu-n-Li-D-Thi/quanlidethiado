using System;
using System.Data;
using System.Threading.Tasks;
using MySqlConnector;

namespace DAL
{
    public static class DatabaseHelper
    {
        public static string ConnectionString { get; set; } = string.Empty;

        public static void SetConnectionString(string connStr)
        {
            ConnectionString = connStr;
        }

        public static MySqlConnection GetConnection()
        {
            if (string.IsNullOrWhiteSpace(ConnectionString))
            {
                throw new InvalidOperationException("Chuỗi kết nối CSDL chưa được khởi tạo trong DatabaseHelper.");
            }
            return new MySqlConnection(ConnectionString);
        }

        public static async Task<int> ExecuteNonQueryAsync(string sql, params MySqlParameter[] parameters)
        {
            await using var conn = GetConnection();
            await conn.OpenAsync();
            await using var cmd = new MySqlCommand(sql, conn);
            if (parameters != null && parameters.Length > 0)
            {
                cmd.Parameters.AddRange(parameters);
            }
            return await cmd.ExecuteNonQueryAsync();
        }

        public static async Task<int> ExecuteNonQueryAsync(string sql, MySqlConnection conn, MySqlTransaction? trans, params MySqlParameter[] parameters)
        {
            await using var cmd = new MySqlCommand(sql, conn, trans);
            if (parameters != null && parameters.Length > 0)
            {
                cmd.Parameters.AddRange(parameters);
            }
            return await cmd.ExecuteNonQueryAsync();
        }

        public static async Task<object?> ExecuteScalarAsync(string sql, params MySqlParameter[] parameters)
        {
            await using var conn = GetConnection();
            await conn.OpenAsync();
            await using var cmd = new MySqlCommand(sql, conn);
            if (parameters != null && parameters.Length > 0)
            {
                cmd.Parameters.AddRange(parameters);
            }
            var result = await cmd.ExecuteScalarAsync();
            return result == DBNull.Value ? null : result;
        }

        public static async Task<object?> ExecuteScalarAsync(string sql, MySqlConnection conn, MySqlTransaction? trans, params MySqlParameter[] parameters)
        {
            await using var cmd = new MySqlCommand(sql, conn, trans);
            if (parameters != null && parameters.Length > 0)
            {
                cmd.Parameters.AddRange(parameters);
            }
            var result = await cmd.ExecuteScalarAsync();
            return result == DBNull.Value ? null : result;
        }

        public static async Task<DataTable> ExecuteDataTableAsync(string sql, params MySqlParameter[] parameters)
        {
            var dt = new DataTable();
            await using var conn = GetConnection();
            await conn.OpenAsync();
            await using var cmd = new MySqlCommand(sql, conn);
            if (parameters != null && parameters.Length > 0)
            {
                cmd.Parameters.AddRange(parameters);
            }
            await using var reader = await cmd.ExecuteReaderAsync();
            dt.Load(reader);
            return dt;
        }

        public static async Task<DataTable> ExecuteDataTableAsync(string sql, MySqlConnection conn, MySqlTransaction? trans, params MySqlParameter[] parameters)
        {
            var dt = new DataTable();
            await using var cmd = new MySqlCommand(sql, conn, trans);
            if (parameters != null && parameters.Length > 0)
            {
                cmd.Parameters.AddRange(parameters);
            }
            await using var reader = await cmd.ExecuteReaderAsync();
            dt.Load(reader);
            return dt;
        }

        public static object ToDbVal(object? val)
        {
            return val ?? DBNull.Value;
        }

        public static T? GetValue<T>(DataRow row, string colName)
        {
            if (!row.Table.Columns.Contains(colName) || row.IsNull(colName))
                return default;

            var val = row[colName];
            if (val is T tVal) return tVal;

            var targetType = Nullable.GetUnderlyingType(typeof(T)) ?? typeof(T);
            return (T)Convert.ChangeType(val, targetType);
        }
    }
}
