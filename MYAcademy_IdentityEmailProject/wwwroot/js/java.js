/* =========================================================
   Zelora — Arayüz etkileşimleri (Backend AJAX entegreli)
   ========================================================= */

document.addEventListener('DOMContentLoaded', function () {
    // Bootstrap tooltip'lerini başlat
    document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(el => new bootstrap.Tooltip(el));

    // Aydınlık / Karanlık Tema Geçişi (tek merkezden)
    const themeToggleBtn = document.getElementById('themeToggleBtn');
    const themeToggleIcon = document.getElementById('themeToggleIcon');
    const themeToggleText = document.getElementById('themeToggleText');
    const themeButtons = document.querySelectorAll('.theme-option');

    function applyTheme(theme) {
        document.documentElement.setAttribute('data-theme', theme);
        localStorage.setItem('postane-theme', theme);

        if (themeToggleIcon && themeToggleText) {
            if (theme === 'dark') {
                themeToggleIcon.className = 'bi bi-sun';
                themeToggleText.textContent = 'Aydınlık';
            } else {
                themeToggleIcon.className = 'bi bi-moon-stars';
                themeToggleText.textContent = 'Karanlık';
            }
        }

        themeButtons.forEach(button => {
            button.classList.toggle('active', button.dataset.theme === theme);
        });

        window.dispatchEvent(new CustomEvent('postane-theme-changed', { detail: { theme: theme } }));
    }

    applyTheme(localStorage.getItem('postane-theme') || 'light');

    if (themeToggleBtn) {
        themeToggleBtn.addEventListener('click', function () {
            const current = document.documentElement.getAttribute('data-theme') || 'light';
            applyTheme(current === 'dark' ? 'light' : 'dark');
        });
    }

    themeButtons.forEach(button => {
        button.addEventListener('click', function () {
            applyTheme(this.dataset.theme);
        });
    });

    // Sidebar aç / kapat
    const sidebarToggle = document.getElementById('sidebarToggle');
    const sidebarBackdrop = document.getElementById('sidebarBackdrop');

    if (sidebarToggle) {
        sidebarToggle.addEventListener('click', function () {
            if (window.innerWidth < 992) {
                document.body.classList.toggle('sidebar-open');
            } else {
                document.body.classList.toggle('sidebar-collapsed');
            }
        });
    }

    if (sidebarBackdrop) {
        sidebarBackdrop.addEventListener('click', function () {
            document.body.classList.remove('sidebar-open');
        });
    }
    const mailList = document.getElementById('mailList');
    if (!mailList) return; // Dashboard, Profil, CreateMessage, MessageDetail gibi sayfalarda çık

    const selectAll = document.getElementById('selectAll');
    const inboxSearch = document.getElementById('inboxSearch');
    const inboxToolbar = document.getElementById('inboxToolbar');
    const selectionInfo = document.getElementById('selectionInfo');
    const mailEmpty = document.getElementById('mailEmpty');
    const antiForgeryInput = document.querySelector('#antiForgeryForm input[name="__RequestVerificationToken"]');
    const csrfToken = antiForgeryInput ? antiForgeryInput.value : '';

    const deleteModalEl = document.getElementById('deleteModal');
    const deleteModal = deleteModalEl ? new bootstrap.Modal(deleteModalEl) : null;
    const appToastEl = document.getElementById('appToast');
    const appToast = appToastEl ? new bootstrap.Toast(appToastEl, { delay: 2500 }) : null;

    let activeFilter = 'all';

    function showToast(message) {
        if (!appToast) return;
        document.getElementById('appToastText').textContent = message;
        appToast.show();
    }

    function getAllMails() {
        return Array.from(mailList.querySelectorAll('.mail-item'));
    }

    function getVisibleMails() {
        return getAllMails().filter(mail => !mail.hidden);
    }

    function getSelectedMails() {
        return getAllMails().filter(mail => {
            const cb = mail.querySelector('.mail-check');
            return cb && cb.checked;
        });
    }

    function setTextIfExists(selector, value) {
        const el = document.querySelector(selector);
        if (el) el.textContent = value;
    }

    function updateCounts() {
        const mails = getAllMails();
        const total = mails.length;
        const unread = mails.filter(m => m.dataset.read === 'false').length;
        const starred = mails.filter(m => m.dataset.starred === 'true').length;

        setTextIfExists('#totalCount', total);
        setTextIfExists('#footerTotal', total);
        setTextIfExists('#unreadCount', unread);
        setTextIfExists('[data-count="all"]', total);
        setTextIfExists('[data-count="unread"]', unread);
        setTextIfExists('[data-count="starred"]', starred);

        if (mailList.dataset.folder === 'inbox') {
            setTextIfExists('#sidebarUnreadCount', unread);
        }
    }

    function applyFilters() {
        const term = inboxSearch ? inboxSearch.value.trim().toLocaleLowerCase('tr') : '';
        let visibleCount = 0;

        getAllMails().forEach(function (mail) {
            let matchesFilter = true;
            if (activeFilter === 'unread') matchesFilter = mail.dataset.read === 'false';
            if (activeFilter === 'starred') matchesFilter = mail.dataset.starred === 'true';

            const senderText = mail.querySelector('.mail-sender')?.textContent || '';
            const subjectText = mail.querySelector('.mail-subject')?.textContent || '';
            const previewText = mail.querySelector('.mail-preview')?.textContent || '';
            const text = (senderText + ' ' + subjectText + ' ' + previewText).toLocaleLowerCase('tr');

            const matchesSearch = text.includes(term);
            mail.hidden = !(matchesFilter && matchesSearch);
            if (!mail.hidden) visibleCount++;
        });

        if (mailEmpty) mailEmpty.hidden = visibleCount > 0;
        updateSelection();
    }

    document.querySelectorAll('.inbox-filter').forEach(function (button) {
        button.addEventListener('click', function () {
            document.querySelectorAll('.inbox-filter').forEach(b => b.classList.remove('active'));
            button.classList.add('active');
            activeFilter = button.dataset.filter;
            applyFilters();
        });
    });

    if (inboxSearch) {
        inboxSearch.addEventListener('input', applyFilters);
    }

    function updateSelection() {
        if (!selectAll || !inboxToolbar || !selectionInfo) return;
        const visible = getVisibleMails();
        const selected = getSelectedMails();

        getAllMails().forEach(function (mail) {
            const cb = mail.querySelector('.mail-check');
            mail.classList.toggle('is-selected', cb ? cb.checked : false);
        });

        const allVisibleSelected = visible.length > 0 &&
            visible.every(mail => mail.querySelector('.mail-check')?.checked);

        selectAll.checked = allVisibleSelected;
        selectAll.indeterminate = selected.length > 0 && !allVisibleSelected;

        inboxToolbar.classList.toggle('has-selection', selected.length > 0);
        selectionInfo.textContent = selected.length > 0 ? selected.length + ' mesaj seçildi' : '';
    }

    if (selectAll) {
        selectAll.addEventListener('change', function () {
            getVisibleMails().forEach(function (mail) {
                const cb = mail.querySelector('.mail-check');
                if (cb) cb.checked = selectAll.checked;
            });
            updateSelection();
        });
    }

    mailList.addEventListener('change', function (event) {
        if (event.target.classList.contains('mail-check')) updateSelection();
    });

    // Yıldız ekle / kaldır (veritabanına kaydeder)
    mailList.addEventListener('click', async function (event) {
        const starBtn = event.target.closest('.mail-star');
        if (!starBtn) return;

        const mail = starBtn.closest('.mail-item');
        if (!mail) return;
        const id = mail.dataset.id;

        const formData = new FormData();
        formData.append('id', id);
        formData.append('__RequestVerificationToken', csrfToken);

        const response = await fetch('/Message/ToggleStar', {
            method: 'POST',
            headers: { 'X-Requested-With': 'XMLHttpRequest' },
            body: formData
        });

        if (response.ok) {
            const result = await response.json();
            mail.dataset.starred = result.isStarred ? 'true' : 'false';
            const icon = starBtn.querySelector('i');
            if (icon) icon.className = result.isStarred ? 'bi bi-star-fill' : 'bi bi-star';

            const sidebarStarred = document.getElementById('sidebarStarredCount');
            if (sidebarStarred) {
                const current = parseInt(sidebarStarred.textContent || '0', 10);
                sidebarStarred.textContent = Math.max(0, current + (result.isStarred ? 1 : -1));
            }

            if (mailList.dataset.folder === 'starred' && !result.isStarred) {
                mail.remove();
            }

            updateCounts();
            applyFilters();
        }
    });

    // Toplu okundu / okunmadı işaretle
    async function bulkSetReadState(isRead) {
        const selected = getSelectedMails();
        if (selected.length === 0) return;

        const formData = new FormData();
        selected.forEach(m => formData.append('ids', m.dataset.id));
        formData.append('isRead', isRead ? 'true' : 'false');
        formData.append('__RequestVerificationToken', csrfToken);

        const response = await fetch('/Message/BulkUpdateRead', {
            method: 'POST',
            body: formData
        });

        if (response.ok) {
            selected.forEach(function (mail) {
                mail.dataset.read = isRead ? 'true' : 'false';
                const cb = mail.querySelector('.mail-check');
                if (cb) cb.checked = false;
            });
            updateCounts();
            applyFilters();
            showToast(isRead ? 'Seçili mesajlar okundu olarak işaretlendi.' : 'Seçili mesajlar okunmadı olarak işaretlendi.');
        }
    }

    document.getElementById('markReadBtn')?.addEventListener('click', () => bulkSetReadState(true));
    document.getElementById('markUnreadBtn')?.addEventListener('click', () => bulkSetReadState(false));

    // Toplu Çöp Kutusu'na taşıma
    document.getElementById('deleteBtn')?.addEventListener('click', function () {
        const count = getSelectedMails().length;
        if (count === 0 || !deleteModal) return;
        document.getElementById('deleteCount').textContent = count;
        deleteModal.show();
    });

    document.getElementById('confirmDeleteBtn')?.addEventListener('click', async function () {
        const selected = getSelectedMails();
        if (selected.length === 0) return;

        const formData = new FormData();
        selected.forEach(m => formData.append('ids', m.dataset.id));
        formData.append('__RequestVerificationToken', csrfToken);

        const response = await fetch('/Message/BulkMoveToTrash', {
            method: 'POST',
            body: formData
        });

        if (response.ok) {
            selected.forEach(mail => mail.remove());
            deleteModal?.hide();
            updateCounts();
            applyFilters();
            showToast(selected.length + " mesaj Çöp Kutusu'na taşındı.");
        }
    });
});
