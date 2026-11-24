using System;
using System.Web.UI;

namespace main.site
{
    public partial class PortalMaster : MasterPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            string currentPath = Request.AppRelativeCurrentExecutionFilePath.ToLower();

            // If session role is present, check authorization
            if (Session["Role"] != null)
            {
                string role = Session["Role"].ToString().ToLower();

                if (currentPath.Contains("/admin/") && role != "admin")
                {
                    Response.Redirect("~/403.aspx");
                }
                else if (currentPath.Contains("/receptionist/") && role != "receptionist" && role != "admin")
                {
                    Response.Redirect("~/403.aspx");
                }
                else if (currentPath.Contains("/security/") && role != "security" && role != "admin")
                {
                    Response.Redirect("~/403.aspx");
                }
            }
        }
    }
}
