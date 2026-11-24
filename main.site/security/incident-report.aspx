<%@ Page Title="Incident Reporting" Language="C#" MasterPageFile="~/Portal.Master" AutoEventWireup="true" CodeBehind="incident-report.aspx.cs" Inherits="main.site.SecurityIncidentReport" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <!-- Flatpickr Date/Time Picker CSS -->
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/flatpickr/dist/flatpickr.min.css" />
    <style>
        .char-counter {
            font-size: 0.75rem;
            color: var(--text-secondary);
            font-weight: 500;
            transition: color var(--transition-fast);
        }
        .char-counter.valid {
            color: #10b981;
        }
        .priority-option-card {
            border: 1px solid var(--border-color);
            border-radius: var(--radius-input);
            padding: 10px 16px;
            background-color: var(--input-bg);
            transition: all var(--transition-fast);
            cursor: pointer;
        }
        .priority-option-card:hover {
            border-color: var(--primary);
            background-color: rgba(var(--primary-rgb), 0.04);
        }
        .form-check-input:checked ~ .priority-label-text {
            font-weight: 700;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <!-- Main Content -->
    <main class="main-content flex-grow-1">
        <div class="card-premium" style="max-width: 780px; margin: 0 auto;" data-aos="fade-up">
            <div class="mb-4 d-flex justify-content-between align-items-start flex-wrap gap-2">
                <div>
                    <h5 class="text-bold mb-1 text-color-primary">
                        <i class="bi bi-shield-exclamation text-danger me-2"></i>Submit Security Incident Report
                    </h5>
                    <p class="text-color-secondary fs-7 mb-0">Record and report gate violations, unauthorized intrusions, or safety alerts inside campus premises.</p>
                </div>
                <span class="badge bg-danger-subtle text-danger border border-danger-subtle px-3 py-2 rounded-pill fs-8">
                    <i class="bi bi-broadcast me-1"></i> Live Dispatch
                </span>
            </div>

            <div id="incident-report-form" class="needs-validation" novalidate>
                <div class="row g-3">
                    <!-- Incident Type -->
                    <div class="col-md-6">
                        <label class="form-label-premium" for="incType">Incident Type<span class="required-indicator">*</span></label>
                        <select class="form-select form-control-premium text-color-primary" id="incType" required data-error-message="Please select an incident type.">
                            <option value="">Choose Incident Type...</option>
                            <option value="Unauthorized Gate Intrusion">Unauthorized Gate Intrusion</option>
                            <option value="Banned Pass Attempt">Banned Pass Attempt</option>
                            <option value="Visitor Misbehavior / Altercation">Visitor Misbehavior / Altercation</option>
                            <option value="CCTV Device Failure">CCTV Device Failure</option>
                            <option value="Unregistered Vehicle / Parking Violation">Unregistered Vehicle / Parking Violation</option>
                            <option value="Identity Impersonation / Fake ID">Identity Impersonation / Fake ID</option>
                            <option value="Other Safety Violations">Other Safety Violations</option>
                        </select>
                        <div class="invalid-feedback">Please select an incident type.</div>
                    </div>

                    <!-- Incident Location / Gate -->
                    <div class="col-md-6">
                        <label class="form-label-premium" for="incGate">Incident Location / Gate<span class="required-indicator">*</span></label>
                        <select class="form-select form-control-premium text-color-primary" id="incGate" required data-error-message="Please choose the incident location / gate.">
                            <option value="">Select Location...</option>
                            <option value="Main Entrance Gate A">Main Entrance Gate A</option>
                            <option value="North Service Gate B">North Service Gate B</option>
                            <option value="VIP Gate C">VIP Gate C</option>
                            <option value="General Campus Area">General Campus Area</option>
                            <option value="Student Parking Area">Student Parking Area</option>
                            <option value="Admin Block Lobby">Admin Block Lobby</option>
                        </select>
                        <div class="invalid-feedback">Please choose the incident location.</div>
                    </div>

                    <!-- Incident Date -->
                    <div class="col-md-6">
                        <label class="form-label-premium" for="incDate">Incident Date<span class="required-indicator">*</span></label>
                        <div class="position-relative">
                            <input type="text" class="form-control form-control-premium datepicker-premium incident-datepicker" id="incDate" placeholder="YYYY-MM-DD" required data-error-message="Please select the incident date.">
                            <i class="bi bi-calendar-event position-absolute text-color-muted" style="right: 14px; top: 12px; pointer-events: none;"></i>
                        </div>
                        <div class="invalid-feedback">Please select the incident date.</div>
                    </div>

                    <!-- Incident Time -->
                    <div class="col-md-6">
                        <label class="form-label-premium" for="incTime">Incident Time<span class="required-indicator">*</span></label>
                        <div class="position-relative">
                            <input type="text" class="form-control form-control-premium timepicker-premium" id="incTime" placeholder="HH:MM" required data-error-message="Please select incident time.">
                            <i class="bi bi-clock position-absolute text-color-muted" style="right: 14px; top: 12px; pointer-events: none;"></i>
                        </div>
                        <div class="invalid-feedback">Please select incident time.</div>
                    </div>

                    <!-- Description of Incident -->
                    <div class="col-md-12">
                        <div class="d-flex justify-content-between align-items-center mb-1">
                            <label class="form-label-premium mb-0" for="incDesc">Description of Incident<span class="required-indicator">*</span></label>
                            <span class="char-counter" id="incDesc-counter">0 / 10 characters minimum</span>
                        </div>
                        <textarea class="form-control form-control-premium" id="incDesc" rows="4" placeholder="Detail the events that occurred, persons involved, vehicle numbers, or observations..." required minlength="10" data-error-message="Please describe the incident in detail (at least 10 characters)."></textarea>
                        <div class="invalid-feedback">Please describe the incident in detail (at least 10 characters).</div>
                    </div>

                    <!-- Upload Evidence -->
                    <div class="col-12">
                        <label class="form-label-premium">Attach CCTV Snapshot / Evidence Image <span class="text-color-muted fs-8">(Optional - Max 5MB, JPG/PNG)</span></label>
                        <div class="upload-dropzone p-3" id="evidence-dropzone" data-preview="evidence-preview-container">
                            <i class="bi bi-cloud-arrow-up-fill upload-icon fs-2"></i>
                            <div class="fs-8 text-bold">Drop Evidence JPG/PNG Files</div>
                            <small class="text-color-muted d-block mt-1">or click to browse from device</small>
                            <input type="file" class="upload-file-input" id="evidence-file-input" accept="image/png, image/jpeg, image/jpg">
                        </div>
                        <div class="upload-preview-container text-center p-2" id="evidence-preview-container" style="display: none;">
                            <img id="evidence-preview-img" class="upload-preview-image rounded border shadow" style="max-height: 140px; object-fit: contain;">
                            <button type="button" class="remove-upload-btn" id="btn-remove-evidence" title="Remove attachment"><i class="bi bi-trash"></i></button>
                        </div>
                    </div>

                    <!-- Alert Priority -->
                    <div class="col-12">
                        <label class="form-label-premium d-block mb-2">Alert Severity Priority</label>
                        <div class="d-flex flex-wrap gap-3">
                            <label class="priority-option-card form-check form-check-inline m-0 flex-grow-1" for="prHigh">
                                <input class="form-check-input" type="radio" name="priorityOptions" id="prHigh" value="High" checked>
                                <span class="priority-label-text text-danger fs-7 ms-2">
                                    <i class="bi bi-exclamation-octagon-fill me-1"></i> High Severity (Alert Admin)
                                </span>
                            </label>
                            <label class="priority-option-card form-check form-check-inline m-0 flex-grow-1" for="prMed">
                                <input class="form-check-input" type="radio" name="priorityOptions" id="prMed" value="Medium">
                                <span class="priority-label-text text-warning fs-7 ms-2">
                                    <i class="bi bi-exclamation-triangle-fill me-1"></i> Medium Priority
                                </span>
                            </label>
                            <label class="priority-option-card form-check form-check-inline m-0 flex-grow-1" for="prLow">
                                <input class="form-check-input" type="radio" name="priorityOptions" id="prLow" value="Low">
                                <span class="priority-label-text text-secondary fs-7 ms-2">
                                    <i class="bi bi-info-circle-fill me-1"></i> Low Priority
                                </span>
                            </label>
                        </div>
                    </div>
                </div>

                <div class="text-end border-top pt-4 mt-4">
                    <button type="button" onclick="location.href='dashboard.aspx'" class="btn btn-premium btn-premium-outline me-2">Cancel</button>
                    <button type="button" id="btn-submit-incident" class="btn btn-premium btn-premium-primary">
                        <i class="bi bi-send-fill me-1"></i> Submit Safety Report
                    </button>
                </div>
            </div>
        </div>
    </main>
</asp:Content>

<asp:Content ID="Content3" ContentPlaceHolderID="ScriptsContent" runat="server">
<script src="https://cdn.jsdelivr.net/npm/flatpickr"></script>
<script>
    document.addEventListener('DOMContentLoaded', () => {
        const incidentForm = document.getElementById('incident-report-form');
        const submitBtn = document.getElementById('btn-submit-incident');
        const descInput = document.getElementById('incDesc');
        const descCounter = document.getElementById('incDesc-counter');
        const dateInput = document.getElementById('incDate');
        const timeInput = document.getElementById('incTime');

        // Initialize Flatpickr for Incident Report with today or past allowed
        if (typeof flatpickr !== 'undefined') {
            flatpickr(dateInput, {
                dateFormat: 'Y-m-d',
                maxDate: 'today',
                defaultDate: 'today',
                disableMobile: true,
                onChange: function(selectedDates, dateStr) {
                    if (window.SVPMSForms) {
                        window.SVPMSForms.validateField(dateInput, false);
                    }
                }
            });

            const now = new Date();
            const currentHours = String(now.getHours()).padStart(2, '0');
            const currentMinutes = String(now.getMinutes()).padStart(2, '0');
            flatpickr(timeInput, {
                enableTime: true,
                noCalendar: true,
                dateFormat: 'H:i',
                defaultDate: `${currentHours}:${currentMinutes}`,
                disableMobile: true,
                onChange: function(selectedDates, dateStr) {
                    if (window.SVPMSForms) {
                        window.SVPMSForms.validateField(timeInput, false);
                    }
                }
            });
        }

        // Live character counter for description
        if (descInput && descCounter) {
            const updateCounter = () => {
                const len = descInput.value.trim().length;
                descCounter.textContent = `${len} / 10 characters minimum`;
                if (len >= 10) {
                    descCounter.classList.add('valid');
                } else {
                    descCounter.classList.remove('valid');
                }
            };
            descInput.addEventListener('input', updateCounter);
            updateCounter();
        }

        // Setup real-time validation triggers on form fields
        if (incidentForm) {
            const requiredFields = incidentForm.querySelectorAll('input[required], select[required], textarea[required]');
            requiredFields.forEach(field => {
                field.addEventListener('input', () => {
                    if (field.classList.contains('is-invalid') || incidentForm.classList.contains('was-validated')) {
                        if (window.SVPMSForms) {
                            window.SVPMSForms.validateField(field, false);
                        }
                    }
                });
                field.addEventListener('change', () => {
                    if (window.SVPMSForms) {
                        window.SVPMSForms.validateField(field, false);
                    }
                });
                field.addEventListener('blur', () => {
                    if (window.SVPMSForms) {
                        window.SVPMSForms.validateField(field, false);
                    }
                });
            });
        }

        // Submit action with validation and storage
        if (submitBtn && incidentForm) {
            submitBtn.addEventListener('click', (e) => {
                e.preventDefault();

                // 1. Perform complete form validation
                let isValid = true;
                if (window.SVPMSForms) {
                    isValid = window.SVPMSForms.validateForm(incidentForm, true);
                } else {
                    // Fallback validation if forms.js not available
                    const requiredElements = incidentForm.querySelectorAll('[required]');
                    let firstInvalid = null;
                    requiredElements.forEach(el => {
                        const val = (el.value || '').trim();
                        const minLength = el.getAttribute('minlength') ? parseInt(el.getAttribute('minlength'), 10) : 0;
                        if (!val || (minLength > 0 && val.length < minLength)) {
                            el.classList.add('is-invalid');
                            el.classList.remove('is-valid');
                            isValid = false;
                            if (!firstInvalid) firstInvalid = el;
                        } else {
                            el.classList.remove('is-invalid');
                            el.classList.add('is-valid');
                        }
                    });
                    if (!isValid && firstInvalid) {
                        incidentForm.classList.add('was-validated');
                        firstInvalid.focus();
                        firstInvalid.scrollIntoView({ behavior: 'smooth', block: 'center' });
                    }
                }

                if (!isValid) {
                    if (typeof showWarningToast === 'function') {
                        showWarningToast('Please fill in all required fields marked with an asterisk (*).');
                    }
                    return;
                }

                // 2. Gather verified form values
                const incType = document.getElementById('incType').value;
                const incGate = document.getElementById('incGate').value;
                const incDate = document.getElementById('incDate').value;
                const incTime = document.getElementById('incTime').value;
                const incDesc = document.getElementById('incDesc').value.trim();
                const selectedPriority = document.querySelector('input[name="priorityOptions"]:checked')?.value || 'High';
                const previewImg = document.getElementById('evidence-preview-img');
                const evidenceSrc = previewImg && previewImg.src && previewImg.src.startsWith('data:') ? previewImg.src : null;
                const reportedBy = localStorage.getItem('svpms_name') || 'Officer Vikram Singh';

                // Show button loading state
                const originalBtnText = submitBtn.innerHTML;
                submitBtn.disabled = true;
                submitBtn.innerHTML = '<span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>Registering Report...';

                // Generate Incident Number
                const incidentId = 'INC-' + new Date().getFullYear() + '-' + Math.floor(1000 + Math.random() * 9000);

                // Save report into localStorage
                try {
                    const incidents = JSON.parse(localStorage.getItem('svpms_incidents') || '[]');
                    const newIncident = {
                        id: incidentId,
                        type: incType,
                        gate: incGate,
                        date: incDate,
                        time: incTime,
                        description: incDesc,
                        priority: selectedPriority,
                        evidence: evidenceSrc,
                        reportedBy: reportedBy,
                        createdAt: new Date().toISOString()
                    };
                    incidents.unshift(newIncident);
                    localStorage.setItem('svpms_incidents', JSON.stringify(incidents));
                } catch (err) {
                    console.error('Error saving incident report to localStorage:', err);
                }

                // Trigger confirmation dialog
                setTimeout(() => {
                    submitBtn.disabled = false;
                    submitBtn.innerHTML = originalBtnText;

                    Swal.fire({
                        title: 'Incident Report Logged!',
                        html: `
                            <div class="text-start fs-7 p-2 bg-light rounded border my-2">
                                <div class="mb-1"><strong>Report ID:</strong> <span class="badge bg-primary">${incidentId}</span></div>
                                <div class="mb-1"><strong>Incident Type:</strong> ${incType}</div>
                                <div class="mb-1"><strong>Location / Gate:</strong> ${incGate}</div>
                                <div class="mb-1"><strong>Date & Time:</strong> ${incDate} at ${incTime}</div>
                                <div><strong>Severity:</strong> <span class="badge ${selectedPriority === 'High' ? 'bg-danger' : selectedPriority === 'Medium' ? 'bg-warning text-dark' : 'bg-secondary'}">${selectedPriority}</span></div>
                            </div>
                            <p class="text-color-secondary fs-8 mt-2 mb-0">Dispatched immediately to Campus Security Control and Administration.</p>
                        `,
                        icon: 'success',
                        confirmButtonText: 'Return to Dashboard',
                        confirmButtonColor: '#2563EB'
                    }).then(() => {
                        window.location.href = 'dashboard.aspx';
                    });
                }, 400);
            });
        }
    });
</script>
</asp:Content>
