using System;
using System.Configuration;
using System.Data;
using System.Security.Cryptography;
using System.Text;
using MySqlConnector;
using Newtonsoft.Json;

namespace main.site
{
    public static class DbHelper
    {
        private static string _connectionString;

        public static string ConnectionString
        {
            get
            {
                if (string.IsNullOrEmpty(_connectionString))
                {
                    if (ConfigurationManager.ConnectionStrings["DefaultConnection"] != null)
                    {
                        _connectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;
                    }
                    else
                    {
                        _connectionString = "Server=127.0.0.1;Port=3306;Database=dotnet;Uid=root;Pwd=;AllowUserVariables=True;";
                    }
                }
                return _connectionString;
            }
        }

        public static MySqlConnection GetConnection()
        {
            var conn = new MySqlConnection(ConnectionString);
            if (conn.State != ConnectionState.Open)
            {
                conn.Open();
            }
            return conn;
        }

        public static DataTable ExecuteQuery(string query, params MySqlParameter[] parameters)
        {
            using (var conn = GetConnection())
            using (var cmd = new MySqlCommand(query, conn))
            {
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }

                using (var adapter = new MySqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    adapter.Fill(dt);
                    return dt;
                }
            }
        }

        public static int ExecuteNonQuery(string query, params MySqlParameter[] parameters)
        {
            using (var conn = GetConnection())
            using (var cmd = new MySqlCommand(query, conn))
            {
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                return cmd.ExecuteNonQuery();
            }
        }

        public static object ExecuteScalar(string query, params MySqlParameter[] parameters)
        {
            using (var conn = GetConnection())
            using (var cmd = new MySqlCommand(query, conn))
            {
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                return cmd.ExecuteScalar();
            }
        }

        public static long ExecuteInsertAndGetId(string query, params MySqlParameter[] parameters)
        {
            using (var conn = GetConnection())
            using (var cmd = new MySqlCommand(query, conn))
            {
                if (parameters != null && parameters.Length > 0)
                {
                    cmd.Parameters.AddRange(parameters);
                }
                cmd.ExecuteNonQuery();
                return cmd.LastInsertedId;
            }
        }

        public static string ToJson(DataTable dt)
        {
            return JsonConvert.SerializeObject(dt, Formatting.Indented);
        }

        public static string HashPassword(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes("SVPMS_SALT_" + plain));
                var sb = new StringBuilder(bytes.Length * 2);
                foreach (byte b in bytes)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }

        public static bool VerifyPassword(string plain, string stored)
        {
            if (string.IsNullOrEmpty(plain) || string.IsNullOrEmpty(stored)) return false;
            // Support both hashed passwords and legacy plaintext seed passwords
            return string.Equals(stored, HashPassword(plain), StringComparison.OrdinalIgnoreCase)
                || string.Equals(stored, plain, StringComparison.Ordinal);
        }
    }
}
