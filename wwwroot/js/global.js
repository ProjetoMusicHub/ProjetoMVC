document.addEventListener('DOMContentLoaded', () => {
    const btnAlternar = document.getElementById('btnAlternarMenu');
    if (!btnAlternar) return;

    const STORAGE_KEY = 'musichub_menu_expandido';

    const aplicarEstado = (expandido) => {
        document.body.classList.toggle('menu-expandido', expandido);
        btnAlternar.setAttribute('aria-expanded', String(expandido));
        btnAlternar.setAttribute('aria-label', expandido ? 'Recolher menu' : 'Expandir menu');
    };

    // Sincroniza os atributos aria sem disparar animação
    aplicarEstado(localStorage.getItem(STORAGE_KEY) === 'true');

    btnAlternar.addEventListener('click', () => {
        // Liga a animação somente no momento do clique
        document.body.classList.add('animar-menu');

        const novoEstado = !document.body.classList.contains('menu-expandido');
        aplicarEstado(novoEstado);
        localStorage.setItem(STORAGE_KEY, String(novoEstado));
    });
});
