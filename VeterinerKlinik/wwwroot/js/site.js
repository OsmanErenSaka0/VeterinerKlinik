// SakaVet istemci tarafı tema (Aydınlık / Karanlık) ve etkileşim yönetimi
(function () {
    const STORAGE_KEY = "sakavet-theme";

    // Geçerli temayı belge köküne uygula ve buton metnini güncelle.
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

    // Sayfa kaydırıldığında sabit üst menüye derinlik gölgesi uygula.
    function setupNavbarScroll() {
        const navbar = document.querySelector(".sakavet-navbar");
        if (!navbar) {
            return;
        }

        const updateScrollClass = function () {
            navbar.classList.toggle("navbar-scrolled", window.scrollY > 8);
        };

        updateScrollClass();
        window.addEventListener("scroll", updateScrollClass, { passive: true });
    }

    // Aynı satırdaki kartlara kademeli giriş gecikmesi ata.
    function setupStaggeredCards() {
        document.querySelectorAll(".row").forEach(function (row) {
            const cards = row.querySelectorAll(":scope > [class*='col'] > .card");
            cards.forEach(function (card, index) {
                card.style.setProperty("--sakavet-stagger", String(Math.min(index, 6)));
            });
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        const currentTheme = document.documentElement.getAttribute("data-bs-theme") || "light";
        applyTheme(currentTheme);
        setupNavbarScroll();
        setupStaggeredCards();

        const toggleBtn = document.getElementById("themeToggleBtn");
        if (toggleBtn) {
            toggleBtn.addEventListener("click", function () {
                const active = document.documentElement.getAttribute("data-bs-theme") === "dark" ? "dark" : "light";
                const nextTheme = active === "dark" ? "light" : "dark";
                localStorage.setItem(STORAGE_KEY, nextTheme);
                applyTheme(nextTheme);

                toggleBtn.classList.add("theme-pulse");
                setTimeout(function () {
                    toggleBtn.classList.remove("theme-pulse");
                }, 160);
            });
        }
    });
})();
