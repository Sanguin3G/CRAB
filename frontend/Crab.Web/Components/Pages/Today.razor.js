export function scrollToReminder(elementId) {
    const element = document.getElementById(elementId);
    if (!element) {
        return;
    }

    element.scrollIntoView({ behavior: "smooth", block: "center" });
    element.classList.add("is-targeted");
    window.setTimeout(() => element.classList.remove("is-targeted"), 1800);
}
