using System;
using System.Web;
using System.Web.UI;

namespace main.site
{
    public partial class ReceptionistUpcomingVisitors : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                DbHelper.PopulateVisitorDropdowns(addVisHost, addVisDept);
                if (string.IsNullOrWhiteSpace(addVisDate.Text))
                {
                    addVisDate.Text = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd");
                }
            }
        }

        protected void btnAddVisitor_Click(object sender, EventArgs e)
        {
            string passId, message;
            bool ok = DbHelper.InsertVisitorDirect(
                addVisName.Text,
                addVisEmail.Text,
                addVisPhone.Text,
                addVisCompany.Text,
                addVisHost.SelectedValue,
                addVisDept.SelectedValue,
                addVisDate.Text,
                addVisTime.Text,
                addVisStatus.SelectedValue,
                addVisPurpose.Text,
                out passId,
                out message);

            string safeMsg = HttpUtility.JavaScriptStringEncode(message);
            if (ok)
            {
                addVisName.Text = "";
                addVisEmail.Text = "";
                addVisPhone.Text = "";
                addVisCompany.Text = "";
                addVisPurpose.Text = "";
                addVisDate.Text = DateTime.Today.AddDays(1).ToString("yyyy-MM-dd");
                addVisTime.Text = "10:00 AM";

                string script = $@"
                    document.addEventListener('DOMContentLoaded', function () {{
                        if (typeof Swal !== 'undefined') {{
                            Swal.fire('Saved!', '{safeMsg}', 'success');
                        }}
                    }});";
                ClientScript.RegisterStartupScript(this.GetType(), "AddUpcomingResult", script, true);
            }
            else
            {
                string script = $@"
                    document.addEventListener('DOMContentLoaded', function () {{
                        var modalEl = document.getElementById('addVisitorModal');
                        if (modalEl && typeof bootstrap !== 'undefined') {{
                            (bootstrap.Modal.getInstance(modalEl) || new bootstrap.Modal(modalEl)).show();
                        }}
                        if (typeof Swal !== 'undefined') {{
                            Swal.fire('Database Error', '{safeMsg}', 'error');
                        }}
                    }});";
                ClientScript.RegisterStartupScript(this.GetType(), "AddUpcomingResult", script, true);
            }
        }
    }
}
