(() => {
    const panel = document.querySelector('.menu-map');
    if (!panel) return;

    const canvas = panel.querySelector('#menu-location-map');
    const status = panel.querySelector('[role="status"]');
    const legend = panel.querySelector('.menu-legend');
    const { user, markers, link } = JSON.parse(panel.querySelector('script').textContent);
    let requested = false;
    let failed = false;
    let timeout;

    function unavailable() {
        clearTimeout(timeout);
        failed = true;
        canvas.hidden = legend.hidden = true;
        status.hidden = false;
        status.textContent = status.dataset.error;
    }

    function render() {
        if (!panel.open || failed || !canvas.hidden) return;
        try {
            canvas.hidden = false;
            const maps = window.google.maps;
            const map = new maps.Map(canvas, {
                center: user ?? markers[0], zoom: 11, mapTypeControl: false, streetViewControl: false
            });
            const bounds = new maps.LatLngBounds();
            const popup = new maps.InfoWindow();

            // Several menus may share a caterer's location. Keep all of their links reachable.
            const groups = new Map();
            for (const item of markers) {
                const key = `${item.lat},${item.lng}`;
                if (!groups.has(key)) groups.set(key, []);
                groups.get(key).push(item);
            }
            function pin(items, personal) {
                const { lat, lng, title } = items[0];
                const position = { lat, lng };
                const marker = new maps.Marker({
                    position, map, title,
                    icon: {
                        path: maps.SymbolPath.CIRCLE, scale: 10, strokeColor: '#fff', strokeWeight: 2,
                        fillOpacity: 1, fillColor: personal ? '#1769ce' : '#bd3228'
                    },
                    zIndex: personal ? 2 : 1
                });
                bounds.extend(position);
                marker.addListener('click', () => {
                    const body = document.createElement('div');
                    body.className = 'menu-map-popup';
                    for (const item of items) {
                        const block = document.createElement('div');
                        for (const text of [item.title, item.address, item.distance, item.menu, item.price, item.minimum]) {
                            if (!text) continue;
                            const line = document.createElement(text === item.title ? 'strong' : 'div');
                            line.textContent = text;
                            block.append(line);
                        }
                        if (item.url) {
                            const anchor = document.createElement('a');
                            anchor.href = item.url;
                            anchor.textContent = link;
                            block.append(anchor);
                        }
                        body.append(block);
                    }
                    popup.setContent(body);
                    popup.open(map, marker);
                });
            }
            if (user) pin([user], true);
            groups.forEach(items => pin(items, false));
            maps.event.addListenerOnce(map, 'idle', () => {
                if (map.getZoom() > 13) map.setZoom(13);
            });
            map.fitBounds(bounds);
            legend.hidden = false;
            status.hidden = true;
        } catch {
            unavailable();
        }
    }

    function onToggle() {
        if (!panel.open || requested) return;
        requested = true;
        window.gm_authFailure = unavailable;
        window.initMenuLocationMap = () => {
            clearTimeout(timeout);
            panel.addEventListener('toggle', render);
            render();
        };
        const script = document.createElement('script');
        const params = new URLSearchParams({
            key: panel.dataset.mapKey, language: panel.dataset.language,
            callback: 'initMenuLocationMap', loading: 'async'
        });
        script.src = `https://maps.googleapis.com/maps/api/js?${params}`;
        script.onerror = unavailable;
        timeout = setTimeout(unavailable, 15000);
        document.head.append(script);
    }
    panel.addEventListener('toggle', onToggle);
    onToggle();
})();
