/* svpms/assets/js/security.js */

document.addEventListener('DOMContentLoaded', () => {
    populateGateSelector();
    initScanner();
    initEntryVerification();
    initExitVerification();
    initIncidentReporting();
});

window.addEventListener('svpms:synced', () => {
    populateGateSelector();
});

function populateGateSelector() {
    const sel = document.getElementById('gate-select');
    if (!sel) return;
    const gates = JSON.parse(localStorage.getItem('svpms_gates') || '[]');
    if (gates.length === 0) return;

    const savedGateId = localStorage.getItem('svpms_active_gate_id');
    sel.innerHTML = '';
    gates.forEach(g => {
        const opt = document.createElement('option');
        opt.value = g.GateId || g.id || 1;
        opt.textContent = g.GateName || g.name || 'Gate';
        if (savedGateId && String(opt.value) === String(savedGateId)) opt.selected = true;
        sel.appendChild(opt);
    });
    sel.onchange = () => localStorage.setItem('svpms_active_gate_id', sel.value);
}

function getSelectedGateInfo() {
    const sel = document.getElementById('gate-select');
    if (sel && sel.value) {
        const id = parseInt(sel.value, 10) || 1;
        const name = sel.options[sel.selectedIndex]?.textContent || 'Main Gate A';
        return { id, name };
    }
    return { id: parseInt(localStorage.getItem('svpms_active_gate_id') || '1', 10) || 1, name: 'Main Gate A' };
}

// Simulator Scanner Logic
function initScanner() {
    const scannerForm = document.getElementById('scanner-mock-form');
    if (!scannerForm) return;

    scannerForm.addEventListener('submit', async (e) => {
        e.preventDefault();
        if (window.SVPMSForms && !window.SVPMSForms.validateForm(scannerForm)) {
            return;
        } else if (!scannerForm.checkValidity()) {
            scannerForm.classList.add('was-validated');
            return;
        }

        const input = document.getElementById('scanner-code-input');
        const code = input ? input.value.trim().toUpperCase() : '';
        
        if (!code) {
            if (input) input.classList.add('is-invalid');
            showErrorToast('Please enter a Pass ID.');
            return;
        }

        // Live check against MySQL database
        if (window.SVPMS && window.SVPMS.apiGet) {
            try {
                const verifyRes = await window.SVPMS.apiGet('verify_pass', { token: code });
                if (verifyRes) {
                    if (verifyRes.isBlacklisted) {
                        Swal.fire({
                            title: '🚨 BLACKLIST SECURITY ALERT! 🚨',
                            html: `<div class="text-danger fw-bold fs-5 mb-2">ACCESS STRICTLY PROHIBITED</div>
                                   <p class="mb-1"><strong>Pass / ID:</strong> ${code}</p>
                                   <p class="mb-1"><strong>Visitor:</strong> ${verifyRes.visitor ? verifyRes.visitor.FullName : 'Unknown'}</p>
                                   <p class="text-danger mb-0"><strong>Violation:</strong> ${verifyRes.blacklistReason || 'Barred individual on active security blacklist.'}</p>`,
                            icon: 'error',
                            confirmButtonColor: '#EF4444',
                            confirmButtonText: 'Sound Gate Alarm'
                        });
                        return;
                    }

                    if (verifyRes.success && verifyRes.visitor) {
                        const v = verifyRes.visitor;
                        const vStatus = (v.Status || v.status || '').trim();
                        const vId = v.PassId || v.id;

                        if (vStatus === 'Approved' || vStatus === 'Pass Generated') {
                            window.location.href = `entry-verification.aspx?visitorId=${encodeURIComponent(vId)}`;
                            return;
                        } else if (vStatus === 'Inside' || vStatus === 'Checked In') {
                            window.location.href = `exit-verification.aspx?visitorId=${encodeURIComponent(vId)}`;
                            return;
                        } else if (vStatus === 'Pending' || vStatus === 'Pending Review' || vStatus === 'Under Verification' || vStatus === 'Pending Approval') {
                            Swal.fire({
                                title: 'Entry Denied',
                                text: `Visitor ${v.FullName} (${vStatus}) has not been approved by staff yet.`,
                                icon: 'warning',
                                confirmButtonColor: '#F59E0B'
                            });
                            return;
                        } else if (vStatus === 'Rejected' || vStatus === 'Cancelled') {
                            Swal.fire({
                                title: 'Entry Blocked',
                                text: `Visiting request for ${v.FullName} is ${vStatus}.`,
                                icon: 'error',
                                confirmButtonColor: '#EF4444'
                            });
                            return;
                        } else if (vStatus === 'Exited' || vStatus === 'Completed' || vStatus === 'Expired') {
                            Swal.fire({
                                title: vStatus === 'Expired' ? 'Expired Pass' : 'Visit Completed',
                                text: `Visitor ${v.FullName} pass status is '${vStatus}'. This pass is no longer active for entry.`,
                                icon: 'info',
                                confirmButtonColor: '#06B6D4'
                            });
                            return;
                        }
                    }
                }
            } catch (err) {
                console.warn('API verify failed, checking fallback', err);
            }
        }

        let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
        const visitor = visitors.find(v => v.id === code);

        if (!visitor) {
            // Check if it matches blacklisted ids
            const blacklist = JSON.parse(localStorage.getItem('svpms_blacklisted_ids') || '[]');
            if (blacklist.includes(code)) {
                Swal.fire({
                    title: 'BLACKLIST WARNING!',
                    text: `Pass ${code} belongs to a blacklisted individual. Bar entry immediately!`,
                    icon: 'error',
                    confirmButtonColor: '#EF4444'
                });
                return;
            }
            
            showErrorToast('Invalid Pass ID. Code not found.');
            return;
        }

        // Direct based on status
        if (visitor.status === 'Approved' || visitor.status === 'Pass Generated') {
            window.location.href = `entry-verification.aspx?visitorId=${visitor.id}`;
        } else if (visitor.status === 'Inside' || visitor.status === 'Checked In') {
            window.location.href = `exit-verification.aspx?visitorId=${visitor.id}`;
        } else if (['Pending', 'Pending Review', 'Under Verification', 'Pending Approval'].includes(visitor.status)) {
            Swal.fire({
                title: 'Entry Denied',
                text: `Visitor ${visitor.name} (${visitor.status}) has not been approved yet.`,
                icon: 'warning',
                confirmButtonColor: '#F59E0B'
            });
        } else if (visitor.status === 'Rejected' || visitor.status === 'Cancelled') {
            Swal.fire({
                title: 'Entry Blocked',
                text: `Visiting request for ${visitor.name} is ${visitor.status}.`,
                icon: 'error',
                confirmButtonColor: '#EF4444'
            });
        } else if (visitor.status === 'Exited' || visitor.status === 'Completed' || visitor.status === 'Expired') {
            Swal.fire({
                title: 'Pass Inactive',
                text: `Visitor ${visitor.name} pass status is '${visitor.status}'.`,
                icon: 'info',
                confirmButtonColor: '#06B6D4'
            });
        }
    });
}

// Entry verification actions
async function initEntryVerification() {
    const entryPage = document.getElementById('entry-verification-container');
    if (!entryPage) return;

    const urlParams = new URLSearchParams(window.location.search);
    const visitorId = urlParams.get('visitorId');

    if (!visitorId) {
        // Show manual lookup form if no query param is loaded
        entryPage.innerHTML = `
            <div class="row g-4 justify-content-center" data-aos="fade-up">
                <div class="col-lg-6">
                    <div class="card-premium text-center shadow-lg border">
                        <div class="kpi-icon primary mx-auto mb-3" style="width: 60px; height: 60px; font-size: 1.8rem;">
                            <i class="bi bi-box-arrow-in-right"></i>
                        </div>
                        <h4 class="text-bold text-color-primary mb-2">Gate Entry Verification</h4>
                        <p class="text-color-secondary fs-7 mb-4">No visitor file loaded. Scan a QR code at the gate camera or enter a Pass ID manually below to audit the pass.</p>
                        
                        <form id="entry-manual-lookup-form" class="text-start needs-validation" novalidate>
                            <div class="mb-3">
                                <label class="form-label-premium" for="entryLookupId">Enter Pass ID</label>
                                <input type="text" class="form-control form-control-premium" id="entryLookupId" placeholder="e.g. VP-264025" required minlength="3">
                                <div class="invalid-feedback">Please enter a valid Pass ID (e.g. VP-264025).</div>
                            </div>
                            <button type="submit" class="btn btn-premium btn-premium-primary w-100 py-3"><i class="bi bi-shield-check"></i> Load Visitor File</button>
                        </form>
                    </div>
                </div>
            </div>
        `;
        
        const lookupForm = document.getElementById('entry-manual-lookup-form');
        lookupForm.addEventListener('submit', (e) => {
            e.preventDefault();
            if (window.SVPMSForms && !window.SVPMSForms.validateForm(lookupForm)) {
                return;
            } else if (!lookupForm.checkValidity()) {
                lookupForm.classList.add('was-validated');
                return;
            }
            const input = document.getElementById('entryLookupId');
            const id = input.value.trim().toUpperCase();
            if (id) {
                window.location.href = `entry-verification.aspx?visitorId=${encodeURIComponent(id)}`;
            }
        });
        return;
    }

    let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
    let visitor = visitors.find(v => v.id === visitorId);

    // If not in local cache, load from live MySQL
    if (!visitor && window.SVPMS && window.SVPMS.apiGet) {
        try {
            const res = await window.SVPMS.apiGet('get_visitor_by_id', { id: visitorId });
            if (res && res.success && res.visitor) {
                const v = res.visitor;
                visitor = {
                    id: v.PassId || v.id,
                    name: v.FullName || v.name,
                    company: v.Company || v.company,
                    host: v.HostName || v.host,
                    purpose: v.Purpose || v.purpose,
                    date: v.VisitDate || v.date,
                    time: v.VisitTime || v.time,
                    status: v.Status || v.status,
                    photo: v.PhotoUrl || v.photo
                };
            }
        } catch (e) { console.warn('Could not fetch entry visitor:', e); }
    }

    if (visitor) {
        // Load details to page
        document.getElementById('entry-visitor-name').textContent = visitor.name;
        document.getElementById('entry-visitor-company').textContent = visitor.company;
        document.getElementById('entry-visitor-host').textContent = visitor.host;
        document.getElementById('entry-visitor-purpose').textContent = visitor.purpose;
        document.getElementById('entry-visitor-schedule').textContent = visitor.date + ' at ' + visitor.time;
        document.getElementById('entry-visitor-id').textContent = visitor.id;
        
        if (visitor.photo) {
            document.getElementById('entry-visitor-photo').src = visitor.photo;
        }

        // Action handles
        document.getElementById('btn-allow-entry').addEventListener('click', () => {
            allowVisitorEntry(visitor.id);
        });

        document.getElementById('btn-reject-entry').addEventListener('click', () => {
            rejectVisitorEntry(visitor.id);
        });
    }
}

async function allowVisitorEntry(visitorId) {
    const officer = localStorage.getItem('svpms_name') || 'Officer Vikram Singh';
    const gate = getSelectedGateInfo();
    if (window.SVPMS && window.SVPMS.apiPost) {
        const res = await window.SVPMS.apiPost('gate_checkin', { passId: visitorId, officer: officer, gateId: gate.id, remarks: `Check-in entry allowed at ${gate.name}` });
        if (res && !res.success) {
            Swal.fire({
                title: res.isBlacklisted ? '🚨 BLACKLIST ALERT!' : 'Entry Denied',
                text: res.message || 'Could not allow gate entry.',
                icon: 'error',
                confirmButtonColor: '#EF4444'
            });
            return;
        }
    }

    let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
    const idx = visitors.findIndex(v => v.id === visitorId);
    const visitorName = idx !== -1 ? visitors[idx].name : visitorId;
    const entryTime = new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });

    if (idx !== -1) {
        visitors[idx].status = 'Inside';
        visitors[idx].entryTime = entryTime;
        localStorage.setItem('svpms_visitors', JSON.stringify(visitors));

        // Add to entry logs
        let entryLogs = JSON.parse(localStorage.getItem('svpms_entry_logs') || '[]');
        entryLogs.unshift({
            id: visitorId,
            name: visitorName,
            photo: visitors[idx].photo,
            gate: 'Main Gate A',
            date: new Date().toLocaleDateString(),
            time: entryTime,
            officer: officer
        });
        localStorage.setItem('svpms_entry_logs', JSON.stringify(entryLogs));
    }

    Swal.fire({
        title: 'Entry Recorded!',
        text: `${visitorName} checked-in successfully.`,
        icon: 'success',
        confirmButtonColor: '#2563EB'
    }).then(() => {
        window.location.href = 'dashboard.aspx';
    });
}

function rejectVisitorEntry(visitorId) {
    Swal.fire({
        title: 'Deny Gate Entry?',
        text: 'Enter the reason for denying entry at the security gate:',
        input: 'text',
        inputPlaceholder: 'e.g. Identity mismatch, invalid credentials...',
        icon: 'warning',
        showCancelButton: true,
        confirmButtonColor: '#EF4444',
        cancelButtonColor: '#E2E8F0',
        confirmButtonText: 'Confirm Deny Entry',
        customClass: {
            cancelButton: 'text-dark'
        },
        inputValidator: (value) => {
            if (!value) return 'Please provide a reason for denying entry.';
        }
    }).then(async (result) => {
        if (result.isConfirmed) {
            if (window.SVPMS && window.SVPMS.apiPost) {
                await window.SVPMS.apiPost('update_visitor_status', { id: visitorId, status: 'Rejected', reason: result.value });
            }
            let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
            const idx = visitors.findIndex(v => v.id === visitorId);
            if (idx !== -1) {
                visitors[idx].status = 'Rejected';
                localStorage.setItem('svpms_visitors', JSON.stringify(visitors));
            }
            Swal.fire('Entry Denied', 'Denial has been recorded in the database.', 'info').then(() => {
                window.location.href = 'dashboard.aspx';
            });
        }
    });
}

// Exit verification actions
async function initExitVerification() {
    const exitPage = document.getElementById('exit-verification-container');
    if (!exitPage) return;

    const urlParams = new URLSearchParams(window.location.search);
    const visitorId = urlParams.get('visitorId');

    if (!visitorId) {
        // Show manual lookup form if no query param is loaded
        exitPage.innerHTML = `
            <div class="row g-4 justify-content-center" data-aos="fade-up">
                <div class="col-lg-6">
                    <div class="card-premium text-center shadow-lg border">
                        <div class="kpi-icon secondary mx-auto mb-3" style="width: 60px; height: 60px; font-size: 1.8rem;">
                            <i class="bi bi-box-arrow-left"></i>
                        </div>
                        <h4 class="text-bold text-color-primary mb-2">Gate Exit Verification</h4>
                        <p class="text-color-secondary fs-7 mb-4">No active visitor checked in. Enter a Pass ID manually below to register campus exit check-out.</p>
                        
                        <form id="exit-manual-lookup-form" class="text-start needs-validation" novalidate>
                            <div class="mb-3">
                                <label class="form-label-premium" for="exitLookupId">Enter Pass ID</label>
                                <input type="text" class="form-control form-control-premium" id="exitLookupId" placeholder="e.g. VP-264027" required minlength="3">
                                <div class="invalid-feedback">Please enter a valid Pass ID (e.g. VP-264027).</div>
                            </div>
                            <button type="submit" class="btn btn-premium btn-premium-primary w-100 py-3"><i class="bi bi-shield-check"></i> Load Visitor File</button>
                        </form>
                    </div>
                </div>
            </div>
        `;
        
        const exitLookupForm = document.getElementById('exit-manual-lookup-form');
        exitLookupForm.addEventListener('submit', (e) => {
            e.preventDefault();
            if (window.SVPMSForms && !window.SVPMSForms.validateForm(exitLookupForm)) {
                return;
            } else if (!exitLookupForm.checkValidity()) {
                exitLookupForm.classList.add('was-validated');
                return;
            }
            const input = document.getElementById('exitLookupId');
            const id = input.value.trim().toUpperCase();
            if (id) {
                window.location.href = `exit-verification.aspx?visitorId=${encodeURIComponent(id)}`;
            }
        });
        return;
    }

    let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
    let visitor = visitors.find(v => v.id === visitorId);

    // If not in local cache, load from live MySQL
    if (!visitor && window.SVPMS && window.SVPMS.apiGet) {
        try {
            const res = await window.SVPMS.apiGet('get_visitor_by_id', { id: visitorId });
            if (res && res.success && res.visitor) {
                const v = res.visitor;
                visitor = {
                    id: v.PassId || v.id,
                    name: v.FullName || v.name,
                    company: v.Company || v.company,
                    host: v.HostName || v.host,
                    entryTime: v.EntryTime || v.entryTime || '09:00 AM',
                    status: v.Status || v.status,
                    photo: v.PhotoUrl || v.photo
                };
            }
        } catch (e) { console.warn('Could not fetch exit visitor:', e); }
    }

    if (visitor) {
        document.getElementById('exit-visitor-name').textContent = visitor.name;
        document.getElementById('exit-visitor-company').textContent = visitor.company;
        document.getElementById('exit-visitor-host').textContent = visitor.host;
        document.getElementById('exit-visitor-entry-time').textContent = visitor.entryTime || '10:00 AM';
        document.getElementById('exit-visitor-id').textContent = visitor.id;
        
        if (visitor.photo) {
            document.getElementById('exit-visitor-photo').src = visitor.photo;
        }

        // Action handles
        document.getElementById('btn-confirm-exit').addEventListener('click', () => {
            confirmVisitorExit(visitor.id);
        });
    }
}

async function confirmVisitorExit(visitorId) {
    const officer = localStorage.getItem('svpms_name') || 'Officer Vikram Singh';
    const gate = getSelectedGateInfo();
    if (window.SVPMS && window.SVPMS.apiPost) {
        const res = await window.SVPMS.apiPost('gate_checkout', { passId: visitorId, officer: officer, gateId: gate.id, remarks: `Check-out exit logged at ${gate.name}` });
        if (res && !res.success) {
            Swal.fire({
                title: 'Exit Denied',
                text: res.message || 'Could not record exit.',
                icon: 'warning',
                confirmButtonColor: '#F59E0B'
            });
            return;
        }
    }

    let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
    const idx = visitors.findIndex(v => v.id === visitorId);
    const visitorName = idx !== -1 ? visitors[idx].name : visitorId;
    const exitTime = new Date().toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });

    if (idx !== -1) {
        visitors[idx].status = 'Completed';
        visitors[idx].exitTime = exitTime;
        localStorage.setItem('svpms_visitors', JSON.stringify(visitors));

        // Add to exit logs
        let exitLogs = JSON.parse(localStorage.getItem('svpms_exit_logs') || '[]');
        exitLogs.unshift({
            id: visitorId,
            name: visitorName,
            photo: visitors[idx].photo,
            gate: 'Main Gate A',
            date: new Date().toLocaleDateString(),
            time: exitTime,
            officer: officer
        });
        localStorage.setItem('svpms_exit_logs', JSON.stringify(exitLogs));
    }

    Swal.fire({
        title: 'Exit Completed!',
        text: `${visitorName} checked-out successfully.`,
        icon: 'success',
        confirmButtonColor: '#2563EB'
    }).then(() => {
        window.location.href = 'dashboard.aspx';
    });
}

// Incident Report form submit
function initIncidentReporting() {
    const reportForm = document.getElementById('incident-report-form');
    if (!reportForm || reportForm.dataset.listenerAttached === 'true') return;
    reportForm.dataset.listenerAttached = 'true';

    reportForm.addEventListener('submit', async (e) => {
        e.preventDefault();
        if (window.SVPMSForms && !window.SVPMSForms.validateForm(reportForm)) {
            return;
        } else if (!reportForm.checkValidity()) {
            reportForm.classList.add('was-validated');
            return;
        }
        
        const type = document.getElementById('incType')?.value || 'Security Alert';
        const severity = document.getElementById('incSeverity')?.value || 'Medium';
        const passId = document.getElementById('incPassId')?.value?.trim() || '';
        const gateId = document.getElementById('incGate')?.value || 1;
        const description = document.getElementById('incDesc')?.value?.trim() || type;
        const reportedBy = localStorage.getItem('svpms_name') || 'Security Officer';

        if (window.SVPMS && window.SVPMS.apiPost) {
            const res = await window.SVPMS.apiPost('save_incident', {
                type,
                severity,
                passId,
                gateId: parseInt(gateId, 10) || 1,
                description,
                reportedBy
            });
            if (res && !res.success) {
                Swal.fire('Database Error', res.message || 'Could not save incident report.', 'error');
                return;
            }
        }
        
        Swal.fire({
            title: 'Incident Submitted!',
            text: `Incident type: ${type} has been reported.`,
            icon: 'success',
            confirmButtonColor: '#2563EB'
        }).then(() => {
            reportForm.reset();
            reportForm.classList.remove('was-validated');
            reportForm.querySelectorAll('.is-valid, .is-invalid').forEach(el => el.classList.remove('is-valid', 'is-invalid'));
            window.location.href = 'dashboard.aspx';
        });
    });
}
