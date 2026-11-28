// Chuyển chế độ sáng / tối (Astryx). Chế độ được chọn lưu trong localStorage "ax-theme".
// Chế độ ban đầu được đặt bằng đoạn script nhỏ trong <head> của layout để trang không bị nháy.
(function () {
    var KEY = "ax-theme";
    var root = document.documentElement;

    function hienTai() {
        return root.getAttribute("data-bs-theme") === "dark" ? "dark" : "light";
    }

    function capNhatNut() {
        var toi = hienTai() === "dark";
        document.querySelectorAll("[data-ax-theme-toggle]").forEach(function (btn) {
            var nhan = toi ? "Chuyển sang chế độ sáng" : "Chuyển sang chế độ tối";
            btn.setAttribute("aria-label", nhan);
            btn.setAttribute("title", nhan);
            btn.setAttribute("aria-pressed", toi ? "true" : "false");
        });
    }

    function dat(cheDo, luu) {
        root.setAttribute("data-bs-theme", cheDo);
        if (luu) {
            try { localStorage.setItem(KEY, cheDo); } catch (e) { }
        }
        capNhatNut();
        document.dispatchEvent(new CustomEvent("ax:theme", { detail: { theme: cheDo } }));
    }

    document.addEventListener("click", function (e) {
        var btn = e.target.closest("[data-ax-theme-toggle]");
        if (!btn) return;
        dat(hienTai() === "dark" ? "light" : "dark", true);
    });

    // Chưa tự chọn thì đi theo chế độ của hệ điều hành
    if (window.matchMedia) {
        var mq = window.matchMedia("(prefers-color-scheme: dark)");
        var theoHeThong = function (ev) {
            var daChon = null;
            try { daChon = localStorage.getItem(KEY); } catch (e) { }
            if (!daChon) dat(ev.matches ? "dark" : "light", false);
        };
        if (mq.addEventListener) mq.addEventListener("change", theoHeThong);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", capNhatNut);
    } else {
        capNhatNut();
    }
})();
