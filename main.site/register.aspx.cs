using System;
using System.Data;
using System.Web.UI;
using MySqlConnector;

namespace main.site
{
    public partial class Register : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                lblError.Visible = false;
                lblSuccess.Visible = false;

                try
                {
                    DataTable dtRoles = DbHelper.ExecuteQuery("SELECT RoleId, RoleName FROM tbl_Roles ORDER BY RoleId");
                    if (dtRoles.Rows.Count > 0)
                    {
                        ddlRole.DataSource = dtRoles;
                        ddlRole.DataTextField = "RoleName";
                        ddlRole.DataValueField = "RoleId";
                        ddlRole.DataBind();

                        // Default to Receptionist (2) if present
                        var item = ddlRole.Items.FindByValue("2");
                        if (item != null) item.Selected = true;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("Error loading roles: " + ex.Message);
                }
            }
        }

        protected void btnRegister_Click(object sender, EventArgs e)
        {
            lblError.Visible = false;
            lblSuccess.Visible = false;

            if (Page.IsValid)
            {
                string fullName = txtFullName.Text.Trim();
                string email = txtEmail.Text.Trim().ToLower();
                string username = txtUsername.Text.Trim().ToLower();
                string password = txtPassword.Text;
                int roleId = Convert.ToInt32(ddlRole.SelectedValue);

                // BUG-5 fix: Require Admin session or valid StaffInviteCode; block public Admin creation
                string activeRole = (Session["Role"]?.ToString() ?? "").ToLower();
                string expectedInvite = System.Configuration.ConfigurationManager.AppSettings["StaffInviteCode"] ?? "SVPMS-2026";
                string enteredInvite = txtInviteCode.Text.Trim();

                if (activeRole != "admin" && !string.Equals(enteredInvite, expectedInvite, StringComparison.Ordinal))
                {
                    lblError.Text = "Invalid staff invite code. Contact your organization administrator.";
                    lblError.Visible = true;
                    return;
                }
                if (roleId == 1 && activeRole != "admin")
                {
                    lblError.Text = "Administrator accounts can only be created by an existing Admin.";
                    lblError.Visible = true;
                    return;
                }

                try
                {
                    // 1. Check if email already registered
                    string checkEmailSql = "SELECT COUNT(*) FROM tbl_Users WHERE LOWER(Email) = LOWER(@email)";
                    object emailCountObj = DbHelper.ExecuteScalar(checkEmailSql, new MySqlParameter("@email", email));
                    if (Convert.ToInt32(emailCountObj) > 0)
                    {
                        lblError.Text = "An account with this email address already exists. Please sign in or use another email.";
                        lblError.Visible = true;
                        return;
                    }

                    // 2. Check if username already taken
                    string checkUserSql = "SELECT COUNT(*) FROM tbl_Users WHERE LOWER(Username) = LOWER(@uname)";
                    object userCountObj = DbHelper.ExecuteScalar(checkUserSql, new MySqlParameter("@uname", username));
                    if (Convert.ToInt32(userCountObj) > 0)
                    {
                        lblError.Text = "The username '" + username + "' is already taken. Please choose another username.";
                        lblError.Visible = true;
                        return;
                    }

                    // 3. Insert real user into tbl_Users in MySQL 'dotnet' database with hashed password
                    string hashedPwd = DbHelper.HashPassword(password);
                    string insertSql = @"
                        INSERT INTO tbl_Users (Username, PasswordHash, FullName, Email, RoleId, Status, CreatedAt, LastLoginAt)
                        VALUES (@uname, @pwd, @fullName, @email, @rid, 'Active', NOW(), NOW());
                        SELECT LAST_INSERT_ID();";

                    object newUserIdObj = DbHelper.ExecuteScalar(insertSql,
                        new MySqlParameter("@uname", username),
                        new MySqlParameter("@pwd", hashedPwd),
                        new MySqlParameter("@fullName", fullName),
                        new MySqlParameter("@email", email),
                        new MySqlParameter("@rid", roleId)
                    );

                    int newUserId = Convert.ToInt32(newUserIdObj);

                    // 4. Determine dashboard destination by role
                    string roleName = ddlRole.SelectedItem != null ? ddlRole.SelectedItem.Text : "Receptionist";
                    string roleLower = roleName.ToLower();

                    string redirectPage = "admin/dashboard.aspx";
                    if (roleLower.Contains("reception") || roleLower.Contains("host"))
                    {
                        redirectPage = "receptionist/dashboard.aspx";
                    }
                    else if (roleLower.Contains("security"))
                    {
                        redirectPage = "security/dashboard.aspx";
                    }

                    // 5. Initialize active Session
                    Session["UserId"] = newUserId;
                    Session["Username"] = username;
                    Session["FullName"] = fullName;
                    Session["Email"] = email;
                    Session["Role"] = roleLower;

                    // 6. Set client localStorage and redirect to dashboard
                    string script = string.Format(
                        "localStorage.setItem('svpms_logged_in','true');" +
                        "localStorage.setItem('svpms_role','{0}');" +
                        "localStorage.setItem('svpms_name','{1}');" +
                        "localStorage.setItem('svpms_email','{2}');" +
                        "localStorage.setItem('svpms_username','{3}');" +
                        "Swal.fire({{" +
                        "  title: 'Registration Successful!'," +
                        "  text: 'Account created for {1} as {4}. Redirecting to your dashboard...'," +
                        "  icon: 'success'," +
                        "  timer: 2000," +
                        "  showConfirmButton: false" +
                        "}}).then(function() {{" +
                        "  window.location.href = '{5}';" +
                        "}});",
                        roleLower,
                        fullName.Replace("'", "\\'"),
                        email.Replace("'", "\\'"),
                        username.Replace("'", "\\'"),
                        roleName.Replace("'", "\\'"),
                        redirectPage
                    );

                    ClientScript.RegisterStartupScript(this.GetType(), "regRedirect", script, true);
                }
                catch (Exception ex)
                {
                    lblError.Text = "Database registration error: " + ex.Message;
                    lblError.Visible = true;
                }
            }
        }
    }
}
