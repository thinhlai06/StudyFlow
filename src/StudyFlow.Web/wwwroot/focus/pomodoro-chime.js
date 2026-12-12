export function createPomodoroChime(AudioContext = globalThis.AudioContext) {
    let context;

    async function prepare() {
        if (!AudioContext) {
            return false;
        }
        try {
            context ??= new AudioContext();
            if (context.state !== "running") {
                await context.resume();
            }
            return context.state === "running";
        } catch {
            // Completion is still announced if the browser prevents access to audio.
            return false;
        }
    }

    function play() {
        if (context?.state !== "running") {
            return;
        }
        try {
            const firstNote = context.currentTime;
            [660, 880, 990].forEach((frequency, index) => {
                const start = firstNote + index * 0.19;
                const tone = context.createOscillator();
                const volume = context.createGain();
                tone.frequency.setValueAtTime(frequency, start);
                volume.gain.setValueAtTime(0.001, start);
                volume.gain.exponentialRampToValueAtTime(0.12, start + 0.02);
                volume.gain.exponentialRampToValueAtTime(0.001, start + 0.15);
                tone.connect(volume);
                volume.connect(context.destination);
                tone.start(start);
                tone.stop(start + 0.16);
            });
        } catch {
            // A device can become unavailable between preparation and playback.
        }
    }

    return { prepare, play };
}
