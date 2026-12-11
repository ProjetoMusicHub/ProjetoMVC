(function () {
    const audio = new Audio();
    let botaoAtual = null;

    function resetar(botao) {
        if (!botao) return;
        botao.classList.remove('tocando');
        const icone = botao.querySelector('i');
        if (icone) icone.className = 'fa-solid fa-play';
    }

    document.addEventListener('click', function (e) {
        const botao = e.target.closest('.card-musica__play');
        if (!botao || !botao.dataset.audio) return;

        // Clicou na que já está tocando: pausa
        if (botao === botaoAtual && !audio.paused) {
            audio.pause();
            resetar(botao);
            return;
        }

        // Clicou em outra música: troca
        if (botao !== botaoAtual) {
            resetar(botaoAtual);
            audio.src = botao.dataset.audio;
            botaoAtual = botao;
        }

        audio.play()
            .then(function () {
                botao.classList.add('tocando');
                botao.querySelector('i').className = 'fa-solid fa-pause';
            })
            .catch(function (erro) {
                console.error('Não foi possível tocar:', erro);
                resetar(botao);
            });
    });

    // Quando a música termina, volta o ícone para play
    audio.addEventListener('ended', function () {
        resetar(botaoAtual);
    });
})();