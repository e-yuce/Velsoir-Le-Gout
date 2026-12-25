const gallery = document.querySelector('.gallery');
const photos = [...gallery.querySelectorAll('[data-photo]')];
gallery.hidden = false;
gallery.addEventListener('click', event => {
    const button = event.target.closest('button');
    if (!button) return;
    const current = photos.findIndex(b => b.getAttribute('aria-pressed') === 'true');
    const index = button.dataset.direction
        ? (current + Number(button.dataset.direction) + photos.length) % photos.length
        : photos.indexOf(button);
    photos.forEach((photo, i) => photo.setAttribute('aria-pressed', String(i === index)));
    const path = `/images/menus/${photos[index].dataset.photo}`;
    document.querySelector('.cover-story source').srcset = `${path}.webp`;
    document.querySelector('.scene').src = `${path}-wide.webp`;
});

const filter = document.querySelector('.quick-filter');
if (filter) {
    filter.hidden = false;
    const [term, guests] = filter.querySelectorAll('input');
    const status = document.querySelector('.match-count');
    const fold = text => text.toLocaleLowerCase('tr').replaceAll('ı','i').normalize('NFD').replace(/\p{M}/gu,'');
    const update = () => {
        let count = 0;
        for (const menu of document.querySelectorAll('.menu-tile')) {
            const name = menu.querySelector('h3').textContent + ' ' + menu.querySelector('p').textContent;
            menu.hidden = !fold(name).includes(fold(term.value.trim())) ||
                !guests.validity.valid || (guests.value !== '' && guests.valueAsNumber < Number(menu.dataset.min));
            if (!menu.hidden) count++;
        }
        status.textContent = !term.value && !guests.value ? '' : count ? `${count} ${status.dataset.label}` : status.dataset.empty;
    };
    filter.addEventListener('input', update);
    filter.querySelector('button').addEventListener('click', () => {
        term.value = guests.value = '';
        update();
        term.focus();
    });
    window.addEventListener('pageshow', update);
}
