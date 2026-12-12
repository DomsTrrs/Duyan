(function () {
    'use strict';
    var body = document.body;
    var card = document.getElementById('authCard');
    var form = document.getElementById('bookingForm');
    var heroInner = document.querySelector('.hero-inner');
    var panes = Array.prototype.slice.call(card.querySelectorAll('.pane'));
    var reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var state = null, flashTimer, noteTimer, focusTimer;
    var rooms = [];

    function el(id) { return document.getElementById(id); }
    function selectedText(id) { var s = el(id); return s.options[s.selectedIndex].text; }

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

    // ---------- room type and room dropdowns ----------
    function resetSelect(id, text) { el(id).replaceChildren(new Option(text, '')); }

    function loadRooms() {
        var hotelId = el('HotelId').value;
        rooms = [];
        resetSelect('RoomTypeId', 'Select a room type');
        resetSelect('RoomId', 'Select a room');
        if (!hotelId) return;

        fetch('/Reservation/RoomOptions?hotelId=' + encodeURIComponent(hotelId))
            .then(function (res) {
                if (!res.ok) throw new Error(res.status);
                return res.json();
            })
            .then(function (data) {
                if (hotelId !== el('HotelId').value) return; // hotel changed meanwhile
                rooms = data;
                var types = new Map(rooms.map(function (r) { return [r.typeId, r]; }));
                types.forEach(function (t) {
                    el('RoomTypeId').add(new Option(t.typeName + ' · up to ' + t.capacity + ' person(s)', t.typeId));
                });
            })
            .catch(function () { note('bookingMsg', 'Could not load rooms.'); });
    }

    function filterRooms() {
        resetSelect('RoomId', 'Select a room');
        rooms.filter(function (r) { return String(r.typeId) === el('RoomTypeId').value; })
            .forEach(function (r) {
                el('RoomId').add(new Option('Room ' + r.roomNumber + ' · ₱' + r.rate + '/night', r.roomId));
            });
    }

    // Checks State 1, fills the summary, then opens State 2
    function proceed() {
        var checkIn = el('CheckInDate'), checkOut = el('CheckOutDate');
        checkOut.setCustomValidity(
            checkIn.value && checkOut.value && checkOut.value <= checkIn.value
                ? 'Check-out must be after check-in.' : '');

        var fields = ['HotelId', 'CheckInDate', 'CheckOutDate', 'RoomTypeId', 'RoomId'].map(el);
        if (!fields.every(function (f) { return f.reportValidity(); })) return;

        var nights = (new Date(checkOut.value) - new Date(checkIn.value)) / 86400000;
        var room = rooms.find(function (r) { return String(r.roomId) === el('RoomId').value; });

        el('sumHotel').textContent = selectedText('HotelId');
        el('sumStay').textContent = [
            selectedText('RoomTypeId'),
            selectedText('RoomId'),
            checkIn.value + ' to ' + checkOut.value,
            nights + ' night(s)',
            'Total ₱' + (room.rate * nights)
        ].join(', ');
        go('form');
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

    function bookingNote(msg) {
        note('bookingMsg', msg);
        clearTimeout(noteTimer);
        noteTimer = setTimeout(function () { note('bookingMsg', ''); }, 4000);
    }

    window.DuyanLogin = {
        go: go,
        flash: flash,
        reserved: function (msg) {
            bookingNote(msg || 'Reservation placed');
            flash('login-card--success', 2000);
        },
        bookingFailed: function (msg) {
            bookingNote(msg || 'Reservation failed');
            flash('login-card--error', 1400);
        },
        failed: function (msg) {
            note('formError', msg || '');
            flash('login-card--error', 1400);
        }
    };

    // ---------- events ----------
    el('HotelId').addEventListener('change', loadRooms);
    el('RoomTypeId').addEventListener('change', filterRooms);

    document.addEventListener('click', function (e) {
        var g = e.target.closest('[data-go]');
        if (g) { go(g.getAttribute('data-go')); return; }
        if (e.target.closest('[data-action="proceed"]')) { e.preventDefault(); proceed(); }
    });
    // Enter on State 1 proceeds; on State 2 the form posts normally
    form.addEventListener('keydown', function (e) {
        if (e.key === 'Enter' && state === 'teaser' && e.target.matches('input, select')) {
            e.preventDefault();
            proceed();
        }
    });

    // ---------- start ----------
    if (card.classList.contains('login-card--error')) {
        setTimeout(function () { card.classList.remove('login-card--error'); }, 1500);
    }
    state = body.dataset.state;
    panes.forEach(function (p) { p.inert = !p.classList.contains('is-active'); });
    loadRooms(); // in case the browser kept a selected hotel
})();