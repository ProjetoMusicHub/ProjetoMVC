document.addEventListener('DOMContentLoaded', () => {
    const playerBox = document.getElementById('musichub-player');
    const audio = document.getElementById('musichub-audio');
    if (!playerBox || !audio) return;

    const capaEl = document.getElementById('player-capa');
    const tituloEl = document.getElementById('player-titulo');
    const artistaEl = document.getElementById('player-artista');

    const btnPlayPause = document.getElementById('btn-play-pause');
    const iconePlayPause = document.getElementById('icone-play-pause');
    const btnVoltar10 = document.getElementById('btn-voltar-10');
    const btnAvancar10 = document.getElementById('btn-avancar-10');

    const barraProgresso = document.getElementById('player-barra-progresso');
    const tempoAtualEl = document.getElementById('player-tempo-atual');
    const tempoTotalEl = document.getElementById('player-tempo-total');

    const btnMute = document.getElementById('btn-mute');
    const iconeVolume = document.getElementById('icone-volume');
    const barraVolume = document.getElementById('player-volume');
    const btnFechar = document.getElementById('btn-fechar-player');

    let botaoCardAtual = null;

    function formatarTempo(segundos) {
        if (!isFinite(segundos) || segundos < 0) return '0:00';
        const min = Math.floor(segundos / 60);
        const seg = Math.floor(segundos % 60);
        return `${min}:${seg < 10 ? '0' : ''}${seg}`;
    }

        function sincronizarTodosIcones() {
        const tocando = !audio.paused && !audio.ended && Boolean(audio.getAttribute('src'));

        // Ativa ou pausa a onda de degradê do player junto com a música
        playerBox.classList.toggle('tocando', tocando);

        // 1. Ícone do player inferior
        if (iconePlayPause) {
            iconePlayPause.className = tocando ? 'fa-solid fa-pause' : 'fa-solid fa-play';
        }

        // 2. Ícones dos cards da página
        document.querySelectorAll('.card-musica__play').forEach(btn => {
            const icone = btn.querySelector('i');
            if (!icone) return;
            icone.className = (btn === botaoCardAtual && tocando)
                ? 'fa-solid fa-pause'
                : 'fa-solid fa-play';
        });
    }


    window.tocarMusica = function (urlAudio, titulo, artista, urlCapa) {
        if (!urlAudio) return;

        audio.src = urlAudio;
        if (tituloEl) tituloEl.textContent = titulo || 'Sem título';
        if (artistaEl) artistaEl.textContent = artista || 'Artista desconhecido';
        if (capaEl && urlCapa) capaEl.src = urlCapa;

        playerBox.hidden = false;
        audio.play().catch(() => sincronizarTodosIcones());
    };

    // Clique nos botões de play dos cards (delegação de evento: funciona em qualquer tela)
    document.addEventListener('click', (e) => {
        const botao = e.target.closest('.card-musica__play');
        if (!botao) return;

        const urlAudio = botao.dataset.audio;
        if (!urlAudio) return;

        // Se clicou no mesmo card já carregado, apenas alterna play/pause
        if (botaoCardAtual === botao && audio.getAttribute('src')) {
            if (audio.paused) {
                audio.play();
            } else {
                audio.pause();
            }
            return;
        }

        botaoCardAtual = botao;
        window.tocarMusica(
            urlAudio,
            botao.dataset.titulo,
            botao.dataset.artista,
            botao.dataset.capa
        );
    });

    // Play / Pause pelo botão central do player inferior
    if (btnPlayPause) {
        btnPlayPause.addEventListener('click', () => {
            if (!audio.getAttribute('src')) return;
            if (audio.paused) {
                audio.play();
            } else {
                audio.pause();
            }
        });
    }

    // Eventos nativos do áudio garantem sincronização total
    audio.addEventListener('play', sincronizarTodosIcones);
    audio.addEventListener('pause', sincronizarTodosIcones);
    audio.addEventListener('ended', () => {
        botaoCardAtual = null;
        sincronizarTodosIcones();
    });

    // -10s e +10s
    if (btnVoltar10) {
        btnVoltar10.addEventListener('click', () => {
            audio.currentTime = Math.max(0, audio.currentTime - 10);
        });
    }

    if (btnAvancar10) {
        btnAvancar10.addEventListener('click', () => {
            if (isFinite(audio.duration)) {
                audio.currentTime = Math.min(audio.duration, audio.currentTime + 10);
            }
        });
    }

    // Barra de progresso e tempo
    audio.addEventListener('loadedmetadata', () => {
        if (tempoTotalEl) tempoTotalEl.textContent = formatarTempo(audio.duration);
    });

    audio.addEventListener('timeupdate', () => {
        if (tempoAtualEl) tempoAtualEl.textContent = formatarTempo(audio.currentTime);
        if (barraProgresso && isFinite(audio.duration) && audio.duration > 0) {
            barraProgresso.value = (audio.currentTime / audio.duration) * 100;
        }
    });

    if (barraProgresso) {
        barraProgresso.addEventListener('input', () => {
            if (isFinite(audio.duration) && audio.duration > 0) {
                audio.currentTime = (barraProgresso.value / 100) * audio.duration;
            }
        });
    }

    // Volume e Mute
    if (barraVolume) {
        barraVolume.addEventListener('input', () => {
            audio.volume = barraVolume.value;
            audio.muted = audio.volume === 0;
            if (iconeVolume) {
                iconeVolume.className = audio.muted ? 'fa-solid fa-volume-xmark' : 'fa-solid fa-volume-high';
            }
        });
    }

    if (btnMute) {
        btnMute.addEventListener('click', () => {
            audio.muted = !audio.muted;
            if (iconeVolume) {
                iconeVolume.className = audio.muted ? 'fa-solid fa-volume-xmark' : 'fa-solid fa-volume-high';
            }
        });
    }

    // Fechar (X)
    if (btnFechar) {
        btnFechar.addEventListener('click', () => {
            audio.pause();
            audio.currentTime = 0;
            audio.removeAttribute('src');
            botaoCardAtual = null;
            playerBox.hidden = true;
            sincronizarTodosIcones();
        });
    }
});
