const search = document.getElementById('reservationSearch');
const filter = document.getElementById('reservationFilter');

function applyFilter()
{
    const rows = document.querySelectorAll('.resv-row');
    let shown = 0;

    rows.forEach(row => {
        const match = row.textContent.toLowerCase().includes(search.value.trim().toLowerCase())
            && (!filter.value || row.dataset.status === filter.value);
        row.style.display = match ? '' : 'none';
        if (match) shown++;
    });

    document.getElementById('noReservationMatch').style.display =
        rows.length && !shown ? '' : 'none';
}

search.addEventListener('input', applyFilter);
filter.addEventListener('change', applyFilter);