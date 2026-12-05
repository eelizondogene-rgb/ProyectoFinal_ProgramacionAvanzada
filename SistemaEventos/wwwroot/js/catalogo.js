(function () {
    function configurarFallbacksImagen() {
        document.querySelectorAll('img[data-se-fallback]').forEach(function (img) {
            img.addEventListener('error', function () {
                if (img.dataset.seFallbackUsed === '1') {
                    return;
                }

                var fallback = img.dataset.seFallback;
                if (!fallback) {
                    return;
                }

                img.dataset.seFallbackUsed = '1';
                img.src = fallback;
            });
        });
    }

    configurarFallbacksImagen();

    const buscar = document.getElementById('buscarEvento');
    const filtro = document.getElementById('filtroEvento');
    if (!buscar || !filtro) {
        return;
    }

    const tarjetas = document.querySelectorAll('.evento-item');
    const cantidad = document.getElementById('cantidadVisible');
    const vacio = document.getElementById('sinResultados');
    const normalizar = texto => (texto || '')
        .normalize('NFD')
        .replace(/[\u0300-\u036f]/g, '')
        .toLowerCase()
        .trim();

    function textoResultados(visibles) {
        return visibles === 1 ? '1 resultado' : visibles + ' resultados';
    }

    function filtrar() {
        const texto = normalizar(buscar.value);
        let visibles = 0;

        tarjetas.forEach(tarjeta => {
            const coincide = normalizar(tarjeta.dataset.busqueda).includes(texto)
                && (filtro.value === 'todos' || tarjeta.dataset.estado === filtro.value);
            tarjeta.hidden = !coincide;
            if (coincide) {
                visibles++;
            }
        });

        if (cantidad) {
            cantidad.textContent = textoResultados(visibles);
        }

        if (vacio) {
            vacio.hidden = visibles !== 0;
        }
    }

    buscar.addEventListener('input', filtrar);
    filtro.addEventListener('change', filtrar);
})();
