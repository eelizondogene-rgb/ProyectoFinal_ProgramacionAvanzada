(() => {

        const Evento = {
            tabla: null,

            init() {
                this.inicializarTabla();
                this.registrarEventos();
            },

            /**
             * Inicializa la tabla de eventos. Los datos se cargan por AJAX desde el controlador.
             * Las columnas de texto usan render.text() para escapar HTML y evitar XSS.
             */
            inicializarTabla() {
                this.tabla = new DataTable('#tblEvento', {
                    ajax: {
                        url: '/Evento/ObtenerEventos',
                        dataSrc: '',
                        type: 'GET'
                    },
                    columns: [
                        { data: 'id' },
                        { data: 'nombre', render: DataTable.render.text() },
                        { data: 'lugar', render: DataTable.render.text() },
                        {
                            data: 'fechaEvento',
                            render: (data) => data ? new Date(data).toLocaleString('es-CR') : ''
                        },
                        { data: 'capacidad' },
                        {
                            data: 'precioEntrada',
                            render: (data) => `₡${Number(data).toLocaleString('es-CR')}`
                        },
                        {
                            data: null,
                            title: 'Acciones',
                            className: 'dt-actions-cell',
                            orderable: false,
                            searchable: false,
                            render: (data, type, row) => {
                                return `<div class="table-actions">
                                        <button type="button" class="btn-action btn-action-edit btn-editar" data-id="${row.id}" aria-label="Editar evento" title="Editar">
                                            <i class="bi bi-pencil-fill" aria-hidden="true"></i>
                                        </button>
                                        <button type="button" class="btn-action btn-action-delete btn-eliminar" data-id="${row.id}" aria-label="Eliminar evento" title="Eliminar">
                                            <i class="bi bi-trash3-fill" aria-hidden="true"></i>
                                        </button>
                                    </div>`;
                            }
                        }
                    ],
                    language: {
                        url: 'https://cdn.datatables.net/plug-ins/1.13.6/i18n/es-ES.json'
                    }
                });
            },

            /**
             * Registra los eventos de los botones de los modales y de las acciones de la tabla.
             */
            registrarEventos() {
                $('#formCrearEvento').off('submit').on('submit', (e) => {
                    e.preventDefault();
                    Evento.guardarEvento();
                });

                $('#formEditarEvento').off('submit').on('submit', (e) => {
                    e.preventDefault();
                    Evento.editarEvento();
                });

                // Delegacion de eventos: las filas se generan dinamicamente por DataTables
                $('#tblEvento').on('click', '.btn-eliminar', function () {
                    Evento.eliminarEvento($(this).data('id'));
                });
                $('#tblEvento').on('click', '.btn-editar', function () {
                    Evento.cargarEvento($(this).data('id'));
                });

                // Limpia los formularios al cerrar los modales para no arrastrar datos
                $('#modalCrearEvento').on('hidden.bs.modal', () => $('#formCrearEvento')[0].reset());
                $('#modalEditarEvento').on('hidden.bs.modal', () => $('#formEditarEvento')[0].reset());
            },
            /**
             * Obtiene el token antifalsificacion del formulario de creacion.
             * @returns {string} Valor del token.
             */
            obtenerToken() {
                return $('#formCrearEvento [name="__RequestVerificationToken"]').val();
            },

            /**
             * Convierte una fecha del servidor al formato que espera un input datetime-local.
             * @param {string} valor Fecha en formato ISO.
             * @returns {string} Fecha con formato yyyy-MM-ddTHH:mm en hora local.
             */
            formatearFechaInput(valor) {
                const fecha = new Date(valor);
                const desfase = fecha.getTimezoneOffset() * 60000;
                return new Date(fecha - desfase).toISOString().slice(0, 16);
            },

            /**
             * Envia el formulario de creacion al servidor.
             */
            guardarEvento() {
                Evento.enviarFormulario($('#formCrearEvento'), $('#modalCrearEvento'));
            },

            /**
             * Envia el formulario de edicion al servidor.
             */
            editarEvento() {
                Evento.enviarFormulario($('#formEditarEvento'), $('#modalEditarEvento'));
            },

            /**
             * Flujo comun de crear y editar: valida en el navegador, envia el formulario
             * (incluye el token antifalsificacion) y muestra el resultado de las reglas de negocio.
             * @param {jQuery} form Formulario a enviar.
             * @param {jQuery} modal Modal que contiene el formulario.
             */
            enviarFormulario(form, modal) {
                if (!form[0].reportValidity()) {
                    return;
                }

                $.ajax({
                    url: form.attr('action'),
                    type: 'POST',
                    data: form.serialize(),
                    success: function (respuesta) { // Las reglas de negocio son procesos correctos, se informan con esCorrecto, no con excepciones
                        if (respuesta.esCorrecto) {
                            Swal.fire({
                                title: "¡Listo!",
                                text: respuesta.mensaje,
                                icon: "success"
                            });
                            modal.modal('hide');
                            Evento.tabla.ajax.reload();
                        }
                        else {
                            Swal.fire({
                                icon: "error",
                                title: "Oops...",
                                text: respuesta.mensaje
                            });
                        }
                    },
                    error: function (xhr) { // Errores de validacion (400) o no controlados
                        Evento.mostrarError(xhr);
                    }
                });
            },

            /**
             * Pide confirmacion y elimina el evento. El servidor rechaza la eliminacion
             * si el evento tiene compras asociadas.
             * @param {number} id Id del evento.
             */
            eliminarEvento(id) {
                Swal.fire({
                    title: "¿Estás seguro?",
                    text: "No podrás revertir esta operación.",
                    icon: "warning",
                    showCancelButton: true,
                    confirmButtonText: "Sí, eliminar",
                    cancelButtonText: "Cancelar"
                }).then((result) => {
                    if (!result.isConfirmed) {
                        return;
                    }

                    // EliminarEvento es [HttpPost] con [ValidateAntiForgeryToken]
                    $.ajax({
                        url: '/Evento/EliminarEvento',
                        type: 'POST',
                        headers: { RequestVerificationToken: Evento.obtenerToken() },
                        data: { id: id },
                        success: function (respuesta) {
                            if (respuesta.esCorrecto) {
                                Swal.fire({
                                    title: "¡Listo!",
                                    text: respuesta.mensaje,
                                    icon: "success"
                                });
                                Evento.tabla.ajax.reload();
                            }
                            else {
                                Swal.fire({
                                    icon: "error",
                                    title: "Oops...",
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

            /**
             * Obtiene el evento por id, llena el formulario de edicion y abre el modal.
             * @param {number} id Id del evento.
             */
            cargarEvento(id) {
                $.get(`/Evento/ObtenerEventoPorId?id=${encodeURIComponent(id)}`)
                    .done(function (resultado) {
                        if (resultado == null) {
                            Swal.fire({
                                icon: "error",
                                title: "Oops...",
                                text: "No se encontró el evento seleccionado."
                            });
                            return;
                        }

                        // Los modales de crear y editar comparten ids, por eso se busca dentro del formulario
                        $('#formEditarEvento #Id').val(resultado.id);
                        $('#formEditarEvento #Nombre').val(resultado.nombre);
                        $('#formEditarEvento #Descripcion').val(resultado.descripcion);
                        $('#formEditarEvento #Lugar').val(resultado.lugar);
                        $('#formEditarEvento #FechaEvento').val(Evento.formatearFechaInput(resultado.fechaEvento));
                        $('#formEditarEvento #Capacidad').val(resultado.capacidad);
                        $('#formEditarEvento #PrecioEntrada').val(resultado.precioEntrada);
                        $('#formEditarEvento #BannerUrl').val(resultado.bannerUrl);
                        $('#modalEditarEvento').modal('show');
                    })
                    .fail(function (xhr) {
                        Evento.mostrarError(xhr);
                    });
            },

            /**
             * Muestra un error de la peticion. Si es un 400 con ModelState, lista los mensajes de validacion.
             * @param {jqXHR} xhr Respuesta fallida de la peticion.
             */
            mostrarError(xhr) {
                let mensaje = "Ocurrió un error inesperado. Intenta de nuevo.";

                if (xhr.status === 400 && xhr.responseJSON) {
                    const errores = Object.values(xhr.responseJSON.errors ?? xhr.responseJSON).flat();
                    if (errores.length > 0) {
                        mensaje = errores.join('\n');
                    }
                }

                Swal.fire({
                    icon: "error",
                    title: "Oops...",
                    text: mensaje
                });
            }
        };

        $(document).ready(() => Evento.init());

    })();