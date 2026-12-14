var App = (function () {
    var base = document.body.getAttribute('data-base') || '/';
    var msgTimer = null;

    function url(path) {
        return base + String(path || '').replace(/^\/+/, '');
    }

    function token() {
        var input = document.querySelector('input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    function loading(on) {
        document.getElementById('app-loading').classList.toggle('on', !!on);
    }

    function message(text) {
        var box = document.getElementById('app-msg');
        box.textContent = text || '';
        box.classList.add('on');
        clearTimeout(msgTimer);
        msgTimer = setTimeout(function () { box.classList.remove('on'); }, 4000);
    }

    function signedOut(res) {
        if (res.status === 401) {
            location.href = url('Login');
            return true;
        }
        return false;
    }

    function post(path, data) {
        var body = new URLSearchParams();
        Object.keys(data || {}).forEach(function (k) {
            body.append(k, data[k] == null ? '' : data[k]);
        });

        loading(true);
        return fetch(url(path), {
            method: 'POST',
            credentials: 'same-origin',
            headers: {
                'X-Requested-With': 'XMLHttpRequest',
                'RequestVerificationToken': token()
            },
            body: body
        }).then(function (res) {
            if (signedOut(res)) return { ok: false, data: null, msg: 'Signed out.' };
            return res.json();
        }).catch(function () {
            return { ok: false, data: null, msg: 'Request failed.' };
        }).finally(function () {
            loading(false);
        });
    }

    function runScripts(panel) {
        var scripts = panel.querySelectorAll('script');
        Array.prototype.forEach.call(scripts, function (old) {
            var s = document.createElement('script');
            Array.prototype.forEach.call(old.attributes, function (a) { s.setAttribute(a.name, a.value); });
            s.text = old.text;
            old.parentNode.replaceChild(s, old);
        });
    }

    function tabId(key) { return 'app-tab-' + key; }
    function pageId(key) { return 'app-page-' + key; }

    function focusTab(key) {
        document.querySelectorAll('.app-tab').forEach(function (t) {
            t.classList.toggle('sel', t.id === tabId(key));
        });
        document.querySelectorAll('.app-page').forEach(function (p) {
            p.style.display = p.id === pageId(key) ? '' : 'none';
        });
        document.getElementById('app-empty').style.display = 'none';
    }

    function closeTab(key) {
        var tab = document.getElementById(tabId(key));
        var page = document.getElementById(pageId(key));
        var wasSel = tab && tab.classList.contains('sel');
        if (tab) tab.remove();
        if (page) page.remove();

        var tabs = document.querySelectorAll('.app-tab');
        if (tabs.length === 0) {
            document.getElementById('app-empty').style.display = '';
        } else if (wasSel) {
            focusTab(tabs[tabs.length - 1].getAttribute('data-key'));
        }
    }

    function addTab(key, name, html) {
        var tab = document.createElement('div');
        tab.id = tabId(key);
        tab.className = 'app-tab';
        tab.setAttribute('data-key', key);

        var label = document.createElement('span');
        label.className = 'app-tab-label';
        label.textContent = name;
        label.addEventListener('click', function () { focusTab(key); });

        var close = document.createElement('span');
        close.className = 'app-tab-close';
        close.innerHTML = '&#10005;';
        close.title = 'Close';
        close.addEventListener('click', function () { closeTab(key); });

        tab.appendChild(label);
        tab.appendChild(close);
        document.getElementById('app-tabs').appendChild(tab);

        var page = document.createElement('div');
        page.id = pageId(key);
        page.className = 'app-page';
        page.innerHTML = html;
        document.getElementById('app-pages').appendChild(page);

        focusTab(key);
        runScripts(page);
    }

    function open(name, area, controller, action) {
        var key = (area + '_' + controller).replace(/[^A-Za-z0-9_-]/g, '');
        if (document.getElementById(tabId(key))) {
            focusTab(key);
            return;
        }

        loading(true);
        fetch(url(area + '/' + controller + '/' + action), {
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        }).then(function (res) {
            if (signedOut(res)) return null;
            var type = res.headers.get('content-type') || '';
            if (type.indexOf('application/json') >= 0) {
                return res.json().then(function (j) { throw new Error(j.msg || 'Page load failed.'); });
            }
            if (!res.ok) throw new Error('Page load failed.');
            return res.text();
        }).then(function (html) {
            if (html != null) addTab(key, name, html);
        }).catch(function (e) {
            message(e.message || 'Page load failed.');
        }).finally(function () {
            loading(false);
        });
    }

    document.querySelectorAll('.app-menuitem').forEach(function (b) {
        b.addEventListener('click', function () {
            open(b.getAttribute('data-name'), b.getAttribute('data-area'), b.getAttribute('data-controller'), b.getAttribute('data-action'));
        });
    });

    return { url: url, post: post, open: open, message: message };
})();
