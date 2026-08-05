window.crabTheme = {
    get: function () {
        return document.documentElement.classList.contains("dark") ? "dark" : "light";
    },
    set: function (theme) {
        var nextTheme = theme === "dark" ? "dark" : "light";
        document.documentElement.classList.toggle("dark", nextTheme === "dark");
        document.documentElement.style.colorScheme = nextTheme;

        try {
            window.localStorage.setItem("crab-theme", nextTheme);
        } catch (error) {
            // Theme still applies for this session when local storage is unavailable.
        }

        return nextTheme;
    },
    toggle: function () {
        return this.set(this.get() === "dark" ? "light" : "dark");
    }
};
