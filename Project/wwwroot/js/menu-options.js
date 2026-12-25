(() => {
    const guests = document.querySelector('#packageGuestCount');
    const english = document.documentElement.lang === 'en';
    const text = (tr, en) => english ? en : tr;
    const count = input => Math.max(0, input.valueAsNumber || 0);

    for (const group of document.querySelectorAll('.option-group-panel')) {
        const status = group.querySelector('.option-group-status');
        if (!status) continue;
        const split = group.dataset.wholeGuestChoice !== 'true';
        const required = group.dataset.required === 'true';
        const min = Number(group.dataset.min);
        const max = Number(group.dataset.max);
        const inputs = [...group.querySelectorAll(split ? '.option-quantity-input' : '.side-dish-checkbox')];
        if (!inputs.length) continue;

        function refresh(limitReached = false) {
            const selected = inputs.filter(input => split ? count(input) : input.checked);
            const total = split ? selected.reduce((sum, input) => sum + count(input), 0) : 0;
            const amount = count(guests);
            const messages = [];
            if (split) {
                messages.push(text(`Seçim toplamı: ${total} / ${amount} kişi`, `Selection total: ${total} / ${amount} guests`));
            }
            messages.push(text(`Seçenek sayısı: ${selected.length}`, `Selected options: ${selected.length}`));
            let problem = '';
            if (!selected.length && required) {
                problem = text('Bu grupta seçim yapın.', 'This group is required.');
            } else if (selected.length && selected.length < min) {
                problem = text(`En az ${min} seçenek belirleyin.`, `Minimum ${min} option(s).`);
            } else if (selected.length > max || limitReached) {
                problem = text(`En fazla ${max} seçenek belirleyebilirsiniz.`, `You can select at most ${max} option(s).`);
            } else if (split && selected.length && total !== amount) {
                problem = text('Toplam, misafir sayısına eşit olmalı.', 'Total must match guest count.');
            }
            if (problem) messages.push(problem);
            status.textContent = messages.join(' · ');
            status.classList.toggle('menu-warning', Boolean(problem));
            // Let the browser focus the group before a failed POST would discard the user's other choices.
            inputs[0].setCustomValidity(limitReached ? '' : problem);
        }

        if (split) {
            const initial = inputs.find(input => input.dataset.autoDefault === 'true');
            let previous = count(guests);
            guests.addEventListener('input', () => {
                // Follow the headcount only while the default allocation is untouched.
                if (initial && count(initial) === previous && inputs.every(input => input === initial || !count(input))) {
                    initial.value = count(guests);
                }
                previous = count(guests);
                refresh();
            });
            group.addEventListener('input', () => refresh());
        } else {
            inputs.filter(input => input.checked).slice(max).forEach(input => { input.checked = false; });
            group.addEventListener('change', event => {
                const exceeded = inputs.filter(input => input.checked).length > max;
                if (exceeded) event.target.checked = false;
                refresh(exceeded);
            });
        }
        refresh();
        window.addEventListener('pageshow', () => refresh());
    }
})();
