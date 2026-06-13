(function () {
    function applyDarkMode(enabled) {
        document.documentElement.classList.toggle("dark-mode", enabled);
        document.body.classList.toggle("dark-mode", enabled);
    }

    window.zakaTheme = {
        getDarkMode: function (storageKey) {
            return localStorage.getItem(storageKey) === "true";
        },
        setDarkMode: function (storageKey, enabled) {
            localStorage.setItem(storageKey, enabled ? "true" : "false");
            applyDarkMode(enabled);
        },
        applyDarkMode: applyDarkMode
    };
})();
