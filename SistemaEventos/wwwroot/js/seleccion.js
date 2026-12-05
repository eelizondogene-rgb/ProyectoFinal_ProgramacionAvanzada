(function () {
    function etiquetaDesdeValor(valor) {
        if (!valor) {
            return '';
        }

        var partes = String(valor).split('-');
        if (partes.length !== 2) {
            return valor;
        }

        var fila = parseInt(partes[0], 10);
        var columna = parseInt(partes[1], 10);
        if (!fila || !columna || fila < 1 || fila > 10) {
            return valor;
        }

        return String.fromCharCode(64 + fila) + columna;
    }

    function formatearColones(monto) {
        try {
            return new Intl.NumberFormat('es-CR', {
                style: 'currency',
                currency: 'CRC',
                maximumFractionDigits: 0
            }).format(monto);
        } catch (e) {
            return '₡' + Math.round(monto).toLocaleString('es-CR');
        }
    }

    function obtenerSeleccionados(formulario) {
        return Array.prototype.slice.call(
            formulario.querySelectorAll('input.btn-check[name="Posiciones"]:checked')
        );
    }

    function iniciarPanelResumen(formulario) {
        var panel = document.getElementById('seSeleccionResumen');
        if (!panel) {
            return;
        }

        var precio = Number(panel.dataset.precio || '0');
        var chips = document.getElementById('seSeleccionChips');
        var vacio = document.getElementById('seSeleccionChipsVacio');
        var cantidad = document.getElementById('seSeleccionCantidad');
        var unitario = document.getElementById('seSeleccionUnitario');
        var total = document.getElementById('seSeleccionTotal');
        var error = document.getElementById('seSeleccionError');
        var botones = document.querySelectorAll('.se-continuar-btn');

        if (unitario) {
            unitario.textContent = formatearColones(precio);
        }

        function actualizar() {
            var seleccionados = obtenerSeleccionados(formulario);
            var haySeleccion = seleccionados.length > 0;

            if (chips) {
                chips.innerHTML = '';
                seleccionados.forEach(function (input) {
                    var span = document.createElement('span');
                    span.className = 'se-seleccion-chip';
                    span.textContent = etiquetaDesdeValor(input.value);
                    chips.appendChild(span);
                });
            }

            if (vacio) {
                vacio.hidden = haySeleccion;
            }

            if (cantidad) {
                cantidad.textContent = String(seleccionados.length);
            }

            if (total) {
                total.textContent = formatearColones(seleccionados.length * precio);
            }

            botones.forEach(function (boton) {
                boton.disabled = !haySeleccion;
            });

            if (haySeleccion && error) {
                error.hidden = true;
            }
        }

        formulario.addEventListener('change', actualizar);
        actualizar();
    }

    function iniciarMapa() {
        var formulario = document.getElementById('formSeleccionMapa');
        if (!formulario) {
            return;
        }

        var error = document.getElementById('seSeleccionError');

        var retirarOcupado = function (origen) {
            var celda = origen && origen.closest
                ? origen.closest('.seleccion-bloqueado')
                : null;

            if (!celda) {
                return false;
            }

            celda.querySelectorAll('input').forEach(function (entrada) {
                entrada.checked = false;
                entrada.disabled = true;
                entrada.removeAttribute('name');
            });

            return true;
        };

        formulario.addEventListener('click', function (evento) {
            if (retirarOcupado(evento.target)) {
                evento.preventDefault();
                evento.stopPropagation();
            }
        }, true);

        formulario.addEventListener('change', function (evento) {
            if (retirarOcupado(evento.target)) {
                evento.preventDefault();
                evento.stopPropagation();
            }
        }, true);

        formulario.addEventListener('submit', function (evento) {
            formulario.querySelectorAll('.seleccion-bloqueado input').forEach(function (entrada) {
                entrada.checked = false;
                entrada.disabled = true;
                entrada.removeAttribute('name');
            });

            var seleccionados = obtenerSeleccionados(formulario);
            if (seleccionados.length === 0) {
                evento.preventDefault();
                if (error) {
                    error.hidden = false;
                    error.focus();
                }
                document.querySelectorAll('.se-continuar-btn').forEach(function (boton) {
                    boton.disabled = true;
                });
            }
        });

        iniciarPanelResumen(formulario);
    }

    function iniciarConfirmacionAntiDoble() {
        var formulario = document.getElementById('formConfirmarCompra');
        if (!formulario) {
            return;
        }

        formulario.addEventListener('submit', function (evento) {
            if (formulario.dataset.enviado === '1') {
                evento.preventDefault();
                return;
            }

            if (typeof formulario.checkValidity === 'function'
                && !formulario.checkValidity()) {
                return;
            }

            formulario.dataset.enviado = '1';

            window.setTimeout(function () {
                var boton = formulario.querySelector('button[type="submit"]');
                if (boton) {
                    boton.disabled = true;
                }
            }, 0);
        });
    }

    iniciarMapa();
    iniciarConfirmacionAntiDoble();
})();
