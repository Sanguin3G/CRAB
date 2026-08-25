const INACTIVITY_MS = 5000;
let state;

function now() { return performance.now(); }

function closeBurst(at = now()) {
    if (!state?.activeField || state.activeSince === null) return;
    const duration = Math.max(0, at - state.activeSince);
    state.activeTotal += duration;
    state.fields.set(state.activeField, (state.fields.get(state.activeField) ?? 0) + duration);
    state.activeSince = null;
    state.activeField = null;
}

function beginBurst(field) {
    const at = now();
    if (state.activeField === field && state.activeSince !== null) {
        window.clearTimeout(state.inactivityTimer);
    } else {
        closeBurst(at);
        state.activeField = field;
        state.activeSince = at;
    }
    state.inactivityTimer = window.setTimeout(() => closeBurst(), INACTIVITY_MS);
}

function renderClock() {
    if (!state) return;
    const elapsed = (now() - state.startedAt) / 1000;
    for (const element of state.root.querySelectorAll('[data-draft-clock]')) {
        element.textContent = `${Math.floor(elapsed / 60).toString().padStart(2, '0')}:${(elapsed % 60).toFixed(1).padStart(4, '0')}`;
    }
}

export function start(root, condition) {
    dispose();
    const abortController = new AbortController();
    state = {
        root,
        condition,
        startedAt: now(),
        activeTotal: 0,
        offPageTotal: 0,
        offPageStartedAt: null,
        activeField: null,
        activeSince: null,
        fields: new Map(),
        pasteDetected: false,
        interrupted: false,
        inactivityTimer: null,
        abortController,
        clockTimer: window.setInterval(renderClock, 100)
    };

    const tracked = '[data-draft-field]';
    root.addEventListener('input', event => {
        const field = event.target?.dataset?.draftField;
        if (field) beginBurst(field);
    }, { signal: abortController.signal });
    root.addEventListener('paste', event => {
        if (event.target?.matches?.(tracked)) {
            state.pasteDetected = true;
            beginBurst(event.target.dataset.draftField);
        }
    }, { signal: abortController.signal });
    root.addEventListener('focusout', event => {
        if (event.target?.matches?.(tracked)) closeBurst();
    }, { signal: abortController.signal });
    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'hidden') {
            closeBurst();
            state.offPageStartedAt = now();
        } else if (state.offPageStartedAt !== null) {
            const offPage = now() - state.offPageStartedAt;
            state.offPageTotal += offPage;
            state.interrupted ||= offPage >= 15000;
            state.offPageStartedAt = null;
        }
    }, { signal: abortController.signal });
}

export function finish() {
    if (!state) throw new Error('No active drafting timer exists.');
    const at = now();
    closeBurst(at);
    if (state.offPageStartedAt !== null) {
        const offPage = at - state.offPageStartedAt;
        state.offPageTotal += offPage;
        state.interrupted ||= offPage >= 15000;
        state.offPageStartedAt = null;
    }
    const result = {
        wallClockMilliseconds: Math.round(at - state.startedAt),
        activeEditingMilliseconds: Math.round(state.activeTotal),
        offPageMilliseconds: Math.round(state.offPageTotal),
        pasteDetected: state.pasteDetected,
        interrupted: state.interrupted,
        fieldTimings: Array.from(state.fields, ([field, activeMilliseconds]) => ({ field, activeMilliseconds: Math.round(activeMilliseconds) }))
    };
    dispose();
    return result;
}

export function confirmDiscard() {
    return window.confirm('Discard the active measurement? This timing will not be saved.');
}

export function dispose() {
    if (!state) return;
    window.clearTimeout(state.inactivityTimer);
    window.clearInterval(state.clockTimer);
    state.abortController.abort();
    state = undefined;
}
