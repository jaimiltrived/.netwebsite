/* svpms/assets/js/visitor.js */

document.addEventListener('DOMContentLoaded', () => {
    initNavbarAuth();
    initPublicVisitorRegistration();
    loadVisitorStatusTimeline();
    loadVisitorQRPass();
});

window.addEventListener('svpms:synced', () => {
    loadVisitorStatusTimeline();
    loadVisitorQRPass();
});

// Public registration submit
function initPublicVisitorRegistration() {
    const publicRegForm = document.getElementById('public-register-form');
    if (!publicRegForm) return;

    publicRegForm.addEventListener('submit', async (e) => {
        e.preventDefault();
        if (window.SVPMSForms && !window.SVPMSForms.validateForm(publicRegForm)) {
            return;
        } else if (!publicRegForm.checkValidity()) {
            publicRegForm.classList.add('was-validated');
            return;
        }

        const name = document.getElementById('pubName').value;
        const email = document.getElementById('pubEmail').value;
        const phone = document.getElementById('pubPhone').value;
        const company = document.getElementById('pubCompany').value;
        const host = document.getElementById('pubHost').value;
        const dept = document.getElementById('pubDept').value;
        const purpose = document.getElementById('pubPurpose').value;
        const date = document.getElementById('pubDate').value;
        const time = document.getElementById('pubTime').value;

        const newVisitor = {
            id: 'VIS-2026-' + Math.floor(100000 + Math.random() * 900000),
            name,
            email,
            phone,
            company,
            host,
            department: dept,
            purpose,
            date,
            time,
            status: 'Pending Review', // Initial review state
            photo: document.getElementById('avatar-preview-img')?.src || 'https://placehold.co/150x150/06b6d4/ffffff?text=' + name.split(' ').map(n=>n[0]).join(''),
            idProof: 'https://placehold.co/400x250/06b6d4/ffffff?text=Public+ID',
            entryTime: '',
            exitTime: ''
        };

        if (window.SVPMS && window.SVPMS.apiPost) {
            const res = await window.SVPMS.apiPost('register_visitor', newVisitor);
            if (res && res.success && res.passId) {
                newVisitor.id = res.passId;
                if (res.qrToken) newVisitor.qrToken = res.qrToken;
                if (res.status) newVisitor.status = res.status;
            } else if (res && !res.success) {
                Swal.fire('Registration Failed', res.message || 'Could not submit visit request.', 'error');
                return;
            }
        }

        // Save reconciled record to localStorage
        let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
        visitors.unshift(newVisitor);
        localStorage.setItem('svpms_visitors', JSON.stringify(visitors));

        Swal.fire({
            title: 'Registration Successful!',
            text: `Your visit reference number is ${newVisitor.id}. Initial status: ${newVisitor.status}.`,
            icon: 'success',
            confirmButtonColor: '#2563EB',
            confirmButtonText: 'Track Status'
        }).then(() => {
            window.location.href = `status.aspx?visitorId=${encodeURIComponent(newVisitor.id)}`;
        });
    });
}

// Load tracking timeline
async function loadVisitorStatusTimeline() {
    const timelineContainer = document.getElementById('visitor-status-container');
    if (!timelineContainer) return;

    const urlParams = new URLSearchParams(window.location.search);
    const visitorId = urlParams.get('visitorId');

    if (!visitorId) {
        timelineContainer.innerHTML = `
            <div class="empty-state text-center py-5" data-aos="fade-up">
                <i class="bi bi-search empty-state-icon text-primary fs-1 mb-3"></i>
                <h5 class="text-bold">No Active Tracking File</h5>
                <p class="text-color-secondary">Please enter a Pass ID in the Track tab above to lookup live gate logs.</p>
            </div>
        `;
        return;
    }

    let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
    let visitor = visitors.find(v => v.id === visitorId);

    if (!visitor && window.SVPMS && window.SVPMS.apiGet) {
        try {
            const res = await window.SVPMS.apiGet('get_visitor_by_id', { id: visitorId });
            if (res && res.success && res.visitor) {
                visitor = {
                    id: res.visitor.id || res.visitor.PassId,
                    name: res.visitor.name || res.visitor.FullName,
                    company: res.visitor.company || res.visitor.Company,
                    email: res.visitor.email || res.visitor.Email,
                    phone: res.visitor.phone || res.visitor.Phone,
                    photo: res.visitor.photo || res.visitor.PhotoUrl,
                    idProof: res.visitor.idProof || res.visitor.IdProofUrl,
                    host: res.visitor.host || res.visitor.HostName,
                    department: res.visitor.department || res.visitor.DepartmentName,
                    purpose: res.visitor.purpose || res.visitor.Purpose,
                    date: res.visitor.date || res.visitor.VisitDate,
                    time: res.visitor.time || res.visitor.VisitTime,
                    status: res.visitor.status || res.visitor.Status
                };
            }
        } catch (e) { }
    }

    if (!visitor) {
        timelineContainer.innerHTML = `
            <div class="empty-state text-center py-5" data-aos="fade-up">
                <i class="bi bi-x-circle text-danger empty-state-icon fs-1 mb-3"></i>
                <h5 class="text-bold">Pass ID Not Found</h5>
                <p class="text-color-secondary">The ID "${visitorId}" does not exist or has expired. Please verify spelling.</p>
                <a href="index.aspx" class="btn btn-premium btn-premium-primary mt-3">Back to Portal Home</a>
            </div>
        `;
        return;
    }

    const status = visitor.status || 'Pending Review';
    const statusNorm = status.toLowerCase().trim();
    let s1 = '', s2 = '', s3 = '', s4 = '', s5 = '';
    
    if (statusNorm === 'draft') {
        s1 = 'active';
    } else if (statusNorm === 'pending' || statusNorm === 'pending review') {
        s1 = 'completed'; 
        s2 = 'active';    
    } else if (statusNorm === 'under verification' || statusNorm === 'pending approval') {
        s1 = 'completed';
        s2 = 'active';
    } else if (statusNorm === 'approved' || statusNorm === 'pass generated') {
        s1 = 'completed';
        s2 = 'completed';
        s3 = 'active';    
    } else if (statusNorm === 'inside' || statusNorm === 'checked in') {
        s1 = 'completed';
        s2 = 'completed';
        s3 = 'completed';
        s4 = 'active';    
    } else if (statusNorm === 'completed' || statusNorm === 'exited') {
        s1 = 'completed';
        s2 = 'completed';
        s3 = 'completed';
        s4 = 'completed';
        s5 = 'completed'; 
    } else if (statusNorm === 'rejected' || statusNorm === 'cancelled' || statusNorm === 'expired') {
        s1 = 'completed';
        s2 = 'completed';
        s3 = 'rejected';
    }

    // Dynamic QR generation if approved, pass generated, or inside
    let qrSectionHtml = '';
    const canShowQr = statusNorm === 'approved' || statusNorm === 'pass generated' || statusNorm === 'inside' || statusNorm === 'checked in';
    if (canShowQr) {
        qrSectionHtml = `
            <div class="mt-4 pt-4 border-top text-center" data-aos="zoom-in">
                <h6 class="text-bold text-color-primary mb-3"><i class="bi bi-qr-code-scan"></i> Your Digital Security Pass Card</h6>
                <div class="card p-4 mx-auto bg-card-theme border rounded-card shadow-sm" style="max-width: 320px;">
                    <div class="d-flex align-items-center gap-3 mb-3 text-start">
                        <img src="${visitor.photo}" class="rounded-circle border" style="width: 50px; height: 50px; object-fit: cover;">
                        <div>
                            <h6 class="text-bold text-color-primary mb-0">${visitor.name}</h6>
                            <small class="text-color-muted">${visitor.company}</small>
                        </div>
                    </div>
                    <div class="p-3 bg-white rounded-card border d-inline-block mx-auto mb-3" style="width: 140px; height: 140px; overflow: hidden; display: flex; align-items: center; justify-content: center;">
                        <div id="timeline-qr-canvas"></div>
                    </div>
                    <h5 class="text-bold text-primary mb-1">${visitor.id}</h5>
                    <span class="status-chip ${statusNorm.replace(/\s+/g, '-')} mx-auto d-inline-block mb-3">${status}</span>
                    <div class="d-flex gap-2">
                        <button onclick="window.print()" class="btn btn-premium btn-premium-primary btn-sm flex-grow-1"><i class="bi bi-printer"></i> Print Badge</button>
                        <button onclick="Swal.fire('Success', 'PDF version cached.', 'success')" class="btn btn-premium btn-premium-outline btn-sm flex-grow-1"><i class="bi bi-file-pdf"></i> Save PDF</button>
                    </div>
                </div>
            </div>
        `;
    }

    const defaultPhoto = 'https://images.unsplash.com/photo-1534528741775-53994a69daeb?auto=format&fit=facearea&facepad=2&w=256&h=256&q=80';

    let timelineHtml = `
        <div class="card-premium p-4 shadow-lg border" data-aos="fade-up">
            <!-- Profile Info Header -->
            <div class="d-flex align-items-center gap-3 mb-4 flex-wrap pb-3 border-bottom">
                <img src="${visitor.photo || defaultPhoto}" alt="Visitor Photo" class="rounded-circle border border-2 border-primary" style="width: 70px; height: 70px; object-fit: cover;">
                <div class="flex-grow-1">
                    <div class="d-flex align-items-center gap-2 flex-wrap">
                        <h4 class="text-bold text-color-primary mb-0">${visitor.name}</h4>
                        <span class="status-chip ${statusNorm.replace(/\s+/g, '-')}">${status}</span>
                    </div>
                    <p class="text-color-secondary mb-0 fs-7">Company: <strong>${visitor.company}</strong> | ID: <strong>${visitor.id}</strong></p>
                </div>
            </div>

            <!-- Profile Info Details Grid -->
            <div class="row g-3 fs-7 mb-4 bg-light bg-opacity-25 p-3 rounded-card border">
                <div class="col-md-6 border-end">
                    <h6 class="text-bold text-primary mb-2"><i class="bi bi-person-lines-fill"></i> Contact Details</h6>
                    <p class="mb-1 text-truncate"><strong>Email:</strong> ${visitor.email}</p>
                    <p class="mb-1"><strong>Phone:</strong> ${visitor.phone}</p>
                    <button type="button" class="btn btn-sm btn-link text-primary p-0 border-0 fs-8 mt-2" onclick="window.viewIdProof('${visitor.idProof}')"><i class="bi bi-card-image"></i> View Uploaded ID Proof</button>
                </div>
                <div class="col-md-6">
                    <h6 class="text-bold text-primary mb-2"><i class="bi bi-info-circle-fill"></i> Visit Schedule</h6>
                    <p class="mb-1"><strong>Host:</strong> ${visitor.host}</p>
                    <p class="mb-1"><strong>Dept:</strong> ${visitor.department}</p>
                    <p class="mb-1"><strong>Purpose:</strong> ${visitor.purpose}</p>
                    <p class="mb-0"><strong>Schedule:</strong> ${visitor.date} at ${visitor.time}</p>
                </div>
            </div>

            ${status === 'Rejected' ? `
                <div class="alert alert-danger d-flex align-items-center" role="alert">
                    <i class="bi bi-exclamation-octagon-fill me-3 fs-4"></i>
                    <div>
                        <strong>Visiting Request Denied:</strong> Your visit registration request has been rejected by the employee host. Please contact support or book a new slot.
                    </div>
                </div>
            ` : ''}

            <!-- Vertical Timeline Logs -->
            <h6 class="text-bold text-color-primary mb-3"><i class="bi bi-clock-history"></i> Access Audit Tracking Logs</h6>
            <ul class="timeline-vertical mt-2">
                <li class="timeline-item ${s1}">
                    <div class="timeline-marker"><i class="bi bi-send"></i></div>
                    <div class="timeline-content">
                        <h6 class="text-bold text-color-primary mb-0">Registration Request Submitted</h6>
                        <small class="text-color-muted">Done on form submission.</small>
                    </div>
                </li>
                <li class="timeline-item ${s2}">
                    <div class="timeline-marker"><i class="bi bi-eye"></i></div>
                    <div class="timeline-content">
                        <h6 class="text-bold text-color-primary mb-0">Host Employee Verification</h6>
                        <small class="text-color-muted">Under review by ${visitor.host}.</small>
                    </div>
                </li>
                <li class="timeline-item ${s3}">
                    <div class="timeline-marker"><i class="bi bi-qr-code"></i></div>
                    <div class="timeline-content">
                        <h6 class="text-bold text-color-primary mb-0">QR Digital Pass Generated</h6>
                        <small class="text-color-muted">Active immediately for scanning at gates upon approval.</small>
                    </div>
                </li>
                <li class="timeline-item ${s4}">
                    <div class="timeline-marker"><i class="bi bi-door-open"></i></div>
                    <div class="timeline-content">
                        <h6 class="text-bold text-color-primary mb-0">In-Facility (Inside Campus)</h6>
                        <small class="text-color-muted">Logged by security guard scanning upon gate arrival.</small>
                    </div>
                </li>
                <li class="timeline-item ${s5}">
                    <div class="timeline-marker"><i class="bi bi-check2-all"></i></div>
                    <div class="timeline-content">
                        <h6 class="text-bold text-color-primary mb-0">Visit Completed & Logged Out</h6>
                        <small class="text-color-muted">Logged by security guard scanning upon campus exit.</small>
                    </div>
                </li>
            </ul>

            <!-- QR Section placeholder -->
            ${qrSectionHtml}

            <div class="text-center mt-4">
                <a href="index.aspx" class="btn btn-premium btn-premium-outline"><i class="bi bi-house"></i> Portal Home</a>
            </div>
        </div>
    `;

    timelineContainer.innerHTML = timelineHtml;

    // Render offline QR Code if approved, pass generated, or inside (BUG-8 & BUG-11 fix)
    const canvasEl = document.getElementById('timeline-qr-canvas');
    if (canvasEl && canShowQr) {
        const qrPayload = visitor.qrToken || visitor.id;
        if (typeof QRCode !== 'undefined') {
            new QRCode(canvasEl, {
                text: qrPayload,
                width: 120,
                height: 120,
                colorDark: "#0F172A",
                colorLight: "#FFFFFF",
                correctLevel: QRCode.CorrectLevel.M
            });
        } else {
            canvasEl.innerHTML = `<img src="https://api.qrserver.com/v1/create-qr-code/?size=140x140&data=${encodeURIComponent(qrPayload)}" style="width:120px;height:120px;">`;
        }
    }
}

// Global function to view ID document proof popup
window.viewIdProof = function(url) {
    Swal.fire({
        imageUrl: url || 'https://placehold.co/400x250/2563eb/ffffff?text=No+ID+Doc+Found',
        imageAlt: 'Government ID Proof',
        title: 'Visitor ID Credentials Proof',
        confirmButtonColor: '#2563EB',
        confirmButtonText: 'Close Panel'
    });
};

// Public QR Pass page loader
async function loadVisitorQRPass() {
    const pubPass = document.getElementById('public-pass-id');
    if (!pubPass) return;

    const urlParams = new URLSearchParams(window.location.search);
    const visitorId = urlParams.get('visitorId') || 'VP-PUB2015';

    let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
    let visitor = visitors.find(v => v.id === visitorId);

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
                    date: v.VisitDate || v.date,
                    time: v.VisitTime || v.time,
                    status: v.Status || v.status,
                    photo: v.PhotoUrl || v.photo
                };
            }
        } catch(e) {}
    }

    if (visitor) {
        const nameEl = document.getElementById('pub-visitor-name');
        if (nameEl) nameEl.textContent = visitor.name;

        const compEl = document.getElementById('pub-visitor-company');
        if (compEl) compEl.textContent = visitor.company;

        const hostEl = document.getElementById('pub-visitor-host');
        if (hostEl) hostEl.textContent = visitor.host;

        const dateEl = document.getElementById('pub-visitor-date');
        if (dateEl) dateEl.textContent = visitor.date;

        const timeEl = document.getElementById('pub-visitor-time');
        if (timeEl) timeEl.textContent = visitor.time;

        const idEl = document.getElementById('pub-visitor-id');
        if (idEl) idEl.textContent = visitor.id;

        const statusBadge = document.getElementById('pub-visitor-status');
        if (statusBadge) {
            statusBadge.textContent = visitor.status;
            statusBadge.className = 'status-chip ' + visitor.status.toLowerCase();
        }

        const photoEl = document.getElementById('pub-visitor-photo');
        if (photoEl && visitor.photo) {
            photoEl.src = visitor.photo;
        }

        // Offline QR Pass Container
        const qrPassContainer = document.getElementById('pub-qr-code-container') || document.getElementById('public-pass-qr');
        if (qrPassContainer) {
            qrPassContainer.innerHTML = '';
            if (typeof QRCode !== 'undefined') {
                new QRCode(qrPassContainer, {
                    text: visitor.id,
                    width: 160,
                    height: 160,
                    colorDark: "#0F172A",
                    colorLight: "#FFFFFF",
                    correctLevel: QRCode.CorrectLevel.M
                });
            } else {
                qrPassContainer.innerHTML = `<img src="https://api.qrserver.com/v1/create-qr-code/?size=160x160&data=${encodeURIComponent(visitor.id)}" style="width:160px;height:160px;">`;
            }
        }

        // Print trigger
        const printBtn = document.getElementById('pub-print-pass-btn');
        if (printBtn) {
            printBtn.onclick = () => {
                window.print();
            };
        }
    }
}

function initNavbarAuth() {
    const role = localStorage.getItem('svpms_role');
    const name = localStorage.getItem('svpms_name');
    
    if (role && name) {
        const loginBtn = document.querySelector('a[href="../login.aspx"]');
        if (loginBtn) {
            // Transform into Logout button
            loginBtn.innerHTML = '<i class="bi bi-box-arrow-right text-danger"></i> Logout';
            loginBtn.href = '#';
            loginBtn.className = 'btn btn-premium btn-premium-outline border-danger text-danger fs-7 py-2';
            loginBtn.id = 'visitor-navbar-logout-btn';
            
            loginBtn.addEventListener('click', (e) => {
                e.preventDefault();
                Swal.fire({
                    title: 'Logout',
                    text: 'Are you sure you want to sign out of the staff session?',
                    icon: 'question',
                    showCancelButton: true,
                    confirmButtonColor: '#EF4444',
                    cancelButtonColor: '#E2E8F0',
                    confirmButtonText: 'Yes, Sign Out',
                    cancelButtonText: 'Cancel',
                    customClass: {
                        cancelButton: 'text-dark'
                    }
                }).then((result) => {
                    if (result.isConfirmed) {
                        localStorage.removeItem('svpms_role');
                        localStorage.removeItem('svpms_name');
                        
                        Swal.fire({
                            title: 'Signed Out!',
                            text: 'You have been logged out successfully.',
                            icon: 'success',
                            confirmButtonColor: '#2563EB'
                        }).then(() => {
                            window.location.reload();
                        });
                    }
                });
            });

            // Prepend Dashboard link shortcut
            const parent = loginBtn.parentElement;
            if (parent) {
                const dashBtn = document.createElement('a');
                dashBtn.href = `../${role}/dashboard.aspx`;
                dashBtn.className = 'btn btn-premium btn-premium-primary fs-7 py-2 me-2';
                dashBtn.innerHTML = '<i class="bi bi-speedometer2"></i> Dashboard';
                parent.insertBefore(dashBtn, loginBtn);
            }
        }
    }
}
