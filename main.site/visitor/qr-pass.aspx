<%@ Page Title="Digital QR Pass" Language="C#" MasterPageFile="~/Visitor.Master" AutoEventWireup="true" CodeBehind="qr-pass.aspx.cs" Inherits="main.site.VisitorQrPass" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<!-- Main Content QR pass -->
    <main class="flex-grow-1 py-5" style="background-color: var(--bg-primary);">
        <div class="container px-4" data-aos="zoom-in">
            <div class="row justify-content-center">
                <div class="col-md-6 col-lg-5">

                    <!-- Digital QR Pass Card -->
                    <div class="qr-pass-card">
                        <div class="qr-pass-header">
                            <h5 class="text-bold mb-0">VISITOR ENTRY PASS</h5>
                            <small class="text-white text-opacity-75">Present at Gate Scanner Checkpoint</small>
                        </div>
                        <div class="qr-pass-body text-center">
                            <img id="pass-visitor-photo" src="" alt="Visitor Photo"
                                class="avatar avatar-lg shadow border mb-3"
                                style="border-radius: var(--radius-card) !important;">

                            <h4 class="text-bold text-color-primary mb-1" id="pass-visitor-name">Siddharth Malhotra</h4>
                            <p class="text-color-secondary fs-7 mb-3" id="pass-visitor-company">Infosys Ltd.</p>

                            <!-- Email Verification Gate (shown if email not verified yet) -->
                            <div id="visitor-email-gate" class="alert alert-warning text-start fs-8 mb-3 d-none">
                                <div class="d-flex align-items-center gap-2 mb-2">
                                    <i class="bi bi-envelope-lock-fill fs-5 text-warning"></i>
                                    <div>
                                        <strong class="d-block">Verify Email to Unlock QR Pass</strong>
                                        <span class="text-muted" id="gate-email-label">Verification required for your email</span>
                                    </div>
                                </div>
                                <div class="mb-2">
                                    <input type="email" class="form-control form-control-sm" id="visitor-email-confirm" placeholder="Confirm your registered email">
                                </div>
                                <div class="d-grid gap-2 mb-2">
                                    <button type="button" class="btn btn-sm btn-primary" id="btn-visitor-send-otp" onclick="sendVisitorOtp()">
                                        <i class="bi bi-send"></i> Send 6-Digit Verification Code
                                    </button>
                                </div>
                                <div class="input-group input-group-sm">
                                    <input type="text" class="form-control" id="visitor-otp-input" placeholder="Enter 6-digit OTP" maxlength="6">
                                    <button type="button" class="btn btn-success" onclick="verifyVisitorOtp()">Verify &amp; Unlock</button>
                                </div>
                            </div>

                            <div class="qr-image-wrapper mx-auto" id="pass-qr-wrapper" style="width: 160px; height: 160px; display: flex; align-items: center; justify-content: center; background: #fff; padding: 6px; border-radius: 8px; border: 1px solid #e2e8f0;">
                                <div id="pass-qr-code"></div>
                            </div>

                            <h5 class="text-bold text-primary mt-2" id="pass-visitor-id">VP-PUB9021</h5>

                            <div class="qr-pass-divider"></div>

                            <div class="row g-2 text-start fs-7 text-color-primary">
                                <div class="col-6">
                                    <small class="text-color-muted d-block">Host Employee</small>
                                    <span class="text-semibold" id="pass-visitor-host">Dr. Priya Sharma</span>
                                </div>
                                <div class="col-6">
                                    <small class="text-color-muted d-block">Scheduled Date</small>
                                    <span class="text-semibold" id="pass-visitor-date">2026-08-27</span>
                                </div>
                                <div class="col-6">
                                    <small class="text-color-muted d-block">Meeting Slot</small>
                                    <span class="text-semibold" id="pass-visitor-time">10:00 AM</span>
                                </div>
                                <div class="col-6">
                                    <small class="text-color-muted d-block">Valid Status</small>
                                    <span class="status-chip approved" id="pass-visitor-status">Approved</span>
                                </div>
                            </div>
                        </div>
                    </div>

                    <!-- Pass Action Buttons -->
                    <div class="d-grid gap-2 mt-4 px-3">
                        <button onclick="window.print()" class="btn btn-premium btn-premium-primary py-3"><i
                                class="bi bi-printer-fill"></i> Print Pass Badge</button>
                        <button onclick="downloadPassMock()" class="btn btn-premium btn-premium-outline py-2"><i
                                class="bi bi-file-earmark-pdf-fill text-danger"></i> Save PDF File</button>
                    </div>

                </div>
            </div>
        </div>
    </main>

    <!-- Footer -->
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="ScriptsContent" runat="server">
<script>
            let currentVisitorPassId = '';

            document.addEventListener('DOMContentLoaded', async () => {
            const urlParams = new URLSearchParams(window.location.search);
            const visitorId = urlParams.get('visitorId');

            if (!visitorId) {
                window.location.href = 'status.aspx';
                return;
            }
            currentVisitorPassId = visitorId;

            let v = null;
            if (window.SVPMS && window.SVPMS.apiGet) {
                try {
                    const res = await window.SVPMS.apiGet('get_visitor_by_id', { id: visitorId });
                    if (res && res.success && res.visitor) {
                        v = {
                            id: res.visitor.id || res.visitor.PassId,
                            name: res.visitor.name || res.visitor.FullName,
                            email: res.visitor.email || res.visitor.Email,
                            company: res.visitor.company || res.visitor.Company,
                            photo: res.visitor.photo || res.visitor.PhotoUrl,
                            host: res.visitor.host || res.visitor.HostName,
                            date: res.visitor.date || res.visitor.VisitDate,
                            time: res.visitor.time || res.visitor.VisitTime,
                            status: res.visitor.status || res.visitor.Status,
                            emailVerified: Number(res.visitor.emailVerified ?? res.visitor.EmailVerified ?? 0) === 1
                        };
                    }
                } catch (e) { }
            }

            if (!v) {
                let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
                v = visitors.find(item => item.id === visitorId);
            }

            if (!v) {
                window.location.href = 'status.aspx';
                return;
            }

            // Bind values
            if (v.photo) document.getElementById('pass-visitor-photo').src = v.photo;
            document.getElementById('pass-visitor-name').textContent = v.name;
            document.getElementById('pass-visitor-company').textContent = v.company;
            document.getElementById('pass-visitor-id').textContent = v.id;
            document.getElementById('pass-visitor-host').textContent = v.host;
            document.getElementById('pass-visitor-date').textContent = v.date;
            document.getElementById('pass-visitor-time').textContent = v.time;

            const statusEl = document.getElementById('pass-visitor-status');
            statusEl.className = `status-chip ${(v.status || 'approved').toLowerCase().replace(/\s+/g, '-')}`;
            statusEl.textContent = v.status;

            if (Number(v.emailVerified ?? 0) === 1) {
                renderVisitorPassQr(v.qrToken || v.id);
            } else {
                const gate = document.getElementById('visitor-email-gate');
                const wrapper = document.getElementById('pass-qr-wrapper');
                const lbl = document.getElementById('gate-email-label');
                if (gate) gate.classList.remove('d-none');
                if (wrapper) wrapper.style.display = 'none';
                if (lbl && v.email) lbl.textContent = `Send OTP to ${v.email}`;
            }
        });

        function renderVisitorPassQr(passId) {
            const gate = document.getElementById('visitor-email-gate');
            const wrapper = document.getElementById('pass-qr-wrapper');
            if (gate) gate.classList.add('d-none');
            if (wrapper) wrapper.style.display = 'flex';

            const qrContainer = document.getElementById('pass-qr-code');
            if (qrContainer) {
                qrContainer.innerHTML = '';
                if (typeof QRCode !== 'undefined') {
                    new QRCode(qrContainer, {
                        text: passId,
                        width: 148,
                        height: 148,
                        colorDark: "#0F172A",
                        colorLight: "#FFFFFF",
                        correctLevel: QRCode.CorrectLevel.M
                    });
                } else {
                    qrContainer.innerHTML = `<img src="https://api.qrserver.com/v1/create-qr-code/?size=180x180&data=${encodeURIComponent(passId)}" style="width:148px;height:148px;">`;
                }
            }
        }

        async function sendVisitorOtp() {
            const btn = document.getElementById('btn-visitor-send-otp');
            const confirmEmail = (document.getElementById('visitor-email-confirm')?.value || '').trim();
            if (btn) btn.disabled = true;
            try {
                const res = await window.SVPMS.apiPost('send_email_otp', { passId: currentVisitorPassId, email: confirmEmail });
                if (res && res.success) {
                    Swal.fire({
                        title: 'OTP Sent!',
                        html: `<p class="mb-1">${res.message}</p>`,
                        icon: 'success',
                        confirmButtonColor: '#2563EB'
                    });
                } else {
                    Swal.fire('Error', (res && res.message) || 'Failed to send OTP.', 'error');
                }
            } finally {
                if (btn) btn.disabled = false;
            }
        }

        async function verifyVisitorOtp() {
            const otp = (document.getElementById('visitor-otp-input')?.value || '').trim();
            const confirmEmail = (document.getElementById('visitor-email-confirm')?.value || '').trim();
            if (!otp) {
                Swal.fire('Required', 'Please enter your 6-digit verification code.', 'warning');
                return;
            }
            const res = await window.SVPMS.apiPost('verify_email_otp', { passId: currentVisitorPassId, otp: otp, email: confirmEmail });
            if (res && res.success && res.verified) {
                renderVisitorPassQr(res.qrToken || currentVisitorPassId);
                Swal.fire('Verified!', 'Your email is verified and your Digital QR Pass is unlocked.', 'success');
            } else {
                Swal.fire('Invalid Code', (res && res.message) || 'Verification failed.', 'error');
            }
        }

        function downloadPassMock() {
            showSuccessToast('Pass layout printed into PDF file.');
        }
    </script>
</asp:Content>
