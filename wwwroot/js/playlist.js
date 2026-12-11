// Telas de Playlist (Criar e Detalhes)
document.addEventListener('DOMContentLoaded', () => {

    // Minúsculas e sem acento, para "cafe" achar "Café"
    const normalizar = (texto) =>
        (texto || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');

    // ===== Seletor de músicas: busca + contador =====
    const seletor = document.getElementById('seletorMusicas');

    if (seletor) {
        const busca = document.getElementById('buscaMusica');
        const contador = document.getElementById('seletorContador');
        const semResultado = document.getElementById('seletorSemResultado');
        const itens = Array.from(seletor.querySelectorAll('.seletor-item'));

        const atualizarContador = () => {
            contador.textContent = seletor.querySelectorAll('input[type="checkbox"]:checked').length;
        };

        const filtrar = () => {
            const termo = normalizar(busca.value.trim());
            let visiveis = 0;

            itens.forEach((item) => {
                const mostrar = !termo || normalizar(item.dataset.busca).includes(termo);
                item.hidden = !mostrar;
                if (mostrar) visiveis++;
            });

            if (semResultado) semResultado.hidden = visiveis > 0;
        };

        busca.addEventListener('input', filtrar);

        // Enter na busca não pode enviar o formulário
        busca.addEventListener('keydown', (e) => {
            if (e.key === 'Enter') e.preventDefault();
        });

        // Itens escondidos pela busca continuam marcados e são enviados normalmente
        seletor.addEventListener('change', atualizarContador);

        atualizarContador();
    }

    // ===== Prévia da capa =====
    const capa = document.getElementById('Capa');

    if (capa) {
        const previa = document.getElementById('capaPrevia');
        const icone = document.getElementById('capaIcone');
        const nome = document.getElementById('capaNome');
        let urlAtual = null;

        capa.addEventListener('change', () => {
            const arquivo = capa.files[0];

            if (urlAtual) {
                URL.revokeObjectURL(urlAtual);
                urlAtual = null;
            }

            nome.textContent = arquivo ? arquivo.name : '';

            if (!arquivo) {
                previa.hidden = true;
                icone.hidden = false;
                return;
            }

            urlAtual = URL.createObjectURL(arquivo);
            previa.src = urlAtual;
            previa.hidden = false;
            icone.hidden = true;
        });
    }

    // ===== Evita enviar o mesmo formulário duas vezes (duplo clique) =====
    document.querySelectorAll('form[data-evitar-duplo-envio]').forEach((form) => {
        const botao = form.querySelector('button[type="submit"]');
        if (!botao) return;

        form.addEventListener('submit', () => {
            botao.disabled = true;
        });

        // Voltar pelo botão do navegador restaura a página com o botão desabilitado
        window.addEventListener('pageshow', () => {
            botao.disabled = false;
        });
    });
});
