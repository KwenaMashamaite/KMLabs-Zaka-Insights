const sessions = new Map();

function stopCapture(session) {
    session.recording = false;
    session.media?.getTracks().forEach((track) => {
        track.onended = null;
        track.stop();
    });
    session.media = null;
    if (session.node) {
        session.node.port.onmessage = null;
        session.node.disconnect();
        session.node = null;
    }
    if (session.context?.state !== 'closed') void session.context?.close().catch(() => {});
}

export function discardDictation(id) {
    const session = sessions.get(id);
    if (!session) return;
    sessions.delete(id);
    stopCapture(session);
    session.samples?.fill(0);
    session.samples = null;
    session.blob = null;
}

function interrupt(session) {
    if (session.stage !== 'recording' && session.stage !== 'paused' && session.stage !== 'opening') return;
    stopCapture(session);
    session.samples?.fill(0);
    session.samples = null;
    session.stage = 'interrupted';
}

document.addEventListener('visibilitychange', () => {
    if (document.hidden) for (const session of sessions.values()) interrupt(session);
});
window.addEventListener('pagehide', () => {
    for (const id of sessions.keys()) discardDictation(id);
});

export async function startDictation(id, maximumSeconds) {
    if (!navigator.mediaDevices?.getUserMedia || !globalThis.AudioContext) return 'unsupported';
    const session = { stage: 'opening', recording: false, count: 0, rate: 0 };
    sessions.set(id, session);
    try {
        const media = await navigator.mediaDevices.getUserMedia({ audio: { channelCount: 1 } });
        if (sessions.get(id) !== session || session.stage === 'interrupted') {
            media.getTracks().forEach((track) => track.stop());
            discardDictation(id);
            return 'interrupted';
        }
        session.media = media;
        try { session.context = new AudioContext({ sampleRate: 16000 }); }
        catch { session.context = new AudioContext(); }
        const ctx = session.context;
        if (!ctx.audioWorklet || ctx.sampleRate < 8000 || ctx.sampleRate > 48000) {
            discardDictation(id);
            return 'unsupported';
        }
        session.rate = ctx.sampleRate;
        session.samples = new Int16Array(ctx.sampleRate * Math.min(60, maximumSeconds));
        await ctx.audioWorklet.addModule(new URL('./chat-voice-processor.js', import.meta.url));
        if (sessions.get(id) !== session || session.stage === 'interrupted') {
            discardDictation(id);
            return 'interrupted';
        }
        const source = ctx.createMediaStreamSource(media);
        const node = new AudioWorkletNode(ctx, 'chat-voice-processor');
        session.node = node;
        node.port.onmessage = ({ data }) => {
            if (!session.recording || !session.samples || !(data instanceof Int16Array)) return;
            const remaining = session.samples.length - session.count;
            const accepted = Math.min(data.length, remaining);
            session.samples.set(data.subarray(0, accepted), session.count);
            session.count += accepted;
            data.fill(0);
            if (session.count === session.samples.length) {
                session.stage = 'limit';
                stopCapture(session);
            }
        };
        media.getTracks().forEach((track) => { track.onended = () => interrupt(session); });
        source.connect(node);
        node.connect(ctx.destination);
        await ctx.resume();
        if (sessions.get(id) !== session || session.stage === 'interrupted') {
            discardDictation(id);
            return 'interrupted';
        }
        session.stage = 'recording';
        session.recording = true;
        return null;
    } catch (error) {
        discardDictation(id);
        return error?.name === 'NotAllowedError' || error?.name === 'SecurityError' ? 'permission' : 'unsupported';
    }
}

export function dictationStatus(id) {
    const session = sessions.get(id);
    return { stage: session?.stage ?? 'interrupted', seconds: Math.floor((session?.count ?? 0) / (session?.rate || 1)) };
}

export function setDictationRecording(id, recording) {
    const session = sessions.get(id);
    if (!session || !session.media || !['recording', 'paused'].includes(session.stage)) return false;
    session.media.getAudioTracks().forEach(track => { track.enabled = recording; });
    session.recording = recording;
    session.stage = recording ? 'recording' : 'paused';
    return true;
}

export function finishDictation(id) {
    const session = sessions.get(id);
    if (!session) return null;
    if (session.blob) return DotNet.createJSStreamReference(session.blob);
    if (!session.samples || session.count / session.rate < 0.25) {
        setDictationRecording(id, false);
        return null;
    }

    stopCapture(session);
    const bytes = new ArrayBuffer(44 + session.count * 2);
    const wav = new DataView(bytes);
    const tag = (offset, text) => {
        for (let position = 0; position < text.length; position++) wav.setUint8(offset + position, text.charCodeAt(position));
    };
    tag(0, 'RIFF'); wav.setUint32(4, bytes.byteLength - 8, true);
    tag(8, 'WAVEfmt '); wav.setUint32(16, 16, true); wav.setUint16(20, 1, true); wav.setUint16(22, 1, true);
    wav.setUint32(24, session.rate, true); wav.setUint32(28, session.rate * 2, true);
    wav.setUint16(32, 2, true); wav.setUint16(34, 16, true);
    tag(36, 'data'); wav.setUint32(40, session.count * 2, true);
    for (let index = 0; index < session.count; index++) wav.setInt16(44 + index * 2, session.samples[index], true);
    session.samples.fill(0);
    session.samples = null;
    session.blob = new Blob([bytes], { type: 'audio/wav' });
    new Uint8Array(bytes).fill(0);
    session.stage = 'finished';
    return DotNet.createJSStreamReference(session.blob);
}
