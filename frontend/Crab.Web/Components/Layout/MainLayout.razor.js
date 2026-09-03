const preferenceKey = "crab.user-preferences.v1";
const legacyThemeKey = "crab-theme";
const demoWorkspaceSessionKey = "crab.demo-workspace-session.v1";
const assistantConversationSessionKey = "crab.assistant-session.v1";
const demoAuthTokenKey = "crab.demo-auth-token.v1";

let systemMediaQuery;
let systemThemeHandler;

function normalizeTheme(theme) {
    return theme === "Dark" || theme === "Light" || theme === "System" ? theme : "System";
}

function normalizePreferences(preferences) {
    const reasoning = preferences?.reasoning ?? preferences?.Reasoning;
    const liveSpeechProvider = preferences?.liveSpeechProvider ?? preferences?.LiveSpeechProvider;
    const uploadedAudioTranscriptionProvider = preferences?.uploadedAudioTranscriptionProvider ?? preferences?.UploadedAudioTranscriptionProvider;
    const speechLanguage = preferences?.speechLanguage ?? preferences?.SpeechLanguage;

    return {
        theme: normalizeTheme(preferences?.theme ?? preferences?.Theme),
        defaultModel: (preferences?.defaultModel ?? preferences?.DefaultModel) === "Demo" ? "Demo" : "Economy",
        reasoning: ["Automatic", "Minimal", "Low", "Medium", "High"].includes(reasoning)
            ? reasoning
            : "Automatic",
        liveSpeechProvider: ["Browser", "GeminiLive", "LocalWhisper"].includes(liveSpeechProvider)
            ? liveSpeechProvider
            : "Browser",
        uploadedAudioTranscriptionProvider: uploadedAudioTranscriptionProvider === "LocalWhisper" ? "LocalWhisper" : "GeminiTranscribe",
        selectedMicrophone: typeof (preferences?.selectedMicrophone ?? preferences?.SelectedMicrophone) === "string"
            ? (preferences?.selectedMicrophone ?? preferences?.SelectedMicrophone)
            : null,
        holdToRecord: typeof (preferences?.holdToRecord ?? preferences?.HoldToRecord) === "boolean"
            ? (preferences?.holdToRecord ?? preferences?.HoldToRecord)
            : true,
        speechLanguage: ["auto", "vi", "en"].includes(speechLanguage) ? speechLanguage : "auto"
    };
}

function readPreferences() {
    try {
        const raw = window.localStorage.getItem(preferenceKey);
        if (raw) {
            return normalizePreferences(JSON.parse(raw));
        }

        const legacyTheme = window.localStorage.getItem(legacyThemeKey);
        if (legacyTheme === "dark" || legacyTheme === "light") {
            return normalizePreferences({ theme: legacyTheme === "dark" ? "Dark" : "Light" });
        }
    } catch (error) {
        // Use safe defaults when browser storage is unavailable or malformed.
    }

    return normalizePreferences(null);
}

function resolvedTheme(theme) {
    if (theme !== "System") {
        return theme.toLowerCase();
    }

    return window.matchMedia?.("(prefers-color-scheme: dark)").matches ? "dark" : "light";
}

function applyResolvedTheme(theme) {
    const resolved = resolvedTheme(theme);
    document.documentElement.classList.toggle("dark", resolved === "dark");
    document.documentElement.style.colorScheme = resolved;
}

function subscribeToSystemTheme(theme) {
    if (systemMediaQuery && systemThemeHandler) {
        systemMediaQuery.removeEventListener("change", systemThemeHandler);
        systemMediaQuery = undefined;
        systemThemeHandler = undefined;
    }

    if (theme !== "System" || !window.matchMedia) {
        return;
    }

    systemMediaQuery = window.matchMedia("(prefers-color-scheme: dark)");
    systemThemeHandler = () => applyResolvedTheme("System");
    systemMediaQuery.addEventListener("change", systemThemeHandler);
}

function applyTheme(theme) {
    const normalized = normalizeTheme(theme);
    subscribeToSystemTheme(normalized);
    applyResolvedTheme(normalized);
}

export function loadPreferences() {
    const preferences = readPreferences();
    applyTheme(preferences.theme);
    return preferences;
}

export function savePreferences(theme, defaultModel, reasoning, liveSpeechProvider, uploadedAudioTranscriptionProvider, selectedMicrophone, holdToRecord, speechLanguage) {
    const preferences = normalizePreferences({
        theme,
        defaultModel,
        reasoning,
        liveSpeechProvider,
        uploadedAudioTranscriptionProvider,
        selectedMicrophone,
        holdToRecord,
        speechLanguage
    });

    try {
        window.localStorage.setItem(preferenceKey, JSON.stringify(preferences));
    } catch (error) {
        // The preference still applies for the current session.
    }

    applyTheme(preferences.theme);
}

export function loadDemoWorkspaceSession() {
    try {
        const raw = window.sessionStorage.getItem(demoWorkspaceSessionKey);
        if (!raw) {
            return { isOpen: false, displayName: "" };
        }

        const stored = JSON.parse(raw);
        return {
            isOpen: stored?.isOpen === true,
            displayName: typeof stored?.displayName === "string" ? stored.displayName : ""
        };
    } catch (error) {
        return { isOpen: false, displayName: "" };
    }
}

export function saveDemoWorkspaceSession(isOpen, displayName) {
    try {
        window.sessionStorage.setItem(demoWorkspaceSessionKey, JSON.stringify({
            isOpen: isOpen === true,
            displayName: typeof displayName === "string" ? displayName : ""
        }));
    } catch (error) {
        // The session remains available for the current circuit if browser storage is unavailable.
    }
}

export function loadAssistantConversationSession() {
    try {
        return window.sessionStorage.getItem(assistantConversationSessionKey);
    } catch (error) {
        return null;
    }
}

export function saveAssistantConversationSession(conversationId) {
    try {
        window.sessionStorage.setItem(assistantConversationSessionKey, conversationId);
    } catch (error) {
        // The current circuit remains usable when browser storage is unavailable.
    }
}

export function clearAssistantConversationSession() {
    try {
        window.sessionStorage.removeItem(assistantConversationSessionKey);
    } catch (error) {
        // Nothing else is required when browser storage is unavailable.
    }
}

export function loadDemoAuthToken() {
    try { return window.sessionStorage.getItem(demoAuthTokenKey); } catch { return null; }
}

export function saveDemoAuthToken(token) {
    try { window.sessionStorage.setItem(demoAuthTokenKey, token); } catch { }
}

export function clearDemoAuthToken() {
    try { window.sessionStorage.removeItem(demoAuthTokenKey); } catch { }
}
