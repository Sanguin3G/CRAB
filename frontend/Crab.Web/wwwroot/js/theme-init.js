(function () {
    var preferenceKey = "crab.user-preferences.v1";
    var legacyThemeKey = "crab-theme";
    var theme = "System";

    try {
        var rawPreferences = window.localStorage.getItem(preferenceKey);
        if (rawPreferences) {
            var preferences = JSON.parse(rawPreferences);
            theme = preferences && (preferences.theme || preferences.Theme) || "System";
        } else {
            var legacyTheme = window.localStorage.getItem(legacyThemeKey);
            if (legacyTheme === "light" || legacyTheme === "dark") {
                theme = legacyTheme === "dark" ? "Dark" : "Light";
            }
        }
    } catch (error) {
        theme = "System";
    }

    var resolvedTheme = theme === "Dark"
        ? "dark"
        : theme === "Light"
            ? "light"
            : window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches
                ? "dark"
                : "light";

    document.documentElement.classList.toggle("dark", resolvedTheme === "dark");
    document.documentElement.style.colorScheme = resolvedTheme;
})();
