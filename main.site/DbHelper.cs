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
        /// <summary>
        /// Custom delegate and event fired whenever a visitor is registered via direct MySQL query.
        /// </summary>
        public delegate void VisitorRegisteredHandler(string passId, string visitorName, string status);
        public static event VisitorRegisteredHandler OnVisitorRegistered;

        static DbHelper()
        {
            // Multicast delegate subscribers: debug trace + registration audit hook
            OnVisitorRegistered += (passId, visitorName, status) =>
            {
                System.Diagnostics.Debug.WriteLine($"[SVPMS] Visitor registered: {passId} - {visitorName} ({status})");
            };
        }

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

        public static void PopulateVisitorDropdowns(System.Web.UI.WebControls.DropDownList ddlHost, System.Web.UI.WebControls.DropDownList ddlDept)
        {
            if (ddlHost != null)
            {
                ddlHost.Items.Clear();
                DataTable dtEmp = ExecuteQuery("SELECT FullName, DepartmentName FROM tbl_Employees e LEFT JOIN tbl_Departments d ON e.DepartmentId = d.DepartmentId WHERE e.Status = 'Active' ORDER BY e.FullName");
                if (dtEmp.Rows.Count > 0)
                {
                    foreach (DataRow row in dtEmp.Rows)
                    {
                        string name = row["FullName"]?.ToString() ?? "";
                        string dept = row["DepartmentName"]?.ToString() ?? "Staff";
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            ddlHost.Items.Add(new System.Web.UI.WebControls.ListItem($"{name} ({dept})", name));
                        }
                    }
                }
                if (ddlHost.Items.Count == 0)
                {
                    ddlHost.Items.Add(new System.Web.UI.WebControls.ListItem("Dr. Priya Sharma (IT)", "Dr. Priya Sharma"));
                    ddlHost.Items.Add(new System.Web.UI.WebControls.ListItem("Arjun Mehta (HR)", "Arjun Mehta"));
                    ddlHost.Items.Add(new System.Web.UI.WebControls.ListItem("Prof. Anand Kulkarni (Academics)", "Prof. Anand Kulkarni"));
                    ddlHost.Items.Add(new System.Web.UI.WebControls.ListItem("Capt. Devendra Rathore (Admin)", "Capt. Devendra Rathore"));
                    ddlHost.Items.Add(new System.Web.UI.WebControls.ListItem("Siddharth Malhotra (Engineering)", "Siddharth Malhotra"));
                }
            }

            if (ddlDept != null)
            {
                ddlDept.Items.Clear();
                DataTable dtDept = ExecuteQuery("SELECT DepartmentName FROM tbl_Departments ORDER BY DepartmentName");
                if (dtDept.Rows.Count > 0)
                {
                    foreach (DataRow row in dtDept.Rows)
                    {
                        string deptName = row["DepartmentName"]?.ToString() ?? "";
                        if (!string.IsNullOrWhiteSpace(deptName))
                        {
                            ddlDept.Items.Add(new System.Web.UI.WebControls.ListItem(deptName, deptName));
                        }
                    }
                }
                if (ddlDept.Items.Count == 0)
                {
                    ddlDept.Items.Add(new System.Web.UI.WebControls.ListItem("Information Technology", "Information Technology"));
                    ddlDept.Items.Add(new System.Web.UI.WebControls.ListItem("Human Resources", "Human Resources"));
                    ddlDept.Items.Add(new System.Web.UI.WebControls.ListItem("Administration", "Administration"));
                    ddlDept.Items.Add(new System.Web.UI.WebControls.ListItem("Academics", "Academics"));
                    ddlDept.Items.Add(new System.Web.UI.WebControls.ListItem("Engineering", "Engineering"));
                }
            }
        }

        public static bool InsertVisitorDirect(
            string name,
            string email,
            string phone,
            string company,
            string hostName,
            string deptName,
            string dateStr,
            string timeStr,
            string status,
            string purpose,
            out string passId,
            out string message)
        {
            passId = "";
            message = "";

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(phone))
            {
                message = "Name, email, and phone are required.";
                return false;
            }

            DateTime parsedDate;
            if (!DateTime.TryParse(dateStr, out parsedDate))
            {
                parsedDate = DateTime.Today;
            }
            if (parsedDate.Date < DateTime.Today)
            {
                message = "Visit date cannot be in the past.";
                return false;
            }
            string normalizedDate = parsedDate.ToString("yyyy-MM-dd");
            string normalizedTime = string.IsNullOrWhiteSpace(timeStr) ? "10:00 AM" : timeStr.Trim();
            string finalStatus = string.IsNullOrWhiteSpace(status) ? "Approved" : status.Trim();
            string finalPurpose = string.IsNullOrWhiteSpace(purpose) ? "Official Meeting" : purpose.Trim();

            int? hostId = null;
            if (!string.IsNullOrWhiteSpace(hostName))
            {
                object hObj = ExecuteScalar("SELECT EmployeeId FROM tbl_Employees WHERE LOWER(FullName) LIKE LOWER(@h) LIMIT 1",
                    new MySqlParameter("@h", "%" + hostName.Trim() + "%"));
                if (hObj != null && hObj != DBNull.Value) hostId = Convert.ToInt32(hObj);
            }

            int? deptId = null;
            if (!string.IsNullOrWhiteSpace(deptName))
            {
                object dObj = ExecuteScalar("SELECT DepartmentId FROM tbl_Departments WHERE LOWER(DepartmentName) LIKE LOWER(@d) LIMIT 1",
                    new MySqlParameter("@d", "%" + deptName.Trim() + "%"));
                if (dObj != null && dObj != DBNull.Value) deptId = Convert.ToInt32(dObj);
            }

            object dupCount = ExecuteScalar(
                "SELECT COUNT(*) FROM tbl_Visitors WHERE LOWER(Email) = LOWER(@em) AND VisitDate = @vd AND Status IN ('Pending', 'Pending Review', 'Under Verification', 'Approved', 'Pass Generated', 'Inside')",
                new MySqlParameter("@em", email.Trim()),
                new MySqlParameter("@vd", normalizedDate));
            if (Convert.ToInt32(dupCount) > 0)
            {
                message = "An active visit request already exists for this email on the selected date.";
                return false;
            }

            var rng = new Random();
            for (int attempt = 0; attempt < 10; attempt++)
            {
                string candidate = "VIS-2026-" + rng.Next(100000, 999999);
                object exists = ExecuteScalar("SELECT COUNT(*) FROM tbl_Visitors WHERE PassId = @pid", new MySqlParameter("@pid", candidate));
                if (Convert.ToInt32(exists) == 0)
                {
                    passId = candidate;
                    break;
                }
            }
            if (string.IsNullOrEmpty(passId))
            {
                passId = "VIS-2026-" + DateTime.Now.ToString("HHmmss");
            }

            string qrToken = "TOKEN-" + Guid.NewGuid().ToString("N").Substring(0, 12).ToUpper();
            string photoUrl = "https://images.unsplash.com/photo-1534528741775-53994a69daeb?auto=format&fit=facearea&facepad=2&w=256&h=256&q=80";
            string idProofUrl = "https://placehold.co/400x250/2563eb/ffffff?text=" + Uri.EscapeDataString(name.Trim()) + "+ID";

            string insertSql = @"
                INSERT INTO tbl_Visitors
                (PassId, FullName, Email, Phone, Company, Purpose, HostEmployeeId, DepartmentId, VisitDate, VisitTime, Status, PhotoUrl, IdProofUrl, QrToken, EmailVerified)
                VALUES
                (@passId, @name, @email, @phone, @company, @purpose, @hostId, @deptId, @vDate, @vTime, @status, @photo, @idProof, @token, 1)";

            try
            {
                ExecuteNonQuery(insertSql,
                    new MySqlParameter("@passId", passId),
                    new MySqlParameter("@name", name.Trim()),
                    new MySqlParameter("@email", email.Trim()),
                    new MySqlParameter("@phone", phone.Trim()),
                    new MySqlParameter("@company", company.Trim()),
                    new MySqlParameter("@purpose", finalPurpose),
                    new MySqlParameter("@hostId", hostId.HasValue ? (object)hostId.Value : DBNull.Value),
                    new MySqlParameter("@deptId", deptId.HasValue ? (object)deptId.Value : DBNull.Value),
                    new MySqlParameter("@vDate", normalizedDate),
                    new MySqlParameter("@vTime", normalizedTime),
                    new MySqlParameter("@status", finalStatus),
                    new MySqlParameter("@photo", photoUrl),
                    new MySqlParameter("@idProof", idProofUrl),
                    new MySqlParameter("@token", qrToken));

                OnVisitorRegistered?.Invoke(passId, name.Trim(), finalStatus);
                message = $"Visitor {name.Trim()} saved to MySQL database (Pass ID: {passId}).";
                return true;
            }
            catch (Exception ex)
            {
                message = "Could not save visitor to MySQL database: " + ex.Message;
                return false;
            }
        }

        public static void ShowVisitorSubmitAlert(System.Web.UI.Page page, bool ok, string message, string modalId = "addVisitorModal")
        {
            if (page == null) return;
            string safeMsg = System.Web.HttpUtility.JavaScriptStringEncode(message ?? "");
            string safeModal = System.Web.HttpUtility.JavaScriptStringEncode(modalId ?? "addVisitorModal");

            string script = ok
                ? $@"
                    document.addEventListener('DOMContentLoaded', function () {{
                        if (typeof Swal !== 'undefined') {{
                            Swal.fire({{
                                icon: 'success',
                                title: 'Saved to Database!',
                                text: '{safeMsg}',
                                confirmButtonColor: '#2563EB'
                            }});
                        }}
                    }});"
                : $@"
                    document.addEventListener('DOMContentLoaded', function () {{
                        var modalEl = document.getElementById('{safeModal}');
                        if (modalEl && typeof bootstrap !== 'undefined') {{
                            (bootstrap.Modal.getInstance(modalEl) || new bootstrap.Modal(modalEl)).show();
                        }}
                        if (typeof Swal !== 'undefined') {{
                            Swal.fire({{
                                icon: 'warning',
                                title: 'Data Not Saved to Database',
                                text: '{safeMsg}',
                                confirmButtonColor: '#EF4444'
                            }});
                        }}
                    }});";

            page.ClientScript.RegisterStartupScript(page.GetType(), "VisitorSubmitAlert", script, true);
        }
    }
}
