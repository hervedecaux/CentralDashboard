// Affichage sur téléphone (voir app.css, « Téléphone »).
// 1. Tableaux : chaque cellule reçoit le titre de sa colonne (data-label) pour que le CSS puisse
//    présenter chaque ligne comme une carte lisible ; la cellule principale (celle qui contient le lien,
//    sinon la première) est marquée .cell-primary et affichée en tête de carte.
// 2. Planning : la grille de la semaine défile jusqu'au jour en cours.
// Le contenu étant re-rendu par Blazor, le traitement est relancé à chaque modification du DOM.
(() => {
    const phone = window.matchMedia('(max-width: 640px)');

    function labelTable(table) {
        const heads = [...table.querySelectorAll(':scope > thead > tr:last-child > th')]
            .map(th => (th.querySelector('.col-title-text') ?? th).textContent.replace(/[▲▼↑↓]/g, '').trim());
        if (heads.length === 0) return;
        for (const tr of table.querySelectorAll(':scope > tbody > tr, :scope > tfoot > tr')) {
            let col = 0;
            for (const cell of tr.children) {
                const span = cell.colSpan || 1;
                const label = span === 1 ? (heads[col] ?? '') : '';
                if (cell.dataset.label !== label) cell.dataset.label = label;
                col += span;
            }
            // Cellule principale : parmi les deux premières colonnes titrées, celle qui porte un lien,
            // un champ ou un texte en gras (ex. le libellé plutôt que la date d'une opération).
            const labelled = [...tr.children].filter(c => c.dataset.label).slice(0, 2);
            const primary = labelled.find(c => c.querySelector('a[href], strong, input:not([type=checkbox]), select')) ?? labelled[0];
            for (const cell of tr.children) cell.classList.toggle('cell-primary', cell === primary);
        }
    }

    const scrolled = new WeakSet();
    function scrollWeek(scroller) {
        if (scrolled.has(scroller)) return;
        const today = scroller.querySelector('.wg-day-head.today');
        if (!today) return;
        scrolled.add(scroller);
        const hours = scroller.querySelector('.wg-hours')?.offsetWidth ?? 0;
        scroller.scrollLeft += today.getBoundingClientRect().left - scroller.getBoundingClientRect().left - hours;
    }

    let pending = false;
    function run() {
        pending = false;
        document.querySelectorAll('.table-card table.table').forEach(labelTable);
        if (phone.matches) document.querySelectorAll('.week-grid-scroll').forEach(scrollWeek);
    }
    function schedule() {
        if (pending) return;
        pending = true;
        requestAnimationFrame(run);
    }

    new MutationObserver(schedule).observe(document.documentElement, { childList: true, subtree: true });
    phone.addEventListener?.('change', schedule);
    document.addEventListener('DOMContentLoaded', schedule);
    schedule();
})();
