class ChatVoiceProcessor extends AudioWorkletProcessor {
    process(inputs, outputs) {
        const mono = inputs[0]?.[0];
        if (mono?.length) {
            const samples = new Int16Array(mono.length);
            for (let index = 0; index < mono.length; index++) {
                const value = Math.min(1, Math.max(-1, mono[index]));
                samples[index] = value * (value < 0 ? 32768 : 32767);
            }
            this.port.postMessage(samples, [samples.buffer]);
        }
        for (const channel of outputs[0] ?? []) channel.fill(0);
        return true;
    }
}
registerProcessor('chat-voice-processor', ChatVoiceProcessor);
