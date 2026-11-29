<%@ Page Title="Register - Smart Visitor Pass Management System" Language="C#" MasterPageFile="~/Auth.Master" AutoEventWireup="true" CodeBehind="register.aspx.cs" Inherits="main.site.Register" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
<style>
        body {
            font-family: 'Inter', sans-serif;
            background-color: var(--bg-primary);
        }

        .split-left {
            background: radial-gradient(circle at 20% 30%, rgba(37, 99, 235, 0.95) 0%, rgba(79, 70, 229, 0.98) 100%);
            color: #FFFFFF;
            min-height: 100vh;
            display: flex;
            flex-direction: column;
            justify-content: space-between;
            padding: 60px 48px;
            position: relative;
            overflow: hidden;
        }

        .grid-overlay {
            position: absolute;
            top: 0; left: 0; right: 0; bottom: 0;
            background-image: linear-gradient(rgba(255, 255, 255, 0.05) 1px, transparent 1px),
                              linear-gradient(90deg, rgba(255, 255, 255, 0.05) 1px, transparent 1px);
            background-size: 32px 32px;
            mask-image: radial-gradient(circle at 20% 30%, black, transparent 80%);
            pointer-events: none;
            z-index: 1;
        }

        .split-left-content {
            position: relative;
            z-index: 2;
        }

        .preview-pass-mockup {
            background-color: rgba(255, 255, 255, 0.08);
            border: 1px solid rgba(255, 255, 255, 0.15);
            backdrop-filter: blur(12px);
            border-radius: 16px;
            padding: 24px;
            box-shadow: 0 20px 40px rgba(0, 0, 0, 0.15);
            max-width: 320px;
            margin: 40px 0;
        }

        .split-right {
            min-height: 100vh;
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 48px 24px;
            background-color: var(--bg-primary);
        }

        .register-card {
            width: 100%;
            max-width: 480px;
        }

        .form-control-premium {
            border-radius: 10px;
            border: 1px solid var(--border-color);
            transition: all 0.25s ease;
        }

        .form-control-premium:focus {
            border-color: var(--primary);
            box-shadow: 0 0 0 4px rgba(37, 99, 235, 0.1);
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid p-0">
    <div class="row g-0">
        <!-- Left Side - Branding & Vector Grid Visuals -->
        <div class="col-lg-6 d-none d-lg-flex split-left">
            <div class="grid-overlay"></div>
            
            <div class="split-left-content" data-aos="fade-down">
                <a class="d-flex align-items-center gap-2 text-white text-decoration-none" href="index.aspx">
                    <i class="bi bi-shield-check fs-2"></i>
                    <span class="fs-4 text-bold tracking-wider">SVPMS</span>
                </a>
            </div>

            <div class="split-left-content my-auto text-start" data-aos="zoom-in" data-aos-delay="100">
                <h1 class="text-extrabold mb-3 display-4" style="line-height: 1.1;">Staff & Officer Onboarding</h1>
                <p class="fs-6 text-white text-opacity-75 mb-4" style="max-width: 460px;">
                    Register your official account to manage campus visitors, handle checkpoint security gate approvals, and generate digital access badges.
                </p>

                <!-- Preview Feature List -->
                <div class="preview-pass-mockup">
                    <div class="d-flex align-items-center gap-3 mb-3">
                        <i class="bi bi-person-badge text-primary fs-3"></i>
                        <div>
                            <h6 class="text-bold text-white mb-0">Role-Based Gateways</h6>
                            <small class="text-white text-opacity-60">Admin, Reception, Security & Host</small>
                        </div>
                    </div>
                    <div class="d-flex align-items-center gap-3">
                        <i class="bi bi-qr-code text-success fs-3"></i>
                        <div>
                            <h6 class="text-bold text-white mb-0">Live MySQL Synchronization</h6>
                            <small class="text-white text-opacity-60">Instant database credential binding</small>
                        </div>
                    </div>
                </div>
            </div>

            <div class="split-left-content fs-8 text-white text-opacity-40" data-aos="fade-up" data-aos-delay="200">
                <span>SVPMS Secure Portal &bull; Enterprise Standard Design</span>
            </div>
        </div>

        <!-- Right Side - Humanist Registration Form -->
        <div class="col-lg-6 split-right">
            <div class="register-card" data-aos="fade-left">
                <!-- Mobile Logo Header -->
                <div class="d-flex d-lg-none align-items-center gap-2 mb-4">
                    <i class="bi bi-shield-check text-primary fs-3"></i>
                    <span class="fs-4 text-bold text-color-primary">SVPMS</span>
                </div>

                <div class="mb-4">
                    <h2 class="text-bold text-color-primary">Create an account</h2>
                    <p class="text-color-secondary mb-0">Register with your real credentials to access SVPMS.</p>
                </div>

                <div id="register-form-wrapper">
                    <asp:ValidationSummary ID="vsRegister" runat="server" CssClass="alert alert-danger py-2 px-3 fs-8 mb-3" DisplayMode="BulletList" HeaderText="Please correct the following errors:" ValidationGroup="RegisterGroup" />
                    
                    <asp:Label ID="lblError" runat="server" CssClass="alert alert-danger py-2 px-3 fs-8 mb-3 d-block" Visible="false" />
                    <asp:Label ID="lblSuccess" runat="server" CssClass="alert alert-success py-2 px-3 fs-8 mb-3 d-block" Visible="false" />

                    <!-- Full Name Field -->
                    <div class="mb-3 text-start">
                        <label class="form-label-premium" for="<%= txtFullName.ClientID %>">Full Name <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtFullName" runat="server" CssClass="form-control form-control-premium" placeholder="e.g. Rahul Sharma" ValidationGroup="RegisterGroup" />
                        <asp:RequiredFieldValidator ID="rfvFullName" runat="server" ControlToValidate="txtFullName" ErrorMessage="Full name is required." CssClass="validator-error" Display="Dynamic" SetFocusOnError="True" ValidationGroup="RegisterGroup" />
                    </div>

                    <!-- Email Field -->
                    <div class="mb-3 text-start">
                        <label class="form-label-premium" for="<%= txtEmail.ClientID %>">Email Address <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control form-control-premium" TextMode="Email" placeholder="e.g. rahul@college.edu" ValidationGroup="RegisterGroup" />
                        <asp:RequiredFieldValidator ID="rfvEmail" runat="server" ControlToValidate="txtEmail" ErrorMessage="Email address is required." CssClass="validator-error" Display="Dynamic" SetFocusOnError="True" ValidationGroup="RegisterGroup" />
                        <asp:RegularExpressionValidator ID="revEmail" runat="server" ControlToValidate="txtEmail" ValidationExpression="^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$" ErrorMessage="Please enter a valid email address." CssClass="validator-error" Display="Dynamic" SetFocusOnError="True" ValidationGroup="RegisterGroup" />
                    </div>

                    <!-- Username Field -->
                    <div class="mb-3 text-start">
                        <label class="form-label-premium" for="<%= txtUsername.ClientID %>">Username <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtUsername" runat="server" CssClass="form-control form-control-premium" placeholder="e.g. rahul123" ValidationGroup="RegisterGroup" />
                        <asp:RequiredFieldValidator ID="rfvUsername" runat="server" ControlToValidate="txtUsername" ErrorMessage="Username is required." CssClass="validator-error" Display="Dynamic" SetFocusOnError="True" ValidationGroup="RegisterGroup" />
                        <asp:RegularExpressionValidator ID="revUsername" runat="server" ControlToValidate="txtUsername" ValidationExpression="^[a-zA-Z0-9_]{3,30}$" ErrorMessage="Username must be 3-30 characters (letters, numbers, underscore)." CssClass="validator-error" Display="Dynamic" SetFocusOnError="True" ValidationGroup="RegisterGroup" />
                    </div>

                    <!-- Role Dropdown -->
                    <div class="mb-3 text-start">
                        <label class="form-label-premium" for="<%= ddlRole.ClientID %>">System Role <span class="text-danger">*</span></label>
                        <asp:DropDownList ID="ddlRole" runat="server" CssClass="form-select form-control-premium" ValidationGroup="RegisterGroup">
                            <asp:ListItem Value="2" Text="Receptionist (Front Desk Operations)" Selected="True" />
                            <asp:ListItem Value="3" Text="Security Officer (Gate & Scanner Verification)" />
                            <asp:ListItem Value="1" Text="Administrator (Full System Control)" />
                            <asp:ListItem Value="4" Text="Employee Host (Pre-approvals & Visits)" />
                        </asp:DropDownList>
                    </div>

                    <!-- Password Field -->
                    <div class="mb-3 position-relative text-start">
                        <label class="form-label-premium" for="<%= txtPassword.ClientID %>">Password <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control form-control-premium" TextMode="Password" placeholder="Minimum 6 characters" ValidationGroup="RegisterGroup" />
                        <button type="button" class="btn btn-link position-absolute text-color-muted border-0 p-0" id="btn-toggle-pwd" style="right: 16px; top: 38px; z-index: 10;">
                            <i class="bi bi-eye-slash fs-5"></i>
                        </button>
                        <asp:RequiredFieldValidator ID="rfvPassword" runat="server" ControlToValidate="txtPassword" ErrorMessage="Password is required." CssClass="validator-error" Display="Dynamic" SetFocusOnError="True" ValidationGroup="RegisterGroup" />
                        <asp:RegularExpressionValidator ID="revPassword" runat="server" ControlToValidate="txtPassword" ValidationExpression="^.{6,}$" ErrorMessage="Password must be at least 6 characters." CssClass="validator-error" Display="Dynamic" SetFocusOnError="True" ValidationGroup="RegisterGroup" />
                    </div>

                    <!-- Confirm Password Field -->
                    <div class="mb-3 text-start">
                        <label class="form-label-premium" for="<%= txtConfirmPassword.ClientID %>">Confirm Password <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtConfirmPassword" runat="server" CssClass="form-control form-control-premium" TextMode="Password" placeholder="Re-enter your password" ValidationGroup="RegisterGroup" />
                        <asp:RequiredFieldValidator ID="rfvConfirmPassword" runat="server" ControlToValidate="txtConfirmPassword" ErrorMessage="Please confirm your password." CssClass="validator-error" Display="Dynamic" SetFocusOnError="True" ValidationGroup="RegisterGroup" />
                        <asp:CompareValidator ID="cvPassword" runat="server" ControlToValidate="txtConfirmPassword" ControlToCompare="txtPassword" ErrorMessage="Passwords do not match." CssClass="validator-error" Display="Dynamic" SetFocusOnError="True" ValidationGroup="RegisterGroup" />
                    </div>

                    <!-- Organization Staff Invite Code -->
                    <div class="mb-4 text-start">
                        <label class="form-label-premium" for="<%= txtInviteCode.ClientID %>">Staff Invite Code <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtInviteCode" runat="server" CssClass="form-control form-control-premium" placeholder="Enter organization invite code (e.g. SVPMS-2026)" ValidationGroup="RegisterGroup" />
                        <asp:RequiredFieldValidator ID="rfvInviteCode" runat="server" ControlToValidate="txtInviteCode" ErrorMessage="Organization invite code is required for staff onboarding." CssClass="validator-error" Display="Dynamic" SetFocusOnError="True" ValidationGroup="RegisterGroup" />
                    </div>

                    <!-- Submit Button -->
                    <asp:Button ID="btnRegister" runat="server" Text="Create Account" CssClass="btn btn-primary w-100 py-3 mb-4 text-semibold" ValidationGroup="RegisterGroup" OnClick="btnRegister_Click" />
                </div>

                <div class="text-center mt-2">
                    <span class="text-color-secondary fs-7">Already have an account?</span>
                    <a href="login.aspx" class="text-primary text-bold fs-7 text-decoration-none ms-1">Sign In here</a>
                </div>
            </div>
        </div>
    </div>
</div>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="ScriptsContent" runat="server">
<script>
    // Toggle password eye icon
    const btnToggle = document.getElementById('btn-toggle-pwd');
    if (btnToggle) {
        btnToggle.addEventListener('click', () => {
            const pwdInput = document.getElementById('<%= txtPassword.ClientID %>');
            const confirmInput = document.getElementById('<%= txtConfirmPassword.ClientID %>');
            if (pwdInput) {
                const isPass = pwdInput.type === 'password';
                pwdInput.type = isPass ? 'text' : 'password';
                if (confirmInput) confirmInput.type = isPass ? 'text' : 'password';
                btnToggle.innerHTML = isPass ? '<i class="bi bi-eye fs-5"></i>' : '<i class="bi bi-eye-slash fs-5"></i>';
            }
        });
    }
</script>
</asp:Content>