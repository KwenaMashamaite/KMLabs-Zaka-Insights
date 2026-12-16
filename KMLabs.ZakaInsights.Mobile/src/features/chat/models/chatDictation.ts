export function appendChatDictation(current: string, transcript: string): string {
  const text = transcript.trim();
  if (!text) return current;
  if (!current.trim()) return text;
  return current + (/\s$/.test(current) ? '' : ' ') + text;
}

export function planChatDictation(current: string, transcript: string, autoSend: boolean, composerUnchanged: boolean) {
  if (!transcript.trim()) return null;
  return {
    text: appendChatDictation(current, transcript),
    send: autoSend && composerUnchanged && !current.trim(),
  };
}

/** A bounded mono PCM capture, held in memory and zeroed when cleared. */
export class ChatPcmCapture {
  private rate = 0;
  private count = 0;
  private samples: Int16Array | undefined;

  private readonly maximumSeconds: number;

  public constructor(maximumSeconds: number) { this.maximumSeconds = maximumSeconds; }

  public get seconds() { return this.rate ? this.count / this.rate : 0; }

  public push(buffer: ArrayBuffer, rate: number, channels: number) {
    if (!Number.isInteger(rate) || rate < 8000 || rate > 48000 || ![1, 2].includes(channels)
      || buffer.byteLength % (channels * 2) !== 0 || (this.rate && this.rate !== rate)) {
      throw new Error('The microphone format changed.');
    }
    if (!this.samples) {
      this.rate = rate;
      this.samples = new Int16Array(rate * this.maximumSeconds);
    }
    const frame = new DataView(buffer);
    const length = Math.min(buffer.byteLength / (channels * 2), this.samples.length - this.count);
    let square = 0;
    for (let index = 0; index < length; index++) {
      const offset = index * channels * 2;
      const first = frame.getInt16(offset, true);
      const value = channels === 2 ? (first + frame.getInt16(offset + 2, true)) / 2 : first;
      this.samples[this.count++] = value;
      square += (value / 32768) ** 2;
    }

    return { seconds: this.seconds, level: length ? Math.sqrt(square / length) : 0, full: this.count === this.samples.length };
  }

  public toWave(): ArrayBuffer | null {
    if (!this.samples || this.seconds < 0.25) return null;
    const wave = new ArrayBuffer(44 + this.count * 2);
    const data = new DataView(wave);
    const tag = (offset: number, word: string) => {
      for (let index = 0; index < word.length; index++) data.setUint8(offset + index, word.charCodeAt(index));
    };
    tag(0, 'RIFF');
    data.setUint32(4, wave.byteLength - 8, true);
    tag(8, 'WAVEfmt ');
    data.setUint32(16, 16, true);
    data.setUint16(20, 1, true);
    data.setUint16(22, 1, true);
    data.setUint32(24, this.rate, true);
    data.setUint32(28, this.rate * 2, true);
    data.setUint16(32, 2, true);
    data.setUint16(34, 16, true);
    tag(36, 'data');
    data.setUint32(40, this.count * 2, true);
    for (let index = 0; index < this.count; index++) data.setInt16(44 + index * 2, this.samples[index], true);
    return wave;
  }

  public clear() {
    this.samples?.fill(0);
    this.samples = undefined;
    this.rate = 0;
    this.count = 0;
  }
}
