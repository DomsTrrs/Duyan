document.addEventListener('DOMContentLoaded', () => {
    const hero = document.getElementById('hero');
    if (!hero) return;
    const $ = (id) => document.getElementById(id);

    const searchForm = $('searchForm');
    const searchBtn = $('searchHotelsBtn');
    const backBtn = $('backToSearch');
    const sIn = $('searchCheckIn'), sOut = $('searchCheckOut'), sGuests = $('searchGuests');
    const rIn = $('reserveCheckIn'), rOut = $('reserveCheckOut'), rGuests = $('reserveGuests');
    const roomSel = $('reserveRoom');
    const totalView = $('totalCostView'), totalVal = $('totalCostValue');

    // Local "today" (not UTC) so dates in the Philippines don't shift a day
    const d = new Date();
    const today = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
    sIn.min = rIn.min = sOut.min = rOut.min = today;

    // BR-03: check-out must be after check-in
    function checkDates(inEl, outEl) {
        outEl.setCustomValidity('');
        if (inEl.value && outEl.value && outEl.value <= inEl.value) {
            outEl.setCustomValidity('Check-out must be after check-in.');
        }
    }

    function nightsBetween(a, b) {
        if (!a || !b) return 0;
        return Math.max(0, Math.round((new Date(b) - new Date(a)) / 86400000));
    }

    // BR-04: total = rate x nights (the server must recompute this too)
    function updateTotal() {
        const opt = roomSel.selectedOptions[0];
        const rate = parseFloat(opt?.dataset.rate || 0);
        const max = parseInt(opt?.dataset.max || 0, 10);
        const nights = nightsBetween(rIn.value, rOut.value);
        const total = rate * nights;

        totalVal.value = total.toFixed(2);
        totalView.value = total
            ? total.toLocaleString('en-PH', { style: 'currency', currency: 'PHP' }) +
            ` (${nights} night${nights > 1 ? 's' : ''})`
            : '—';

        rGuests.setCustomValidity(
            max && parseInt(rGuests.value || 0, 10) > max ? `This room fits up to ${max} guests.` : ''
        );
    }

    // Keep check-out after check-in
    sIn.addEventListener('change', () => { sOut.min = sIn.value || today; checkDates(sIn, sOut); });
    sOut.addEventListener('change', () => checkDates(sIn, sOut));
    rIn.addEventListener('change', () => { rOut.min = rIn.value || today; checkDates(rIn, rOut); updateTotal(); });
    rOut.addEventListener('change', () => { checkDates(rIn, rOut); updateTotal(); });
    rGuests.addEventListener('input', updateTotal);
    roomSel.addEventListener('change', updateTotal);

    // Search Hotels -> animate into the reservation form
    searchBtn.addEventListener('click', () => {
        checkDates(sIn, sOut);
        if (!searchForm.reportValidity()) return;

        rIn.value = sIn.value;
        rOut.value = sOut.value;
        rGuests.value = sGuests.value;
        updateTotal();

        hero.classList.add('is-reserving');
    });

    searchForm.addEventListener('submit', (e) => { e.preventDefault(); searchBtn.click(); });

    // Back to search -> reverse the animation
    backBtn.addEventListener('click', () => hero.classList.remove('is-reserving'));
});