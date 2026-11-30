<%@ Page Title="Generate QR Pass" Language="C#" MasterPageFile="~/Portal.Master" AutoEventWireup="true" CodeBehind="generate-qr.aspx.cs" Inherits="main.site.ReceptionistGenerateQr" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .qr-pass-card {
            background-color: var(--card-bg, #ffffff);
            border-radius: 16px;
            overflow: hidden;
            box-shadow: 0 10px 30px rgba(0,0,0,0.1);
            border: 1px solid var(--border-color, #e2e8f0);
            transition: transform 0.3s ease;
        }
        .qr-pass-header {
            background: linear-gradient(135deg, #2563eb, #1d4ed8);
            color: #ffffff;
            padding: 1.25rem;
            text-align: center;
        }
        .qr-pass-body {
            padding: 1.5rem;
            text-align: center;
        }
        .qr-image-wrapper {
            background: #ffffff;
            padding: 12px;
            border-radius: 12px;
            display: inline-block;
            box-shadow: 0 4px 12px rgba(0,0,0,0.06);
            border: 1px solid #e2e8f0;
            margin: 12px auto;
        }
        #qrcode-canvas canvas, #qrcode-canvas img {
            margin: 0 auto;
            display: block;
        }
        .qr-pass-divider {
            height: 1px;
            background: #e2e8f0;
            margin: 1.25rem 0;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <main class="main-content flex-grow-1">
        <div class="container-fluid px-0">
            <!-- Top Controls Row -->
            <div class="row g-4 justify-content-center mb-4" data-aos="fade-down">
                <div class="col-md-8 col-lg-6">
                    <div class="card-premium p-3 shadow-sm border">
                        <label class="form-label-premium mb-2"><i class="bi bi-person-check-fill text-primary me-1"></i> Choose Visitor to Generate Access Pass</label>
                        <div class="input-group">
                            <select class="form-select form-control-premium" id="visitor-select-dropdown">
                                <option value="">Loading visitors from database...</option>
                            </select>
                            <button class="btn btn-premium btn-premium-primary" type="button" id="btn-generate-selected">
                                <i class="bi bi-qr-code"></i> Generate Pass
                            </button>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Pass Card Row -->
            <div class="row g-4 justify-content-center" data-aos="zoom-in">
                <div class="col-md-6 col-lg-5">
                    
                    <!-- Dynamic QR Pass Card Component -->
                    <div class="qr-pass-card" id="printable-pass-card">
                        <div class="qr-pass-header">
                            <h5 class="text-bold mb-0"><i class="bi bi-shield-check me-1"></i> VISITOR ACCESS PASS</h5>
                            <small class="text-white text-opacity-75">SVPMS Gate Clearance Pass</small>
                        </div>
                        <div class="qr-pass-body">
                            <!-- Photo -->
                            <img id="qr-visitor-photo" src="https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=facearea&facepad=2&w=256&h=256&q=80" alt="Visitor Photo" class="avatar avatar-lg shadow border mb-3">
                            
                            <h4 class="text-bold text-color-primary mb-1" id="qr-visitor-name">Aarav Patel</h4>
                            <p class="text-color-secondary fs-7 mb-2" id="qr-visitor-company">Tata Consultancy Services</p>
                            
                            <!-- Email Verification Status & OTP Gate -->
                            <div class="mb-3 p-2 rounded-3 border bg-light bg-opacity-50 text-start fs-8" id="email-verification-box">
                                <div class="d-flex justify-content-between align-items-center flex-wrap gap-2">
                                    <div>
                                        <span class="text-color-muted d-block">Visitor Email</span>
                                        <strong class="text-color-primary" id="qr-visitor-email">loading...</strong>
                                    </div>
                                    <span id="qr-email-badge" class="badge bg-warning text-dark">Unverified</span>
                                </div>
                                <div id="otp-verification-controls" class="mt-2 pt-2 border-top d-none">
                                    <div class="d-flex gap-2 mb-2">
                                        <button type="button" class="btn btn-sm btn-outline-primary flex-grow-1" id="btn-send-otp" onclick="sendEmailOtp()">
                                            <i class="bi bi-envelope-check"></i> Send Verification OTP
                                        </button>
                                    </div>
                                    <div class="input-group input-group-sm">
                                        <input type="text" class="form-control" id="qr-otp-input" placeholder="Enter 6-digit OTP" maxlength="6">
                                        <button type="button" class="btn btn-success" id="btn-verify-otp" onclick="verifyEmailOtp()">Verify &amp; Unlock QR</button>
                                    </div>
                                </div>
                            </div>

                            <!-- Pure Local QR Code Canvas / Img Engine -->
                            <div class="qr-image-wrapper position-relative">
                                <div id="qrcode-canvas" style="width: 180px; height: 180px; display: flex; align-items: center; justify-content: center;"></div>
                                <div id="qr-locked-overlay" class="position-absolute top-0 start-0 w-100 h-100 d-none flex-column align-items-center justify-content-center bg-white bg-opacity-95 rounded-3 p-2">
                                    <i class="bi bi-envelope-lock fs-1 text-warning mb-1"></i>
                                    <small class="fw-bold text-dark">Email Verification Required</small>
                                    <small class="text-muted fs-8">Verify OTP above to generate QR</small>
                                </div>
                            </div>
                            
                            <div class="d-flex align-items-center justify-content-center gap-2 mt-2">
                                <h5 class="text-bold text-primary mb-0" id="qr-visitor-id">VP-264025</h5>
                                <button type="button" class="btn btn-sm btn-outline-secondary py-0 px-2" onclick="copyPassId()" title="Copy Pass ID">
                                    <i class="bi bi-clipboard"></i>
                                </button>
                            </div>
                            
                            <div class="qr-pass-divider"></div>
                            
                            <div class="row g-2 text-start fs-7">
                                <div class="col-6">
                                    <small class="text-color-muted d-block">Host Employee</small>
                                    <span class="text-semibold text-color-primary" id="qr-visitor-host">Dr. Priya Sharma</span>
                                </div>
                                <div class="col-6">
                                    <small class="text-color-muted d-block">Scheduled Date</small>
                                    <span class="text-semibold text-color-primary" id="qr-visitor-date">2026-11-21</span>
                                </div>
                                <div class="col-6">
                                    <small class="text-color-muted d-block">Meeting Slot</small>
                                    <span class="text-semibold text-color-primary" id="qr-visitor-time">10:00 AM</span>
                                </div>
                                <div class="col-6">
                                    <small class="text-color-muted d-block">Verification Status</small>
                                    <span class="status-chip approved" id="qr-visitor-status">Approved</span>
                                </div>
                            </div>
                        </div>
                    </div>

                    <!-- Card Action buttons -->
                    <div class="d-flex gap-2 mt-4 px-2">
                        <button onclick="downloadPassQr()" class="btn btn-premium btn-premium-primary flex-grow-1">
                            <i class="bi bi-download"></i> Download QR
                        </button>
                        <a id="qr-print-link" href="print-badge.aspx?visitorId=VP-264025" class="btn btn-premium btn-premium-outline flex-grow-1">
                            <i class="bi bi-printer-fill"></i> Print Badge
                        </a>
                        <button onclick="sendQrToEmail()" class="btn btn-premium btn-premium-outline" title="Email QR Pass">
                            <i class="bi bi-envelope"></i>
                        </button>
                    </div>

                </div>
            </div>
        </div>
    </main>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="ScriptsContent" runat="server">
    <script>
        let currentPassId = 'VP-264025';
        let qrcodeInstance = null;

        document.addEventListener('DOMContentLoaded', async () => {
            await initVisitorSelector();
            
            const urlParams = new URLSearchParams(window.location.search);
            const paramId = urlParams.get('visitorId');
            if (paramId) {
                currentPassId = paramId;
                const sel = document.getElementById('visitor-select-dropdown');
                if (sel) sel.value = paramId;
            }
            
            loadAndRenderPass(currentPassId);
        });

        window.addEventListener('svpms:synced', async () => {
            await initVisitorSelector();
            const sel = document.getElementById('visitor-select-dropdown');
            if (sel && currentPassId) sel.value = currentPassId;
            loadAndRenderPass(currentPassId);
        });

        async function initVisitorSelector() {
            const sel = document.getElementById('visitor-select-dropdown');
            if (!sel) return;

            let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
            if (visitors.length === 0 && window.SVPMS && window.SVPMS.apiGet) {
                visitors = await window.SVPMS.apiGet('get_visitors') || [];
            }

            sel.innerHTML = '';
            if (visitors.length === 0) {
                sel.innerHTML = '<option value="VP-264025">Default (Aarav Patel - VP-264025)</option>';
                return;
            }

            visitors.forEach(v => {
                const opt = document.createElement('option');
                opt.value = v.id;
                opt.textContent = `${v.name} (${v.id} - ${v.status} - ${v.company})`;
                if (v.id === currentPassId) opt.selected = true;
                sel.appendChild(opt);
            });

            document.getElementById('btn-generate-selected').addEventListener('click', () => {
                const chosen = sel.value;
                if (chosen) {
                    currentPassId = chosen;
                    loadAndRenderPass(chosen);
                    window.history.replaceState(null, '', `generate-qr.aspx?visitorId=${encodeURIComponent(chosen)}`);
                }
            });

            sel.addEventListener('change', () => {
                const chosen = sel.value;
                if (chosen) {
                    currentPassId = chosen;
                    loadAndRenderPass(chosen);
                    window.history.replaceState(null, '', `generate-qr.aspx?visitorId=${encodeURIComponent(chosen)}`);
                }
            });
        }

        async function loadAndRenderPass(passId) {
            let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
            let v = visitors.find(item => item.id === passId);

            if (!v && window.SVPMS && window.SVPMS.apiGet) {
                try {
                    const res = await window.SVPMS.apiGet('get_visitor_by_id', { id: passId });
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
                            qrToken: res.visitor.qrToken || res.visitor.QrToken,
                            emailVerified: Number(res.visitor.emailVerified ?? res.visitor.EmailVerified ?? 0) === 1
                        };
                    }
                } catch (e) { }
            }

            if (!v) {
                v = {
                    id: passId,
                    name: 'Guest Visitor',
                    company: 'Organization',
                    photo: 'https://images.unsplash.com/photo-1507003211169-0a1dd7228f2d?auto=format&fit=facearea&facepad=2&w=256&h=256&q=80',
                    host: 'Administration',
                    date: new Date().toISOString().split('T')[0],
                    time: '10:00 AM',
                    status: 'Approved'
                };
            }

            // Update DOM text elements
            document.getElementById('qr-visitor-name').textContent = v.name;
            document.getElementById('qr-visitor-company').textContent = v.company;
            document.getElementById('qr-visitor-id').textContent = v.id;
            document.getElementById('qr-visitor-host').textContent = v.host;
            document.getElementById('qr-visitor-date').textContent = v.date;
            document.getElementById('qr-visitor-time').textContent = v.time;
            document.getElementById('qr-visitor-email').textContent = v.email || 'Not provided';
            
            const statusEl = document.getElementById('qr-visitor-status');
            statusEl.textContent = v.status;
            statusEl.className = 'status-chip ' + (v.status || 'approved').toLowerCase().replace(/\s+/g, '-');

            if (v.photo) {
                document.getElementById('qr-visitor-photo').src = v.photo;
            }

            // Update print link
            const printLink = document.getElementById('qr-print-link');
            if (printLink) {
                printLink.href = `print-badge.aspx?visitorId=${encodeURIComponent(v.id)}`;
            }

            // Check Email Verification state
            const isVerified = Number(v.emailVerified ?? 0) === 1;
            const qrPayload = v.qrToken || v.id;
            window.currentQrPayload = qrPayload;
            updateEmailVerificationUi(isVerified, qrPayload);
        }

        function updateEmailVerificationUi(isVerified, passId) {
            const badge = document.getElementById('qr-email-badge');
            const controls = document.getElementById('otp-verification-controls');
            const lockOverlay = document.getElementById('qr-locked-overlay');

            // Always hide lock overlay and auto-generate QR on staff QR console
            if (lockOverlay) {
                lockOverlay.classList.add('d-none');
                lockOverlay.classList.remove('d-flex');
            }
            generateQrCode(passId);

            if (isVerified) {
                if (badge) {
                    badge.className = 'badge bg-success';
                    badge.innerHTML = '<i class="bi bi-patch-check-fill me-1"></i> Email Verified';
                }
                if (controls) controls.classList.add('d-none');
            } else {
                if (badge) {
                    badge.className = 'badge bg-info text-dark';
                    badge.innerHTML = '<i class="bi bi-qr-code me-1"></i> Auto QR Ready (Optional OTP)';
                }
                if (controls) controls.classList.remove('d-none');
            }
        }

        async function sendEmailOtp() {
            const btn = document.getElementById('btn-send-otp');
            if (btn) {
                btn.disabled = true;
                btn.innerHTML = '<span class="spinner-border spinner-border-sm me-1"></span> Sending...';
            }
            try {
                const res = await window.SVPMS.apiPost('send_email_otp', { passId: currentPassId });
                if (res && res.success) {
                    Swal.fire({
                        title: 'Verification Code Sent',
                        html: `<p class="mb-1">${res.message}</p>` + (res.demoOtp ? `<div class="alert alert-info py-2 mt-2 mb-0"><strong>Local Test OTP:</strong> <span class="fs-5 fw-bold">${res.demoOtp}</span></div>` : ''),
                        icon: 'success',
                        confirmButtonColor: '#2563EB'
                    });
                } else {
                    Swal.fire('Error', (res && res.message) || 'Could not send OTP.', 'error');
                }
            } finally {
                if (btn) {
                    btn.disabled = false;
                    btn.innerHTML = '<i class="bi bi-envelope-check"></i> Resend Verification OTP';
                }
            }
        }

        async function verifyEmailOtp() {
            const otpInput = document.getElementById('qr-otp-input');
            const otp = otpInput ? otpInput.value.trim() : '';
            if (!otp || otp.length < 4) {
                Swal.fire('Invalid OTP', 'Please enter the 6-digit verification code sent to the visitor email.', 'warning');
                return;
            }

            const res = await window.SVPMS.apiPost('verify_email_otp', { passId: currentPassId, otp: otp });
            if (res && res.success && res.verified) {
                // Update localStorage cache
                let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
                const idx = visitors.findIndex(item => item.id === currentPassId);
                if (idx !== -1) {
                    visitors[idx].emailVerified = 1;
                    if (res.status) visitors[idx].status = res.status;
                    localStorage.setItem('svpms_visitors', JSON.stringify(visitors));
                }

                if (res.status) {
                    const statusEl = document.getElementById('qr-visitor-status');
                    statusEl.textContent = res.status;
                    statusEl.className = 'status-chip ' + res.status.toLowerCase().replace(/\s+/g, '-');
                }

                updateEmailVerificationUi(true, window.currentQrPayload || currentPassId);
                Swal.fire('Verified!', res.message || 'Email verified and QR Pass generated.', 'success');
            } else {
                Swal.fire('Verification Failed', (res && res.message) || 'Incorrect OTP.', 'error');
            }
        }

        function generateQrCode(codeText) {
            const container = document.getElementById('qrcode-canvas');
            if (!container) return;
            container.innerHTML = '';

            try {
                if (typeof QRCode !== 'undefined') {
                    qrcodeInstance = new QRCode(container, {
                        text: codeText,
                        width: 170,
                        height: 170,
                        colorDark: '#0f172a',
                        colorLight: '#ffffff',
                        correctLevel: QRCode.CorrectLevel.H
                    });
                } else {
                    // Fallback to online image if library fails
                    container.innerHTML = `<img src="https://api.qrserver.com/v1/create-qr-code/?size=170x170&data=${encodeURIComponent(codeText)}" alt="QR Code" style="width:170px; height:170px;">`;
                }
            } catch (err) {
                console.warn('Local QRCode generator error, using fallback', err);
                container.innerHTML = `<img src="https://api.qrserver.com/v1/create-qr-code/?size=170x170&data=${encodeURIComponent(codeText)}" alt="QR Code" style="width:170px; height:170px;">`;
            }
        }

        function downloadPassQr() {
            const container = document.getElementById('qrcode-canvas');
            const img = container.querySelector('img');
            const canvas = container.querySelector('canvas');
            let dataUrl = '';

            if (canvas) {
                dataUrl = canvas.toDataURL('image/png');
            } else if (img && img.src && img.src.startsWith('data:')) {
                dataUrl = img.src;
            } else if (img && img.src) {
                dataUrl = img.src;
            }

            if (dataUrl) {
                const a = document.createElement('a');
                a.href = dataUrl;
                a.download = `${currentPassId}_QR_Code.png`;
                document.body.appendChild(a);
                a.click();
                document.body.removeChild(a);
                if (typeof showSuccessToast === 'function') {
                    showSuccessToast(`Pass ${currentPassId} QR downloaded.`);
                }
            } else {
                showSuccessToast('QR code generation ready.');
            }
        }

        function copyPassId() {
            navigator.clipboard.writeText(currentPassId).then(() => {
                if (typeof showSuccessToast === 'function') {
                    showSuccessToast(`Pass ID "${currentPassId}" copied to clipboard.`);
                }
            }).catch(() => {
                alert(`Pass ID: ${currentPassId}`);
            });
        }

        async function sendQrToEmail() {
            const res = await window.SVPMS.apiPost('send_qr_email', { passId: currentPassId });
            if (res && res.success) {
                Swal.fire('Email Sent!', res.message, 'success');
            } else if (res && res.requiresVerification) {
                Swal.fire('Verification Required', res.message, 'warning');
            } else {
                Swal.fire('Error', (res && res.message) || 'Failed to send QR pass email.', 'error');
            }
        }
    </script>
</asp:Content>
