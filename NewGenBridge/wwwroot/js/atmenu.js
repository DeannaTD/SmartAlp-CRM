(() => {
    const table = document.querySelector('#attendance-pop-up .attendance-table');
    if (!table || table.dataset.initialized) return;
    table.dataset.initialized = 'true';

    const panel = table.closest('.pop-up-content');
    const button = panel.querySelector('#attendance-save');
    const status = panel.querySelector('#attendance-status');
    const labels = [table.dataset.unmarked, table.dataset.present, table.dataset.absent];
    const cells = Array.from(table.querySelectorAll('td.presence-check'));
    const confirmed = new Map(cells.map(cell => [cell, cell.dataset.state]));
    let saving = false;

    function hasChanges(cell) {
        return cell.dataset.state !== confirmed.get(cell);
    }

    function updateStatus(message) {
        table.dataset.dirty = String(saving || cells.some(hasChanges));
        status.textContent = message;
    }

    function describe(cell) {
        const studentName = cell.closest('tr').querySelector('td').textContent.trim();
        const label = labels[Number(cell.dataset.state)];
        cell.setAttribute('aria-label', `${cell.dataset.stamp} · ${studentName} · ${label}`);
        cell.title = label;
    }

    for (const cell of cells) {
        cell.tabIndex = 0;
        cell.setAttribute('role', 'button');
        describe(cell);
        function toggle() {
            cell.dataset.state = String((Number(cell.dataset.state) + 1) % 3);
            describe(cell);
            updateStatus(saving ? table.dataset.saving : cells.some(hasChanges) ? table.dataset.pending : '');
        }
        cell.addEventListener('click', toggle);
        cell.addEventListener('keydown', event => {
            if (event.key === 'Enter' || event.key === ' ') {
                event.preventDefault();
                toggle();
            }
        });
    }

    button.addEventListener('click', async event => {
        event.preventDefault();
        if (saving) return;

        const edits = cells.filter(hasChanges).map(cell => ({ cell, state: cell.dataset.state }));
        if (!edits.length) {
            updateStatus(table.dataset.saved);
            return;
        }
        saving = true;
        button.disabled = true;
        button.classList.add('spin');
        updateStatus(table.dataset.saving);
        let failed = false;
        try {
            const marks = edits.map(({ cell, state }) => ({
                StudentId: cell.closest('tr').dataset.id,
                State: state,
                Stamp: cell.dataset.stamp
            }));
            const response = await fetch(button.dataset.action, {
                method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(marks)
            });
            if (!response.ok || await response.json() !== true) throw new Error('Attendance save failed');
            for (const { cell, state } of edits) confirmed.set(cell, state);
        } catch {
            // The server may have committed before the response was lost. Retry each sent cell,
            // even a mark the user has since returned to its original value.
            for (const { cell } of edits) confirmed.delete(cell);
            failed = true;
        } finally {
            saving = false;
            button.disabled = false;
            button.classList.remove('spin');
            updateStatus(failed ? table.dataset.error : cells.some(hasChanges) ? table.dataset.pending : table.dataset.saved);
        }
    });
})();
