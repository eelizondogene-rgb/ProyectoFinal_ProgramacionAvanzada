(() => {
    const swalBase = {
        confirmButtonText: 'Aceptar',
        cancelButtonText: 'Cancelar',
        customClass: {
            popup: 'se-swal-popup',
            title: 'se-swal-title',
            actions: 'se-swal-actions',
            confirmButton: 'se-swal-confirm',
            cancelButton: 'se-swal-cancel'
        },
        buttonsStyling: false
    };

    function registrarEliminacion() {
        document.querySelectorAll('form.js-eliminar-usuario').forEach((form) => {
            form.addEventListener('submit', (event) => {
                if (form.dataset.seConfirmed === '1') {
                    return;
                }

                event.preventDefault();

                Swal.fire({
                    ...swalBase,
                    title: '¿Eliminar usuario?',
                    text: 'Esta acción no se puede deshacer. Si el usuario tiene compras asociadas o es el último administrador, el servidor rechazará la eliminación.',
                    icon: 'warning',
                    showCancelButton: true,
                    confirmButtonText: 'Sí, eliminar',
                    cancelButtonText: 'Cancelar',
                    customClass: {
                        ...swalBase.customClass,
                        confirmButton: 'se-swal-deny-danger'
                    }
                }).then((result) => {
                    if (!result.isConfirmed) {
                        return;
                    }

                    form.dataset.seConfirmed = '1';
                    const boton = form.querySelector('button[type="submit"]');
                    if (boton) {
                        boton.disabled = true;
                    }
                    form.submit();
                });
            });
        });
    }

    document.addEventListener('DOMContentLoaded', () => {
        registrarEliminacion();
    });
})();
