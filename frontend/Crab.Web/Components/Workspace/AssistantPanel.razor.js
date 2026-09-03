const workRailMedia = window.matchMedia('(max-width: 1199px)');
let workRailPresentationHandler;
let conversationScrollElement;
let conversationScrollHandler;
let conversationScrollNearBottom;
let microphoneStream;
let microphoneRecorder;
let microphoneRecorderStopPromise;
let microphoneChunks = [];
let microphoneContext;
let microphoneAnalyser;
let microphoneLevelElement;
let microphoneLevelFrame;
let microphoneTimeout;
let microphoneDotNetRef;
let microphoneDeviceChangeHandler;
let microphoneDeviceId;
let microphoneUsedDefaultFallback = false;
let browserSpeechRecognition;
let browserSpeechDotNetRef;
let browserSpeechFinalSegments = [];
let browserSpeechInterim = '';
let browserSpeechError;
let browserSpeechStopRequested;
let browserSpeechAbortRequested;
let browserSpeechCompletion;
let browserSpeechTimeout;
let browserSpeechRestartTimeout;
let browserSpeechComposerInput;
let browserSpeechDraftPrefix = '';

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

function browserSpeechConstructor() {
    return window.SpeechRecognition || window.webkitSpeechRecognition;
}

export function getBrowserSpeechCapability() {
    return {
        supported: typeof browserSpeechConstructor() === 'function',
        selectedDeviceRoutingSupported: false
    };
}

function publishBrowserSpeechDraft(text) {
    browserSpeechInterim = text;
    if (!browserSpeechComposerInput) return;

    const transcript = [...browserSpeechFinalSegments, text].filter(Boolean).join(' ').trim();
    const separator = browserSpeechDraftPrefix && transcript && !/\s$/.test(browserSpeechDraftPrefix) ? ' ' : '';
    browserSpeechComposerInput.value = `${browserSpeechDraftPrefix}${separator}${transcript}`;
}

function clearBrowserSpeechState() {
    clearTimeout(browserSpeechTimeout);
    clearTimeout(browserSpeechRestartTimeout);
    browserSpeechTimeout = undefined;
    browserSpeechRestartTimeout = undefined;
    browserSpeechRecognition = undefined;
    browserSpeechDotNetRef = undefined;
    browserSpeechFinalSegments = [];
    browserSpeechInterim = '';
    browserSpeechComposerInput = undefined;
    browserSpeechDraftPrefix = '';
    browserSpeechError = undefined;
    browserSpeechStopRequested = false;
    browserSpeechAbortRequested = false;
    browserSpeechCompletion = undefined;
}

async function completeBrowserSpeech() {
    // A user can release the microphone while the browser still marks the
    // most recent phrase as interim. Keep that phrase in the editable draft.
    const text = [...browserSpeechFinalSegments, browserSpeechInterim].filter(Boolean).join(' ').trim();
    const error = browserSpeechError;
    const completion = browserSpeechCompletion;
    const dotNetRefAtEnd = browserSpeechDotNetRef;
    const wasAborted = browserSpeechAbortRequested;
    clearBrowserSpeechState();

    if (completion) {
        if (wasAborted || !error) {
            completion.resolve(wasAborted ? '' : text);
        } else {
            completion.reject(new Error(`browser-speech-error:${error}`));
        }
        return;
    }

    if (!wasAborted && dotNetRefAtEnd) {
        try {
            await dotNetRefAtEnd.invokeMethodAsync('OnBrowserSpeechEnded', text, error || null);
        } catch {
            // The Blazor circuit may close before the recognition callback returns.
        }
    }
}

function resumeBrowserSpeechAfterNaturalEnd(recognition) {
    browserSpeechRestartTimeout = setTimeout(async () => {
        browserSpeechRestartTimeout = undefined;
        if (browserSpeechStopRequested || browserSpeechAbortRequested || browserSpeechRecognition !== recognition) {
            await completeBrowserSpeech();
            return;
        }

        try {
            recognition.start();
        } catch (error) {
            browserSpeechError = error?.name || 'unknown';
            await completeBrowserSpeech();
        }
    }, 150);
}

export function startBrowserSpeech(language, dotNetRef, selectedDeviceId, composerInput) {
    const Recognition = browserSpeechConstructor();
    if (typeof Recognition !== 'function') {
        throw new Error('browser-speech-error:unsupported');
    }
    if (browserSpeechRecognition) {
        return;
    }

    browserSpeechDotNetRef = dotNetRef;
    browserSpeechFinalSegments = [];
    browserSpeechInterim = '';
    browserSpeechError = undefined;
    browserSpeechStopRequested = false;
    browserSpeechAbortRequested = false;
    browserSpeechComposerInput = composerInput;
    browserSpeechDraftPrefix = composerInput?.value || '';
    const recognition = new Recognition();
    browserSpeechRecognition = recognition;
    recognition.continuous = true;
    recognition.interimResults = true;
    recognition.maxAlternatives = 1;
    recognition.lang = language || 'vi-VN';
    recognition.onstart = () => {};
    recognition.onspeechstart = () => {};
    recognition.onspeechend = () => {};
    recognition.onresult = event => {
        let interim = '';
        for (let index = event.resultIndex; index < event.results.length; index++) {
            const result = event.results[index];
            const text = result?.[0]?.transcript?.trim();
            if (!text) continue;
            if (result.isFinal) {
                browserSpeechFinalSegments.push(text);
            } else {
                interim = interim ? `${interim} ${text}` : text;
            }
        }
        publishBrowserSpeechDraft(interim);
    };
    recognition.onerror = event => {
        if (browserSpeechAbortRequested || event.error === 'aborted') return;
        // Chrome emits no-speech as a normal end-of-utterance condition. Keep
        // the composed draft visible and continue listening while held/toggled.
        browserSpeechError = event.error === 'no-speech' ? undefined : event.error || 'unknown';
    };
    recognition.onend = async () => {
        if (!browserSpeechStopRequested && !browserSpeechAbortRequested && !browserSpeechError) {
            resumeBrowserSpeechAfterNaturalEnd(recognition);
            return;
        }

        await completeBrowserSpeech();
    };

    try {
        // SpeechRecognition cannot be reliably routed to an arbitrary MediaStream
        // track in the target browser. The selected device remains authoritative
        // for the local preview/meter; recognition follows the browser system mic.
        void selectedDeviceId;
        recognition.start();
    } catch (error) {
        clearBrowserSpeechState();
        throw new Error(`browser-speech-error:${error?.name || 'unknown'}`);
    }

    browserSpeechTimeout = setTimeout(() => {
        if (!browserSpeechRecognition) return;
        browserSpeechStopRequested = true;
        try {
            browserSpeechRecognition.stop();
        } catch {
            // The recognition end event will complete normal cleanup.
        }
    }, 60000);
}

export function stopBrowserSpeech() {
    if (!browserSpeechRecognition) return Promise.resolve('');

    return new Promise((resolve, reject) => {
        browserSpeechCompletion = { resolve, reject };
        browserSpeechStopRequested = true;
        if (browserSpeechRestartTimeout) {
            clearTimeout(browserSpeechRestartTimeout);
            browserSpeechRestartTimeout = undefined;
            void completeBrowserSpeech();
            return;
        }
        try {
            browserSpeechRecognition.stop();
        } catch (error) {
            clearBrowserSpeechState();
            reject(new Error(`browser-speech-error:${error?.name || 'unknown'}`));
        }
    });
}

export function cancelBrowserSpeech() {
    if (!browserSpeechRecognition) return Promise.resolve();

    return new Promise(resolve => {
        browserSpeechCompletion = { resolve, reject: resolve };
        browserSpeechAbortRequested = true;
        browserSpeechStopRequested = true;
        if (browserSpeechRestartTimeout) {
            clearTimeout(browserSpeechRestartTimeout);
            browserSpeechRestartTimeout = undefined;
            void completeBrowserSpeech();
            return;
        }
        try {
            browserSpeechRecognition.abort();
        } catch {
            clearBrowserSpeechState();
            resolve();
        }
    });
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
    microphoneUsedDefaultFallback = false;
    try {
        return await navigator.mediaDevices.getUserMedia(microphoneConstraints(deviceId));
    } catch (error) {
        if (deviceId && (error?.name === 'OverconstrainedError' || error?.name === 'NotFoundError')) {
            try {
                const fallbackStream = await navigator.mediaDevices.getUserMedia({ audio: true });
                microphoneUsedDefaultFallback = true;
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
    microphoneUsedDefaultFallback = false;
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
    microphoneDeviceId = microphoneUsedDefaultFallback ? undefined : deviceId || undefined;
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
        microphoneDeviceId = microphoneUsedDefaultFallback ? undefined : deviceId || undefined;
        connectMicrophoneAnalyser();
    } else {
        await microphoneContext?.resume?.();
    }

    microphoneChunks = [];
    microphoneRecorder = new MediaRecorder(microphoneStream);
    microphoneRecorder.ondataavailable = event => { if (event.data.size) microphoneChunks.push(event.data); };
    microphoneRecorderStopPromise = new Promise(resolve => {
        microphoneRecorder.addEventListener('stop', resolve, { once: true });
    });
    microphoneRecorder.start();
    microphoneTimeout = setTimeout(() => {
        if (microphoneRecorder?.state === 'recording') {
            microphoneRecorder.stop();
            microphoneDotNetRef?.invokeMethodAsync('OnMicrophoneLimitReached').catch(() => {});
        }
    }, 60000);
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
    if (recorder.state !== 'inactive') recorder.stop();
    await microphoneRecorderStopPromise;
    const sourceBlob = new Blob(microphoneChunks, { type: recorder.mimeType || 'audio/webm' });
    microphoneChunks = [];
    microphoneRecorder = undefined;
    microphoneRecorderStopPromise = undefined;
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
    const recorder = microphoneRecorder;
    if (recorder) {
        recorder.ondataavailable = null;
        if (recorder.state !== 'inactive') recorder.stop();
        await microphoneRecorderStopPromise;
    }
    microphoneRecorder = undefined;
    microphoneRecorderStopPromise = undefined;
    microphoneChunks = [];
    await releaseMicrophoneResources();
}

export async function disposeMicrophone() {
    await cancelBrowserSpeech();
    await cancelMicrophone();
    if (microphoneDeviceChangeHandler) navigator.mediaDevices?.removeEventListener('devicechange', microphoneDeviceChangeHandler);
    microphoneDeviceChangeHandler = undefined;
    microphoneDotNetRef = undefined;
    microphoneLevelElement = undefined;
}
