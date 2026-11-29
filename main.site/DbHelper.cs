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
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }
            using (var pbkdf2 = new Rfc2898DeriveBytes(plain, salt, 100000, HashAlgorithmName.SHA256))
            {
                byte[] hash = pbkdf2.GetBytes(32);
                return "pbkdf2$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(hash);
            }
        }

        public static bool VerifyPassword(string plain, string stored)
        {
            if (string.IsNullOrEmpty(plain) || string.IsNullOrEmpty(stored)) return false;
            if (!stored.StartsWith("pbkdf2$", StringComparison.Ordinal)) return false;

            string[] parts = stored.Split('$');
            if (parts.Length != 3) return false;

            try
            {
                byte[] salt = Convert.FromBase64String(parts[1]);
                byte[] expectedHash = Convert.FromBase64String(parts[2]);

                using (var pbkdf2 = new Rfc2898DeriveBytes(plain, salt, 100000, HashAlgorithmName.SHA256))
                {
                    byte[] actualHash = pbkdf2.GetBytes(32);
                    if (actualHash.Length != expectedHash.Length) return false;
                    int diff = 0;
                    for (int i = 0; i < actualHash.Length; i++)
                    {
                        diff |= actualHash[i] ^ expectedHash[i];
                    }
                    return diff == 0;
                }
            }
            catch
            {
                return false;
            }
        }
    }
}
