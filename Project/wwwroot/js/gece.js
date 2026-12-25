const navigation = document.querySelector('#navigation');
const toggle = document.querySelector('.nav-toggle');
const lang = document.querySelector('[data-language]');
if (navigation && toggle) {
    toggle.hidden = false;
    const mobile = matchMedia('(max-width: 1050px)');
    function expand(open) {
        toggle.setAttribute('aria-expanded', String(open));
        navigation.hidden = mobile.matches && !open;
    }
    expand(false);
    mobile.addEventListener('change', () => expand(false));
    toggle.addEventListener('click', () => expand(navigation.hidden));
    navigation.addEventListener('click', e => { if (e.target.closest('a')) expand(false); });
    document.addEventListener('keydown', e => {
        if (e.key === 'Escape' && mobile.matches && !navigation.hidden) {
            expand(false);
            toggle.focus();
        }
    });
    for (const link of navigation.querySelectorAll('a')) {
        if (link.pathname === location.pathname && !link.hash) link.setAttribute('aria-current', 'page');
    }
}
if (lang) {
    lang.hidden = false;
    lang.addEventListener('click', () => {
        document.cookie = `Velsoir.Language=${lang.dataset.language}; Path=/; SameSite=Strict${location.protocol === 'https:' ? '; Secure' : ''}`;
        // Never replay a booking or another POST when changing language.
        if (lang.dataset.get === 'yes') location.reload();
        else location.assign('/');
    });
}

document.addEventListener('submit', e => {
    const form = e.target;
    setTimeout(() => {
        if (!e.defaultPrevented) form.setAttribute('aria-busy', 'true');
    }, 200);
});
window.addEventListener('pageshow', () => {
    document.querySelectorAll('form[aria-busy]').forEach(form => form.removeAttribute('aria-busy'));
});
