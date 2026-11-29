using System;
using System.Data;
using System.Web.UI;
using MySqlConnector;

namespace main.site
{
    public partial class Login : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                lblError.Visible = false;
            }
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            lblError.Visible = false;

            if (Page.IsValid)
            {
                string input = txtEmail.Text.Trim();
                string pass = txtPassword.Text;

                try
                {
                    string sql = @"
                        SELECT u.UserId, u.Username, u.FullName, u.Email, u.PasswordHash, u.Status, r.RoleName 
                        FROM tbl_Users u
                        JOIN tbl_Roles r ON u.RoleId = r.RoleId
                        WHERE LOWER(u.Email) = LOWER(@input) OR LOWER(u.Username) = LOWER(@input)
                        LIMIT 1";

                    DataTable dt = DbHelper.ExecuteQuery(sql, new MySqlParameter("@input", input));

                    if (dt.Rows.Count > 0)
                    {
                        var row = dt.Rows[0];
                        string dbPass = row["PasswordHash"].ToString();
                        string status = row["Status"].ToString();
                        string roleName = row["RoleName"].ToString();
                        string fullName = row["FullName"].ToString();
                        string email = row["Email"].ToString();
                        string username = row["Username"].ToString();

                        if (status != "Active")
                        {
                            lblError.Text = "Your account status is '" + status + "'. Please contact administrator.";
                            lblError.Visible = true;
                            return;
                        }

                        if (DbHelper.VerifyPassword(pass, dbPass))
                        {
                            // Auto-upgrade legacy plaintext password to SHA-256 hash
                            string hashed = DbHelper.HashPassword(pass);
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

                            string roleLower = roleName.ToLower();
                            Session["UserId"] = row["UserId"];
                            Session["Username"] = username;
                            Session["FullName"] = fullName;
                            Session["Email"] = email;
                            Session["Role"] = roleLower;

                            string redirectPage = "admin/dashboard.aspx";
                            if (roleLower.Contains("reception") || roleLower.Contains("host")) redirectPage = "receptionist/dashboard.aspx";
                            else if (roleLower.Contains("security")) redirectPage = "security/dashboard.aspx";

                            string script = string.Format(
                                "localStorage.setItem('svpms_logged_in','true');" +
                                "localStorage.setItem('svpms_role','{0}');" +
                                "localStorage.setItem('svpms_name','{1}');" +
                                "localStorage.setItem('svpms_email','{2}');" +
                                "localStorage.setItem('svpms_username','{3}');" +
                                "window.location.href='{4}';",
                                roleLower,
                                fullName.Replace("'", "\\'"),
                                email.Replace("'", "\\'"),
                                username.Replace("'", "\\'"),
                                redirectPage
                            );

                            ClientScript.RegisterStartupScript(this.GetType(), "authRedirect", script, true);
                            return;
                        }
                        else
                        {
                            lblError.Text = "Incorrect password. Please try again.";
                            lblError.Visible = true;
                            return;
                        }
                    }

                    lblError.Text = "No user found with the email or username '" + input + "'.";
                    lblError.Visible = true;
                }
                catch (Exception ex)
                {
                    lblError.Text = "Database authentication error: " + ex.Message;
                    lblError.Visible = true;
                }
            }
        }
    }
}
