(() => {
    const promptInput = document.querySelector('#planner-prompt');
    const counter = document.querySelector('#planner-char-count');
    const examples = document.querySelector('.planner-examples');

    if (promptInput && counter) {
        const max = Number(counter.dataset.max || promptInput.getAttribute('maxlength') || 1000);
        const updateCount = () => {
            counter.textContent = `${promptInput.value.length} / ${max}`;
        };
        promptInput.addEventListener('input', updateCount);
        updateCount();
    }

    if (examples && promptInput) {
        examples.hidden = false;
        examples.addEventListener('click', event => {
            const button = event.target.closest('.planner-chip[data-example]');
            if (!button) return;
            promptInput.value = button.dataset.example || '';
            promptInput.dispatchEvent(new Event('input', { bubbles: true }));
            promptInput.focus();
        });
    }
})();
