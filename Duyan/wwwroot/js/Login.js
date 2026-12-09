(function () {
    'use strict';
    var body = document.body;
    var card = document.getElementById('authCard');
    var form = document.getElementById('bookingForm');
    var heroInner = document.querySelector('.hero-inner');
    var panes = Array.prototype.slice.call(card.querySelectorAll('.pane'));
    var reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var state = null, flashTimer, noteTimer, focusTimer;

    function el(id) { return document.getElementById(id); }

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
        if (prev && (prev === 'login' || next === 'login') && !reduceMotion) {
            heroInner.classList.remove('is-swapping');
            void heroInner.offsetWidth;
            heroInner.classList.add('is-swapping');
        }
        if (prev) {
            clearTimeout(focusTimer);
            focusTimer = setTimeout(function () {
                var f = card.querySelector('.pane.is-active input:not([type="hidden"]), .pane.is-active select');
                if (f) f.focus({ preventScroll: true });
            }, reduceMotion ? 0 : 900);
        }
    }
    heroInner.addEventListener('animationend', function () { heroInner.classList.remove('is-swapping'); });

    // Fills the State 2 summary from whatever is in State 1 (no checks)
    function renderSummary() {
        var h = el('HotelId');
        el('sumHotel').textContent = h.selectedIndex > 0 ? h.options[h.selectedIndex].text : '';
        el('sumStay').textContent = [el('CheckInDate').value, el('CheckOutDate').value].filter(Boolean).join(' to ') +
            (el('NumberOfGuests').value ? ', ' + el('NumberOfGuests').value + ' guest(s)' : '');
    }

    function note(id, text) { var n = el(id); n.textContent = text || ''; n.classList.toggle('is-shown', !!text); }

    // Green glow (success) or red glow + shake (error)
    function flash(cls, ms) {
        card.classList.remove('login-card--error', 'login-card--success');
        void card.offsetWidth;
        card.classList.add(cls);
        clearTimeout(flashTimer);
        flashTimer = setTimeout(function () { card.classList.remove(cls); }, ms);
    }

    // Hooks for your backend wiring
    window.DuyanLogin = {
        go: go,
        flash: flash,
        reserved: function (msg) {
            form.reset();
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
        if (e.target.closest('[data-action="proceed"]')) { renderSummary(); go('form'); }
    });
    form.addEventListener('submit', function (e) {
        e.preventDefault();
        if (state === 'teaser') { renderSummary(); go('form'); return; }
        // TEST ONLY: pretend the reservation succeeded. Replace with your real post.
        window.DuyanLogin.reserved('Reservation placed');
    });

    // ---------- start ----------
    if (card.classList.contains('login-card--error')) {
        setTimeout(function () { card.classList.remove('login-card--error'); }, 1500);
    }
    panes.forEach(function (p) {
        Array.prototype.forEach.call(p.querySelectorAll('.stagger'), function (s, i) { s.style.setProperty('--i', i); });
        p.inert = true;
    });
    requestAnimationFrame(function () {
        requestAnimationFrame(function () {
            go(body.dataset.state);
        });
    });
})();