// Trang theo dõi thí sinh đang thi: tải dữ liệu mỗi 5 giây, vẽ bảng, báo sự kiện bất thường mới
function theoDoiLich(cauHinh) {
    var CHU_KY = 5000;
    var duLieu = null;
    var loc = "tat-ca";
    var suKienMoiNhat = null;   // id sự kiện lớn nhất đã thấy
    var henGio = null;
    var dangTai = false;

    var TRANG_THAI = {
        "chua-vao": ["Chưa vào thi", "secondary", "bi-hourglass"],
        "dang-lam": ["Đang làm bài", "success", "bi-pencil"],
        "mat-ket-noi": ["Mất kết nối", "danger", "bi-wifi-off"],
        "da-nop": ["Đã nộp bài", "primary", "bi-check2"],
        "het-gio": ["Hết giờ", "dark", "bi-clock-history"],
        "dinh-chi": ["Đình chỉ", "danger", "bi-slash-circle"]
    };

    // Mọi nội dung từ máy chủ đều đưa vào trang dưới dạng chữ
    var the = function (ten, lop, chu) {
        var $x = $("<" + ten + "/>");
        if (lop) $x.addClass(lop);
        if (chu !== undefined && chu !== null) $x.text(chu);
        return $x;
    };

    var p2 = function (n) { return String(n).padStart(2, "0"); };

    var gio = function (iso, kemGiay) {
        if (!iso) return "—";
        var d = new Date(iso);
        var chu = p2(d.getHours()) + ":" + p2(d.getMinutes()) + (kemGiay ? ":" + p2(d.getSeconds()) : "");
        return d.toDateString() === new Date().toDateString() ? chu : p2(d.getDate()) + "/" + p2(d.getMonth() + 1) + " " + chu;
    };

    var khoangGiay = function (giay) {
        var h = Math.floor(giay / 3600), m = Math.floor((giay % 3600) / 60), s = giay % 60;
        return (h > 0 ? h + ":" + p2(m) : p2(m)) + ":" + p2(s);
    };

    var cachDay = function (giay) {
        return giay < 60 ? giay + " giây trước" : giay < 3600 ? Math.floor(giay / 60) + " phút trước" : Math.floor(giay / 3600) + " giờ trước";
    };

    var khop = function (ts, l) {
        if (l === "tat-ca") return true;
        if (l === "bat-thuong") return ts.soBatThuong > 0;
        if (l === "da-xong") return ts.trangThai === "da-nop" || ts.trangThai === "het-gio";
        return ts.trangThai === l;
    };

    var theoPhong = function (ds) {
        var phong = $("#gsPhong").val();
        // Thí sinh chưa xếp phòng vẫn hiện để không bị bỏ sót
        return phong ? ds.filter(function (x) { return x.phongThiId === null || String(x.phongThiId) === phong; }) : ds;
    };

    var tenThiSinh = function (ts) { return ts.hoTen + " · " + ts.maSinhVien; };

    var nut = function (viec, ts, icon, mau, ten) {
        return the("button", "btn btn-sm btn-outline-" + mau + " gs-viec")
            .attr({ type: "button", title: ten, "aria-label": ten, "data-viec": viec, "data-du-thi": ts.sinhVienDuThiId })
            .append(the("i", "bi " + icon));
    };

    var dongThiSinh = function (ts) {
        var $tr = the("tr").attr("data-ma", ts.maSinhVien);
        if (ts.trangThai === "mat-ket-noi" || ts.trangThai === "dinh-chi") $tr.addClass("table-danger");
        else if (ts.soBatThuong > 0 && ts.trangThai === "dang-lam") $tr.addClass("table-warning");

        var phu = ts.maSinhVien;
        if (ts.soBaoDanh !== null) phu += " · SBD " + String(ts.soBaoDanh).padStart(3, "0");
        if (ts.maPhong) phu += " · " + ts.maPhong;
        $tr.append(the("td").append(the("div", "fw-semibold", ts.hoTen), the("div", "text-muted", phu)));

        var tt = TRANG_THAI[ts.trangThai] || [ts.trangThai, "secondary", "bi-question"];
        var $tt = the("td").append(the("span", "badge text-bg-" + tt[1] + " gs-trang-thai").append(the("i", "bi " + tt[2] + " me-1"), document.createTextNode(tt[0])));
        if (ts.lanThu > 1) $tt.append(the("div", "text-muted", "Lượt " + ts.lanThu));
        if (ts.trangThai === "dinh-chi" && ts.lyDoDinhChi) $tt.append(the("div", "text-danger", ts.lyDoDinhChi));
        $tr.append($tt);

        var $td = the("td");
        if (ts.soCau > 0) {
            $td.append(the("div", "", ts.soDaLam + "/" + ts.soCau + " câu"),
                the("div", "progress").css("height", "5px").append(
                    the("div", "progress-bar bg-success").css("width", Math.round(ts.soDaLam * 100 / ts.soCau) + "%")));
        } else {
            $td.text("—");
        }
        $tr.append($td);

        var $con = the("td", "font-monospace", ts.conLaiGiay === null ? "—" : khoangGiay(ts.conLaiGiay));
        if (ts.phutBuThem > 0) $con.append(the("div", "text-primary", "+" + ts.phutBuThem + " phút"));
        if (ts.nopBai) $con.append(the("div", "text-muted", "nộp " + gio(ts.nopBai)));
        $tr.append($con);

        $tr.append(the("td", "text-nowrap").append(
            the("div", "", ts.duocThaoTac ? "ĐN " + gio(ts.dangNhapLuc) : ""),
            the("div", "text-muted", "Vào " + gio(ts.batDau))));

        var $kn = the("td");
        if (ts.duocThaoTac && ts.lanThiId !== null) {
            var dangMo = ts.trangThai === "dang-lam" || ts.trangThai === "mat-ket-noi";
            if (dangMo) $kn.append(the("div", "", ts.tinHieuCachGiay === null ? "Chưa có tín hiệu" : "Tín hiệu " + cachDay(ts.tinHieuCachGiay)));
            if (ts.ip) $kn.append(the("div", "text-muted", ts.ip));
            if (ts.trinhDuyet) $kn.append(the("div", "text-muted", ts.trinhDuyet));
        } else {
            $kn.text("—");
        }
        $tr.append($kn);

        if (cauHinh.coCamera) {
            var $anh = the("td");
            if (ts.anhId !== null) {
                $anh.append(the("a").attr({ href: "/Admin/GiamSat/Anh/" + ts.anhId, target: "_blank" }).append(
                    the("img", "gs-anh").attr({ src: "/Admin/GiamSat/Anh/" + ts.anhId, alt: "Ảnh webcam của " + ts.hoTen })));
            }
            if (ts.duocThaoTac && ts.camera === 2) $anh.append(the("div", "text-danger").append(the("i", "bi bi-camera-video-off me-1"), document.createTextNode("Không bật camera")));
            else if (ts.anhId === null) $anh.append(the("span", "text-muted", "—"));
            $tr.append($anh);
        }

        var $bt = the("td", "text-center");
        $bt.append(ts.soBatThuong > 0 ? the("span", "badge text-bg-warning gs-so-bat-thuong", ts.soBatThuong) : the("span", "text-muted", "0"));
        if (ts.soRoiTab > 0) $bt.append(the("div", "text-danger text-nowrap", "rời tab " + ts.soRoiTab));
        $tr.append($bt);

        var $nut = the("td", "text-end text-nowrap");
        if (ts.duocThaoTac) {
            var $nhom = the("div", "btn-group");
            if (ts.trangThai === "dang-lam" || ts.trangThai === "mat-ket-noi") {
                $nhom.append(nut("CanhBao", ts, "bi-chat-dots", "warning", "Gửi nhắc nhở"),
                    nut("CongGio", ts, "bi-clock", "primary", "Cộng thêm giờ"),
                    nut("DinhChi", ts, "bi-slash-circle", "danger", "Đình chỉ"));
            } else if (ts.trangThai === "dinh-chi") {
                $nhom.append(nut("ChoThiTiep", ts, "bi-arrow-counterclockwise", "success", "Cho thi tiếp"));
            }
            $nhom.append(the("a", "btn btn-sm btn-outline-secondary gs-nhat-ky")
                .attr({ href: "/Admin/GiamSat/ThiSinh/" + ts.sinhVienDuThiId, title: "Nhật ký, ảnh, đăng nhập", "aria-label": "Nhật ký" })
                .append(the("i", "bi bi-journal-text")));
            $nut.append($nhom);
        }
        $tr.append($nut);
        return $tr;
    };

    var ve = function () {
        if (!duLieu) return;
        var trongPhong = theoPhong(duLieu.thiSinhs);
        $("[data-so]").each(function () {
            var l = $(this).data("so");
            $(this).text(trongPhong.filter(function (x) { return khop(x, l); }).length);
        });

        var tim = $.trim($("#gsTim").val()).toLowerCase();
        var ds = trongPhong.filter(function (x) {
            return khop(x, loc) && (!tim || (x.hoTen + " " + x.maSinhVien + " " +
                (x.soBaoDanh === null ? "" : String(x.soBaoDanh).padStart(3, "0"))).toLowerCase().indexOf(tim) >= 0);
        });
        var $than = $("#gsBang tbody").empty();
        ds.forEach(function (ts) { $than.append(dongThiSinh(ts)); });
        if (!ds.length) {
            $than.append(the("tr").append(the("td", "text-center text-muted py-4", "Không có thí sinh nào trong mục này.")
                .attr("colspan", $("#gsBang thead th").length)));
        }

        var $sk = $("#gsSuKien").empty();
        var suKiens = theoPhong(duLieu.suKiens);
        suKiens.forEach(function (s) {
            $sk.append(the("li", "list-group-item d-flex flex-wrap gap-2 align-items-baseline").append(
                the("span", "text-muted font-monospace", gio(s.thoiGian, true)),
                the("span", "badge text-bg-" + (s.loai === "Đình chỉ" ? "danger" : "warning"), s.loai),
                the("a", "fw-semibold text-decoration-none", s.hoTen).attr("href", "/Admin/GiamSat/ThiSinh/" + s.sinhVienDuThiId),
                the("span", "", s.moTa)));
        });
        if (!suKiens.length) {
            $sk.append(the("li", "list-group-item text-muted", "Chưa có sự kiện bất thường nào."));
        }
    };

    // Sự kiện xuất hiện sau lần tải đầu thì bật thông báo
    var baoMoi = function (suKiens) {
        var lonNhat = suKiens.reduce(function (m, s) { return Math.max(m, s.id); }, 0);
        if (suKienMoiNhat !== null) {
            var moi = theoPhong(suKiens).filter(function (s) { return s.id > suKienMoiNhat; }).reverse();
            moi.slice(-4).forEach(function (s) {
                toastr.warning($("<div/>").text(s.hoTen + ": " + s.moTa).html(), $("<div/>").text(s.loai).html(), { timeOut: 8000 });
            });
            if (moi.length > 4) toastr.warning("Và " + (moi.length - 4) + " sự kiện khác.");
        }
        suKienMoiNhat = Math.max(suKienMoiNhat || 0, lonNhat);
    };

    var tai = function () {
        if (dangTai) return;
        dangTai = true;
        clearTimeout(henGio);
        $.ajax({ url: "/Admin/GiamSat/DuLieu/" + cauHinh.lichThiId, timeout: 15000 })
            .done(function (res) {
                if (!res || !res.thiSinhs) {
                    $("#gsCapNhat").addClass("text-danger").text("Không đọc được dữ liệu, hãy tải lại trang.");
                    return;
                }
                duLieu = res;
                baoMoi(res.suKiens);
                ve();
                var d = new Date();
                $("#gsCapNhat").removeClass("text-danger").text("Cập nhật " + p2(d.getHours()) + ":" + p2(d.getMinutes()) + ":" + p2(d.getSeconds()));
            })
            .fail(function (xhr) {
                $("#gsCapNhat").addClass("text-danger").text(xhr.status === 401
                    ? "Phiên đăng nhập đã hết, hãy tải lại trang."
                    : "Mất kết nối máy chủ, đang thử lại. Số liệu bên dưới có thể đã cũ.");
            })
            .always(function () {
                dangTai = false;
                henGio = setTimeout(tai, CHU_KY);
            });
    };

    $("#gsTongHop").on("click", ".gs-o", function () {
        loc = $(this).data("loc");
        $(".gs-o").removeClass("active");
        $(this).addClass("active");
        ve();
    });
    $("#gsPhong").on("change", ve);
    $("#gsTim").on("input", ve);
    $("#gsLamMoi").on("click", tai);

    $("#gsBang").on("click", ".gs-viec", function () {
        var id = $(this).data("du-thi");
        var ts = duLieu.thiSinhs.find(function (x) { return x.sinhVienDuThiId === id; });
        if (ts) giamSat.mo($(this).data("viec"), ts.lanThiId, tenThiSinh(ts), ts.phutDaKhoa);
    });
    giamSat.khiXong(tai);

    $("#frmXoaAnh").on("submit", function (e) {
        e.preventDefault();
        var form = this;
        Swal.fire({
            title: "Xóa mọi ảnh webcam?",
            text: "Ảnh của tất cả thí sinh trong lịch thi này bị xóa vĩnh viễn. Nhật ký vẫn được giữ.",
            icon: "warning",
            showCancelButton: true,
            confirmButtonColor: "#d33",
            confirmButtonText: "Xóa",
            cancelButtonText: "Hủy"
        }).then(function (kq) {
            if (kq.isConfirmed) form.submit();
        });
    });

    tai();
}
