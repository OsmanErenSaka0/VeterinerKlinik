// SakaVet istemci tarafı tema (Aydınlık / Karanlık) yönetimi
(function () {
    const STORAGE_KEY = "sakavet-theme";

    // Geçerli temayı belge köküne uygula ve buton metnini güncelle
    function applyTheme(theme) {
        document.documentElement.setAttribute("data-bs-theme", theme);
        const toggleBtn = document.getElementById("themeToggleBtn");
        if (!toggleBtn) {
            return;
        }

        const isDark = theme === "dark";
        toggleBtn.textContent = isDark ? "☀ Aydınlık" : "🌙 Karanlık";
        toggleBtn.setAttribute("aria-pressed", String(isDark));
        toggleBtn.setAttribute("title", isDark ? "Aydınlık temaya geç" : "Karanlık temaya geç");
    }

    document.addEventListener("DOMContentLoaded", function () {
        const currentTheme = document.documentElement.getAttribute("data-bs-theme") || "light";
        applyTheme(currentTheme);

        const toggleBtn = document.getElementById("themeToggleBtn");
        if (toggleBtn) {
            toggleBtn.addEventListener("click", function () {
                const active = document.documentElement.getAttribute("data-bs-theme") === "dark" ? "dark" : "light";
                const nextTheme = active === "dark" ? "light" : "dark";
                localStorage.setItem(STORAGE_KEY, nextTheme);
                applyTheme(nextTheme);
            });
        }
    });
})();
