// AI Career Planner — Client-side JavaScript

// Initialize Mermaid if it exists (e.g. on Result page)
if (typeof mermaid !== 'undefined') {
    mermaid.initialize({
        startOnLoad: true,
        theme: 'default',
        securityLevel: 'loose',
    });
}

// ── Utility functions ──────────────────────────────────────────────

/**
 * Show a toast notification (Bootstrap 5).
 */
function showToast(message, type = 'info') {
    const colors = {
        info: 'text-bg-primary',
        success: 'text-bg-success',
        danger: 'text-bg-danger',
        warning: 'text-bg-warning',
    };

    const container = document.getElementById('toastContainer');
    if (!container) return;

    const toast = document.createElement('div');
    toast.className = `toast align-items-center border-0 ${colors[type] || colors.info} show`;
    toast.role = 'alert';
    toast.innerHTML = `
        <div class="d-flex">
            <div class="toast-body">${message}</div>
            <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>
        </div>
    `;
    container.appendChild(toast);

    setTimeout(() => {
        toast.remove();
    }, 4000);
}

/**
 * Format date to Indonesian locale.
 */
function formatDate(dateStr) {
    return new Date(dateStr).toLocaleDateString('id-ID', {
        year: 'numeric',
        month: 'long',
        day: 'numeric',
        hour: '2-digit',
        minute: '2-digit',
    });
}


window.getClerkUserInfo = async function () {
    if (!window.clerkAuth) throw new Error('Clerk helper tidak tersedia');
    return await window.clerkAuth.getUserInfo();
};

console.log('AI Career Planner — JS loaded.');