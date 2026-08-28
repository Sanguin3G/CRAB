const workRailMedia = window.matchMedia('(max-width: 1199px)');
let workRailPresentationHandler;
let conversationScrollElement;
let conversationScrollHandler;
let conversationScrollNearBottom;
let microphoneStream;
let microphoneRecorder;
let microphoneChunks = [];
let microphoneContext;
let microphoneAnalyser;
let microphoneLevelElement;
let microphoneLevelFrame;
let microphoneTimeout;

export function scrollIntoView(element) {
    element?.scrollIntoView({ behavior: 'smooth', block: 'center', inline: 'nearest' });
}

export function scrollToId(id) {
    const element = id ? document.getElementById(id) : null;
    if (!element) {
        return false;
    }

    element.scrollIntoView({ behavior: 'smooth', block: 'center', inline: 'nearest' });
    return true;
}

export function isNearBottom(element) {
    if (!element || element.clientHeight <= 0) {
        return true;
    }

    return element.scrollHeight - element.clientHeight - element.scrollTop <= 72;
}

export function observeConversationScroll(dotNetRef, element) {
    conversationScrollHandler?.();
    conversationScrollElement = element;
    conversationScrollNearBottom = isNearBottom(element);

    const onScroll = () => {
        const nextNearBottom = isNearBottom(element);
        if (nextNearBottom === conversationScrollNearBottom) {
            return;
        }

        conversationScrollNearBottom = nextNearBottom;
        dotNetRef.invokeMethodAsync('OnConversationScrollPositionChanged', nextNearBottom).catch(() => {});
    };

    element?.addEventListener('scroll', onScroll, { passive: true });
    conversationScrollHandler = () => element?.removeEventListener('scroll', onScroll);
}

export function scrollToLatest(element) {
    if (!element) {
        return;
    }

    element.scrollTo({ top: element.scrollHeight, behavior: 'smooth' });
    conversationScrollNearBottom = true;
}

export async function copyText(text) {
    try {
        await navigator.clipboard.writeText(text);
        return true;
    } catch {
        return false;
    }
}

export function isWorkRailDrawer() {
    return workRailMedia.matches;
}

export function observeWorkRailPresentation(dotNetRef) {
    workRailPresentationHandler?.();

    const onChange = async event => {
        try {
            await dotNetRef.invokeMethodAsync('OnWorkRailViewportChanged', event.matches);
        } catch {
            // The Blazor circuit may have closed before this local listener.
        }
    };

    workRailMedia.addEventListener('change', onChange);
    workRailPresentationHandler = () => workRailMedia.removeEventListener('change', onChange);
}

export function dispose() {
    workRailPresentationHandler?.();
    workRailPresentationHandler = undefined;
    conversationScrollHandler?.();
    conversationScrollHandler = undefined;
    conversationScrollElement = undefined;
}

export async function listMicrophones() {
    const devices = await navigator.mediaDevices.enumerateDevices();
    return devices.filter(device => device.kind === 'audioinput').map(device => ({ deviceId: device.deviceId, label: device.label || 'Microphone' }));
}

export function initializeMicrophone(levelElement) {
    microphoneLevelElement = levelElement;
}

function updateMicrophoneLevel() {
    if (!microphoneAnalyser || !microphoneLevelElement) return;
    const values = new Uint8Array(microphoneAnalyser.fftSize);
    microphoneAnalyser.getByteTimeDomainData(values);
    const rms = Math.sqrt(values.reduce((sum, value) => sum + Math.pow((value - 128) / 128, 2), 0) / values.length);
    microphoneLevelElement.style.setProperty('--mic-level', `${Math.min(1, rms * 3) * 100}%`);
    microphoneLevelFrame = requestAnimationFrame(updateMicrophoneLevel);
}

export async function startMicrophone(deviceId) {
    microphoneStream = await navigator.mediaDevices.getUserMedia({ audio: deviceId ? { deviceId: { exact: deviceId } } : true });
    microphoneRecorder = new MediaRecorder(microphoneStream);
    microphoneChunks = [];
    microphoneRecorder.ondataavailable = event => { if (event.data.size) microphoneChunks.push(event.data); };
    microphoneContext = new AudioContext();
    microphoneAnalyser = microphoneContext.createAnalyser();
    microphoneAnalyser.fftSize = 256;
    microphoneContext.createMediaStreamSource(microphoneStream).connect(microphoneAnalyser);
    microphoneRecorder.start();
    microphoneTimeout = setTimeout(() => stopMicrophone(), 60000);
    updateMicrophoneLevel();
}

function writeWav(samples, sampleRate) {
    const buffer = new ArrayBuffer(44 + samples.length * 2);
    const view = new DataView(buffer);
    const text = (offset, value) => [...value].forEach((character, index) => view.setUint8(offset + index, character.charCodeAt(0)));
    text(0, 'RIFF'); view.setUint32(4, 36 + samples.length * 2, true); text(8, 'WAVE'); text(12, 'fmt ');
    view.setUint32(16, 16, true); view.setUint16(20, 1, true); view.setUint16(22, 1, true); view.setUint32(24, sampleRate, true);
    view.setUint32(28, sampleRate * 2, true); view.setUint16(32, 2, true); view.setUint16(34, 16, true); text(36, 'data'); view.setUint32(40, samples.length * 2, true);
    samples.forEach((sample, index) => view.setInt16(44 + index * 2, Math.max(-1, Math.min(1, sample)) * 0x7fff, true));
    return new Blob([view], { type: 'audio/wav' });
}

export async function stopMicrophone() {
    if (!microphoneRecorder) return new Blob([], { type: 'audio/wav' });
    const recorder = microphoneRecorder;
    const result = new Promise(resolve => { recorder.onstop = () => resolve(new Blob(microphoneChunks, { type: recorder.mimeType })); });
    recorder.stop();
    const sourceBlob = await result;
    microphoneStream?.getTracks().forEach(track => track.stop());
    microphoneStream = undefined; microphoneRecorder = undefined;
    clearTimeout(microphoneTimeout);
    cancelAnimationFrame(microphoneLevelFrame); microphoneAnalyser = undefined;
    await microphoneContext?.close(); microphoneContext = undefined;
    const decoded = await new AudioContext().decodeAudioData(await sourceBlob.arrayBuffer());
    const length = Math.round(decoded.duration * 16000);
    const samples = new Float32Array(length);
    for (let index = 0; index < length; index++) {
        const position = index * decoded.sampleRate / 16000;
        const lower = Math.floor(position); const upper = Math.min(lower + 1, decoded.length - 1); const ratio = position - lower;
        let sample = 0;
        for (let channel = 0; channel < decoded.numberOfChannels; channel++) sample += decoded.getChannelData(channel)[lower] * (1 - ratio) + decoded.getChannelData(channel)[upper] * ratio;
        samples[index] = sample / decoded.numberOfChannels;
    }
    return writeWav(samples, 16000);
}

export function cancelMicrophone() {
    microphoneRecorder?.stop(); microphoneStream?.getTracks().forEach(track => track.stop());
    microphoneStream = undefined; microphoneRecorder = undefined; microphoneChunks = [];
    clearTimeout(microphoneTimeout);
    cancelAnimationFrame(microphoneLevelFrame); microphoneAnalyser = undefined;
    microphoneContext?.close(); microphoneContext = undefined;
}

export function disposeMicrophone() { cancelMicrophone(); microphoneLevelElement = undefined; }
