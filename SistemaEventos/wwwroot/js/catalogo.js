(function () {
    const buscar = document.getElementById('buscarEvento');
    const filtro = document.getElementById('filtroEvento');
    if (!buscar || !filtro) return;

    const tarjetas = document.querySelectorAll('.evento-item');
    const cantidad = document.getElementById('cantidadVisible');
    const vacio = document.getElementById('sinResultados');
    const normalizar = texto => texto.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().trim();

    function filtrar() {
        const texto = normalizar(buscar.value);
        let visibles = 0;
        tarjetas.forEach(tarjeta => {
            const coincide = normalizar(tarjeta.dataset.busqueda).includes(texto)
                && (filtro.value === 'todos' || tarjeta.dataset.estado === filtro.value);
            tarjeta.hidden = !coincide;
            if (coincide) visibles++;
        });
        cantidad.textContent = visibles + (visibles === 1 ? ' resultado' : ' resultados');
        vacio.hidden = visibles !== 0;
    }

    buscar.addEventListener('input', filtrar);
    filtro.addEventListener('change', filtrar);
})();
