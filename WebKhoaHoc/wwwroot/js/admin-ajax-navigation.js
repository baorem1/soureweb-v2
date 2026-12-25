(() => {
    const pageContent = document.getElementById('adminPageContent');
    const status = document.getElementById('adminAjaxStatus');
    const sidebar = document.querySelector('.admin-sidebar-card');
    if (!pageContent || !status || !sidebar) return;

    const loadedScripts = new Set(
        Array.from(document.scripts)
            .filter(script => script.src)
            .map(script => new URL(script.src, document.baseURI).href)
    );
    const loadedStylesheets = new Set(
        Array.from(document.head.querySelectorAll('link[rel~="stylesheet"][href]'))
            .map(link => new URL(link.href, document.baseURI).href)
    );
    const activeStyles = {
        ChamSocKhachHang: ['bg-warning', 'text-dark'],
        BaoLoi: ['bg-danger'],
        LuatAI: ['bg-warning', 'text-dark'],
        YouTube: ['bg-danger'],
        ThongBao: ['bg-info'],
        NhatKyHoatDong: ['bg-secondary']
    };
    const activeClasses = ['active', 'bg-primary', 'bg-warning', 'bg-danger', 'bg-info', 'bg-secondary', 'text-dark', 'shadow-sm', 'fw-semibold'];

    function showStatus(message, isError) {
        status.textContent = message;
        status.className = `alert ${isError ? 'alert-danger' : 'alert-info'} mb-3`;
    }

    function hideStatus() {
        status.textContent = '';
        status.className = 'alert d-none mb-3';
    }

    function isAdminUrl(value) {
        const url = new URL(value, window.location.href);
        return url.origin === window.location.origin && /^\/Admin(?:\/|$)/i.test(url.pathname);
    }

    function isYouTubeOAuthUrl(value) {
        return /\/Admin\/YouTube\/Connect(?:\/|$|\?)/i.test(new URL(value, window.location.href).pathname + new URL(value, window.location.href).search);
    }

    function updateActiveLink(value) {
        const path = new URL(value, window.location.href).pathname.replace(/\/+$/, '') || '/';
        const links = Array.from(sidebar.querySelectorAll('a.nav-link[href^="/Admin/"]'));
        const activeLink = links
            .filter(link => {
                const linkPath = new URL(link.href, window.location.href).pathname.replace(/\/+$/, '');
                return path === linkPath || path.startsWith(`${linkPath}/`);
            })
            .sort((left, right) => right.pathname.length - left.pathname.length)[0];

        for (const link of links) {
            link.classList.remove(...activeClasses);
            link.classList.add('opacity-75');
        }

        if (activeLink) {
            activeLink.classList.remove('opacity-75');
            activeLink.classList.add('active', 'shadow-sm', 'fw-semibold', ...(activeStyles[activeLink.pathname.split('/')[2]] || ['bg-primary']));
        }
    }

    function initializeTableSearch(root) {
        const normalize = value => value
            .normalize('NFD')
            .replace(/[\u0300-\u036f]/g, '')
            .replace(/đ/g, 'd')
            .replace(/Đ/g, 'D')
            .toLocaleLowerCase('vi')
            .trim();

        root.querySelectorAll('[data-admin-table-search]').forEach(input => {
            if (input.dataset.adminSearchInitialized) return;
            input.dataset.adminSearchInitialized = 'true';

            const tableId = input.dataset.adminTableSearch;
            const table = root.querySelector(`#${CSS.escape(tableId)}`);
            if (!table) return;

            const counter = root.querySelector(`[data-admin-table-search-count="${tableId}"]`);
            const emptyMessage = root.querySelector(`[data-admin-table-search-empty="${tableId}"]`);
            const clearButton = root.querySelector(`[data-admin-table-search-clear="${tableId}"]`);
            const filterRows = () => {
                const rows = Array.from(table.querySelectorAll('tbody tr[data-search-row]'));
                const query = normalize(input.value);
                let visibleCount = 0;
                rows.forEach(row => {
                    const matches = normalize(row.textContent || '').includes(query);
                    row.classList.toggle('d-none', !matches);
                    if (matches) visibleCount++;
                });
                if (counter) counter.textContent = `Hiển thị ${visibleCount}/${rows.length} mục`;
                if (emptyMessage) emptyMessage.classList.toggle('d-none', visibleCount > 0 || rows.length === 0);
            };

            input.addEventListener('input', filterRows);
            clearButton?.addEventListener('click', () => {
                input.value = '';
                filterRows();
                input.focus();
            });
            filterRows();
        });
    }

    function closeOpenModals() {
        document.querySelectorAll('.modal.show').forEach(modalElement => {
            window.bootstrap?.Modal.getInstance(modalElement)?.hide();
        });
        pageContent.querySelectorAll('input.flatpickr-input').forEach(input => {
            input._flatpickr?.destroy();
        });
        pageContent.querySelectorAll('canvas').forEach(canvas => {
            window.Chart?.getChart?.(canvas)?.destroy();
        });
        document.querySelectorAll('.modal-backdrop').forEach(backdrop => backdrop.remove());
        document.body.classList.remove('modal-open');
        document.body.style.removeProperty('overflow');
        document.body.style.removeProperty('padding-right');
    }

    function shouldRunScript(script) {
        const type = (script.getAttribute('type') || '').toLowerCase();
        if (type && type !== 'text/javascript' && type !== 'application/javascript') return false;
        if (!script.src && script.textContent.includes('data-admin-table-search')) return false;
        return Boolean(script.closest('#adminPageContent') || script.parentElement?.tagName === 'BODY');
    }

    async function runPageScripts(parsedPage, pageUrl) {
        for (const script of parsedPage.querySelectorAll('script')) {
            if (!shouldRunScript(script)) continue;

            if (script.src) {
                const sourceUrl = new URL(script.getAttribute('src'), pageUrl).href;
                if (loadedScripts.has(sourceUrl)) continue;

                await new Promise((resolve, reject) => {
                    const newScript = document.createElement('script');
                    newScript.src = sourceUrl;
                    newScript.async = false;
                    newScript.onload = resolve;
                    newScript.onerror = () => {
                        loadedScripts.delete(sourceUrl);
                        reject(new Error(`Không tải được script ${sourceUrl}`));
                    };
                    document.head.appendChild(newScript);
                    loadedScripts.add(sourceUrl);
                });
                continue;
            }

            const code = script.textContent.trim();
            if (!code) continue;
            const executable = document.createElement('script');
            executable.textContent = `(() => {\n${code}\n})();`;
            document.body.appendChild(executable);
            executable.remove();
        }
    }

    async function runPageStyles(pageContent, pageUrl) {
        for (const stylesheet of pageContent.querySelectorAll('link[rel~="stylesheet"][href]')) {
            const stylesheetUrl = new URL(stylesheet.getAttribute('href'), pageUrl).href;
            if (loadedStylesheets.has(stylesheetUrl)) continue;

            await new Promise((resolve, reject) => {
                const newStylesheet = document.createElement('link');
                newStylesheet.rel = 'stylesheet';
                newStylesheet.href = stylesheetUrl;
                newStylesheet.onload = resolve;
                newStylesheet.onerror = () => {
                    loadedStylesheets.delete(stylesheetUrl);
                    reject(new Error(`Không tải được stylesheet ${stylesheetUrl}`));
                };
                document.head.appendChild(newStylesheet);
                loadedStylesheets.add(stylesheetUrl);
            });
        }
    }

    function keepPageStylesheetsInHead(root) {
        for (const stylesheet of root.querySelectorAll('link[rel~="stylesheet"][href]')) {
            const stylesheetUrl = new URL(stylesheet.href, document.baseURI).href;
            if (loadedStylesheets.has(stylesheetUrl)) {
                stylesheet.remove();
                continue;
            }

            stylesheet.href = stylesheetUrl;
            document.head.appendChild(stylesheet);
            loadedStylesheets.add(stylesheetUrl);
        }
    }

    function downloadResponse(response, blob) {
        const disposition = response.headers.get('Content-Disposition') || '';
        const match = disposition.match(/filename\*=UTF-8''([^;]+)|filename="?([^";]+)"?/i);
        let filename = match?.[1] || match?.[2] || 'download';
        try {
            filename = decodeURIComponent(filename);
        } catch {
            filename = match?.[1] || match?.[2] || 'download';
        }

        const objectUrl = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = objectUrl;
        link.download = filename;
        document.body.appendChild(link);
        link.click();
        link.remove();
        URL.revokeObjectURL(objectUrl);
    }

    async function navigate(value, options = {}) {
        const focusedElement = document.activeElement;
        if (focusedElement instanceof HTMLElement) focusedElement.blur();

        const url = new URL(value, window.location.href);
        const requestOptions = {
            credentials: 'same-origin',
            headers: {
                'Accept': 'text/html',
                'X-Requested-With': 'XMLHttpRequest'
            },
            ...options.request
        };

        try {
            const response = await fetch(url.href, requestOptions);
            const contentType = response.headers.get('Content-Type') || '';

            if (!contentType.toLowerCase().includes('text/html')) {
                if (!response.ok) {
                    let message = 'Không thực hiện được thao tác. Vui lòng thử lại.';
                    if (contentType.toLowerCase().includes('json')) {
                        const payload = await response.json();
                        message = payload.message || payload.detail || message;
                    }
                    showStatus(message, true);
                    return false;
                }

                if (response.status === 204) {
                    return navigate(window.location.href, { historyMode: 'replace' });
                }

                if (contentType.toLowerCase().includes('json')) {
                    const payload = await response.json();
                    if (payload.redirectUrl && isAdminUrl(payload.redirectUrl)) {
                        return navigate(payload.redirectUrl, { historyMode: 'replace' });
                    }
                    if (payload.message) showStatus(payload.message, false);
                    return navigate(window.location.href, { historyMode: 'replace' });
                }

                downloadResponse(response, await response.blob());
                hideStatus();
                return true;
            }

            const html = await response.text();
            const parsedPage = new DOMParser().parseFromString(html, 'text/html');
            const nextContent = parsedPage.querySelector('#adminPageContent');
            if (!nextContent) {
                window.location.assign(response.url || url.href);
                return false;
            }

            const finalUrl = response.url || url.href;
            await runPageStyles(nextContent, finalUrl);
            nextContent.querySelectorAll('link[rel~="stylesheet"][href]').forEach(stylesheet => stylesheet.remove());
            closeOpenModals();
            pageContent.innerHTML = nextContent.innerHTML;
            document.title = parsedPage.title || document.title;
            if (options.historyMode === 'push') {
                window.history.pushState({ adminAjax: true }, '', finalUrl);
            } else if (options.historyMode === 'replace') {
                window.history.replaceState({ adminAjax: true }, '', finalUrl);
            }

            updateActiveLink(finalUrl);
            initializeTableSearch(pageContent);
            window.scrollTo(0, 0);
            await runPageScripts(parsedPage, finalUrl);
            hideStatus();
            return true;
        } catch (error) {
            console.error('Admin AJAX navigation failed.', error);
            showStatus('Không tải được nội dung. Kiểm tra kết nối rồi thử lại.', true);
            return false;
        }
    }

    window.adminAjaxNavigate = value => {
        if (!isAdminUrl(value)) {
            return Promise.reject(new Error('Chỉ có thể điều hướng AJAX nội bộ trong admin.'));
        }
        return navigate(value, { historyMode: 'replace' });
    };
    window.adminAjaxPostForm = async form => {
        const response = await fetch(form.action, {
            method: 'POST',
            body: new FormData(form),
            credentials: 'same-origin',
            headers: {
                'Accept': 'application/json',
                'X-Requested-With': 'XMLHttpRequest'
            }
        });
        const payload = await response.json().catch(() => null);
        if (!response.ok || !payload?.redirectUrl) {
            throw new Error(payload?.message || 'Không lưu được dữ liệu. Hãy thử lại.');
        }
        await window.adminAjaxNavigate(payload.redirectUrl);
    };

    document.addEventListener('click', event => {
        if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return;
        const link = event.target.closest('a[href]');
        if (!link || link.target && link.target !== '_self' || link.hasAttribute('download')) return;
        if (link.hasAttribute('data-bs-toggle') || link.getAttribute('href').startsWith('#')) return;
        if (!sidebar.contains(link) && !pageContent.contains(link)) return;
        if (!isAdminUrl(link.href) || isYouTubeOAuthUrl(link.href)) return;

        event.preventDefault();
        navigate(link.href, { historyMode: 'push' });
    });

    document.addEventListener('submit', event => {
        if (event.defaultPrevented) return;
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || !pageContent.contains(form)) return;
        if (form.matches('form[data-review-action]')) return;

        const submitter = event.submitter;
        if (form.target && form.target !== '_self' || submitter?.formTarget && submitter.formTarget !== '_self') return;
        const action = submitter?.hasAttribute('formaction')
            ? submitter.formAction
            : form.action || window.location.href;
        if (!isAdminUrl(action) || isYouTubeOAuthUrl(action)) return;

        let formData;
        try {
            formData = submitter ? new FormData(form, submitter) : new FormData(form);
        } catch {
            formData = new FormData(form);
        }

        const method = (
            submitter?.hasAttribute('formmethod')
                ? submitter.formMethod
                : form.method || 'get'
        ).toUpperCase();
        let requestUrl = new URL(action, window.location.href);
        const request = { method };
        if (method === 'GET') {
            requestUrl.search = '';
            for (const [key, value] of formData.entries()) {
                requestUrl.searchParams.append(key, value instanceof File ? value.name : value);
            }
        } else {
            request.body = formData;
        }

        const submitButtons = Array.from(form.querySelectorAll('button:not([type]), button[type="submit"], input[type="submit"]'));
        const disabledStates = submitButtons.map(button => button.disabled);
        submitButtons.forEach(button => button.disabled = true);
        event.preventDefault();
        showStatus('Đang xử lý...', false);
        navigate(requestUrl.href, {
            historyMode: method === 'GET' ? 'push' : 'replace',
            request
        }).finally(() => {
            if (form.isConnected) {
                submitButtons.forEach((button, index) => button.disabled = disabledStates[index]);
            }
        });
    });

    window.addEventListener('popstate', () => {
        navigate(window.location.href);
    });

    keepPageStylesheetsInHead(pageContent);
    initializeTableSearch(pageContent);
    updateActiveLink(window.location.href);
})();
