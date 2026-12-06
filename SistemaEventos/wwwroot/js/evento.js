(() => {
    const FALLBACK_DEFAULT = '/images/events/default-event.webp';

    const ICON_EDIT = '<svg viewBox="0 0 24 24" fill="none" aria-hidden="true"><path d="M4 20h4l10.5-10.5a2.1 2.1 0 0 0-3-3L5 17v3z" stroke="currentColor" stroke-width="1.8" stroke-linejoin="round"/><path d="M13.5 6.5l3 3" stroke="currentColor" stroke-width="1.8" stroke-linecap="round"/></svg>';
    const ICON_DELETE = '<svg viewBox="0 0 24 24" fill="none" aria-hidden="true"><path d="M5 7h14M10 11v6M14 11v6M9 7l1-2h4l1 2M8 7v12a1 1 0 0 0 1 1h6a1 1 0 0 0 1-1V7" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>';

    const swalTheme = {
        customClass: {
            popup: 'se-swal-popup',
            title: 'se-swal-title',
            actions: 'se-swal-actions',
            confirmButton: 'se-swal-confirm',
            cancelButton: 'se-swal-cancel'
        },
        buttonsStyling: false
    };

    const swalAviso = {
        ...swalTheme,
        confirmButtonText: 'Aceptar',
        showCancelButton: false,
        showDenyButton: false
    };

    const swalConfirmarEliminar = {
        ...swalTheme,
        icon: 'warning',
        showCancelButton: true,
        showDenyButton: false,
        confirmButtonText: 'Eliminar',
        cancelButtonText: 'Cancelar',
        customClass: {
            ...swalTheme.customClass,
            confirmButton: 'se-swal-deny-danger'
        }
    };

    function escapeHtml(valor) {
        return String(valor ?? '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    function escapeAttr(valor) {
        return escapeHtml(valor).replace(/`/g, '&#96;');
    }

    function esBannerRemotoUtil(url) {
        if (!url || !String(url).trim()) {
            return false;
        }
        const u = String(url).toLowerCase();
        return !u.includes('placehold.co') && !u.includes('placeholder');
    }

    function resolverFallbackLocal(nombre, descripcion) {
        const texto = `${nombre || ''} ${descripcion || ''}`.toLowerCase();
        if (texto.includes('festival') || texto.includes('feria')) return '/images/events/festival.webp';
        if (texto.includes('teatro') || texto.includes('obra') || texto.includes('comedia') || texto.includes('drama')) return '/images/events/theater.webp';
        if (texto.includes('futbol') || texto.includes('fútbol') || texto.includes('deporte') || texto.includes('partido') || texto.includes('estadio')) return '/images/events/sports.webp';
        if (texto.includes('concierto') || texto.includes('musica') || texto.includes('música') || texto.includes('banda') || texto.includes('live') || texto.includes('show')) return '/images/events/concert.webp';
        return FALLBACK_DEFAULT;
    }

    function actualizarPreview(input) {
        const previewId = input.getAttribute('data-preview');
        if (!previewId) return;
        const img = document.getElementById(previewId);
        if (!img) return;

        const fallback = FALLBACK_DEFAULT;
        const url = (input.value || '').trim();
        img.dataset.fallbackUsed = '0';

        if (!esBannerRemotoUtil(url)) {
            img.src = fallback;
            return;
        }

        img.onerror = function () {
            if (img.dataset.fallbackUsed === '1') return;
            img.dataset.fallbackUsed = '1';
            img.src = fallback;
        };
        img.src = url;
    }

    function registrarPreviewsBanner() {
        document.querySelectorAll('.se-banner-input').forEach((input) => {
            input.addEventListener('input', () => actualizarPreview(input));
            input.addEventListener('change', () => actualizarPreview(input));
            actualizarPreview(input);
        });
    }

    function actualizarIndicadores(filas) {
        const total = filas.length;
        const ahora = Date.now();
        let proximos = 0;
        let capacidad = 0;

        filas.forEach((row) => {
            capacidad += Number(row.capacidad) || 0;
            if (row.fechaEvento && new Date(row.fechaEvento).getTime() > ahora) {
                proximos += 1;
            }
        });

        const elTotal = document.getElementById('seStatTotal');
        const elProx = document.getElementById('seStatProximos');
        const elCap = document.getElementById('seStatCapacidad');
        if (elTotal) elTotal.textContent = String(total);
        if (elProx) elProx.textContent = String(proximos);
        if (elCap) elCap.textContent = capacidad.toLocaleString('es-CR');
    }

    const Evento = {
        tabla: null,

        init() {
            this.inicializarTabla();
            this.registrarEventos();
            registrarPreviewsBanner();
        },

        inicializarTabla() {
            this.tabla = new DataTable('#tblEvento', {
                ajax: {
                    url: '/Evento/ObtenerEventos',
                    dataSrc: '',
                    type: 'GET'
                },
                columns: [
                    { data: 'id' },
                    {
                        data: 'nombre',
                        render: (data, type, row) => {
                            if (type !== 'display') {
                                return data ?? '';
                            }

                            const nombre = escapeHtml(data);
                            const fallback = escapeAttr(resolverFallbackLocal(row.nombre, row.descripcion));
                            const remoto = esBannerRemotoUtil(row.bannerUrl);
                            const src = escapeAttr(remoto ? row.bannerUrl : fallback);

                            return `<div class="se-admin-event-cell">
                                        <img class="se-admin-thumb" src="${src}" alt="" loading="lazy"
                                             data-se-fallback="${fallback}"
                                             onerror="if(this.dataset.seFallbackUsed==='1')return;this.dataset.seFallbackUsed='1';this.src=this.dataset.seFallback;" />
                                        <span class="se-admin-event-name">${nombre}</span>
                                    </div>`;
                        }
                    },
                    { data: 'lugar', render: DataTable.render.text() },
                    {
                        data: 'fechaEvento',
                        render: (data) => data ? new Date(data).toLocaleString('es-CR') : ''
                    },
                    { data: 'capacidad' },
                    {
                        data: 'precioEntrada',
                        render: (data) => {
                            const monto = Number(data) || 0;
                            try {
                                return new Intl.NumberFormat('es-CR', {
                                    style: 'currency',
                                    currency: 'CRC',
                                    maximumFractionDigits: 0
                                }).format(monto);
                            } catch (e) {
                                return `₡${monto.toLocaleString('es-CR')}`;
                            }
                        }
                    },
                    {
                        data: null,
                        title: 'Acciones',
                        className: 'dt-actions-cell',
                        orderable: false,
                        searchable: false,
                        render: (data, type, row) => {
                            const id = escapeAttr(row.id);
                            return `<div class="se-admin-actions table-actions">
                                        <button type="button" class="se-admin-btn se-admin-btn-edit btn-editar" data-id="${id}" aria-label="Editar evento" title="Editar">
                                            ${ICON_EDIT}<span>Editar</span>
                                        </button>
                                        <button type="button" class="se-admin-btn se-admin-btn-danger btn-eliminar" data-id="${id}" aria-label="Eliminar evento" title="Eliminar">
                                            ${ICON_DELETE}<span>Eliminar</span>
                                        </button>
                                    </div>`;
                        }
                    }
                ],
                language: {
                    url: 'https://cdn.datatables.net/plug-ins/1.13.6/i18n/es-ES.json'
                },
                drawCallback: function () {
                    const api = this.api();
                    actualizarIndicadores(api.rows({ page: 'all' }).data().toArray());
                }
            });
        },

        registrarEventos() {
            $('#formCrearEvento').off('submit').on('submit', (e) => {
                e.preventDefault();
                Evento.guardarEvento();
            });

            $('#formEditarEvento').off('submit').on('submit', (e) => {
                e.preventDefault();
                Evento.editarEvento();
            });

            $('#tblEvento').on('click', '.btn-eliminar', function () {
                Evento.eliminarEvento($(this).data('id'));
            });
            $('#tblEvento').on('click', '.btn-editar', function () {
                Evento.cargarEvento($(this).data('id'));
            });

            $('#modalCrearEvento').on('hidden.bs.modal', () => {
                $('#formCrearEvento')[0].reset();
                const input = document.querySelector('#formCrearEvento .se-banner-input');
                if (input) actualizarPreview(input);
            });
            $('#modalEditarEvento').on('hidden.bs.modal', () => {
                $('#formEditarEvento')[0].reset();
                const input = document.querySelector('#formEditarEvento .se-banner-input');
                if (input) actualizarPreview(input);
            });
        },

        obtenerToken() {
            return $('#formCrearEvento [name="__RequestVerificationToken"]').val();
        },

        formatearFechaInput(valor) {
            const fecha = new Date(valor);
            const desfase = fecha.getTimezoneOffset() * 60000;
            return new Date(fecha - desfase).toISOString().slice(0, 16);
        },

        guardarEvento() {
            Evento.enviarFormulario($('#formCrearEvento'), $('#modalCrearEvento'));
        },

        editarEvento() {
            Evento.enviarFormulario($('#formEditarEvento'), $('#modalEditarEvento'));
        },

        enviarFormulario(form, modal) {
            if (!form[0].reportValidity()) {
                return;
            }

            const boton = form.find('button[type="submit"]');
            boton.prop('disabled', true);

            $.ajax({
                url: form.attr('action'),
                type: 'POST',
                data: form.serialize(),
                success: function (respuesta) {
                    if (respuesta.esCorrecto) {
                        Swal.fire({
                            ...swalAviso,
                            title: 'Listo',
                            text: respuesta.mensaje,
                            icon: 'success'
                        });
                        modal.modal('hide');
                        Evento.tabla.ajax.reload();
                    } else {
                        Swal.fire({
                            ...swalAviso,
                            icon: 'error',
                            title: 'No se pudo completar',
                            text: respuesta.mensaje
                        });
                    }
                },
                error: function (xhr) {
                    Evento.mostrarError(xhr);
                },
                complete: function () {
                    boton.prop('disabled', false);
                }
            });
        },

        eliminarEvento(id) {
            Swal.fire({
                ...swalConfirmarEliminar,
                title: '¿Eliminar evento?',
                text: 'Esta acción no se puede deshacer. Si el evento tiene compras asociadas, el servidor rechazará la eliminación.'
            }).then((result) => {
                if (!result.isConfirmed) {
                    return;
                }

                $.ajax({
                    url: '/Evento/EliminarEvento',
                    type: 'POST',
                    headers: { RequestVerificationToken: Evento.obtenerToken() },
                    data: { id: id },
                    success: function (respuesta) {
                        if (respuesta.esCorrecto) {
                            Swal.fire({
                                ...swalAviso,
                                title: 'Listo',
                                text: respuesta.mensaje,
                                icon: 'success'
                            });
                            Evento.tabla.ajax.reload();
                        } else {
                            Swal.fire({
                                ...swalAviso,
                                icon: 'error',
                                title: 'No se pudo eliminar',
                                text: respuesta.mensaje
                            });
                        }
                    },
                    error: function (xhr) {
                        Evento.mostrarError(xhr);
                    }
                });
            });
        },

        cargarEvento(id) {
            $.get(`/Evento/ObtenerEventoPorId?id=${encodeURIComponent(id)}`)
                .done(function (resultado) {
                    if (resultado == null) {
                        Swal.fire({
                            ...swalAviso,
                            icon: 'error',
                            title: 'No encontrado',
                            text: 'No se encontró el evento seleccionado.'
                        });
                        return;
                    }

                    $('#formEditarEvento #Id').val(resultado.id);
                    $('#formEditarEvento #Nombre').val(resultado.nombre);
                    $('#formEditarEvento #Descripcion').val(resultado.descripcion);
                    $('#formEditarEvento #Lugar').val(resultado.lugar);
                    $('#formEditarEvento #FechaEvento').val(Evento.formatearFechaInput(resultado.fechaEvento));
                    $('#formEditarEvento #Capacidad').val(resultado.capacidad);
                    $('#formEditarEvento #PrecioEntrada').val(resultado.precioEntrada);
                    $('#formEditarEvento #BannerUrl').val(resultado.bannerUrl);
                    const input = document.querySelector('#formEditarEvento .se-banner-input');
                    if (input) actualizarPreview(input);
                    $('#modalEditarEvento').modal('show');
                })
                .fail(function (xhr) {
                    Evento.mostrarError(xhr);
                });
        },

        mostrarError(xhr) {
            let mensaje = 'Ocurrió un error inesperado. Intenta de nuevo.';

            if (xhr.status === 400 && xhr.responseJSON) {
                const errores = Object.values(xhr.responseJSON.errors ?? xhr.responseJSON).flat();
                if (errores.length > 0) {
                    mensaje = errores.join('\n');
                }
            }

            Swal.fire({
                ...swalAviso,
                icon: 'error',
                title: 'Error de validación',
                text: mensaje
            });
        }
    };

    $(document).ready(() => Evento.init());
})();
