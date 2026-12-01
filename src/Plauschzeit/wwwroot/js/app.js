// Hilfsfunktionen für Blazor (JS-Interop)
window.pz = (function () {
    let wakeLock = null;
    let wachGewuenscht = false;
    let audio = null;

    async function wakeLockHolen() {
        try {
            if ('wakeLock' in navigator && document.visibilityState === 'visible') {
                wakeLock = await navigator.wakeLock.request('screen');
            }
        } catch (e) {
            console.warn('Wake Lock nicht möglich', e);
        }
    }

    document.addEventListener('visibilitychange', () => {
        if (wachGewuenscht && document.visibilityState === 'visible') wakeLockHolen();
    });

    function datei(name, inhalt, mime) {
        // BOM, damit Excel Umlaute in CSV richtig anzeigt
        const teile = mime === 'text/csv' ? ['﻿', inhalt] : [inhalt];
        return new File(teile, name, { type: mime });
    }

    function download(name, inhalt, mime) {
        const f = datei(name, inhalt, mime);
        const url = URL.createObjectURL(f);
        const a = document.createElement('a');
        a.href = url;
        a.download = name;
        document.body.appendChild(a);
        a.click();
        a.remove();
        setTimeout(() => URL.revokeObjectURL(url), 1000);
    }

    return {
        laden: (k) => localStorage.getItem(k),
        speichern: (k, v) => localStorage.setItem(k, v),

        persistentAnfragen: async () => {
            try {
                if (navigator.storage && navigator.storage.persist) await navigator.storage.persist();
            } catch (e) { /* egal */ }
        },

        download: download,

        teilenOderDownload: async (name, inhalt, mime) => {
            const f = datei(name, inhalt, mime);
            if (navigator.canShare && navigator.canShare({ files: [f] })) {
                try {
                    await navigator.share({ files: [f], title: name });
                    return;
                } catch (e) {
                    if (e.name === 'AbortError') return;
                }
            }
            download(name, inhalt, mime);
        },

        teilenText: async (text) => {
            if (navigator.share) {
                try {
                    await navigator.share({ text: text });
                    return;
                } catch (e) {
                    if (e.name === 'AbortError') return;
                }
            }
            try {
                await navigator.clipboard.writeText(text);
                alert('In die Zwischenablage kopiert.');
            } catch (e) {
                prompt('Text kopieren:', text);
            }
        },

        wachHalten: async () => {
            wachGewuenscht = true;
            await wakeLockHolen();
        },

        wachFreigeben: async () => {
            wachGewuenscht = false;
            try { if (wakeLock) await wakeLock.release(); } catch (e) { /* egal */ }
            wakeLock = null;
        },

        piep: (frequenz, dauerMs) => {
            try {
                audio = audio || new (window.AudioContext || window.webkitAudioContext)();
                if (audio.state === 'suspended') audio.resume();
                const osc = audio.createOscillator();
                const gain = audio.createGain();
                osc.frequency.value = frequenz;
                gain.gain.value = 0.3;
                osc.connect(gain);
                gain.connect(audio.destination);
                osc.start();
                osc.stop(audio.currentTime + dauerMs / 1000);
            } catch (e) { /* kein Ton möglich */ }
        },

        vibrieren: (ms) => {
            if (navigator.vibrate) navigator.vibrate(ms);
        }
    };
})();

// iOS: Audio erst nach erster Berührung erlaubt
document.addEventListener('pointerdown', function entsperren() {
    window.pz.piep(1, 1);
    document.removeEventListener('pointerdown', entsperren);
}, { once: true });
