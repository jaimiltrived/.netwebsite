using System;
using System.Web.UI;

namespace main.site
{
    public partial class PortalMaster : MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            string currentPath = Request.AppRelativeCurrentExecutionFilePath.ToLower();

            // Enforce server-side authentication on all protected portal routes
            if (Session["Role"] == null)
            {
                if (currentPath.Contains("/admin/") || currentPath.Contains("/receptionist/") || currentPath.Contains("/security/"))
                {
                    Response.Redirect("~/login.aspx", true);
                    return;
                }
                return;
            }

            string role = Session["Role"].ToString().ToLower();

            if (currentPath.Contains("/admin/") && role != "admin")
            {
                Response.Redirect("~/403.aspx", true);
            }
            else if (currentPath.Contains("/receptionist/") && role != "receptionist" && role != "host" && role != "admin")
            {
                Response.Redirect("~/403.aspx", true);
            }
            else if (currentPath.Contains("/security/") && role != "security" && role != "admin")
            {
                Response.Redirect("~/403.aspx", true);
            }
        }
    }
}
