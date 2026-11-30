(() => {
    const body = document.querySelector('#tblEvento tbody');
    const create = document.querySelector('#formCrearEvento');
    const edit = document.querySelector('#formEditarEvento');
    const modal = new bootstrap.Modal(document.querySelector('#modalEditarEvento'));
    const token = form => form.querySelector('[name="__RequestVerificationToken"]').value;
    const error = value => alert(value || 'No se pudo completar la operación.');
    const date = value => value ? new Date(value).toLocaleString('es-ES') : '';
    const inputDate = value => { const d = new Date(value), z = d.getTimezoneOffset() * 60000; return new Date(d - z).toISOString().slice(0, 16); };
    const safe = value => String(value ?? '').replace(/[&<>"']/g, c => ({ '&':'&amp;', '<':'&lt;', '>':'&gt;', '"':'&quot;', "'":'&#39;' }[c]));
    async function load() {
        const response = await fetch('/Evento/ObtenerEventos');
        if (!response.ok) throw new Error('No se pudieron cargar los eventos.');
        const events = await response.json();
        body.innerHTML = events.map(e => `<tr><td>${e.id}</td><td>${safe(e.nombre)}</td><td>${safe(e.lugar)}</td><td>${date(e.fechaEvento)}</td><td>${e.capacidad}</td><td>₡${e.precioEntrada.toLocaleString('es-CR')}</td><td><button class="btn btn-sm btn-primary edit" data-id="${e.id}">Editar</button> <button class="btn btn-sm btn-danger delete" data-id="${e.id}">Eliminar</button></td></tr>`).join('');
    }
    async function save(form) {
        const response = await fetch(form.action, { method: 'POST', headers: { RequestVerificationToken: token(form) }, body: new URLSearchParams(new FormData(form)) });
        const result = await response.json();
        if (!response.ok || !result.esCorrecto) { error(result.mensaje); return false; }
        return true;
    }
    create.addEventListener('submit', async e => { e.preventDefault(); if (!create.reportValidity() || !(await save(create))) return; bootstrap.Modal.getInstance(document.querySelector('#modalCrearEvento')).hide(); create.reset(); await load(); });
    edit.addEventListener('submit', async e => { e.preventDefault(); if (!edit.reportValidity() || !(await save(edit))) return; modal.hide(); await load(); });
    body.addEventListener('click', async e => {
        const button = e.target.closest('button'); if (!button) return;
        if (button.classList.contains('edit')) {
            const event = await (await fetch(`/Evento/ObtenerEventoPorId?id=${button.dataset.id}`)).json();
            if (!event) return error('El evento no existe.');
            edit.elements.Id.value = event.id; edit.elements.Nombre.value = event.nombre; edit.elements.Descripcion.value = event.descripcion; edit.elements.Lugar.value = event.lugar; edit.elements.FechaEvento.value = inputDate(event.fechaEvento); edit.elements.Capacidad.value = event.capacidad; edit.elements.PrecioEntrada.value = event.precioEntrada; edit.elements.BannerUrl.value = event.bannerUrl; modal.show();
        } else if (button.classList.contains('delete') && confirm('¿Desea eliminar este evento?')) {
            const response = await fetch('/Evento/EliminarEvento', { method: 'POST', headers: { RequestVerificationToken: token(create), 'Content-Type': 'application/x-www-form-urlencoded' }, body: new URLSearchParams({ id: button.dataset.id, __RequestVerificationToken: token(create) }) });
            const result = await response.json(); if (!response.ok || !result.esCorrecto) return error(result.mensaje); await load();
        }
    });
    load().catch(e => error(e.message));
})();
