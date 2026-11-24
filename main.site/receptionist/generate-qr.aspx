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
                            
                            <!-- Pure Local QR Code Canvas / Img Engine -->
                            <div class="qr-image-wrapper">
                                <div id="qrcode-canvas" style="width: 180px; height: 180px; display: flex; align-items: center; justify-content: center;"></div>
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
                        <button onclick="emailPassMock()" class="btn btn-premium btn-premium-outline" title="Email QR Pass">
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
                            company: res.visitor.company || res.visitor.Company,
                            photo: res.visitor.photo || res.visitor.PhotoUrl,
                            host: res.visitor.host || res.visitor.HostName,
                            date: res.visitor.date || res.visitor.VisitDate,
                            time: res.visitor.time || res.visitor.VisitTime,
                            status: res.visitor.status || res.visitor.Status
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
            
            const statusEl = document.getElementById('qr-visitor-status');
            statusEl.textContent = v.status;
            statusEl.className = 'status-chip ' + v.status.toLowerCase();

            if (v.photo) {
                document.getElementById('qr-visitor-photo').src = v.photo;
            }

            // Update print link
            const printLink = document.getElementById('qr-print-link');
            if (printLink) {
                printLink.href = `print-badge.aspx?visitorId=${encodeURIComponent(v.id)}`;
            }

            // Generate Crisp Native QR Code
            generateQrCode(v.id);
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

        function emailPassMock() {
            Swal.fire({
                title: 'Email QR Pass',
                text: `Send digital pass for ${currentPassId} via email:`,
                input: 'email',
                inputPlaceholder: 'visitor@company.com',
                showCancelButton: true,
                confirmButtonColor: '#2563EB',
                confirmButtonText: 'Send Digital Pass'
            }).then((result) => {
                if (result.isConfirmed && result.value) {
                    if (typeof showSuccessToast === 'function') {
                        showSuccessToast(`Digital QR pass sent to ${result.value}.`);
                    } else {
                        Swal.fire('Sent!', `QR Pass sent to ${result.value}`, 'success');
                    }
                }
            });
        }
    </script>
</asp:Content>
