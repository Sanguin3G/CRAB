(function () {
    var key = "crab-theme";
    var theme = null;

    try {
        var stored = window.localStorage.getItem(key);
        if (stored === "light" || stored === "dark") {
            theme = stored;
        }
    } catch (error) {
        theme = null;
    }

    if (!theme) {
        theme = window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches
            ? "dark"
            : "light";
    }

    document.documentElement.classList.toggle("dark", theme === "dark");
    document.documentElement.style.colorScheme = theme;
})();
