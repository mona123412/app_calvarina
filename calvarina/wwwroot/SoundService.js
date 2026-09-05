// SoundService: generate brevi effetti sonori con la Web Audio API
// (nessun file audio necessario). Espone i metodi richiesti dalle pagine.
var SoundService = (function () {
    "use strict";

    var audioCtx = null;
    var muted = false;

    // File audio caricati a richiesta (mp3 serviti dalla cartella wwwroot/sounds)
    var audioCache = {};

    function ensureCtx() {
        if (audioCtx === null) {
            var AC = window.AudioContext || window.webkitAudioContext;
            if (AC) audioCtx = new AC();
        }
        if (audioCtx && audioCtx.state === "suspended") {
            audioCtx.resume();
        }
        return audioCtx;
    }

    function getAudio(url) {
        if (!audioCache[url]) {
            var a = new Audio(url);
            a.preload = 'auto';
            audioCache[url] = a;
        }
        return audioCache[url];
    }

    // Riproduce un file audio mp3; salvaguardia con try/catch
    function playFile(url) {
        if (muted) return;
        var ctx = ensureCtx();
        if (!ctx) return;
        var a = getAudio(url);
        a.currentTime = 0;
        var p = a.play();
        if (p && p.catch) p.catch(function () { /* autoplay bloccato, ignorato */ });
    }

    function beep(opts) {
        var ctx = ensureCtx();
        if (!ctx || muted) return;
        opts = opts || {};

        var freq = opts.freq || 880;
        var dur = opts.dur || 0.09;
        var type = opts.type || "sine";
        var vol = opts.vol || 0.15;
        var when = opts.when || 0;
        var freqEnd = opts.freqEnd;

        var osc = ctx.createOscillator();
        var gain = ctx.createGain();
        var t = ctx.currentTime + when;

        osc.type = type;
        osc.frequency.setValueAtTime(freq, t);
        if (freqEnd) osc.frequency.exponentialRampToValueAtTime(freqEnd, t + dur);

        gain.gain.setValueAtTime(vol, t);
        gain.gain.exponentialRampToValueAtTime(0.0001, t + dur);

        osc.connect(gain);
        gain.connect(ctx.destination);
        osc.start(t);
        osc.stop(t + dur + 0.02);
    }

    return {
        setMuted: function (v) { muted = !!v; },

        // click: tono breve e secco
        click: function () {
            beep({ freq: 1200, dur: 0.05, type: "square", vol: 0.08 });
        },

        // death: discesa grave
        death: function () {
            beep({ freq: 320, freqEnd: 90, dur: 0.35, type: "sawtooth", vol: 0.2 });
            beep({ freq: 180, freqEnd: 70, dur: 0.4, type: "square", vol: 0.12, when: 0.05 });
        },

        // flagCaptured: arpeggio ascendente
        flagCaptured: function () {
            beep({ freq: 523, dur: 0.12, type: "triangle", vol: 0.18 });
            beep({ freq: 659, dur: 0.12, type: "triangle", vol: 0.18, when: 0.1 });
            beep({ freq: 784, dur: 0.2, type: "triangle", vol: 0.18, when: 0.2 });
        },

        // gameEnd: gamma finale
        gameEnd: function () {
            beep({ freq: 392, dur: 0.15, type: "triangle", vol: 0.18 });
            beep({ freq: 523, dur: 0.15, type: "triangle", vol: 0.18, when: 0.15 });
            beep({ freq: 659, dur: 0.25, type: "triangle", vol: 0.2, when: 0.3 });
        },

        // cardDetected: doppio bip
        cardDetected: function () {
            beep({ freq: 880, dur: 0.08, type: "sine", vol: 0.15 });
            beep({ freq: 880, dur: 0.08, type: "sine", vol: 0.15, when: 0.12 });
        },

        // playPregameBeep: beep di conto alla rovescia
        playPregameBeep: function () {
            beep({ freq: 660, dur: 0.12, type: "sine", vol: 0.2 });
        },

        // playGameStartBuzzer: buzzer di partenza
        playGameStartBuzzer: function () {
            beep({ freq: 880, dur: 0.3, type: "square", vol: 0.2 });
            beep({ freq: 1100, dur: 0.4, type: "square", vol: 0.18, when: 0.1 });
        },

        // gunshot: colpo singolo AK (file mp3)
        gunshot: function () {
            playFile('/sounds/singolo_colpo_ak.mp3');
        },

        // whistleStart: fischio continuo di inizio partita (file mp3)
        whistleStart: function () {
            playFile('/sounds/fischio_inizio_partita.mp3');
        },

        // whistleEnd: triplice fischio di fine / stop partita (file mp3)
        whistleEnd: function () {
            playFile('/sounds/triplice_fischio_fine_partita.mp3');
        }
    };
})();
