(() => {
    const root = document.documentElement;
    const button = document.querySelector("[data-theme-toggle]");

    try {
        const savedTheme = localStorage.getItem("mso-theme");
        if (savedTheme === "dark" || savedTheme === "light") {
            root.dataset.theme = savedTheme;
        }
    } catch {
        // Theme preferences are optional when browser storage is unavailable.
    }

    const updateButton = () => {
        const isDark = root.dataset.theme === "dark";
        button?.setAttribute("aria-label", isDark ? "Switch to light theme" : "Switch to dark theme");
    };

    updateButton();
    button?.addEventListener("click", () => {
        const nextTheme = root.dataset.theme === "dark" ? "light" : "dark";
        root.dataset.theme = nextTheme;
        updateButton();
        try {
            localStorage.setItem("mso-theme", nextTheme);
        } catch {
            // Keep the current-page theme even when browser storage is unavailable.
        }
    });
})();

document.querySelectorAll("[data-toast]").forEach((toast) => {
    let dismissTimer;
    const dismiss = () => {
        if (!toast.isConnected) return;
        toast.classList.add("is-leaving");
        window.setTimeout(() => toast.remove(), 220);
    };

    const scheduleDismiss = (delay) => {
        window.clearTimeout(dismissTimer);
        dismissTimer = window.setTimeout(dismiss, delay);
    };

    toast.querySelector("[data-toast-close]")?.addEventListener("click", dismiss);
    scheduleDismiss(toast.getAttribute("role") === "alert" ? 8000 : 6500);
    toast.addEventListener("mouseenter", () => window.clearTimeout(dismissTimer));
    toast.addEventListener("mouseleave", () => scheduleDismiss(2500));
    toast.addEventListener("focusin", () => window.clearTimeout(dismissTimer));
    toast.addEventListener("focusout", () => scheduleDismiss(2500));
});
