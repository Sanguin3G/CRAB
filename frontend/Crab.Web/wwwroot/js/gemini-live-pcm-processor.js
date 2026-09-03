class GeminiLivePcmProcessor extends AudioWorkletProcessor {
    constructor(options) {
        super();
        this.targetSampleRate = options.processorOptions?.targetSampleRate || 16000;
        this.samplesPerChunk = Math.round(this.targetSampleRate / 10);
        this.nextSourcePosition = 0;
        this.pending = [];
    }

    process(inputs) {
        const source = inputs[0]?.[0];
        if (!source?.length) return true;

        const ratio = sampleRate / this.targetSampleRate;
        while (this.nextSourcePosition < source.length) {
            const lower = Math.floor(this.nextSourcePosition);
            const upper = Math.min(lower + 1, source.length - 1);
            const fraction = this.nextSourcePosition - lower;
            this.pending.push(source[lower] * (1 - fraction) + source[upper] * fraction);
            this.nextSourcePosition += ratio;

            if (this.pending.length === this.samplesPerChunk) {
                const pcm = new Int16Array(this.samplesPerChunk);
                for (let index = 0; index < pcm.length; index++) {
                    pcm[index] = Math.max(-1, Math.min(1, this.pending[index])) * 0x7fff;
                }
                this.pending = [];
                this.port.postMessage(pcm.buffer, [pcm.buffer]);
            }
        }

        this.nextSourcePosition -= source.length;
        return true;
    }
}

registerProcessor('gemini-live-pcm-processor', GeminiLivePcmProcessor);
