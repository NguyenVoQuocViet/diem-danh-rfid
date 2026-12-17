// Giao diện chung: nút sáng/tối, menu bên trái trên điện thoại, đồng hồ trên topbar.

// Nút đổi giao diện sáng / tối (lưu lựa chọn vào localStorage)
document.querySelectorAll("[data-doi-giao-dien]").forEach(function (nut) {
    nut.addEventListener("click", function () {
        const html = document.documentElement;
        const moi = html.getAttribute("data-bs-theme") === "dark" ? "light" : "dark";
        html.setAttribute("data-bs-theme", moi);
        try { localStorage.setItem("giaoDien", moi); } catch (e) { }
    });
});

// Menu bên trái: trên màn hình nhỏ là ngăn trượt, mở bằng nút ☰ trên topbar
(function () {
    const sidebar = document.getElementById("sidebar");
    const nutMo = document.querySelector("[data-mo-menu]");
    const nen = document.querySelector("[data-dong-menu]");
    if (!sidebar || !nutMo || !nen) return;

    function datTrangThai(mo) {
        document.body.classList.toggle("menu-open", mo);
        nutMo.setAttribute("aria-expanded", mo ? "true" : "false");
        nutMo.setAttribute("aria-label", mo ? "Đóng menu" : "Mở menu");
        nen.hidden = !mo;
        if (mo) {
            const dau = sidebar.querySelector("a, button");
            if (dau) dau.focus();
        }
    }

    nutMo.addEventListener("click", function () {
        datTrangThai(!document.body.classList.contains("menu-open"));
    });
    nen.addEventListener("click", function () { datTrangThai(false); });
    document.addEventListener("keydown", function (e) {
        if (e.key === "Escape" && document.body.classList.contains("menu-open")) {
            datTrangThai(false);
            nutMo.focus();
        }
    });
    // Màn hình rộng ra (xoay ngang tablet) → bỏ trạng thái ngăn trượt
    window.matchMedia("(min-width: 992px)").addEventListener("change", function (e) {
        if (e.matches) datTrangThai(false);
    });
})();

// Đồng hồ trên topbar: "Thứ 5, 17/12 · 08:42"
(function () {
    const o = document.querySelector("[data-dong-ho]");
    if (!o) return;
    const thu = ["Chủ nhật", "Thứ 2", "Thứ 3", "Thứ 4", "Thứ 5", "Thứ 6", "Thứ 7"];
    function hai(n) { return (n < 10 ? "0" : "") + n; }
    function capNhat() {
        const d = new Date();
        o.textContent = thu[d.getDay()] + ", " + hai(d.getDate()) + "/" + hai(d.getMonth() + 1)
            + " · " + hai(d.getHours()) + ":" + hai(d.getMinutes());
    }
    capNhat();
    setInterval(capNhat, 15000);
})();
