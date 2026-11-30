using System;
using System.Data;
using System.IO;
using System.Web;
using System.Web.SessionState;
using MySqlConnector;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace main.site
{
    public class ApiHandler : IHttpHandler, IRequiresSessionState
    {
        public bool IsReusable => false;

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json; charset=utf-8";

            if (context.Request.HttpMethod == "OPTIONS")
            {
                context.Response.StatusCode = 200;
                return;
            }

            string action = context.Request.QueryString["action"] ?? "";
            
            // Read JSON body if available
            JObject body = null;
            if (context.Request.HttpMethod == "POST")
            {
                try
                {
                    using (var reader = new StreamReader(context.Request.InputStream))
                    {
                        string raw = reader.ReadToEnd();
                        if (!string.IsNullOrWhiteSpace(raw))
                        {
                            body = JObject.Parse(raw);
                            if (string.IsNullOrEmpty(action) && body["action"] != null)
                            {
                                action = body["action"].ToString();
                            }
                        }
                    }
                }
                catch { }
            }

            // Server-side Session & Role Authorization Check
            if (!IsActionAuthorized(context, action.ToLower()))
            {
                context.Response.StatusCode = 403;
                SendJson(context, new { success = false, message = "Unauthorized: Active staff session with sufficient privileges required." });
                return;
            }

            try
            {
                switch (action.ToLower())
                {
                    case "health":
                        HandleHealth(context);
                        break;

                    case "get_kpis":
                        HandleGetKpis(context);
                        break;

                    case "get_employees":
                        HandleGetEmployees(context);
                        break;

                    case "save_employee":
                        HandleSaveEmployee(context, body);
                        break;

                    case "delete_employee":
                        HandleDeleteEmployee(context, body);
                        break;

                    case "get_departments":
                        HandleGetDepartments(context);
                        break;

                    case "save_department":
                        HandleSaveDepartment(context, body);
                        break;

                    case "delete_department":
                        HandleDeleteDepartment(context, body);
                        break;

                    case "get_buildings":
                        HandleGetBuildings(context);
                        break;

                    case "save_building":
                        HandleSaveBuilding(context, body);
                        break;

                    case "delete_building":
                        HandleDeleteBuilding(context, body);
                        break;

                    case "get_gates":
                        HandleGetGates(context);
                        break;

                    case "save_gate":
                        HandleSaveGate(context, body);
                        break;

                    case "delete_gate":
                        HandleDeleteGate(context, body);
                        break;

                    case "get_visitors":
                        HandleGetVisitors(context);
                        break;

                    case "get_visitor_by_id":
                        HandleGetVisitorById(context);
                        break;

                    case "register_visitor":
                        HandleRegisterVisitor(context, body);
                        break;

                    case "update_visitor_status":
                        HandleUpdateVisitorStatus(context, body);
                        break;

                    case "edit_visitor":
                        HandleEditVisitor(context, body);
                        break;

                    case "delete_visitor":
                        HandleDeleteVisitor(context, body);
                        break;

                    case "verify_pass":
                        HandleVerifyPass(context);
                        break;

                    case "gate_checkin":
                        HandleGateCheckin(context, body);
                        break;

                    case "gate_checkout":
                        HandleGateCheckout(context, body);
                        break;

                    case "get_logs":
                        HandleGetLogs(context);
                        break;

                    case "get_blacklist":
                        HandleGetBlacklist(context);
                        break;

                    case "add_blacklist":
                        HandleAddBlacklist(context, body);
                        break;

                    case "revoke_blacklist":
                        HandleRevokeBlacklist(context, body);
                        break;

                    case "get_incidents":
                        HandleGetIncidents(context);
                        break;

                    case "save_incident":
                        HandleSaveIncident(context, body);
                        break;

                    case "get_options":
                        HandleGetOptions(context);
                        break;

                    case "login":
                        HandleLogin(context, body);
                        break;

                    case "register_user":
                        HandleRegisterUser(context, body);
                        break;

                    case "send_email_otp":
                        HandleSendEmailOtp(context, body);
                        break;

                    case "verify_email_otp":
                        HandleVerifyEmailOtp(context, body);
                        break;

                    case "send_qr_email":
                        HandleSendQrEmail(context, body);
                        break;

                    case "logout":
                        context.Session.Clear();
                        context.Session.Abandon();
                        SendJson(context, new { success = true, message = "Logged out" });
                        break;

                    default:
                        SendJson(context, new { success = false, message = "Unknown action: " + action });
                        break;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("API Error [" + action + "]: " + ex.ToString());
                SendJson(context, new { success = false, message = ex.Message });
            }
        }

        private bool IsActionAuthorized(HttpContext context, string action)
        {
            // Public / Visitor self-service actions
            switch (action)
            {
                case "health":
                case "login":
                case "logout":
                case "get_options":
                case "get_employees":
                case "get_departments":
                case "get_buildings":
                case "get_gates":
                case "register_visitor":
                case "get_visitor_by_id":
                case "send_email_otp":
                case "verify_email_otp":
                    return true;
            }

            string role = (context.Session?["Role"]?.ToString() ?? "").ToLower();
            if (string.IsNullOrEmpty(role))
            {
                return false;
            }

            // Admin-only infrastructure & user management actions
            switch (action)
            {
                case "register_user":
                case "save_employee":
                case "delete_employee":
                case "save_department":
                case "delete_department":
                case "save_building":
                case "delete_building":
                case "save_gate":
                case "delete_gate":
                    return role == "admin";
            }

            // General staff operations (admin, receptionist, security, host)
            return role == "admin" || role.Contains("reception") || role.Contains("security") || role == "host";
        }

        #region KPI & Health Handlers
        private void HandleHealth(HttpContext context)
        {
            object dbName = DbHelper.ExecuteScalar("SELECT DATABASE()");
            object visitorCount = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Visitors");
            object userCount = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Users");
            SendJson(context, new
            {
                success = true,
                mysqlConnected = true,
                database = dbName?.ToString() ?? "dotnet",
                visitorCount = Convert.ToInt32(visitorCount ?? 0),
                userCount = Convert.ToInt32(userCount ?? 0),
                sessionActive = context.Session?["Role"] != null,
                sessionRole = context.Session?["Role"]?.ToString() ?? "none"
            });
        }

        private void HandleGetKpis(HttpContext context)
        {
            string totalVisitors = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Visitors")?.ToString() ?? "0";
            string todayVisitors = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Visitors WHERE VisitDate = CURDATE()")?.ToString() ?? "0";
            string pendingApprovals = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Visitors WHERE Status IN ('Pending', 'Pending Review', 'Under Verification', 'Pending Approval')")?.ToString() ?? "0";
            string visitorsInside = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Visitors WHERE Status = 'Inside'")?.ToString() ?? "0";
            string totalEmployees = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Employees")?.ToString() ?? "0";
            string totalGates = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Gates")?.ToString() ?? "0";
            string activeBlacklist = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Blacklist WHERE Status = 'Active'")?.ToString() ?? "0";
            string todayCheckins = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_VisitorLogs WHERE ScanType = 'Check-In' AND DATE(ScanTimestamp) = CURDATE()")?.ToString() ?? "0";
            string todayCheckouts = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_VisitorLogs WHERE ScanType = 'Check-Out' AND DATE(ScanTimestamp) = CURDATE()")?.ToString() ?? "0";

            SendJson(context, new
            {
                success = true,
                totalVisitors = Convert.ToInt32(totalVisitors),
                todayVisitors = Convert.ToInt32(todayVisitors),
                pendingApprovals = Convert.ToInt32(pendingApprovals),
                visitorsInside = Convert.ToInt32(visitorsInside),
                totalEmployees = Convert.ToInt32(totalEmployees),
                totalGates = Convert.ToInt32(totalGates),
                activeBlacklist = Convert.ToInt32(activeBlacklist),
                todayCheckins = Convert.ToInt32(todayCheckins),
                todayCheckouts = Convert.ToInt32(todayCheckouts)
            });
        }
        #endregion

        #region Employees
        private void HandleGetEmployees(HttpContext context)
        {
            string sql = @"
                SELECT e.EmployeeId, e.EmployeeCode AS id, e.FullName AS name, e.Email AS email, 
                       e.Phone AS phone, e.DepartmentId, COALESCE(d.DepartmentName, 'General') AS department, 
                       e.Status AS status
                FROM tbl_Employees e
                LEFT JOIN tbl_Departments d ON e.DepartmentId = d.DepartmentId
                ORDER BY e.EmployeeId ASC";

            DataTable dt = DbHelper.ExecuteQuery(sql);
            SendJson(context, dt);
        }

        private void HandleSaveEmployee(HttpContext context, JObject body)
        {
            string code = body?["id"]?.ToString() ?? body?["code"]?.ToString() ?? "";
            string name = body?["name"]?.ToString() ?? "";
            string email = body?["email"]?.ToString() ?? "";
            string phone = body?["phone"]?.ToString() ?? "";
            string deptName = body?["department"]?.ToString() ?? "";
            string status = body?["status"]?.ToString() ?? "Active";

            if (string.IsNullOrWhiteSpace(name))
            {
                SendJson(context, new { success = false, message = "Employee name is required" });
                return;
            }

            int deptId = 1;
            if (!string.IsNullOrEmpty(deptName))
            {
                object dId = DbHelper.ExecuteScalar("SELECT DepartmentId FROM tbl_Departments WHERE LOWER(DepartmentName) = LOWER(@name) LIMIT 1", new MySqlParameter("@name", deptName));
                if (dId != null) deptId = Convert.ToInt32(dId);
            }

            if (string.IsNullOrEmpty(code))
            {
                code = "EMP-" + new Random().Next(2090, 9999);
            }

            // Check if exists
            object existing = DbHelper.ExecuteScalar("SELECT EmployeeId FROM tbl_Employees WHERE EmployeeCode = @code LIMIT 1", new MySqlParameter("@code", code));
            if (existing != null)
            {
                string update = "UPDATE tbl_Employees SET FullName = @name, Email = @email, Phone = @phone, DepartmentId = @deptId, Status = @status WHERE EmployeeCode = @code";
                DbHelper.ExecuteNonQuery(update,
                    new MySqlParameter("@name", name),
                    new MySqlParameter("@email", email),
                    new MySqlParameter("@phone", phone),
                    new MySqlParameter("@deptId", deptId),
                    new MySqlParameter("@status", status),
                    new MySqlParameter("@code", code));
            }
            else
            {
                string insert = "INSERT INTO tbl_Employees (EmployeeCode, FullName, Email, Phone, DepartmentId, Status) VALUES (@code, @name, @email, @phone, @deptId, @status)";
                DbHelper.ExecuteNonQuery(insert,
                    new MySqlParameter("@code", code),
                    new MySqlParameter("@name", name),
                    new MySqlParameter("@email", email),
                    new MySqlParameter("@phone", phone),
                    new MySqlParameter("@deptId", deptId),
                    new MySqlParameter("@status", status));
            }

            SendJson(context, new { success = true, id = code, message = "Employee saved successfully" });
        }

        private void HandleDeleteEmployee(HttpContext context, JObject body)
        {
            string code = body?["id"]?.ToString() ?? context.Request.QueryString["id"] ?? "";
            DbHelper.ExecuteNonQuery("DELETE FROM tbl_Employees WHERE EmployeeCode = @code", new MySqlParameter("@code", code));
            SendJson(context, new { success = true, message = "Employee deleted" });
        }
        #endregion

        #region Departments
        private void HandleGetDepartments(HttpContext context)
        {
            string sql = @"
                SELECT d.DepartmentId, d.DepartmentCode AS id, d.DepartmentName AS name, 
                       d.BuildingId, COALESCE(b.BuildingName, 'Admin Block A') AS building, 
                       d.Status AS status,
                       (SELECT COUNT(*) FROM tbl_Employees e WHERE e.DepartmentId = d.DepartmentId) AS employeeCount
                FROM tbl_Departments d
                LEFT JOIN tbl_Buildings b ON d.BuildingId = b.BuildingId
                ORDER BY d.DepartmentId ASC";

            DataTable dt = DbHelper.ExecuteQuery(sql);
            SendJson(context, dt);
        }

        private void HandleSaveDepartment(HttpContext context, JObject body)
        {
            string code = body?["id"]?.ToString() ?? "";
            string name = body?["name"]?.ToString() ?? "";
            string building = body?["building"]?.ToString() ?? "";
            string status = body?["status"]?.ToString() ?? "Active";

            int bldgId = 1;
            if (!string.IsNullOrEmpty(building))
            {
                object bObj = DbHelper.ExecuteScalar("SELECT BuildingId FROM tbl_Buildings WHERE LOWER(BuildingName) = LOWER(@name) LIMIT 1", new MySqlParameter("@name", building));
                if (bObj != null) bldgId = Convert.ToInt32(bObj);
            }

            if (string.IsNullOrEmpty(code))
            {
                code = "DEPT-" + new Random().Next(20, 99);
            }

            object existing = DbHelper.ExecuteScalar("SELECT DepartmentId FROM tbl_Departments WHERE DepartmentCode = @code LIMIT 1", new MySqlParameter("@code", code));
            if (existing != null)
            {
                DbHelper.ExecuteNonQuery("UPDATE tbl_Departments SET DepartmentName = @name, BuildingId = @bId, Status = @status WHERE DepartmentCode = @code",
                    new MySqlParameter("@name", name),
                    new MySqlParameter("@bId", bldgId),
                    new MySqlParameter("@status", status),
                    new MySqlParameter("@code", code));
            }
            else
            {
                DbHelper.ExecuteNonQuery("INSERT INTO tbl_Departments (DepartmentCode, DepartmentName, BuildingId, Status) VALUES (@code, @name, @bId, @status)",
                    new MySqlParameter("@code", code),
                    new MySqlParameter("@name", name),
                    new MySqlParameter("@bId", bldgId),
                    new MySqlParameter("@status", status));
            }

            SendJson(context, new { success = true, id = code });
        }

        private void HandleDeleteDepartment(HttpContext context, JObject body)
        {
            string code = body?["id"]?.ToString() ?? context.Request.QueryString["id"] ?? "";
            DbHelper.ExecuteNonQuery("DELETE FROM tbl_Departments WHERE DepartmentCode = @code", new MySqlParameter("@code", code));
            SendJson(context, new { success = true });
        }
        #endregion

        #region Buildings
        private void HandleGetBuildings(HttpContext context)
        {
            string sql = @"
                SELECT BuildingId, BuildingCode AS id, BuildingName AS name, Departments AS departments, 
                       GatesCount AS gatesCount, Status AS status
                FROM tbl_Buildings
                ORDER BY BuildingId ASC";

            DataTable dt = DbHelper.ExecuteQuery(sql);
            SendJson(context, dt);
        }

        private void HandleSaveBuilding(HttpContext context, JObject body)
        {
            string code = body?["id"]?.ToString() ?? "";
            string name = body?["name"]?.ToString() ?? "";
            string departments = body?["departments"]?.ToString() ?? "";
            int gatesCount = Convert.ToInt32(body?["gatesCount"]?.ToString() ?? "1");
            string status = body?["status"]?.ToString() ?? "Active";

            if (string.IsNullOrEmpty(code)) code = "BLDG-" + new Random().Next(10, 99);

            object existing = DbHelper.ExecuteScalar("SELECT BuildingId FROM tbl_Buildings WHERE BuildingCode = @code LIMIT 1", new MySqlParameter("@code", code));
            if (existing != null)
            {
                DbHelper.ExecuteNonQuery("UPDATE tbl_Buildings SET BuildingName = @name, Departments = @dept, GatesCount = @gc, Status = @status WHERE BuildingCode = @code",
                    new MySqlParameter("@name", name),
                    new MySqlParameter("@dept", departments),
                    new MySqlParameter("@gc", gatesCount),
                    new MySqlParameter("@status", status),
                    new MySqlParameter("@code", code));
            }
            else
            {
                DbHelper.ExecuteNonQuery("INSERT INTO tbl_Buildings (BuildingCode, BuildingName, Departments, GatesCount, Status) VALUES (@code, @name, @dept, @gc, @status)",
                    new MySqlParameter("@code", code),
                    new MySqlParameter("@name", name),
                    new MySqlParameter("@dept", departments),
                    new MySqlParameter("@gc", gatesCount),
                    new MySqlParameter("@status", status));
            }

            SendJson(context, new { success = true, id = code });
        }

        private void HandleDeleteBuilding(HttpContext context, JObject body)
        {
            string code = body?["id"]?.ToString() ?? context.Request.QueryString["id"] ?? "";
            DbHelper.ExecuteNonQuery("DELETE FROM tbl_Buildings WHERE BuildingCode = @code", new MySqlParameter("@code", code));
            SendJson(context, new { success = true });
        }
        #endregion

        #region Gates
        private void HandleGetGates(HttpContext context)
        {
            string sql = @"
                SELECT g.GateId, g.GateCode AS id, g.GateName AS name, 
                       g.BuildingId, COALESCE(b.BuildingName, 'Main Complex') AS building, 
                       g.AuthorizedRoles AS authorizedRoles, g.Status AS status
                FROM tbl_Gates g
                LEFT JOIN tbl_Buildings b ON g.BuildingId = b.BuildingId
                ORDER BY g.GateId ASC";

            DataTable dt = DbHelper.ExecuteQuery(sql);
            SendJson(context, dt);
        }

        private void HandleSaveGate(HttpContext context, JObject body)
        {
            string code = body?["id"]?.ToString() ?? "";
            string name = body?["name"]?.ToString() ?? "";
            string building = body?["building"]?.ToString() ?? "";
            string roles = body?["authorizedRoles"]?.ToString() ?? "All Roles";
            string status = body?["status"]?.ToString() ?? "Online";

            int bldgId = 1;
            if (!string.IsNullOrEmpty(building))
            {
                object bObj = DbHelper.ExecuteScalar("SELECT BuildingId FROM tbl_Buildings WHERE LOWER(BuildingName) = LOWER(@name) LIMIT 1", new MySqlParameter("@name", building));
                if (bObj != null) bldgId = Convert.ToInt32(bObj);
            }

            if (string.IsNullOrEmpty(code)) code = "GATE-" + new Random().Next(110, 999);

            object existing = DbHelper.ExecuteScalar("SELECT GateId FROM tbl_Gates WHERE GateCode = @code LIMIT 1", new MySqlParameter("@code", code));
            if (existing != null)
            {
                DbHelper.ExecuteNonQuery("UPDATE tbl_Gates SET GateName = @name, BuildingId = @bId, AuthorizedRoles = @roles, Status = @status WHERE GateCode = @code",
                    new MySqlParameter("@name", name),
                    new MySqlParameter("@bId", bldgId),
                    new MySqlParameter("@roles", roles),
                    new MySqlParameter("@status", status),
                    new MySqlParameter("@code", code));
            }
            else
            {
                DbHelper.ExecuteNonQuery("INSERT INTO tbl_Gates (GateCode, GateName, BuildingId, AuthorizedRoles, Status) VALUES (@code, @name, @bId, @roles, @status)",
                    new MySqlParameter("@code", code),
                    new MySqlParameter("@name", name),
                    new MySqlParameter("@bId", bldgId),
                    new MySqlParameter("@roles", roles),
                    new MySqlParameter("@status", status));
            }

            SendJson(context, new { success = true, id = code });
        }

        private void HandleDeleteGate(HttpContext context, JObject body)
        {
            string code = body?["id"]?.ToString() ?? context.Request.QueryString["id"] ?? "";
            DbHelper.ExecuteNonQuery("DELETE FROM tbl_Gates WHERE GateCode = @code", new MySqlParameter("@code", code));
            SendJson(context, new { success = true });
        }
        #endregion

        #region Visitors
        private void HandleGetVisitors(HttpContext context)
        {
            string filter = context.Request.QueryString["filter"] ?? "";
            string sql = @"
                SELECT v.VisitorId, v.PassId AS id, v.FullName AS name, v.Email AS email, v.Phone AS phone, 
                       v.Company AS company, v.Purpose AS purpose, 
                       v.HostEmployeeId, COALESCE(e.FullName, 'Front Desk') AS host, 
                       v.DepartmentId, COALESCE(d.DepartmentName, 'General') AS department, 
                       DATE_FORMAT(v.VisitDate, '%Y-%m-%d') AS date, 
                       v.VisitTime AS time, v.Status AS status, 
                       COALESCE(v.PhotoUrl, 'https://placehold.co/150x150/2563eb/ffffff?text=VP') AS photo, 
                       COALESCE(v.IdProofUrl, 'https://placehold.co/400x250/2563eb/ffffff?text=Govt+ID') AS idProof, 
                       v.QrToken AS qrToken, 
                       v.EmailVerified AS emailVerified,
                       DATE_FORMAT(v.EntryTime, '%H:%i') AS entryTime, 
                       DATE_FORMAT(v.ExitTime, '%H:%i') AS exitTime,
                       DATE_FORMAT(v.CreatedAt, '%Y-%m-%d %H:%i') AS createdAt
                FROM tbl_Visitors v
                LEFT JOIN tbl_Employees e ON v.HostEmployeeId = e.EmployeeId
                LEFT JOIN tbl_Departments d ON v.DepartmentId = d.DepartmentId ";

            if (filter == "today")
            {
                sql += " WHERE v.VisitDate = CURDATE() ";
            }
            else if (filter == "upcoming")
            {
                sql += " WHERE v.VisitDate > CURDATE() ";
            }
            else if (filter == "inside")
            {
                sql += " WHERE v.Status IN ('Inside', 'Checked In') ";
            }
            else if (filter == "pending")
            {
                sql += " WHERE v.Status IN ('Pending', 'Pending Review', 'Under Verification', 'Pending Approval') ";
            }

            sql += " ORDER BY v.VisitorId DESC";

            DataTable dt = DbHelper.ExecuteQuery(sql);
            SendJson(context, dt);
        }

        private void HandleGetVisitorById(HttpContext context)
        {
            string id = context.Request.QueryString["id"] ?? "";
            string sql = @"
                SELECT v.VisitorId, v.PassId AS id, v.FullName AS name, v.Email AS email, v.Phone AS phone, 
                       v.Company AS company, v.Purpose AS purpose, 
                       v.HostEmployeeId, COALESCE(e.FullName, 'Front Desk') AS host, 
                       v.DepartmentId, COALESCE(d.DepartmentName, 'General') AS department, 
                       DATE_FORMAT(v.VisitDate, '%Y-%m-%d') AS date, 
                       v.VisitTime AS time, v.Status AS status, 
                       COALESCE(v.PhotoUrl, 'https://placehold.co/150x150/2563eb/ffffff?text=VP') AS photo, 
                       COALESCE(v.IdProofUrl, 'https://placehold.co/400x250/2563eb/ffffff?text=Govt+ID') AS idProof, 
                       v.QrToken AS qrToken, 
                       v.EmailVerified AS emailVerified,
                       DATE_FORMAT(v.EntryTime, '%H:%i') AS entryTime, 
                       DATE_FORMAT(v.ExitTime, '%H:%i') AS exitTime
                FROM tbl_Visitors v
                LEFT JOIN tbl_Employees e ON v.HostEmployeeId = e.EmployeeId
                LEFT JOIN tbl_Departments d ON v.DepartmentId = d.DepartmentId
                WHERE v.PassId = @id OR CAST(v.VisitorId AS CHAR) = @id
                LIMIT 1";

            DataTable dt = DbHelper.ExecuteQuery(sql, new MySqlParameter("@id", id));
            if (dt.Rows.Count > 0)
            {
                var row = dt.Rows[0];
                bool isStaff = context.Session?["Role"] != null;
                if (isStaff)
                {
                    SendJson(context, new { success = true, visitor = row });
                    return;
                }

                // Public lookup: redact sensitive PII (IdProofUrl, full email/phone) and gate QrToken
                string actualPassId = row["id"].ToString();
                string rawEmail = row["email"]?.ToString() ?? "";
                string rawPhone = row["phone"]?.ToString() ?? "";
                bool emailVerified = row["emailVerified"] != DBNull.Value && Convert.ToInt32(row["emailVerified"]) == 1;
                string suppliedEmail = context.Request.QueryString["email"] ?? "";
                bool ownsPass = context.Session?["MyPass_" + actualPassId] != null || (!string.IsNullOrEmpty(suppliedEmail) && string.Equals(suppliedEmail.Trim(), rawEmail, StringComparison.OrdinalIgnoreCase));

                string maskedEmail = rawEmail;
                int at = rawEmail.IndexOf('@');
                if (at > 2) maskedEmail = rawEmail.Substring(0, 2) + new string('*', at - 2) + rawEmail.Substring(at);

                string maskedPhone = rawPhone.Length > 4 ? new string('*', rawPhone.Length - 4) + rawPhone.Substring(rawPhone.Length - 4) : rawPhone;

                SendJson(context, new
                {
                    success = true,
                    visitor = new
                    {
                        id = actualPassId,
                        name = row["name"],
                        email = maskedEmail,
                        phone = maskedPhone,
                        company = row["company"],
                        purpose = row["purpose"],
                        host = row["host"],
                        department = row["department"],
                        date = row["date"],
                        time = row["time"],
                        status = row["status"],
                        photo = row["photo"],
                        emailVerified = emailVerified ? 1 : 0,
                        qrToken = (emailVerified && ownsPass) ? row["qrToken"] : null,
                        entryTime = row["entryTime"],
                        exitTime = row["exitTime"]
                    }
                });
            }
            else
            {
                SendJson(context, new { success = false, message = "Visitor not found" });
            }
        }

        private void HandleRegisterVisitor(HttpContext context, JObject body)
        {
            string name = body?["name"]?.ToString() ?? "";
            string email = body?["email"]?.ToString() ?? "";
            string phone = body?["phone"]?.ToString() ?? "";
            string company = body?["company"]?.ToString() ?? "";
            string purpose = body?["purpose"]?.ToString() ?? "General Meeting";
            string hostName = body?["host"]?.ToString() ?? "";
            string deptName = body?["department"]?.ToString() ?? "";
            string dateStr = body?["date"]?.ToString() ?? DateTime.Now.ToString("yyyy-MM-dd");
            string timeStr = body?["time"]?.ToString() ?? DateTime.Now.ToString("hh:mm tt");
            string requestedStatus = body?["status"]?.ToString() ?? "Pending Review";
            string staffRole = (context.Session?["Role"]?.ToString() ?? "").ToLower();
            bool isStaffCreator = staffRole == "admin" || staffRole.Contains("reception");
            // BUG-2 fix: Public registration must always start at 'Pending Review'
            string status = isStaffCreator ? requestedStatus : "Pending Review";
            string photo = body?["photo"]?.ToString();
            string idProof = body?["idProof"]?.ToString();

            // Find host
            int? hostId = null;
            if (!string.IsNullOrEmpty(hostName))
            {
                object hObj = DbHelper.ExecuteScalar("SELECT EmployeeId FROM tbl_Employees WHERE LOWER(FullName) LIKE LOWER(@h) LIMIT 1", new MySqlParameter("@h", "%" + hostName + "%"));
                if (hObj != null) hostId = Convert.ToInt32(hObj);
            }

            // Find dept
            int? deptId = null;
            if (!string.IsNullOrEmpty(deptName))
            {
                object dObj = DbHelper.ExecuteScalar("SELECT DepartmentId FROM tbl_Departments WHERE LOWER(DepartmentName) LIKE LOWER(@d) LIMIT 1", new MySqlParameter("@d", "%" + deptName + "%"));
                if (dObj != null) deptId = Convert.ToInt32(dObj);
            }

            // BUG-13 fix: Parse and normalize date server-side before duplicate check & insert
            if (!DateTime.TryParse(dateStr, out DateTime parsedDate))
            {
                parsedDate = DateTime.Today;
            }
            if (parsedDate.Date < DateTime.Today)
            {
                SendJson(context, new { success = false, message = "Visit date cannot be in the past." });
                return;
            }
            string normalizedDate = parsedDate.ToString("yyyy-MM-dd");

            // Duplicate active request check
            if (!string.IsNullOrWhiteSpace(email))
            {
                object dupCount = DbHelper.ExecuteScalar(
                    "SELECT COUNT(*) FROM tbl_Visitors WHERE LOWER(Email) = LOWER(@em) AND VisitDate = @vd AND Status IN ('Pending', 'Pending Review', 'Under Verification', 'Approved', 'Pass Generated', 'Inside')",
                    new MySqlParameter("@em", email.Trim()),
                    new MySqlParameter("@vd", normalizedDate));
                if (Convert.ToInt32(dupCount) > 0)
                {
                    SendJson(context, new { success = false, message = "An active visit request already exists for this email on the selected date." });
                    return;
                }
            }

            // Generate guaranteed unique Pass ID
            string passId = "";
            var rng = new Random();
            for (int attempt = 0; attempt < 10; attempt++)
            {
                string candidate = "VIS-2026-" + rng.Next(100000, 999999);
                object exists = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Visitors WHERE PassId = @pid", new MySqlParameter("@pid", candidate));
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

            string insert = @"
                INSERT INTO tbl_Visitors 
                (PassId, FullName, Email, Phone, Company, Purpose, HostEmployeeId, DepartmentId, VisitDate, VisitTime, Status, PhotoUrl, IdProofUrl, QrToken)
                VALUES 
                (@passId, @name, @email, @phone, @company, @purpose, @hostId, @deptId, @vDate, @vTime, @status, @photo, @idProof, @token)";

            DbHelper.ExecuteNonQuery(insert,
                new MySqlParameter("@passId", passId),
                new MySqlParameter("@name", name),
                new MySqlParameter("@email", email),
                new MySqlParameter("@phone", phone),
                new MySqlParameter("@company", company),
                new MySqlParameter("@purpose", purpose),
                new MySqlParameter("@hostId", (object)hostId ?? DBNull.Value),
                new MySqlParameter("@deptId", (object)deptId ?? DBNull.Value),
                new MySqlParameter("@vDate", normalizedDate),
                new MySqlParameter("@vTime", timeStr),
                new MySqlParameter("@status", status),
                new MySqlParameter("@photo", (object)photo ?? DBNull.Value),
                new MySqlParameter("@idProof", (object)idProof ?? DBNull.Value),
                new MySqlParameter("@token", qrToken));

            if (context.Session != null)
            {
                context.Session["MyPass_" + passId] = true;
            }

            SendJson(context, new { success = true, passId = passId, qrToken = qrToken, status = status, message = "Visitor pass registered successfully" });
        }

        private void HandleUpdateVisitorStatus(HttpContext context, JObject body)
        {
            string passId = body?["id"]?.ToString() ?? "";
            string newStatus = body?["status"]?.ToString() ?? "";
            string reason = body?["reason"]?.ToString();

            if (string.IsNullOrEmpty(passId) || string.IsNullOrEmpty(newStatus))
            {
                SendJson(context, new { success = false, message = "Pass ID and new status required" });
                return;
            }

            DbHelper.ExecuteNonQuery("UPDATE tbl_Visitors SET Status = @status, RejectionReason = COALESCE(@reason, RejectionReason) WHERE PassId = @id",
                new MySqlParameter("@status", newStatus),
                new MySqlParameter("@reason", (object)reason ?? DBNull.Value),
                new MySqlParameter("@id", passId));

            SendJson(context, new { success = true, message = "Status updated to " + newStatus });
        }

        private void HandleEditVisitor(HttpContext context, JObject body)
        {
            string passId = body?["id"]?.ToString() ?? "";
            string name = body?["name"]?.ToString() ?? "";
            string email = body?["email"]?.ToString();
            string phone = body?["phone"]?.ToString();
            string company = body?["company"]?.ToString() ?? "";
            string purpose = body?["purpose"]?.ToString();
            string host = body?["host"]?.ToString() ?? "";
            string dept = body?["department"]?.ToString() ?? "";
            string dateStr = body?["date"]?.ToString();
            string timeStr = body?["time"]?.ToString();
            string status = body?["status"]?.ToString() ?? "";

            if (string.IsNullOrWhiteSpace(passId))
            {
                SendJson(context, new { success = false, message = "Pass ID is required." });
                return;
            }

            int? hostId = null;
            if (!string.IsNullOrWhiteSpace(host))
            {
                object hObj = DbHelper.ExecuteScalar("SELECT EmployeeId FROM tbl_Employees WHERE LOWER(FullName) LIKE LOWER(@h) LIMIT 1", new MySqlParameter("@h", "%" + host.Trim() + "%"));
                if (hObj != null) hostId = Convert.ToInt32(hObj);
            }

            int? deptId = null;
            if (!string.IsNullOrWhiteSpace(dept))
            {
                object dObj = DbHelper.ExecuteScalar("SELECT DepartmentId FROM tbl_Departments WHERE LOWER(DepartmentName) LIKE LOWER(@d) LIMIT 1", new MySqlParameter("@d", "%" + dept.Trim() + "%"));
                if (dObj != null) deptId = Convert.ToInt32(dObj);
            }

            object normalizedDateObj = DBNull.Value;
            if (!string.IsNullOrWhiteSpace(dateStr) && DateTime.TryParse(dateStr, out DateTime parsed))
            {
                normalizedDateObj = parsed.ToString("yyyy-MM-dd");
            }

            string sql = @"
                UPDATE tbl_Visitors
                SET FullName = @name,
                    Email = COALESCE(@email, Email),
                    Phone = COALESCE(@phone, Phone),
                    Company = @company,
                    Purpose = COALESCE(@purpose, Purpose),
                    HostEmployeeId = COALESCE(@hid, HostEmployeeId),
                    DepartmentId = COALESCE(@did, DepartmentId),
                    VisitDate = COALESCE(@vdate, VisitDate),
                    VisitTime = COALESCE(@vtime, VisitTime),
                    Status = @status
                WHERE PassId = @id";

            DbHelper.ExecuteNonQuery(sql,
                new MySqlParameter("@name", name),
                new MySqlParameter("@email", (object)email ?? DBNull.Value),
                new MySqlParameter("@phone", (object)phone ?? DBNull.Value),
                new MySqlParameter("@company", company),
                new MySqlParameter("@purpose", (object)purpose ?? DBNull.Value),
                new MySqlParameter("@hid", (object)hostId ?? DBNull.Value),
                new MySqlParameter("@did", (object)deptId ?? DBNull.Value),
                new MySqlParameter("@vdate", normalizedDateObj),
                new MySqlParameter("@vtime", (object)timeStr ?? DBNull.Value),
                new MySqlParameter("@status", status),
                new MySqlParameter("@id", passId));

            SendJson(context, new { success = true, message = "Visitor updated successfully" });
        }

        private void HandleDeleteVisitor(HttpContext context, JObject body)
        {
            string passId = body?["id"]?.ToString() ?? "";
            if (string.IsNullOrWhiteSpace(passId))
            {
                SendJson(context, new { success = false, message = "Pass ID is required." });
                return;
            }

            DbHelper.ExecuteNonQuery("DELETE FROM tbl_Visitors WHERE PassId = @id OR CAST(VisitorId AS CHAR) = @id",
                new MySqlParameter("@id", passId.Trim()));

            SendJson(context, new { success = true, message = "Visitor deleted successfully" });
        }
        #endregion

        #region Security Gate & Scanner
        private void HandleVerifyPass(HttpContext context)
        {
            string token = context.Request.QueryString["token"] ?? context.Request.QueryString["id"] ?? "";

            // Check visitor
            string sql = @"
                SELECT v.VisitorId, v.PassId, v.FullName, v.Email, v.Phone, v.Company, v.Purpose, 
                       COALESCE(e.FullName, 'General') AS HostName, 
                       COALESCE(d.DepartmentName, 'Main Facility') AS DepartmentName, 
                       DATE_FORMAT(v.VisitDate, '%Y-%m-%d') AS VisitDate, v.VisitTime, v.Status,
                       v.PhotoUrl, v.IdProofUrl, v.QrToken
                FROM tbl_Visitors v
                LEFT JOIN tbl_Employees e ON v.HostEmployeeId = e.EmployeeId
                LEFT JOIN tbl_Departments d ON v.DepartmentId = d.DepartmentId
                WHERE UPPER(TRIM(v.PassId)) = UPPER(TRIM(@t)) 
                   OR UPPER(TRIM(COALESCE(v.QrToken, ''))) = UPPER(TRIM(@t)) 
                   OR CAST(v.VisitorId AS CHAR) = @t
                LIMIT 1";

            DataTable dt = DbHelper.ExecuteQuery(sql, new MySqlParameter("@t", token));
            if (dt.Rows.Count == 0)
            {
                SendJson(context, new { success = false, message = "Pass token not found or invalid" });
                return;
            }

            var row = dt.Rows[0];
            string passId = row["PassId"].ToString();
            string name = row["FullName"].ToString();

            // Check Blacklist!
            object blObj = DbHelper.ExecuteScalar(
                "SELECT Reason FROM tbl_Blacklist WHERE (PassId = @pid OR LOWER(VisitorName) = LOWER(@vname)) AND Status = 'Active' LIMIT 1",
                new MySqlParameter("@pid", passId),
                new MySqlParameter("@vname", name));

            bool isBlacklisted = (blObj != null);
            string blacklistReason = isBlacklisted ? blObj.ToString() : "";

            SendJson(context, new
            {
                success = true,
                visitor = row,
                isBlacklisted = isBlacklisted,
                blacklistReason = blacklistReason
            });
        }

        private void HandleGateCheckin(HttpContext context, JObject body)
        {
            string passId = (body?["passId"]?.ToString() ?? "").Trim();
            string officer = body?["officer"]?.ToString() ?? (context.Session?["FullName"]?.ToString() ?? "Security Officer");
            int gateId = int.TryParse(body?["gateId"]?.ToString(), out int g) ? g : 1;
            string remarks = body?["remarks"]?.ToString() ?? "Check-In verified via scanner";

            DataTable dt = DbHelper.ExecuteQuery(
                "SELECT VisitorId, PassId, FullName, Status, DATE_FORMAT(VisitDate, '%Y-%m-%d') AS VisitDate FROM tbl_Visitors WHERE UPPER(TRIM(PassId)) = UPPER(@pid) LIMIT 1",
                new MySqlParameter("@pid", passId));

            if (dt.Rows.Count == 0)
            {
                SendJson(context, new { success = false, message = "Pass ID not found." });
                return;
            }

            var row = dt.Rows[0];
            int visitorId = Convert.ToInt32(row["VisitorId"]);
            string actualPassId = row["PassId"].ToString();
            string fullName = row["FullName"].ToString();
            string currentStatus = row["Status"]?.ToString() ?? "";
            string visitDateStr = row["VisitDate"]?.ToString() ?? "";

            // 1. Blacklist enforcement (cannot be bypassed by manual entry)
            object blObj = DbHelper.ExecuteScalar(
                "SELECT Reason FROM tbl_Blacklist WHERE (PassId = @pid OR LOWER(VisitorName) = LOWER(@vname)) AND Status = 'Active' LIMIT 1",
                new MySqlParameter("@pid", actualPassId),
                new MySqlParameter("@vname", fullName));
            if (blObj != null)
            {
                SendJson(context, new { success = false, isBlacklisted = true, message = "BLACKLIST ALERT: Entry prohibited (" + blObj.ToString() + ")." });
                return;
            }

            // 2. Check if already inside
            if (currentStatus.Equals("Inside", StringComparison.OrdinalIgnoreCase) || currentStatus.Equals("Checked In", StringComparison.OrdinalIgnoreCase))
            {
                SendJson(context, new { success = false, message = "Visitor is already checked in inside the facility." });
                return;
            }

            // 3. Enforce approved / pass generated status
            if (!currentStatus.Equals("Approved", StringComparison.OrdinalIgnoreCase) && !currentStatus.Equals("Pass Generated", StringComparison.OrdinalIgnoreCase))
            {
                SendJson(context, new { success = false, message = "Entry denied: Pass status is '" + currentStatus + "' (must be Approved or Pass Generated)." });
                return;
            }

            // 4. Enforce visit date expiry
            if (DateTime.TryParse(visitDateStr, out DateTime vDate) && vDate.Date < DateTime.Today)
            {
                DbHelper.ExecuteNonQuery("UPDATE tbl_Visitors SET Status = 'Expired' WHERE VisitorId = @vid", new MySqlParameter("@vid", visitorId));
                SendJson(context, new { success = false, message = "Pass expired: Scheduled visit date (" + visitDateStr + ") has passed." });
                return;
            }

            // 5. Validate Gate ID exists
            object gateExists = DbHelper.ExecuteScalar("SELECT GateId FROM tbl_Gates WHERE GateId = @gid LIMIT 1", new MySqlParameter("@gid", gateId));
            if (gateExists == null)
            {
                object firstGate = DbHelper.ExecuteScalar("SELECT GateId FROM tbl_Gates ORDER BY GateId ASC LIMIT 1");
                gateId = firstGate != null ? Convert.ToInt32(firstGate) : 1;
            }

            // Update visitor status
            DbHelper.ExecuteNonQuery("UPDATE tbl_Visitors SET Status = 'Inside', EntryTime = NOW() WHERE VisitorId = @vid", new MySqlParameter("@vid", visitorId));

            // Log entry
            string ins = "INSERT INTO tbl_VisitorLogs (PassId, VisitorId, GateId, ScanType, VerifyingOfficer, Remarks) VALUES (@pid, @vid, @gid, 'Check-In', @off, @rem)";
            DbHelper.ExecuteNonQuery(ins,
                new MySqlParameter("@pid", actualPassId),
                new MySqlParameter("@vid", visitorId),
                new MySqlParameter("@gid", gateId),
                new MySqlParameter("@off", officer),
                new MySqlParameter("@rem", remarks));

            SendJson(context, new { success = true, message = "Check-In recorded successfully", status = "Inside" });
        }

        private void HandleGateCheckout(HttpContext context, JObject body)
        {
            string passId = (body?["passId"]?.ToString() ?? "").Trim();
            string officer = body?["officer"]?.ToString() ?? (context.Session?["FullName"]?.ToString() ?? "Security Officer");
            int gateId = int.TryParse(body?["gateId"]?.ToString(), out int g) ? g : 1;
            string remarks = body?["remarks"]?.ToString() ?? "Check-Out verified via scanner";

            DataTable dt = DbHelper.ExecuteQuery(
                "SELECT VisitorId, PassId, Status FROM tbl_Visitors WHERE UPPER(TRIM(PassId)) = UPPER(@pid) LIMIT 1",
                new MySqlParameter("@pid", passId));

            if (dt.Rows.Count == 0)
            {
                SendJson(context, new { success = false, message = "Pass ID not found." });
                return;
            }

            var row = dt.Rows[0];
            int visitorId = Convert.ToInt32(row["VisitorId"]);
            string actualPassId = row["PassId"].ToString();
            string currentStatus = row["Status"]?.ToString() ?? "";

            // Enforce exit rule: only visitors currently inside can exit
            if (!currentStatus.Equals("Inside", StringComparison.OrdinalIgnoreCase) && !currentStatus.Equals("Checked In", StringComparison.OrdinalIgnoreCase))
            {
                SendJson(context, new { success = false, message = "Exit denied: Visitor is not currently inside (status: '" + currentStatus + "')." });
                return;
            }

            // Validate Gate ID
            object gateExists = DbHelper.ExecuteScalar("SELECT GateId FROM tbl_Gates WHERE GateId = @gid LIMIT 1", new MySqlParameter("@gid", gateId));
            if (gateExists == null)
            {
                object firstGate = DbHelper.ExecuteScalar("SELECT GateId FROM tbl_Gates ORDER BY GateId ASC LIMIT 1");
                gateId = firstGate != null ? Convert.ToInt32(firstGate) : 1;
            }

            // Update visitor
            DbHelper.ExecuteNonQuery("UPDATE tbl_Visitors SET Status = 'Completed', ExitTime = NOW() WHERE VisitorId = @vid", new MySqlParameter("@vid", visitorId));

            // Log
            string ins = "INSERT INTO tbl_VisitorLogs (PassId, VisitorId, GateId, ScanType, VerifyingOfficer, Remarks) VALUES (@pid, @vid, @gid, 'Check-Out', @off, @rem)";
            DbHelper.ExecuteNonQuery(ins,
                new MySqlParameter("@pid", actualPassId),
                new MySqlParameter("@vid", visitorId),
                new MySqlParameter("@gid", gateId),
                new MySqlParameter("@off", officer),
                new MySqlParameter("@rem", remarks));

            SendJson(context, new { success = true, message = "Check-Out recorded successfully", status = "Completed" });
        }

        private void HandleGetLogs(HttpContext context)
        {
            string sql = @"
                SELECT l.LogId, l.PassId, COALESCE(v.FullName, 'Guest') AS VisitorName, 
                       COALESCE(v.Company, '-') AS Company, 
                       l.GateId, COALESCE(g.GateName, 'Main Gate') AS GateName, 
                       l.ScanType, 
                       DATE_FORMAT(l.ScanTimestamp, '%Y-%m-%d %H:%i:%s') AS ScanTimestamp, 
                       l.VerifyingOfficer, l.Remarks
                FROM tbl_VisitorLogs l
                LEFT JOIN tbl_Visitors v ON l.VisitorId = v.VisitorId
                LEFT JOIN tbl_Gates g ON l.GateId = g.GateId
                ORDER BY l.LogId DESC";

            DataTable dt = DbHelper.ExecuteQuery(sql);
            SendJson(context, dt);
        }
        #endregion

        #region Blacklist
        private void HandleGetBlacklist(HttpContext context)
        {
            string sql = @"
                SELECT BlacklistId AS id, PassId AS passId, VisitorName AS name, Reason AS reason, 
                       RiskLevel AS risk, EnforcedBy AS byUser, 
                       DATE_FORMAT(BannedDate, '%Y-%m-%d') AS date, Status AS status
                FROM tbl_Blacklist
                ORDER BY BlacklistId DESC";

            DataTable dt = DbHelper.ExecuteQuery(sql);
            SendJson(context, dt);
        }

        private void HandleAddBlacklist(HttpContext context, JObject body)
        {
            string passId = body?["passId"]?.ToString() ?? "VP-MANUAL";
            string name = body?["name"]?.ToString() ?? "";
            string reason = body?["reason"]?.ToString() ?? "Security Policy Infraction";
            string risk = body?["risk"]?.ToString() ?? "High";
            string enforcedBy = body?["enforcedBy"]?.ToString() ?? "Security Unit";

            string sql = "INSERT INTO tbl_Blacklist (PassId, VisitorName, Reason, RiskLevel, EnforcedBy) VALUES (@pid, @name, @reason, @risk, @enf)";
            DbHelper.ExecuteNonQuery(sql,
                new MySqlParameter("@pid", passId),
                new MySqlParameter("@name", name),
                new MySqlParameter("@reason", reason),
                new MySqlParameter("@risk", risk),
                new MySqlParameter("@enf", enforcedBy));

            SendJson(context, new { success = true, message = "Profile added to blacklist" });
        }

        private void HandleRevokeBlacklist(HttpContext context, JObject body)
        {
            string id = body?["id"]?.ToString() ?? context.Request.QueryString["id"] ?? "";
            DbHelper.ExecuteNonQuery("UPDATE tbl_Blacklist SET Status = 'Revoked' WHERE BlacklistId = @id OR PassId = @id", new MySqlParameter("@id", id));
            SendJson(context, new { success = true, message = "Blacklist status revoked" });
        }
        #endregion

        #region Incidents
        private void HandleGetIncidents(HttpContext context)
        {
            string sql = @"
                SELECT i.IncidentId, i.IncidentType, i.GateId, COALESCE(g.GateName, 'Campus Perimeter') AS GateName, 
                       DATE_FORMAT(i.IncidentDate, '%Y-%m-%d') AS IncidentDate, i.IncidentTime, 
                       i.Description, i.Severity, i.ReportedBy, 
                       DATE_FORMAT(i.CreatedAt, '%Y-%m-%d %H:%i') AS CreatedAt
                FROM tbl_IncidentReports i
                LEFT JOIN tbl_Gates g ON i.GateId = g.GateId
                ORDER BY i.IncidentId DESC";

            DataTable dt = DbHelper.ExecuteQuery(sql);
            SendJson(context, dt);
        }

        private void HandleSaveIncident(HttpContext context, JObject body)
        {
            string type = body?["type"]?.ToString() ?? "Security Observation";
            int gateId = Convert.ToInt32(body?["gateId"]?.ToString() ?? "1");
            string date = body?["date"]?.ToString() ?? DateTime.Now.ToString("yyyy-MM-dd");
            string time = body?["time"]?.ToString() ?? DateTime.Now.ToString("hh:mm tt");
            string desc = body?["description"]?.ToString() ?? "";
            string severity = body?["severity"]?.ToString() ?? "Medium";
            string reportedBy = body?["reportedBy"]?.ToString() ?? "Security Unit";

            string sql = @"
                INSERT INTO tbl_IncidentReports 
                (IncidentType, GateId, IncidentDate, IncidentTime, Description, Severity, ReportedBy)
                VALUES 
                (@type, @gid, @date, @time, @desc, @sev, @rep)";

            DbHelper.ExecuteNonQuery(sql,
                new MySqlParameter("@type", type),
                new MySqlParameter("@gid", gateId),
                new MySqlParameter("@date", date),
                new MySqlParameter("@time", time),
                new MySqlParameter("@desc", desc),
                new MySqlParameter("@sev", severity),
                new MySqlParameter("@rep", reportedBy));

            SendJson(context, new { success = true, message = "Incident report logged successfully" });
        }
        #endregion

        #region Dropdown Options
        private void HandleGetOptions(HttpContext context)
        {
            DataTable dtEmployees = DbHelper.ExecuteQuery("SELECT EmployeeId, EmployeeCode, FullName, DepartmentId FROM tbl_Employees WHERE Status = 'Active' ORDER BY FullName");
            DataTable dtDepartments = DbHelper.ExecuteQuery("SELECT DepartmentId, DepartmentCode, DepartmentName FROM tbl_Departments WHERE Status = 'Active' ORDER BY DepartmentName");
            DataTable dtGates = DbHelper.ExecuteQuery("SELECT GateId, GateCode, GateName FROM tbl_Gates WHERE Status = 'Online' ORDER BY GateName");
            DataTable dtBuildings = DbHelper.ExecuteQuery("SELECT BuildingId, BuildingCode, BuildingName FROM tbl_Buildings WHERE Status = 'Active' ORDER BY BuildingName");

            SendJson(context, new
            {
                success = true,
                employees = dtEmployees,
                departments = dtDepartments,
                gates = dtGates,
                buildings = dtBuildings
            });
        }
        #endregion

        #region Login
        private void HandleLogin(HttpContext context, JObject body)
        {
            string usernameOrEmail = body?["email"]?.ToString() ?? body?["username"]?.ToString() ?? "";
            string password = body?["password"]?.ToString() ?? "";

            string sql = @"
                SELECT u.UserId, u.Username, u.FullName, u.Email, u.PasswordHash, u.Status, r.RoleName 
                FROM tbl_Users u
                JOIN tbl_Roles r ON u.RoleId = r.RoleId
                WHERE LOWER(u.Email) = LOWER(@id) OR LOWER(u.Username) = LOWER(@id)
                LIMIT 1";

            DataTable dt = DbHelper.ExecuteQuery(sql, new MySqlParameter("@id", usernameOrEmail.Trim()));
            if (dt.Rows.Count > 0)
            {
                var row = dt.Rows[0];
                string dbPass = row["PasswordHash"].ToString();
                string status = row["Status"].ToString();

                if (status != "Active")
                {
                    SendJson(context, new { success = false, message = "Account is " + status });
                    return;
                }

                if (DbHelper.VerifyPassword(password, dbPass))
                {
                    string hashed = DbHelper.HashPassword(password);
                    if (dbPass != hashed)
                    {
                        DbHelper.ExecuteNonQuery("UPDATE tbl_Users SET PasswordHash = @h, LastLoginAt = NOW() WHERE UserId = @uid",
                            new MySqlParameter("@h", hashed),
                            new MySqlParameter("@uid", row["UserId"]));
                    }
                    else
                    {
                        DbHelper.ExecuteNonQuery("UPDATE tbl_Users SET LastLoginAt = NOW() WHERE UserId = @uid", new MySqlParameter("@uid", row["UserId"]));
                    }
                    string role = row["RoleName"].ToString().ToLower();
                    
                    context.Session["UserId"] = row["UserId"];
                    context.Session["Username"] = row["Username"].ToString();
                    context.Session["FullName"] = row["FullName"].ToString();
                    context.Session["Email"] = row["Email"].ToString();
                    context.Session["Role"] = role;

                    SendJson(context, new
                    {
                        success = true,
                        userId = row["UserId"],
                        username = row["Username"],
                        fullName = row["FullName"],
                        email = row["Email"],
                        role = role
                    });
                    return;
                }
            }

            SendJson(context, new { success = false, message = "Invalid email/username or password" });
        }

        private void HandleRegisterUser(HttpContext context, JObject body)
        {
            string fullName = body?["fullName"]?.ToString() ?? "";
            string email = (body?["email"]?.ToString() ?? "").Trim().ToLower();
            string username = (body?["username"]?.ToString() ?? "").Trim().ToLower();
            string password = body?["password"]?.ToString() ?? "";
            int roleId = body?["roleId"] != null ? Convert.ToInt32(body["roleId"]) : 2;
            // Prevent anonymous Admin self-registration via public API
            string activeSessionRole = (context.Session?["Role"]?.ToString() ?? "").ToLower();
            if (roleId == 1 && activeSessionRole != "admin")
            {
                roleId = 2; // Default to Receptionist
            }

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                SendJson(context, new { success = false, message = "Full name, email, username, and password are required." });
                return;
            }

            object emailCheck = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Users WHERE LOWER(Email) = LOWER(@email)", new MySqlParameter("@email", email));
            if (Convert.ToInt32(emailCheck) > 0)
            {
                SendJson(context, new { success = false, message = "An account with this email address already exists." });
                return;
            }

            object userCheck = DbHelper.ExecuteScalar("SELECT COUNT(*) FROM tbl_Users WHERE LOWER(Username) = LOWER(@uname)", new MySqlParameter("@uname", username));
            if (Convert.ToInt32(userCheck) > 0)
            {
                SendJson(context, new { success = false, message = "Username is already taken. Please choose another." });
                return;
            }

            string insert = @"
                INSERT INTO tbl_Users (Username, PasswordHash, FullName, Email, RoleId, Status, CreatedAt, LastLoginAt)
                VALUES (@uname, @pwd, @fullName, @email, @rid, 'Active', NOW(), NOW());
                SELECT LAST_INSERT_ID();";

            string hashedPwd = DbHelper.HashPassword(password);
            object newId = DbHelper.ExecuteScalar(insert,
                new MySqlParameter("@uname", username),
                new MySqlParameter("@pwd", hashedPwd),
                new MySqlParameter("@fullName", fullName),
                new MySqlParameter("@email", email),
                new MySqlParameter("@rid", roleId)
            );

            SendJson(context, new { success = true, userId = newId, message = "User registered successfully" });
        }
        #endregion

        #region Email Verification & QR Pass Email
        private void HandleSendEmailOtp(HttpContext context, JObject body)
        {
            string passId = body?["passId"]?.ToString() ?? body?["id"]?.ToString() ?? "";
            string callerEmail = (body?["email"]?.ToString() ?? "").Trim();
            if (string.IsNullOrWhiteSpace(passId))
            {
                SendJson(context, new { success = false, message = "Pass ID is required." });
                return;
            }

            DataTable dt = DbHelper.ExecuteQuery(
                "SELECT VisitorId, PassId, FullName, Email FROM tbl_Visitors WHERE PassId = @pid OR CAST(VisitorId AS CHAR) = @pid LIMIT 1",
                new MySqlParameter("@pid", passId.Trim()));

            if (dt.Rows.Count == 0)
            {
                SendJson(context, new { success = false, message = "Visitor record not found." });
                return;
            }

            var row = dt.Rows[0];
            int vid = Convert.ToInt32(row["VisitorId"]);
            string fullName = row["FullName"].ToString();
            string email = row["Email"].ToString();
            string actualPassId = row["PassId"].ToString();

            bool isStaff = context.Session?["Role"] != null;
            bool ownsPass = context.Session?["MyPass_" + actualPassId] != null
                || (!string.IsNullOrEmpty(callerEmail) && string.Equals(callerEmail, email, StringComparison.OrdinalIgnoreCase));

            if (!isStaff && !ownsPass)
            {
                context.Response.StatusCode = 403;
                SendJson(context, new { success = false, message = "Please provide your registered email address to request an OTP." });
                return;
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                SendJson(context, new { success = false, message = "No email address is registered for this visitor." });
                return;
            }

            string otp = new Random().Next(100000, 999999).ToString();

            DbHelper.ExecuteNonQuery(
                "UPDATE tbl_Visitors SET VerificationOtp = @otp, OtpExpiresAt = DATE_ADD(NOW(), INTERVAL 15 MINUTE) WHERE VisitorId = @vid",
                new MySqlParameter("@otp", otp),
                new MySqlParameter("@vid", vid));

            string html = $@"
                <div style='font-family:Inter,Arial,sans-serif;max-width:520px;margin:0 auto;padding:24px;border:1px solid #e2e8f0;border-radius:12px;'>
                    <h2 style='color:#2563eb;margin-top:0;'>SVPMS Email Verification</h2>
                    <p>Hello <strong>{HttpUtility.HtmlEncode(fullName)}</strong>,</p>
                    <p>Use the verification code below to verify your email and unlock your Digital QR Gate Pass (<strong>{HttpUtility.HtmlEncode(actualPassId)}</strong>):</p>
                    <div style='background:#f1f5f9;padding:16px;text-align:center;border-radius:8px;margin:20px 0;'>
                        <span style='font-size:28px;font-weight:700;letter-spacing:6px;color:#0f172a;'>{otp}</span>
                    </div>
                    <p style='color:#64748b;font-size:13px;'>This code expires in 15 minutes. Present your verified QR pass at the security gate upon arrival.</p>
                </div>";

            bool sent = EmailHelper.SendEmail(email, $"SVPMS Verification Code ({otp}) - Pass {actualPassId}", html, out string errMsg);

            // Mask email for UI display
            string masked = email;
            int atIdx = email.IndexOf('@');
            if (atIdx > 2)
            {
                masked = email.Substring(0, 2) + new string('*', atIdx - 2) + email.Substring(atIdx);
            }

            // BUG-1 fix: Never leak OTP in unauthenticated JSON responses
            string devHintOtp = (isStaff && context.Request.IsLocal && !sent) ? otp : null;

            SendJson(context, new
            {
                success = true,
                passId = actualPassId,
                email = masked,
                smtpSent = sent,
                demoOtp = devHintOtp,
                message = sent
                    ? $"Verification OTP sent to {masked}."
                    : (isStaff && context.Request.IsLocal
                        ? $"Verification OTP generated for {masked}. (Local staff dev code: {otp})"
                        : $"Verification OTP generated for {masked}. Check your inbox or App_Data/SentEmails.")
            });
        }

        private void HandleVerifyEmailOtp(HttpContext context, JObject body)
        {
            string passId = body?["passId"]?.ToString() ?? body?["id"]?.ToString() ?? "";
            string otp = (body?["otp"]?.ToString() ?? "").Trim();
            string callerEmail = (body?["email"]?.ToString() ?? "").Trim();

            if (string.IsNullOrWhiteSpace(passId) || string.IsNullOrWhiteSpace(otp))
            {
                SendJson(context, new { success = false, message = "Pass ID and 6-digit OTP are required." });
                return;
            }

            DataTable dt = DbHelper.ExecuteQuery(
                "SELECT VisitorId, PassId, Email, Status, QrToken, VerificationOtp, OtpExpiresAt FROM tbl_Visitors WHERE PassId = @pid OR CAST(VisitorId AS CHAR) = @pid LIMIT 1",
                new MySqlParameter("@pid", passId.Trim()));

            if (dt.Rows.Count == 0)
            {
                SendJson(context, new { success = false, message = "Visitor pass not found." });
                return;
            }

            var row = dt.Rows[0];
            int vid = Convert.ToInt32(row["VisitorId"]);
            string actualPassId = row["PassId"].ToString();
            string email = row["Email"]?.ToString() ?? "";
            string dbOtp = row["VerificationOtp"]?.ToString() ?? "";
            string status = row["Status"]?.ToString() ?? "";
            string qrToken = row["QrToken"]?.ToString() ?? actualPassId;

            bool isStaff = context.Session?["Role"] != null;
            bool ownsPass = context.Session?["MyPass_" + actualPassId] != null
                || (!string.IsNullOrEmpty(callerEmail) && string.Equals(callerEmail, email, StringComparison.OrdinalIgnoreCase));

            if (!isStaff && !ownsPass)
            {
                context.Response.StatusCode = 403;
                SendJson(context, new { success = false, message = "Unauthorized: Please confirm your registered email address." });
                return;
            }

            if (string.IsNullOrEmpty(dbOtp) || dbOtp != otp)
            {
                SendJson(context, new { success = false, verified = false, message = "Invalid verification code. Please check and try again." });
                return;
            }

            if (row["OtpExpiresAt"] != DBNull.Value && Convert.ToDateTime(row["OtpExpiresAt"]) < DateTime.Now)
            {
                SendJson(context, new { success = false, verified = false, message = "Verification code has expired. Please request a new OTP." });
                return;
            }

            string newStatus = status.Equals("Approved", StringComparison.OrdinalIgnoreCase) ? "Pass Generated" : status;

            DbHelper.ExecuteNonQuery(
                "UPDATE tbl_Visitors SET EmailVerified = 1, VerificationOtp = NULL, Status = @st WHERE VisitorId = @vid",
                new MySqlParameter("@st", newStatus),
                new MySqlParameter("@vid", vid));

            if (context.Session != null)
            {
                context.Session["MyPass_" + actualPassId] = true;
            }

            SendJson(context, new
            {
                success = true,
                verified = true,
                status = newStatus,
                qrToken = qrToken,
                message = "Email verified! Digital QR pass is now unlocked."
            });
        }

        private void HandleSendQrEmail(HttpContext context, JObject body)
        {
            string passId = body?["passId"]?.ToString() ?? body?["id"]?.ToString() ?? "";
            if (string.IsNullOrWhiteSpace(passId))
            {
                SendJson(context, new { success = false, message = "Pass ID is required." });
                return;
            }

            string sql = @"
                SELECT v.VisitorId, v.PassId, v.FullName, v.Email, v.Company, v.Purpose,
                       DATE_FORMAT(v.VisitDate, '%Y-%m-%d') AS VisitDate, v.VisitTime, v.Status, v.EmailVerified, v.QrToken,
                       COALESCE(e.FullName, 'Front Desk') AS HostName
                FROM tbl_Visitors v
                LEFT JOIN tbl_Employees e ON v.HostEmployeeId = e.EmployeeId
                WHERE v.PassId = @pid OR CAST(v.VisitorId AS CHAR) = @pid
                LIMIT 1";

            DataTable dt = DbHelper.ExecuteQuery(sql, new MySqlParameter("@pid", passId.Trim()));
            if (dt.Rows.Count == 0)
            {
                SendJson(context, new { success = false, message = "Visitor pass not found." });
                return;
            }

            var row = dt.Rows[0];
            string email = row["Email"].ToString();
            string fullName = row["FullName"].ToString();
            string actualPassId = row["PassId"].ToString();
            bool emailVerified = Convert.ToInt32(row["EmailVerified"]) == 1;

            if (!emailVerified)
            {
                SendJson(context, new { success = false, requiresVerification = true, message = "Please verify the visitor email via OTP before sending the QR pass." });
                return;
            }

            string html = $@"
                <div style='font-family:Inter,Arial,sans-serif;max-width:540px;margin:0 auto;padding:24px;border:1px solid #cbd5e1;border-radius:12px;'>
                    <div style='background:#2563eb;color:#fff;padding:16px 20px;border-radius:8px 8px 0 0;'>
                        <h2 style='margin:0;font-size:18px;'>SVPMS &bull; DIGITAL VISITOR PASS</h2>
                    </div>
                    <div style='padding:20px;background:#ffffff;'>
                        <p>Hello <strong>{HttpUtility.HtmlEncode(fullName)}</strong>,</p>
                        <p>Your visitor pass has been verified and generated. Present your Pass ID or QR code at the security checkpoint upon arrival.</p>
                        <table style='width:100%;border-collapse:collapse;margin:16px 0;font-size:14px;'>
                            <tr><td style='padding:6px 0;color:#64748b;'>Pass Reference:</td><td style='font-weight:700;color:#2563eb;'>{HttpUtility.HtmlEncode(actualPassId)}</td></tr>
                            <tr><td style='padding:6px 0;color:#64748b;'>Host Employee:</td><td>{HttpUtility.HtmlEncode(row["HostName"].ToString())}</td></tr>
                            <tr><td style='padding:6px 0;color:#64748b;'>Visit Date:</td><td>{HttpUtility.HtmlEncode(row["VisitDate"].ToString())} at {HttpUtility.HtmlEncode(row["VisitTime"].ToString())}</td></tr>
                            <tr><td style='padding:6px 0;color:#64748b;'>Purpose:</td><td>{HttpUtility.HtmlEncode(row["Purpose"].ToString())}</td></tr>
                            <tr><td style='padding:6px 0;color:#64748b;'>Security Token:</td><td><code>{HttpUtility.HtmlEncode(row["QrToken"].ToString())}</code></td></tr>
                        </table>
                    </div>
                </div>";

            bool sent = EmailHelper.SendEmail(email, $"Your SVPMS Digital QR Pass - {actualPassId}", html, out string errMsg);

            SendJson(context, new
            {
                success = true,
                smtpSent = sent,
                message = sent
                    ? $"Digital QR Pass emailed to {email}."
                    : $"QR Pass email archived locally for {email} (configure SMTP in Web.config to send live emails)."
            });
        }
        #endregion

        private void SendJson(HttpContext context, object data)
        {
            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
            context.Response.Write(json);
        }
    }
}
