// Infobulles des tâches : tout élément [data-tip] contenant une .tip-card l'affiche
// au survol de la souris, au focus clavier, ou en touchant son bouton .tip-toggle (mobile).
(() => {
    let current = null;

    const cardOf = host => host.querySelector(':scope > .tip-card');

    function place(host, card) {
        const r = host.getBoundingClientRect();
        const margin = 8;
        card.style.left = '0px';
        card.style.top = '0px';
        card.classList.add('show');
        const w = card.offsetWidth, h = card.offsetHeight;
        const vw = document.documentElement.clientWidth, vh = window.innerHeight;
        let left = Math.min(Math.max(margin, r.left), vw - w - margin);
        let top = r.bottom + 6;
        if (top + h > vh - margin && r.top - h - 6 >= margin) top = r.top - h - 6;
        top = Math.max(margin, Math.min(top, vh - h - margin));
        card.style.left = Math.max(margin, left) + 'px';
        card.style.top = top + 'px';
    }

    function show(host) {
        if (current === host) return;
        hide();
        const card = cardOf(host);
        if (!card) return;
        current = host;
        host.classList.add('tip-open');
        place(host, card);
    }

    function hide() {
        if (!current) return;
        cardOf(current)?.classList.remove('show');
        current.classList.remove('tip-open');
        current = null;
    }

    document.addEventListener('pointerover', e => {
        if (e.pointerType !== 'mouse') return;
        const host = e.target.closest?.('[data-tip]');
        if (host) show(host);
        else if (!e.target.closest?.('.tip-card')) hide();
    });

    document.addEventListener('pointerout', e => {
        if (e.pointerType !== 'mouse' || !current) return;
        const to = e.relatedTarget;
        if (!to || !current.contains(to)) hide();
    });

    document.addEventListener('focusin', e => {
        const host = e.target.closest?.('[data-tip]');
        if (host && e.target.matches(':focus-visible')) show(host);
    });

    document.addEventListener('click', e => {
        const toggle = e.target.closest?.('.tip-toggle');
        if (toggle) {
            e.preventDefault();
            e.stopPropagation();
            const host = toggle.closest('[data-tip]');
            if (current === host) hide(); else if (host) show(host);
            return;
        }
        if (current && !e.target.closest?.('.tip-card')) hide();
    }, true);

    document.addEventListener('keydown', e => { if (e.key === 'Escape') hide(); });
    window.addEventListener('scroll', hide, true);
    window.addEventListener('resize', hide);
})();
