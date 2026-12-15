(function () {
    'use strict';
    var body = document.body;
    var card = document.getElementById('authCard');
    var panes = Array.prototype.slice.call(card.querySelectorAll('.pane'));
    var reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var state = null, flashTimer, noteTimer, focusTimer;

    function el(id) { return document.getElementById(id); }
    function selectedText(id) { var s = el(id); return s.options[s.selectedIndex].text; }
    var form = el('bookingForm');
    var roomType = el('RoomTypeId');
    var allTypes = roomType ? Array.from(roomType.options).slice(1) : []; // remembered before hiding

    // ---------- states: teaser | form | login ----------
    function go(next) {
        if (next === state) return;
        var prev = state;
        state = next;
        body.dataset.state = next;
        panes.forEach(function (p) {
            var on = p.dataset.pane === next;
            p.classList.toggle('is-active', on);
            p.inert = !on;
        });
        if (prev) {
            clearTimeout(focusTimer);
            focusTimer = setTimeout(function () {
                var f = card.querySelector('.pane.is-active input:not([type="hidden"]), .pane.is-active select');
                if (f) f.focus({ preventScroll: true });
            }, reduceMotion ? 0 : 900);
        }
    }

    function note(id, text) {
        var n = el(id);
        if (!n) return;
        n.textContent = text || '';
        n.classList.toggle('is-shown', !!text);
    }

    // Green glow (success) or red glow + shake (error)
    function flash(cls, ms) {
        card.classList.remove('login-card--error', 'login-card--success');
        void card.offsetWidth;
        card.classList.add(cls);
        clearTimeout(flashTimer);
        flashTimer = setTimeout(function () { card.classList.remove(cls); }, ms);
    }

    // Room types depend on the selected hotel
    function showHotelTypes() {
        if (!roomType) return;
        roomType.length = 1; // keep only "Select a room type"
        allTypes.forEach(function (o) {
            if (o.dataset.hotel === el('HotelId').value) roomType.add(o);
        });
        roomType.value = '';
    }

    // Checks State 1, fills the summary, then sweeps to State 2
    function proceed() {
        var checkIn = el('CheckInDate'), checkOut = el('CheckOutDate');
        checkOut.setCustomValidity(
            checkIn.value && checkOut.value && checkOut.value <= checkIn.value
                ? 'Check-out must be after check-in.' : '');

        var fields = ['HotelId', 'CheckInDate', 'CheckOutDate', 'RoomTypeId'].map(el);
        if (!fields.every(function (f) { return f.reportValidity(); })) return;

        el('sumHotel').textContent = selectedText('HotelId');
        el('sumStay').textContent = selectedText('RoomTypeId') + ', ' + checkIn.value + ' to ' + checkOut.value;
        note('formError', '');
        go('form');
    }

    window.DuyanLogin = {
        go: go,
        flash: flash,
        reserved: function (msg) {
            form.reset();
            showHotelTypes();
            var n = el('bookingMsg');
            n.classList.remove('status-note--err');
            n.classList.add('status-note--ok');
            note('bookingMsg', msg || 'Reservation placed');
            clearTimeout(noteTimer);
            noteTimer = setTimeout(function () { note('bookingMsg', ''); }, 2000);
            flash('login-card--success', 2000);
            go('teaser');
        },
        failed: function (msg) {
            note('formError', msg || '');
            flash('login-card--error', 1400);
        }
    };

    // ---------- events ----------
    document.addEventListener('click', function (e) {
        var g = e.target.closest('[data-go]');
        if (g) { go(g.getAttribute('data-go')); return; }
        if (e.target.closest('[data-action="proceed"]')) { e.preventDefault(); proceed(); }
    });

    function on(id, type, handler) {
        var node = el(id);
        if (node) node.addEventListener(type, handler);
        else console.warn('login.js: #' + id + ' is missing from Login.cshtml');
    }

    on('HotelId', 'change', showHotelTypes);

    // ---------- reserve: normal form post ----------
    on('bookingForm', 'submit', function (e) {
        if (state !== 'form') { e.preventDefault(); proceed(); return; }
        if (!form.checkValidity()) { e.preventDefault(); form.reportValidity(); return; }
        el('reserveBtn').disabled = true; // stops double clicks
    });

    // ---------- staff / manager sign in: no reload on wrong credentials ----------
    on('loginForm', 'submit', function (e) {
        var login = this;
        // let the built-in validation handle empty fields
        if (window.jQuery && jQuery.fn.valid && !jQuery(login).valid()) return;
        e.preventDefault();

        fetch(login.action, { method: 'POST', body: new FormData(login), credentials: 'same-origin' })
            .then(function (res) {
                if (res.redirected) { window.location.href = res.url; return; } // correct login
                if (!res.ok) throw new Error(res.status);
                return res.text().then(function (html) {
                    // wrong login: copy only the error message, keep what was typed
                    var page = new DOMParser().parseFromString(html, 'text/html');
                    var from = page.querySelector('#loginForm > div.text-danger');
                    var to = login.querySelector(':scope > div.text-danger');
                    if (from && to) { to.className = from.className; to.innerHTML = from.innerHTML; }
                    flash('login-card--error', 1400);
                });
            })
            .catch(function () { login.submit(); }); // fall back to a normal post
    });

    // ---------- about section: scroll hint + scroll reveal ----------
    document.documentElement.classList.add('js'); // reveal styles only apply when JS runs

    function onScroll() {
        body.classList.toggle('is-scrolled', window.scrollY > 40);
    }
    window.addEventListener('scroll', onScroll, { passive: true });
    onScroll();

    var reveals = Array.prototype.slice.call(document.querySelectorAll('.reveal'));
    if (!('IntersectionObserver' in window) || reduceMotion) {
        reveals.forEach(function (n) { n.classList.add('is-visible'); });
    } else {
        var io = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    entry.target.classList.add('is-visible');
                    io.unobserve(entry.target);
                }
            });
        }, { threshold: 0.15, rootMargin: '0px 0px -8% 0px' });
        reveals.forEach(function (n) { io.observe(n); });
    }

    // ---------- start ----------
    if (card.classList.contains('login-card--error')) {
        setTimeout(function () { card.classList.remove('login-card--error'); }, 1500);
    }
    // the starting pane shows at once, with no fade on page load
    state = body.dataset.state;
    panes.forEach(function (p) {
        var on = p.dataset.pane === state;
        p.style.transition = 'none';
        p.classList.toggle('is-active', on);
        p.inert = !on;
        void p.offsetWidth;
        p.style.transition = '';
    });
    showHotelTypes();
})();