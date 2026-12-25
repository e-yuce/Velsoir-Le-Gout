(() => {
    const button = document.querySelector('#connect');
    const panel = document.querySelector('#jitsi-meet-container');
    const status = document.querySelector('#live-call-status');
    const message = (tr, en) => { status.textContent = document.documentElement.lang === 'en' ? en : tr; };
    const failed = () => {
        message('Görüşme yüklenemedi. Yeni bir sekmede açmayı deneyin.', 'The meeting could not load. Try opening it in a new tab.');
        button.disabled = false;
    };
    button.hidden = false;
    button.addEventListener('click', () => {
        button.disabled = true;
        message('Görüşme yükleniyor…', 'Loading meeting…');
        const script = document.createElement('script');
        script.src = 'https://meet.jit.si/external_api.js';
        script.onerror = failed;
        script.onload = () => {
            try {
                const api = new JitsiMeetExternalAPI('meet.jit.si', {
                    roomName: panel.dataset.room, parentNode: panel, width: '100%', height: '100%',
                    userInfo: { displayName: panel.dataset.name },
                    configOverwrite: { prejoinPageEnabled: true, disableDeepLinking: true }
                });
                const permission = () => message('Kamera ve mikrofon izinlerini kontrol edin.', 'Check the camera and microphone permissions.');
                api.addEventListener('cameraError', permission);
                api.addEventListener('micError', permission);
                api.addEventListener('videoConferenceJoined', () => message('Görüşmeye katıldınız.', 'You joined the meeting.'));
                api.addEventListener('videoConferenceLeft', () => message('Görüşmeden ayrıldınız.', 'You left the meeting.'));
                message('Katılmak için aşağıdaki odayı kullanın.', 'Join using the room below.');
                button.hidden = true;
            } catch { failed(); }
        };
        document.head.append(script);
    });
})();
