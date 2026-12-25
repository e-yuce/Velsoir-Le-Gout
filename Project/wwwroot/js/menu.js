(() => {
    for (const image of document.querySelectorAll('.menu-photo img')) {
        function fallback() {
            const original = image.dataset.fallback;
            const placeholder = '/images/no-photo.svg';
            const current = image.getAttribute('src');
            delete image.dataset.fallback;
            if (original && original !== current) image.src = original;
            else if (current !== placeholder) image.src = placeholder;
        }
        image.addEventListener('error', fallback);
        if (image.complete && !image.naturalWidth) fallback();
    }

    const sort = document.querySelector('#menu-sort');
    sort?.addEventListener('change', () => sort.form.requestSubmit());

    const button = document.querySelector('.menu-page button[data-loading]');
    if (!button) return;
    const label = button.textContent;
    const reset = () => {
        button.disabled = false;
        button.textContent = label;
    };
    button.form.addEventListener('submit', event => {
        if (event.defaultPrevented) return;
        button.disabled = true;
        button.textContent = button.dataset.loading;
        // A cancelled navigation can leave the original form on screen.
        setTimeout(reset, 15000);
    });
    window.addEventListener('pageshow', reset);
})();
