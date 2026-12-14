(() => {
    'use strict';

    const endpoint = new URL('.', document.currentScript.src);
    const words = {
        en: { open: 'Choose from gallery', title: 'Choose a profile picture', close: 'Close',
            save: 'Use this picture', saving: 'Saving…', saved: 'Profile picture updated.',
            failed: 'Could not save the picture. Try again.', loading: 'Loading previews…',
            empty: 'No profile pictures are available.',
            loadFailed: 'Some pictures could not load. Reopen the gallery to retry.' },
        he: { open: 'בחירה מהגלריה', title: 'בחירת תמונת פרופיל', close: 'סגירה',
            save: 'בחירת התמונה', saving: 'שומר…', saved: 'תמונת הפרופיל עודכנה.',
            failed: 'שמירת התמונה נכשלה. אפשר לנסות שוב.', loading: 'טוען תמונות…',
            empty: 'אין תמונות פרופיל בגלריה.',
            loadFailed: 'חלק מהתמונות לא נטענו. פתחו את הגלריה שוב כדי לנסות מחדש.' }
    };

    let closeGallery = null;
    let scheduled = false;

    function element(tag, className, text) {
        const node = document.createElement(tag);
        if (className) node.className = className;
        if (text) node.textContent = text;
        return node;
    }

    function button(className, title) {
        const node = element('button', className, title);
        node.type = 'button';
        return node;
    }

    function language() {
        return /^he(?:[-_]|$)/i.test(document.documentElement.lang) ||
            document.documentElement.dir === 'rtl' && !document.documentElement.lang ? 'he' : 'en';
    }

    function sameUser(first, second) {
        return typeof first === 'string' && typeof second === 'string' &&
            first.replace(/-/g, '').toLowerCase() === second.replace(/-/g, '').toLowerCase();
    }

    function request(client, url, options) {
        return fetch(url, { ...options, headers: {
            Authorization: 'MediaBrowser Client="Goldfish Gallery", Device="Jellyfin Web", DeviceId="goldfish-gallery", Version="1.0", Token="' + client.accessToken() + '"'
        } });
    }

    function showProfileImage(profile, client, userId, tag) {
        const preview = profile.querySelector('#image');
        if (!preview || !tag) return;
        preview.style.backgroundImage = 'url("' +
            client.getUserImageUrl(userId, { type: 'Primary', tag }) + '")';
        profile.querySelector('#btnAddImage')?.classList.add('hide');
        profile.querySelector('#btnDeleteImage')?.classList.remove('hide');
    }

    async function openGallery(client, userId, profile, trigger, notification) {
        const locale = language();
        const text = words[locale];
        const overlay = element('div', 'gf-overlay');
        overlay.dir = locale === 'he' ? 'rtl' : 'ltr';
        const panel = element('section', 'gf-panel');
        panel.setAttribute('role', 'dialog');
        panel.setAttribute('aria-modal', 'true');
        panel.setAttribute('aria-labelledby', 'gf-title');
        const heading = element('h2', 'gf-title', text.title);
        heading.id = 'gf-title';
        const close = button('gf-close', '×');
        close.setAttribute('aria-label', text.close);
        const header = element('div', 'gf-header');
        header.append(heading, close);
        const grid = element('div', 'gf-grid');
        const status = element('p', 'gf-status', text.loading);
        status.setAttribute('role', 'status');
        const save = button('gf-save', text.save);
        save.disabled = true;
        const footer = element('div', 'gf-footer');
        footer.append(status, save);
        panel.append(header, grid, footer);
        overlay.append(panel);
        document.body.append(overlay);

        const objectUrls = [];
        let closed = false;
        let busy = false;
        let selected = null;
        const tiles = [];

        function dismiss(force = false) {
            if (closed || (busy && !force)) return;
            closed = true;
            document.removeEventListener('keydown', handleKeys, true);
            overlay.remove();
            for (const url of objectUrls) URL.revokeObjectURL(url);
            closeGallery = null;
            if (trigger.isConnected) trigger.focus();
        }

        function handleKeys(event) {
            if (['Escape', 'BrowserBack', 'GoBack', 'Backspace'].includes(event.key) ||
                event.keyCode === 461 || event.keyCode === 10009) {
                event.preventDefault();
                event.stopImmediatePropagation();
                dismiss();
                return;
            }

            if (event.key === 'Tab') {
                const focusable = [close, ...tiles.map(tile => tile.node), save].filter(node => !node.disabled);
                const index = focusable.indexOf(document.activeElement);
                event.preventDefault();
                event.stopImmediatePropagation();
                focusable[(index + (event.shiftKey ? -1 : 1) + focusable.length) % focusable.length].focus();
                return;
            }

            if (!['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown'].includes(event.key)) return;
            event.preventDefault();
            event.stopImmediatePropagation();
            const current = tiles.find(tile => tile.node === document.activeElement);
            if (!current) {
                if (document.activeElement === close && event.key === 'ArrowDown') tiles.find(tile => !tile.node.disabled)?.node.focus();
                if (document.activeElement === save && event.key === 'ArrowUp') tiles.slice().reverse().find(tile => !tile.node.disabled)?.node.focus();
                return;
            }
            const horizontal = event.key === 'ArrowLeft' || event.key === 'ArrowRight';
            const positive = event.key === 'ArrowRight' || event.key === 'ArrowDown';
            const rect = current.node.getBoundingClientRect();
            const x = rect.left + rect.width / 2;
            const y = rect.top + rect.height / 2;
            let next;
            let distance = Infinity;
            for (const tile of tiles) {
                if (tile === current || tile.node.disabled) continue;
                const other = tile.node.getBoundingClientRect();
                const dx = other.left + other.width / 2 - x;
                const dy = other.top + other.height / 2 - y;
                const main = horizontal ? dx : dy;
                const cross = horizontal ? dy : dx;
                if ((positive ? main : -main) < 2 || horizontal && Math.abs(cross) > 2) continue;
                const score = Math.abs(main) + Math.abs(cross) * 3;
                if (score < distance) {
                    distance = score;
                    next = tile.node;
                }
            }
            if (next) next.focus();
            else if (event.key === 'ArrowUp') close.focus();
            else if (event.key === 'ArrowDown' && !save.disabled) save.focus();
        }

        closeGallery = dismiss;
        close.addEventListener('click', () => dismiss());
        overlay.addEventListener('click', event => { if (event.target === overlay) dismiss(); });
        document.addEventListener('keydown', handleKeys, true);
        close.focus();

        let avatars;
        try {
            const response = await request(client, new URL('avatars', endpoint), { cache: 'no-store' });
            if (!response.ok) throw new Error('Gallery unavailable');
            avatars = await response.json();
        } catch {
            status.textContent = text.loadFailed;
            return;
        }
        if (closed) return;
        if (!avatars.length) {
            status.textContent = text.empty;
            return;
        }

        for (const { id, name, hebrewName } of avatars) {
            const label = locale === 'he' ? hebrewName || name : name;
            const node = button('gf-avatar');
            node.disabled = true;
            node.setAttribute('aria-pressed', 'false');
            const img = element('img', 'gf-portrait');
            img.alt = '';
            img.width = 320;
            img.height = 320;
            node.append(img, element('span', 'gf-caption', label));
            grid.append(node);
            const tile = { id, node, img, blob: null };
            tiles.push(tile);
            node.addEventListener('click', () => {
                if (busy || !tile.blob) return;
                selected?.node.setAttribute('aria-pressed', 'false');
                selected = tile;
                node.setAttribute('aria-pressed', 'true');
                save.disabled = false;
            });
        }

        save.addEventListener('click', async () => {
            if (!selected || busy || !sameUser(userId, client.getCurrentUserId())) return;
            busy = true;
            save.disabled = true;
            close.disabled = true;
            status.textContent = text.saving;
            try {
                const file = new File([selected.blob], selected.id + '.jpg', { type: 'image/jpeg' });
                await client.uploadUserImage(userId, 'Primary', file);
                showProfileImage(profile, client, userId, Date.now());
                notification.textContent = text.saved;
                dismiss(true);
            } catch {
                busy = false;
                save.disabled = false;
                close.disabled = false;
                status.textContent = text.failed;
                save.focus();
            }
        });

        const results = await Promise.all(tiles.map(async tile => {
            try {
                const url = new URL('avatars/' + tile.id + '.jpg', endpoint);
                const response = await request(client, url, { cache: 'no-store' });
                if (!response.ok) return false;
                const blob = await response.blob();
                if (closed) return false;
                tile.blob = blob;
                const previewUrl = URL.createObjectURL(blob);
                objectUrls.push(previewUrl);
                tile.img.src = previewUrl;
                tile.node.disabled = false;
                return true;
            } catch {
                return false;
            }
        }));
        if (!closed && !busy) status.textContent = results.every(Boolean) ? '' : text.loadFailed;
    }

    function mount() {
        scheduled = false;
        const profile = document.querySelector('#userProfilePage');
        const upload = profile?.querySelector('#btnAddImage');
        const client = window.ApiClient;
        if (!profile || !upload || !client?.getCurrentUserId || !client?.uploadUserImage) return;
        const currentId = client.getCurrentUserId();
        const routeId = new URLSearchParams(location.hash.split('?')[1] || location.search).get('userId');
        if (!sameUser(currentId, routeId) || profile.querySelector('.gf-trigger')) return;

        const trigger = button('raised gf-trigger', words[language()].open);
        const notification = element('span', 'gf-notification');
        notification.setAttribute('role', 'status');
        upload.insertAdjacentElement('afterend', trigger);
        trigger.insertAdjacentElement('afterend', notification);
        const preview = profile.querySelector('#image');
        if (preview) {
            // A stale Jellyfin Web user query can still show its placeholder after upload.
            void request(client, new URL('../Users/Me', endpoint), { cache: 'no-store' })
                .then(response => response.ok ? response.json() : null)
                .then(user => {
                    if (profile.isConnected && sameUser(user?.Id, currentId) &&
                        preview.style.backgroundImage.includes('assets/img/avatar.png')) {
                        showProfileImage(profile, client, currentId, user.PrimaryImageTag);
                    }
                })
                .catch(() => {});
        }
        trigger.addEventListener('click', async () => {
            if (closeGallery || trigger.disabled || !sameUser(currentId, client.getCurrentUserId())) return;
            trigger.disabled = true;
            try {
                const user = await client.getCurrentUser();
                if (user?.Policy?.EnableUserPreferenceAccess === false || !trigger.isConnected) return;
                notification.textContent = '';
                void openGallery(client, currentId, profile, trigger, notification);
            } catch {
                notification.textContent = words[language()].failed;
            } finally {
                trigger.disabled = false;
            }
        });
    }

    function scheduleMount() {
        if (scheduled) return;
        scheduled = true;
        requestAnimationFrame(mount);
    }

    new MutationObserver(scheduleMount).observe(document.body, { childList: true, subtree: true });
    window.addEventListener('hashchange', () => {
        if (closeGallery) closeGallery(true);
        scheduleMount();
    });
    scheduleMount();
})();
