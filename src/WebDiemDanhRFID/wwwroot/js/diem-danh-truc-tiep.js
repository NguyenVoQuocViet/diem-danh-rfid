// Màn hình điểm danh trực tiếp của giảng viên.
// - Vẽ danh sách từ dữ liệu ban đầu (nhúng trong trang).
// - Kết nối SignalR /hubs/diemdanh, vào nhóm của buổi, nghe sự kiện "DiemDanhMoi".
// - Khi mất kết nối rồi nối lại: tải lại toàn bộ dữ liệu để không sót lượt chạm.
(function () {
    "use strict";

    const trang = document.getElementById("trangDiemDanh");
    if (!trang) return;

    const maBuoi = Number(trang.dataset.maBuoi);
    const dangMo = trang.dataset.dangMo === "1";

    // Trạng thái trên client: MSSV -> dòng đã chạm; danh sách chưa chạm
    let siSo = 0;
    let daCham = [];          // DiemDanhMoiDto[], mới nhất trước
    let chuaCham = [];        // { mssv, hoTen }[]

    const $ = (id) => document.getElementById(id);

    // ---------- Vẽ giao diện ----------
    function gioPhut(iso) {
        // "2026-12-13T09:55:08.27" -> "09:55:08" (giờ đã là giờ VN do server gửi)
        return typeof iso === "string" && iso.length >= 19 ? iso.substring(11, 19) : "";
    }

    function taoTag(ketQua) {
        const span = document.createElement("span");
        if (ketQua === "co_mat") { span.className = "tag tag-ok"; span.textContent = "Có mặt"; }
        else if (ketQua === "di_muon") { span.className = "tag tag-warn"; span.textContent = "Đi muộn"; }
        else { span.className = "tag tag-mute"; span.textContent = ketQua; }
        return span;
    }

    function taoO(text, className) {
        const td = document.createElement("td");
        if (className) td.className = className;
        td.textContent = text ?? "";
        return td;
    }

    function taoDong(d, laMoi) {
        const tr = document.createElement("tr");
        tr.dataset.mssv = d.mssv;
        tr.appendChild(taoO(gioPhut(d.thoiGianCham), "mono"));
        tr.appendChild(taoO(d.mssv, "mono"));
        tr.appendChild(taoO(d.hoTen, "fw-medium"));
        const tdTag = document.createElement("td");
        tdTag.appendChild(taoTag(d.ketQua));
        tr.appendChild(tdTag);
        tr.appendChild(taoO(d.maTB || "—", "mono text-secondary"));
        if (laMoi) {
            tr.classList.add("moi");
            setTimeout(() => tr.classList.remove("moi"), 2500);
        }
        return tr;
    }

    function veSoLieu() {
        const coMat = daCham.filter((d) => d.ketQua === "co_mat").length;
        const diMuon = daCham.filter((d) => d.ketQua === "di_muon").length;
        $("soSiSo").textContent = siSo;
        $("soCoMat").textContent = coMat;
        $("soDiMuon").textContent = diMuon;
        $("soChuaCham").textContent = chuaCham.length;
        $("nhanChuaCham").textContent = chuaCham.length;
        $("thanhTiLe").style.width = siSo > 0 ? Math.min(100, (daCham.length / siSo) * 100) + "%" : "0";
        $("trongDaCham").hidden = daCham.length > 0;
        $("trongChuaCham").hidden = chuaCham.length > 0;
    }

    function veChuaCham() {
        const ul = $("dsChuaCham");
        ul.replaceChildren(...chuaCham.map((sv) => {
            const li = document.createElement("li");
            li.dataset.mssv = sv.mssv;
            const ma = document.createElement("span");
            ma.className = "mono";
            ma.textContent = sv.mssv;
            const ten = document.createElement("span");
            ten.textContent = sv.hoTen;
            li.append(ma, ten);
            return li;
        }));
    }

    function veToanBo(duLieu) {
        siSo = duLieu.siSo;
        daCham = duLieu.daCham || [];
        chuaCham = duLieu.chuaCham || [];
        $("bangDaCham").tBodies[0].replaceChildren(...daCham.map((d) => taoDong(d, false)));
        veChuaCham();
        veSoLieu();
    }

    // Một lượt chạm mới từ SignalR
    function themLuotCham(d) {
        if (d.maBuoiHoc !== maBuoi) return;
        if (daCham.some((x) => x.mssv === d.mssv)) return;   // đã có (vd. nhận trùng sau khi tải lại)
        daCham.unshift(d);
        chuaCham = chuaCham.filter((sv) => sv.mssv !== d.mssv);
        $("bangDaCham").tBodies[0].prepend(taoDong(d, true));
        const li = $("dsChuaCham").querySelector(`li[data-mssv="${CSS.escape(d.mssv)}"]`);
        if (li) li.remove();
        veSoLieu();
    }

    async function taiLai() {
        try {
            const res = await fetch(`/DiemDanh/DuLieu/${maBuoi}`, { headers: { Accept: "application/json" } });
            if (res.ok) veToanBo(await res.json());
        } catch (e) {
            console.warn("Không tải lại được dữ liệu buổi", e);
        }
    }

    // ---------- Trạng thái kết nối ----------
    function datTrangThai(state, text) {
        const el = $("trangThaiKetNoi");
        if (!el) return;
        el.dataset.state = state;
        el.querySelector(".text").textContent = text;
    }

    // ---------- Khởi động ----------
    veToanBo(JSON.parse($("duLieuBanDau").textContent));
    if (!dangMo || typeof signalR === "undefined") return;

    const conn = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/diemdanh")
        .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
        .build();

    conn.on("DiemDanhMoi", themLuotCham);
    // Buổi bị đóng / đổi giờ (có thể từ tab khác): tải lại trang để cập nhật trạng thái & phân loại
    conn.on("BuoiDaDong", () => location.reload());
    conn.on("BuoiCapNhat", () => location.reload());

    conn.onreconnecting(() => datTrangThai("off", "Mất kết nối…"));
    conn.onreconnected(async () => {
        // Nhóm SignalR mất khi kết nối lại → vào lại nhóm, rồi tải lại để bù lượt chạm bị lỡ
        await conn.invoke("ThamGiaBuoi", maBuoi);
        await taiLai();
        datTrangThai("on", "Trực tiếp");
    });
    conn.onclose(() => datTrangThai("off", "Mất kết nối — tải lại trang"));

    async function batDau() {
        try {
            await conn.start();
            await conn.invoke("ThamGiaBuoi", maBuoi);
            await taiLai();   // bù lượt chạm xảy ra giữa lúc tải trang và lúc kết nối xong
            datTrangThai("on", "Trực tiếp");
        } catch (e) {
            console.warn("Kết nối SignalR thất bại, thử lại sau 5 giây", e);
            datTrangThai("off", "Đang thử kết nối lại…");
            setTimeout(batDau, 5000);
        }
    }
    batDau();
})();
