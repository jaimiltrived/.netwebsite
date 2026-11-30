/* svpms/assets/js/app.js 
 * Central API & Database Synchronization Engine for SVPMS
 */

(function () {
    function getApiUrl(action) {
        let base = 'api.ashx';
        const path = window.location.pathname.toLowerCase();
        if (path.includes('/admin/') || path.includes('/receptionist/') || path.includes('/security/') || path.includes('/visitor/')) {
            base = '../api.ashx';
        }
        return action ? `${base}?action=${encodeURIComponent(action)}` : base;
    }

    async function apiGet(action, params = {}) {
        let url = getApiUrl(action);
        const qs = new URLSearchParams(params).toString();
        if (qs) url += (url.includes('?') ? '&' : '?') + qs;
        try {
            const res = await fetch(url, { credentials: 'same-origin' });
            if (res.status === 403) {
                const p = window.location.pathname.toLowerCase();
                if (p.includes('/admin/') || p.includes('/receptionist/') || p.includes('/security/')) {
                    localStorage.removeItem('svpms_logged_in');
                    localStorage.removeItem('svpms_role');
                    window.location.href = '../login.aspx';
                }
                return null;
            }
            if (!res.ok) throw new Error('HTTP ' + res.status);
            return await res.json();
        } catch (err) {
            console.warn('API GET [' + action + '] failed:', err);
            return null;
        }
    }

    async function apiPost(action, body = {}) {
        const url = getApiUrl(action);
        try {
            const res = await fetch(url, {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(body)
            });
            let data = null;
            try { data = await res.json(); } catch (e) { }
            if (!res.ok) {
                return data || { success: false, message: 'HTTP ' + res.status };
            }
            return data;
        } catch (err) {
            console.warn('API POST [' + action + '] failed:', err);
            return { success: false, message: err.message || 'Network error' };
        }
    }

    async function syncWithDatabase() {
        try {
            // 1. Sync Visitors
            const visitors = await apiGet('get_visitors');
            if (visitors && Array.isArray(visitors)) {
                localStorage.setItem('svpms_visitors', JSON.stringify(visitors));
            }

            // 2. Sync Employees
            const employees = await apiGet('get_employees');
            if (employees && Array.isArray(employees)) {
                localStorage.setItem('svpms_employees', JSON.stringify(employees));
            }

            // 3. Sync Departments
            const departments = await apiGet('get_departments');
            if (departments && Array.isArray(departments)) {
                localStorage.setItem('svpms_departments', JSON.stringify(departments));
            }

            // 4. Sync Buildings
            const buildings = await apiGet('get_buildings');
            if (buildings && Array.isArray(buildings)) {
                localStorage.setItem('svpms_buildings', JSON.stringify(buildings));
            }

            // 5. Sync Gates
            const gates = await apiGet('get_gates');
            if (gates && Array.isArray(gates)) {
                localStorage.setItem('svpms_gates', JSON.stringify(gates));
            }

            // 6. Sync Blacklist
            const blacklist = await apiGet('get_blacklist');
            if (blacklist && Array.isArray(blacklist)) {
                localStorage.setItem('svpms_blacklist', JSON.stringify(blacklist));
                const ids = blacklist.map(b => b.passId || b.id).filter(Boolean);
                localStorage.setItem('svpms_blacklisted_ids', JSON.stringify(ids));
            }

            // 7. Sync KPIs if dashboard counters exist
            const kpiData = await apiGet('get_kpis');
            if (kpiData && kpiData.success) {
                updateKpiDom(kpiData);
            }

            // 8. Populate dynamic dropdown options
            populateDropdowns(employees, departments, buildings, gates);

            // Notify UI
            window.dispatchEvent(new CustomEvent('svpms:synced', { detail: { timestamp: new Date() } }));
        } catch (e) {
            console.warn('Sync failed:', e);
        }
    }

    function updateKpiDom(k) {
        const elToday = document.getElementById('kpi-today-visitors');
        if (elToday) elToday.textContent = k.todayVisitors;

        const elPending = document.getElementById('kpi-pending-approvals');
        if (elPending) elPending.textContent = k.pendingApprovals;

        const elInside = document.getElementById('kpi-visitors-inside');
        if (elInside) elInside.textContent = k.visitorsInside;

        const elTotal = document.getElementById('kpi-total-visitors');
        if (elTotal) elTotal.textContent = k.totalVisitors;

        const elCheckins = document.getElementById('kpi-today-checkins');
        if (elCheckins) elCheckins.textContent = k.todayCheckins;

        const elCheckouts = document.getElementById('kpi-today-checkouts');
        if (elCheckouts) elCheckouts.textContent = k.todayCheckouts;

        const elBl = document.getElementById('kpi-active-blacklist');
        if (elBl) elBl.textContent = k.activeBlacklist;
    }

    function populateDropdowns(employees, departments, buildings, gates) {
        // Populate Host Employee Dropdowns
        const hostSelects = ['wHost', 'vHost', 'walkHost', 'pubHost', 'editVisHost'];
        hostSelects.forEach(id => {
            const sel = document.getElementById(id);
            if (sel && employees && employees.length > 0) {
                const curVal = sel.value;
                sel.innerHTML = '<option value="">Choose Employee Host...</option>';
                employees.forEach(emp => {
                    const opt = document.createElement('option');
                    opt.value = emp.name;
                    opt.textContent = `${emp.name} (${emp.department || 'Staff'})`;
                    if (emp.name === curVal) opt.selected = true;
                    sel.appendChild(opt);
                });
            }
        });

        // Populate Department Dropdowns
        const deptSelects = ['wDept', 'vDept', 'pubDept', 'empDept', 'editEmpDept', 'editVisDept'];
        deptSelects.forEach(id => {
            const sel = document.getElementById(id);
            if (sel && departments && departments.length > 0) {
                const curVal = sel.value;
                sel.innerHTML = '<option value="">Choose Department...</option>';
                departments.forEach(dept => {
                    const opt = document.createElement('option');
                    opt.value = dept.name;
                    opt.textContent = dept.name;
                    if (dept.name === curVal) opt.selected = true;
                    sel.appendChild(opt);
                });
            }
        });

        // Populate Building Dropdowns
        const bldgSelects = ['deptBuilding', 'editDeptBuilding', 'gateBuilding', 'editGateBuilding'];
        bldgSelects.forEach(id => {
            const sel = document.getElementById(id);
            if (sel && buildings && buildings.length > 0) {
                const curVal = sel.value;
                sel.innerHTML = '<option value="">Choose Building...</option>';
                buildings.forEach(b => {
                    const opt = document.createElement('option');
                    opt.value = b.name;
                    opt.textContent = b.name;
                    if (b.name === curVal) opt.selected = true;
                    sel.appendChild(opt);
                });
            }
        });
    }

    // Expose SVPMS namespace
    window.validateAddVisitorServerForm = function () {
        const form = document.getElementById('addVisitorForm') || document.getElementById('add-visitor-form');
        if (!form) return true;
        if (window.SVPMSForms && !window.SVPMSForms.validateForm(form, true)) {
            const invalidLabels = Array.from(form.querySelectorAll('.is-invalid')).map(el => {
                const lbl = el.id ? form.querySelector(`label[for="${el.id}"]`) : null;
                return lbl ? lbl.textContent.replace('*', '').trim() : (el.placeholder || el.id || 'Field');
            });
            if (typeof Swal !== 'undefined') {
                Swal.fire({
                    icon: 'warning',
                    title: 'Data Not Saved — Check Form',
                    text: invalidLabels.length
                        ? 'Please fix or fill: ' + invalidLabels.join(', ')
                        : 'Please complete all required fields before submitting.',
                    confirmButtonColor: '#F59E0B'
                });
            }
            return false;
        }
        return true;
    };

    window.SVPMS = {
        getApiUrl,
        apiGet,
        apiPost,
        syncWithDatabase
    };

    window.approveVisitor = async function (visitorId, refresh = true) {
        if (window.SVPMS && window.SVPMS.apiPost) {
            await window.SVPMS.apiPost('update_visitor_status', { id: visitorId, status: 'Approved' });
        }
        let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
        const idx = visitors.findIndex(v => v.id === visitorId);
        if (idx !== -1) {
            visitors[idx].status = 'Approved';
            localStorage.setItem('svpms_visitors', JSON.stringify(visitors));
            if (typeof showSuccessToast === 'function') {
                showSuccessToast(`Visitor ${visitors[idx].name} approved.`);
            }
        }
        if (refresh) {
            setTimeout(() => location.reload(), 1000);
        }
    };

    window.rejectVisitor = function (visitorId, refresh = true) {
        Swal.fire({
            title: 'Reject Visit Request',
            text: 'Provide a reason for rejecting this visiting request:',
            input: 'text',
            inputPlaceholder: 'Reason for rejection...',
            showCancelButton: true,
            confirmButtonColor: '#EF4444',
            cancelButtonColor: '#E2E8F0',
            confirmButtonText: 'Confirm Reject',
            customClass: {
                cancelButton: 'text-dark'
            },
            inputValidator: (value) => {
                if (!value) {
                    return 'You need to write a reason!';
                }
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
                    if (typeof showSuccessToast === 'function') {
                        showSuccessToast('Visitor request rejected.');
                    }
                }
                if (refresh) {
                    setTimeout(() => location.reload(), 1000);
                }
            }
        });
    };

    window.requestCorrectionVisitor = function (visitorId, refresh = true) {
        Swal.fire({
            title: 'Request Correction / Info',
            text: 'Specify what document or detail the visitor needs to correct:',
            input: 'text',
            inputPlaceholder: 'e.g. Please re-upload clearer government ID...',
            showCancelButton: true,
            confirmButtonColor: '#F59E0B',
            confirmButtonText: 'Send Request',
            inputValidator: (value) => {
                if (!value) return 'Please specify the correction needed!';
            }
        }).then(async (result) => {
            if (result.isConfirmed) {
                if (window.SVPMS && window.SVPMS.apiPost) {
                    await window.SVPMS.apiPost('update_visitor_status', { id: visitorId, status: 'Under Verification', reason: result.value });
                }
                let visitors = JSON.parse(localStorage.getItem('svpms_visitors') || '[]');
                const idx = visitors.findIndex(v => v.id === visitorId);
                if (idx !== -1) {
                    visitors[idx].status = 'Under Verification';
                    localStorage.setItem('svpms_visitors', JSON.stringify(visitors));
                    if (typeof showWarningToast === 'function') {
                        showWarningToast('Correction request recorded.');
                    }
                }
                if (refresh) setTimeout(() => location.reload(), 1000);
            }
        });
    };

    document.addEventListener('DOMContentLoaded', () => {
        // Perform live sync with MySQL dotnet database
        syncWithDatabase();

        // Ensure Add Visitor Modal always has valid default date/time when opened
        document.addEventListener('shown.bs.modal', (e) => {
            if (e.target && e.target.id === 'addVisitorModal') {
                const dateEl = document.getElementById('addVisDate');
                if (dateEl && !dateEl.value) {
                    const d = new Date();
                    if (window.location.pathname.toLowerCase().includes('upcoming-visitors')) {
                        d.setDate(d.getDate() + 1);
                    }
                    dateEl.value = d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0');
                }
                const timeEl = document.getElementById('addVisTime');
                if (timeEl && !timeEl.value.trim()) {
                    timeEl.value = '10:00 AM';
                }
            }
        });

        // Initialize Bootstrap Tooltips
        const tooltipTriggerList = Array.from(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
        tooltipTriggerList.map(tooltipTriggerEl => new bootstrap.Tooltip(tooltipTriggerEl));

        // Initialize AOS
        if (typeof AOS !== 'undefined') {
            AOS.init({
                duration: 800,
                once: true,
                easing: 'ease-in-out'
            });
        }

        // Initialize charts if present
        if (typeof initAdminCharts === 'function' && (document.getElementById('visitorTrendChart') || document.getElementById('deptVisitorsChart') || document.getElementById('visitorStatusChart') || document.getElementById('gateTrafficChart'))) {
            initAdminCharts();
        }
        if (typeof initReceptionistCharts === 'function' && (document.getElementById('hourlyVisitorsChart') || document.getElementById('receptionStatusChart'))) {
            initReceptionistCharts();
        }
        if (typeof initSecurityCharts === 'function' && document.getElementById('securityTrafficChart')) {
            initSecurityCharts();
        }
    });
})();
