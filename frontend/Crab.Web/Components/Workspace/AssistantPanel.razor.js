const workRailMedia = window.matchMedia('(max-width: 1199px)');
let workRailPresentationHandler;
let conversationScrollElement;
let conversationScrollHandler;
let conversationScrollNearBottom;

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
