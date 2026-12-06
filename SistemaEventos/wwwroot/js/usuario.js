(() => {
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

    function registrarEliminacion() {
        document.querySelectorAll('form.js-eliminar-usuario').forEach((form) => {
            form.addEventListener('submit', (event) => {
                if (form.dataset.seConfirmed === '1') {
                    return;
                }

                event.preventDefault();

                Swal.fire({
                    ...swalConfirmarEliminar,
                    title: '¿Eliminar usuario?',
                    text: 'Esta acción no se puede deshacer. Si el usuario tiene compras asociadas o es el último administrador, el servidor rechazará la eliminación.'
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
