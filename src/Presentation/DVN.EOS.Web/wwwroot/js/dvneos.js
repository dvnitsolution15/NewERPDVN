// DVN-EOS Global JavaScript

// ── Auto-dismiss alerts ───────────────────────────────────────
document.querySelectorAll('.dvn-alert[data-auto-dismiss]').forEach(el => {
    setTimeout(() => el.remove(), parseInt(el.dataset.autoDismiss) || 5000);
});

// ── Active sidebar item highlighting ────────────────────────
(function() {
    const path = window.location.pathname.toLowerCase();
    document.querySelectorAll('.dvn-sidenav-item').forEach(item => {
        if (path.startsWith(item.getAttribute('href')?.toLowerCase())) {
            item.classList.add('active');
        }
    });
})();

// ── Sidebar scroll position persistence ─────────────────────
(function() {
    const SIDEBAR_KEY = 'dvn-sidebar-scroll';
    const sidebar = document.getElementById('dvn-sidebar');
    if (!sidebar) return;

    // Restore saved scroll position
    const saved = sessionStorage.getItem(SIDEBAR_KEY);
    if (saved !== null) {
        sidebar.scrollTop = parseInt(saved, 10);
    } else {
        // First visit or no saved position: scroll active item into view
        const active = sidebar.querySelector('.dvn-sidenav-item.active');
        if (active) active.scrollIntoView({ block: 'center', behavior: 'instant' });
    }

    // Save scroll position before every navigation
    document.querySelectorAll('.dvn-sidenav-item').forEach(item => {
        item.addEventListener('click', () => {
            sessionStorage.setItem(SIDEBAR_KEY, sidebar.scrollTop);
        });
    });
})();

// ── Notification count badge ─────────────────────────────────
async function loadNotificationCount() {
    try {
        const res = await fetch('/api/v1/notifications?pageSize=1', { credentials: 'include' });
        if (res.ok) {
            const json = await res.json();
            const el = document.getElementById('notif-count');
            if (el && json?.pagination?.totalRecords > 0) {
                el.textContent = json.pagination.totalRecords;
                el.style.display = 'inline';
            }
        }
    } catch {}
}
loadNotificationCount();

// ── Table row click navigation ───────────────────────────────
document.querySelectorAll('tr[data-href]').forEach(row => {
    row.style.cursor = 'pointer';
    row.addEventListener('click', () => { window.location = row.dataset.href; });
});

// ── Confirm dangerous actions ────────────────────────────────
document.querySelectorAll('[data-confirm]').forEach(el => {
    el.addEventListener('click', e => {
        if (!confirm(el.dataset.confirm)) e.preventDefault();
    });
});

// ── KPI tile drill-down ──────────────────────────────────────
document.querySelectorAll('.dvn-kpi[data-href]').forEach(tile => {
    tile.style.cursor = 'pointer';
    tile.addEventListener('click', () => { window.location = tile.dataset.href; });
});

// ── Auto-refresh for production board ───────────────────────
if (document.getElementById('production-board')) {
    setInterval(() => {
        htmx && htmx.trigger('#production-board', 'refresh');
    }, 60000);
}
