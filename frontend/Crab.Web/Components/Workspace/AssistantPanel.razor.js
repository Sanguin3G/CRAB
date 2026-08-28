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
let microphoneDotNetRef;
let microphoneDeviceChangeHandler;
let microphoneDeviceId;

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

function observeMicrophoneDevices() {
    if (microphoneDeviceChangeHandler || !navigator.mediaDevices?.addEventListener) return;
    microphoneDeviceChangeHandler = () => microphoneDotNetRef?.invokeMethodAsync('OnMicrophoneDevicesChanged').catch(() => {});
    navigator.mediaDevices.addEventListener('devicechange', microphoneDeviceChangeHandler);
}

export function initializeMicrophone(levelElement, dotNetRef) {
    microphoneLevelElement = levelElement;
    microphoneDotNetRef = dotNetRef;
    observeMicrophoneDevices();
}

export function setMicrophoneLevelElement(levelElement) {
    microphoneLevelElement = levelElement;
    if (microphoneAnalyser) {
        cancelAnimationFrame(microphoneLevelFrame);
        updateMicrophoneLevel();
    }
}

function updateMicrophoneLevel() {
    if (!microphoneAnalyser || !microphoneLevelElement?.style) return;
    const values = new Uint8Array(microphoneAnalyser.fftSize);
    microphoneAnalyser.getByteTimeDomainData(values);
    const rms = Math.sqrt(values.reduce((sum, value) => sum + Math.pow((value - 128) / 128, 2), 0) / values.length);
    const level = Math.min(1, rms * 3) * 100;
    microphoneLevelElement.style.setProperty('--mic-level', `${level}%`);
    microphoneLevelElement.setAttribute('aria-valuenow', `${Math.round(level)}`);
    microphoneLevelFrame = requestAnimationFrame(updateMicrophoneLevel);
}

function microphoneConstraints(deviceId) {
    return deviceId ? { audio: { deviceId: { exact: deviceId } } } : { audio: true };
}

async function requestMicrophoneStream(deviceId) {
    try {
        return await navigator.mediaDevices.getUserMedia(microphoneConstraints(deviceId));
    } catch (error) {
        if (deviceId && (error?.name === 'OverconstrainedError' || error?.name === 'NotFoundError')) {
            try {
                const fallbackStream = await navigator.mediaDevices.getUserMedia({ audio: true });
                microphoneDotNetRef?.invokeMethodAsync('OnMicrophoneFallbackToDefault').catch(() => {});
                return fallbackStream;
            } catch (fallbackError) {
                throw new Error(`microphone-error:${fallbackError?.name || error?.name || 'unknown'}`);
            }
        } else {
            throw new Error(`microphone-error:${error?.name || 'unknown'}`);
        }
    }
}

function connectMicrophoneAnalyser() {
    microphoneContext = new AudioContext();
    microphoneAnalyser = microphoneContext.createAnalyser();
    microphoneAnalyser.fftSize = 256;
    microphoneContext.createMediaStreamSource(microphoneStream).connect(microphoneAnalyser);
    microphoneContext.resume?.().catch(() => {});
    cancelAnimationFrame(microphoneLevelFrame);
    updateMicrophoneLevel();
}

async function releaseMicrophoneResources() {
    microphoneStream?.getTracks().forEach(track => track.stop());
    microphoneStream = undefined;
    microphoneDeviceId = undefined;
    clearTimeout(microphoneTimeout);
    microphoneTimeout = undefined;
    cancelAnimationFrame(microphoneLevelFrame);
    microphoneLevelFrame = undefined;
    microphoneAnalyser = undefined;
    if (microphoneLevelElement?.style) {
        microphoneLevelElement.style.setProperty('--mic-level', '0%');
        microphoneLevelElement.setAttribute('aria-valuenow', '0');
    }
    const context = microphoneContext;
    microphoneContext = undefined;
    await context?.close();
}

export async function startMicrophonePreview(deviceId, dotNetRef) {
    microphoneDotNetRef = dotNetRef;
    observeMicrophoneDevices();
    if (microphoneRecorder) return;
    if (microphoneStream && microphoneDeviceId === (deviceId || undefined) && microphoneAnalyser) {
        await microphoneContext?.resume?.();
        return;
    }

    await releaseMicrophoneResources();
    microphoneStream = await requestMicrophoneStream(deviceId);
    microphoneDeviceId = deviceId || undefined;
    connectMicrophoneAnalyser();
}

export async function stopMicrophonePreview() {
    if (microphoneRecorder) return;
    await releaseMicrophoneResources();
}

export async function startMicrophone(deviceId, dotNetRef) {
    microphoneDotNetRef = dotNetRef;
    observeMicrophoneDevices();
    if (microphoneRecorder) return;
    if (!microphoneStream || microphoneDeviceId !== (deviceId || undefined)) {
        await releaseMicrophoneResources();
        microphoneStream = await requestMicrophoneStream(deviceId);
        microphoneDeviceId = deviceId || undefined;
        connectMicrophoneAnalyser();
    } else {
        await microphoneContext?.resume?.();
    }

    microphoneChunks = [];
    microphoneRecorder = new MediaRecorder(microphoneStream);
    microphoneRecorder.ondataavailable = event => { if (event.data.size) microphoneChunks.push(event.data); };
    microphoneRecorder.start();
    microphoneTimeout = setTimeout(() => microphoneDotNetRef?.invokeMethodAsync('OnMicrophoneLimitReached').catch(() => {}), 60000);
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
    const result = new Promise(resolve => {
        const complete = () => resolve(new Blob(microphoneChunks, { type: recorder.mimeType || 'audio/webm' }));
        recorder.addEventListener('stop', complete, { once: true });
        if (recorder.state !== 'inactive') recorder.stop(); else complete();
    });
    const sourceBlob = await result;
    microphoneChunks = [];
    microphoneRecorder = undefined;
    await releaseMicrophoneResources();
    if (!sourceBlob.size) return new Blob([], { type: 'audio/wav' });
    const decodingContext = new AudioContext();
    let decoded;
    try {
        decoded = await decodingContext.decodeAudioData(await sourceBlob.arrayBuffer());
    } finally {
        await decodingContext.close();
    }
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

export async function cancelMicrophone() {
    if (microphoneRecorder?.state !== 'inactive') microphoneRecorder?.stop();
    microphoneRecorder = undefined;
    microphoneChunks = [];
    await releaseMicrophoneResources();
}

export async function disposeMicrophone() {
    await cancelMicrophone();
    if (microphoneDeviceChangeHandler) navigator.mediaDevices?.removeEventListener('devicechange', microphoneDeviceChangeHandler);
    microphoneDeviceChangeHandler = undefined;
    microphoneDotNetRef = undefined;
    microphoneLevelElement = undefined;
}
