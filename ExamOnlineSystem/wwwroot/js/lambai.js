// Trang làm bài thi: đếm ngược, tự động lưu từng câu (tự gửi lại khi mất mạng), chuyển câu, lọc câu,
// đánh dấu xem lại, nộp bài
// và xử lý việc mở / chuyển sang tab khác theo quy tắc của kỳ thi (cảnh báo rồi đình chỉ); chặn sao chép nếu được bật.
$(function () {
    var $trang = $("#trangLamBai");
    if (!$trang.length) {
        return;
    }

    var lanThiId = parseInt($trang.data("lan-thi-id"), 10);
    var soCau = parseInt($trang.data("so-cau"), 10) || 0;
    var token = $('#frmNopBai input[name="__RequestVerificationToken"]').val();
    var dangNopBai = false;      // đang nộp -> không chặn rời trang nữa
    var hetGio = false;
    var biDinhChi = false;       // đã mở / chuyển sang tab khác
    var dangRoiTrang = false;    // đang tải lại, đóng hoặc chuyển trang trong chính tab này
    var daDong = false;          // máy chủ đã khóa bài vì vi phạm
    var kiemTraTab = $trang.data("kiem-tra-tab") === true;
    var choPhep = parseInt($trang.data("cho-phep"), 10) || 0;       // số lần cảnh báo của kỳ thi
    var conCanhBao = parseInt($trang.data("con-canh-bao"), 10) || 0; // còn lại ở lượt này
    var lanViPhamCuoi = 0;

    var p2 = function (n) { return String(n).padStart(2, "0"); };

    // ===== Đồng hồ đếm ngược =====
    // Mốc hết giờ tính từ số giây còn lại do máy chủ cấp (không phụ thuộc đồng hồ máy sinh viên)
    var mocHetGio = Date.now() + (parseInt($trang.data("so-giay"), 10) || 0) * 1000;
    var daCanhBao = {};

    // Luôn hiện HH:MM:SS
    var dinhDangGiay = function (giay) {
        var gio = Math.floor(giay / 3600);
        var phut = Math.floor((giay % 3600) / 60);
        return p2(gio) + ":" + p2(phut) + ":" + p2(giay % 60);
    };

    // Dưới 10 phút: cam; dưới 5 phút: đỏ
    var veDongHo = function () {
        var giay = Math.max(0, Math.round((mocHetGio - Date.now()) / 1000));
        $("#dongHo").text(dinhDangGiay(giay));
        $("#spTimer")
            .toggleClass("warn", giay > 300 && giay <= 600)
            .toggleClass("danger", giay <= 300);

        [600, 300, 60].forEach(function (moc) {
            if (giay <= moc && giay > moc - 5 && !daCanhBao[moc]) {
                daCanhBao[moc] = true;
                toastr.warning("Còn " + (moc >= 60 ? moc / 60 + " phút" : moc + " giây") + " để làm bài.");
            }
        });

        if (giay <= 0 && !hetGio) {
            hetGio = true;
            tuNopBai();
        }
    };

    // ===== Lưu bài làm =====
    // Mỗi câu chỉ có một yêu cầu đang gửi: thay đổi trong lúc gửi được gửi tiếp sau đó nên không đến sai thứ tự.
    // Mất mạng hay máy chủ lỗi thì tự thử lại. Câu chưa lưu được còn giữ thêm trên máy, tải lại trang vẫn còn.
    var CHO_NGUNG_GO = 1500;    // tự luận: lưu khi ngừng gõ ngần này
    var CHO_TOI_DA = 10000;     // gõ liên tục thì cứ ngần này lưu một lần
    var hang = {};              // id câu -> trạng thái lưu
    var gioLuu = null;
    var daBaoHetPhien = false;
    var khoaChuaLuu = "lb-chua-luu-" + lanThiId;
    var $trangThaiLuu = $("#trangThaiLuu");

    var giaTri = function ($cau) {
        return JSON.stringify([
            $cau.find(".lb-dap-an:checked").map(function () { return this.value; }).get(),
            $cau.find(".lb-tu-luan").val() || ""
        ]);
    };

    var muc = function ($cau) {
        var ma = $cau.data("cau");
        return hang[ma] || (hang[ma] = { cau: $cau, daGui: null, canGui: false, dangGui: false, loi: false, soLanLoi: 0, henGo: null, henThuLai: null, goTu: 0 });
    };

    var chuaXong = function (m) {
        return m.canGui || m.dangGui || m.loi || m.henGo !== null;
    };

    // Số thứ tự các câu chưa lưu được
    var cauChuaLuu = function () {
        return Object.keys(hang).filter(function (ma) { return chuaXong(hang[ma]); })
            .map(function (ma) { return hang[ma].cau.data("thu-tu"); })
            .sort(function (a, b) { return a - b; });
    };

    var veTrangThai = function () {
        var ds = Object.keys(hang).map(function (ma) { return hang[ma]; });
        var coLoi = ds.some(function (m) { return m.loi || m.soLanLoi > 0; });
        var conLai = cauChuaLuu();
        var icon = "bi-cloud-check", mau = "text-muted", chu = "Tự động lưu";
        if (coLoi && conLai.length) {
            icon = "bi-exclamation-triangle";
            mau = "text-danger";
            chu = "Lưu thất bại " + conLai.length + " câu · đang thử lại";
        } else if (conLai.length) {
            icon = "bi-arrow-repeat";
            chu = "Đang lưu...";
        } else if (gioLuu) {
            mau = "text-success";
            chu = "Đã lưu " + p2(gioLuu.getHours()) + ":" + p2(gioLuu.getMinutes()) + ":" + p2(gioLuu.getSeconds());
        }
        $trangThaiLuu.removeClass("text-muted text-success text-danger").addClass(mau)
            .html('<i class="bi ' + icon + '"></i> ' + chu);

        try {
            var saoLuu = {};
            Object.keys(hang).forEach(function (ma) {
                if (chuaXong(hang[ma])) {
                    saoLuu[ma] = giaTri(hang[ma].cau);
                }
            });
            if ($.isEmptyObject(saoLuu)) {
                localStorage.removeItem(khoaChuaLuu);
            } else {
                localStorage.setItem(khoaChuaLuu, JSON.stringify(saoLuu));
            }
        } catch (e) { /* không dùng được localStorage: bỏ qua */ }
    };

    var capNhatTienDo = function (soCauDaLam) {
        if (typeof soCauDaLam !== "number") {
            return;
        }
        var tiLe = soCau === 0 ? 0 : Math.round(soCauDaLam * 100 / soCau);
        $("#soCauDaLam").text(soCauDaLam);
        $("#thanhTienDo").css("width", tiLe + "%").parent().attr("aria-valuenow", tiLe);
    };

    // Câu đã làm chưa: tự luận có nội dung, trắc nghiệm có đáp án được chọn
    var daTraLoi = function ($cau) {
        return $cau.data("loai") === 2
            ? $.trim($cau.find(".lb-tu-luan").val() || "") !== ""
            : $cau.find(".lb-dap-an:checked").length > 0;
    };

    var veBangCau = function ($cau) {
        var xong = daTraLoi($cau);
        $('#bangCau .lb-o-cau[data-cau="' + $cau.data("cau") + '"]').toggleClass("answered", xong);
        $cau.find(".lb-bo-chon").toggleClass("d-none", !xong);
        var $dem = $cau.find(".lb-dem-ky-tu");
        if ($dem.length) {
            var n = ($cau.find(".lb-tu-luan").val() || "").length;
            $dem.text(n ? n.toLocaleString("vi-VN") + " ký tự" : "");
        }
        veDem();
    };

    var thuLaiSau = function (m) {
        m.canGui = true;
        m.soLanLoi++;
        m.henThuLai = setTimeout(function () {
            m.henThuLai = null;
            gui(m);
        }, Math.min(3000 * m.soLanLoi, 15000));
    };

    var baoHetPhien = function () {
        if (daBaoHetPhien) {
            return;
        }
        daBaoHetPhien = true;
        Swal.fire({
            title: "Phiên đăng nhập đã hết",
            text: "Đăng nhập lại để lưu bài. Câu trả lời chưa lưu được giữ trên máy này và gửi lại sau khi đăng nhập.",
            icon: "warning",
            allowOutsideClick: false,
            allowEscapeKey: false,
            confirmButtonText: "Đăng nhập lại"
        }).then(function () {
            dangNopBai = true; // không hỏi lại khi rời trang
            window.location.reload();
        });
    };

    var gui = function (m) {
        if (m.dangGui || !m.canGui || dangNopBai) {
            return;
        }
        clearTimeout(m.henThuLai);
        m.henThuLai = null;
        m.canGui = false;
        m.dangGui = true;
        m.loi = false;
        m.daGui = giaTri(m.cau);
        veTrangThai();

        $.ajax({
            url: "/Customer/LamBai/LuuCau",
            type: "POST",
            timeout: 15000,
            traditional: true, // dapAnIds=1&dapAnIds=2 (đúng kiểu List<int> của ASP.NET Core)
            data: {
                lanThiId: lanThiId,
                cauHoiLanThiId: m.cau.data("cau"),
                dapAnIds: m.cau.find(".lb-dap-an:checked").map(function () { return this.value; }).get(),
                noiDungTraLoi: m.cau.find(".lb-tu-luan").val() || "",
                __RequestVerificationToken: token
            },
            success: function (res) {
                if (!res || typeof res.success !== "boolean") {
                    thuLaiSau(m);
                    return;
                }
                capNhatTienDo(res.soCauDaLam);
                m.soLanLoi = 0;
                if (res.success) {
                    gioLuu = new Date();
                    return;
                }
                m.loi = true; // máy chủ từ chối: gửi lại y nguyên cũng không được
                toastr.error(res.message || "Không lưu được câu trả lời");
                // Hết giờ / bài đã nộp: về trang kết quả để không làm tiếp vô ích
                if (/hết giờ|đã nộp/i.test(res.message || "")) {
                    hetGio = true;
                    dangNopBai = true;
                    window.location.href = "/Customer/LamBai/KetQua/" + lanThiId;
                }
            },
            error: function (xhr) {
                if (m.soLanLoi === 0) {
                    toastr.warning("Chưa gửi được câu trả lời. Hệ thống sẽ tự thử lại, đừng đóng trang.");
                }
                thuLaiSau(m);
                if (xhr.status === 401) {
                    baoHetPhien();
                }
            },
            complete: function () {
                m.dangGui = false;
                if (m.henThuLai === null) {
                    gui(m); // có thay đổi mới trong lúc đang gửi
                }
                veTrangThai();
            }
        });
    };

    var luuCau = function ($cau) {
        if (dangNopBai || biDinhChi) {
            return;
        }
        var m = muc($cau);
        clearTimeout(m.henGo);
        m.henGo = null;
        m.goTu = 0;
        veBangCau($cau);
        if (giaTri($cau) !== m.daGui) {
            m.canGui = true;
        }
        gui(m);
        veTrangThai();
    };

    // Gửi ngay mọi thứ còn chờ (trước khi nộp, khi hết giờ, khi có mạng lại)
    var luuHet = function () {
        Object.keys(hang).forEach(function (ma) {
            var m = hang[ma];
            if (m.henGo !== null) {
                luuCau(m.cau);
            } else {
                gui(m);
            }
        });
    };

    var choLuuXong = function (toiDa, xong, toiThieu) {
        var batDau = Date.now();
        (function doi() {
            var daCho = Date.now() - batDau;
            if (daCho >= (toiThieu || 0) && (cauChuaLuu().length === 0 || daCho >= toiDa)) {
                xong();
                return;
            }
            setTimeout(doi, 200);
        })();
    };

    // ===== Sự kiện trên câu hỏi =====
    $(".lb-dap-an").on("change", function () {
        luuCau($(this).closest(".lb-cau"));
    });

    // Bấm vào cả dòng lựa chọn (không chỉ ô tròn / nhãn)
    $(".lb-lua-chon").on("click", function (e) {
        // Bấm trực tiếp vào ô chọn / nhãn thì trình duyệt đã tự đổi, không xử lý lại
        if ($(e.target).closest("input, label, a").length) {
            return;
        }
        var $o = $(this).find(".lb-dap-an");
        if ($o.prop("disabled")) {
            return;
        }
        $o.prop("checked", function (i, v) { return this.type === "radio" ? true : !v; }).trigger("change");
    });

    // Xóa câu trả lời (tự luận hỏi lại vì không khôi phục được)
    var xoaCau = function ($cau) {
        var xoa = function () {
            $cau.find(".lb-dap-an").prop("checked", false);
            $cau.find(".lb-tu-luan").val("");
            luuCau($cau);
        };
        if ($cau.data("loai") === 2 && $.trim($cau.find(".lb-tu-luan").val() || "") !== "") {
            Swal.fire({
                title: "Xóa bài làm của câu " + $cau.data("thu-tu") + "?",
                text: "Nội dung đã nhập sẽ bị xóa và không khôi phục được.",
                icon: "warning",
                showCancelButton: true,
                confirmButtonColor: "#DC2626",
                confirmButtonText: "Xóa",
                cancelButtonText: "Giữ lại"
            }).then(function (kq) {
                if (kq.isConfirmed) {
                    xoa();
                }
            });
            return;
        }
        xoa();
    };

    $(".lb-bo-chon").on("click", function () {
        xoaCau($(this).closest(".lb-cau"));
    });

    // Tự luận: lưu khi ngừng nhập, khi gõ liên tục quá lâu và khi rời ô nhập
    $(".lb-tu-luan").on("input", function () {
        var $cau = $(this).closest(".lb-cau");
        var m = muc($cau);
        m.goTu = m.goTu || Date.now();
        clearTimeout(m.henGo);
        m.henGo = setTimeout(function () { luuCau($cau); },
            Math.max(0, Math.min(CHO_NGUNG_GO, m.goTu + CHO_TOI_DA - Date.now())));
        veBangCau($cau);
        veTrangThai();
    }).on("blur", function () {
        luuCau($(this).closest(".lb-cau"));
    });

    $(window).on("online", function () {
        if (!hetGio) {
            luuHet();
        }
    }).on("offline", function () {
        toastr.warning("Mất kết nối mạng. Bạn vẫn làm bài được, câu trả lời sẽ gửi khi có mạng lại.");
    });

    // ===== Đánh dấu xem lại (lưu trên máy sinh viên, không gửi về máy chủ) =====
    var khoaDanhDau = "lb-danh-dau-" + lanThiId;
    var danhDau = {};
    try {
        danhDau = JSON.parse(localStorage.getItem(khoaDanhDau) || "{}");
    } catch (e) {
        danhDau = {};
    }

    var veDanhDau = function (ma) {
        var co = !!danhDau[ma];
        $('#bangCau .lb-o-cau[data-cau="' + ma + '"]').toggleClass("flagged", co);
        var $nut = $('.lb-danh-dau[data-cau="' + ma + '"]');
        $nut.toggleClass("text-warning", co).toggleClass("text-secondary", !co).attr("aria-pressed", co);
        $nut.find("i").toggleClass("bi-flag-fill", co).toggleClass("bi-flag", !co);
        veNutDanhDauHienTai();
    };

    var doiDanhDau = function (ma) {
        danhDau[ma] = !danhDau[ma];
        if (!danhDau[ma]) {
            delete danhDau[ma];
        }
        try {
            localStorage.setItem(khoaDanhDau, JSON.stringify(danhDau));
        } catch (e) { /* bộ nhớ trình duyệt đầy / chế độ riêng tư: bỏ qua */ }
        veDanhDau(ma);
        veDem();
    };

    $(".lb-danh-dau").on("click", function () {
        doiDanhDau($(this).data("cau"));
    });

    // Nút "Xem lại" ở thanh điều khiển: đánh dấu câu đang xem
    var veNutDanhDauHienTai = function () {
        var $cau = $(".lb-cau").eq(typeof viTri === "number" ? viTri : 0);
        var co = !!danhDau[$cau.data("cau")];
        $("#btnDanhDauCauHienTai").toggleClass("btn-warning", co).toggleClass("btn-outline-warning", !co).attr("aria-pressed", co)
            .find("i").toggleClass("bi-flag-fill", co).toggleClass("bi-flag", !co);
    };

    $("#btnDanhDauCauHienTai").on("click", function () {
        var $cau = $cacCau.eq(viTri);
        if ($cau.length) {
            doiDanhDau($cau.data("cau"));
        }
    });

    // ===== Chuyển câu, lọc câu =====
    var $cacCau = $(".lb-cau");
    var cheDo = "tung-cau"; // "tung-cau": mỗi lần một câu (mặc định); "tat-ca": cuộn trang
    var boLoc = "tat-ca";   // "tat-ca" | "da-lam" | "chua-lam" | "danh-dau"
    var viTri = 0;          // câu đang xem
    try {
        cheDo = localStorage.getItem("lb-che-do") === "tat-ca" ? "tat-ca" : "tung-cau";
    } catch (e) { /* không dùng được localStorage: bỏ qua */ }

    var khopLoc = function ($cau, loc) {
        if (loc === "da-lam") return daTraLoi($cau);
        if (loc === "chua-lam") return !daTraLoi($cau);
        if (loc === "danh-dau") return !!danhDau[$cau.data("cau")];
        return true;
    };

    var veDem = function () {
        ["tat-ca", "da-lam", "chua-lam", "danh-dau"].forEach(function (loc) {
            $('[data-dem="' + loc + '"]').text($cacCau.filter(function () { return khopLoc($(this), loc); }).length);
        });
    };

    // Vị trí câu khớp bộ lọc gần nhất kể từ "tu" theo chiều "buoc" (1 hoặc -1); -1 nếu không có
    var timCau = function (tu, buoc) {
        for (var i = tu; i >= 0 && i < $cacCau.length; i += buoc) {
            if (khopLoc($cacCau.eq(i), boLoc)) {
                return i;
            }
        }
        return -1;
    };

    var veOCauDangXem = function () {
        $("#bangCau .lb-o-cau").removeClass("current").removeAttr("aria-current");
        $('#bangCau .lb-o-cau[data-cau="' + $cacCau.eq(viTri).data("cau") + '"]').addClass("current").attr("aria-current", "step");
        $("#lbViTri").text("Câu " + (viTri + 1) + " / " + soCau);
        veNutDanhDauHienTai();
    };

    // Chỉ gọi khi đổi chế độ, bộ lọc hoặc chuyển câu: trả lời xong một câu thì câu đó không tự biến mất
    var veHienThi = function () {
        var tungCau = cheDo === "tung-cau";
        var coCau = timCau(0, 1) >= 0;
        $cacCau.each(function (i) {
            $(this).toggleClass("d-none", tungCau ? !coCau || i !== viTri : !khopLoc($(this), boLoc));
        });
        $("#lbKhongCo").toggleClass("d-none", coCau || soCau === 0);
        // Thanh điều khiển luôn hiện: chế độ cuộn thì câu trước / sau cuộn tới câu đó
        $("#btnCauTruoc").prop("disabled", timCau(viTri - 1, -1) < 0);
        $("#btnCauSau").prop("disabled", timCau(viTri + 1, 1) < 0);
        $(".lb-loc").each(function () { $(this).toggleClass("active", $(this).data("loc") === boLoc); });
        $(".lb-che-do").each(function () { $(this).toggleClass("active", $(this).data("che-do") === cheDo); });
        if (tungCau) {
            veOCauDangXem();
        } else {
            danhDauDangXem();
        }
    };

    var cuonToi = function ($cau) {
        $("html, body").animate({ scrollTop: $cau.offset().top - 150 }, 200);
    };

    var chuyenCau = function (i) {
        if (i < 0) {
            return;
        }
        viTri = i;
        veHienThi();
        cuonToi($cacCau.eq(viTri));
    };

    $("#btnCauTruoc").on("click", function () { chuyenCau(timCau(viTri - 1, -1)); });
    $("#btnCauSau").on("click", function () { chuyenCau(timCau(viTri + 1, 1)); });

    $(".lb-loc").on("click", function () {
        boLoc = $(this).data("loc");
        // Câu đang xem không thuộc mục mới thì nhảy tới câu đầu tiên của mục
        if ($cacCau.length && !khopLoc($cacCau.eq(viTri), boLoc)) {
            viTri = Math.max(timCau(0, 1), 0);
        }
        veHienThi();
    });

    $(".lb-che-do").on("click", function () {
        cheDo = $(this).data("che-do");
        try {
            localStorage.setItem("lb-che-do", cheDo);
        } catch (e) { /* không dùng được localStorage: bỏ qua */ }
        veHienThi();
        if ($cacCau.length) {
            cuonToi($cacCau.eq(viTri));
        }
    });

    // Bảng câu hỏi: tới đúng câu đã bấm, câu nằm ngoài bộ lọc thì bỏ lọc
    $("#bangCau").on("click", ".lb-o-cau", function () {
        var $cau = $("#cau-" + $(this).data("thu-tu"));
        if (!$cau.length) {
            return;
        }
        if (!khopLoc($cau, boLoc)) {
            boLoc = "tat-ca";
        }
        chuyenCau($cacCau.index($cau));
        $cau.addClass("border-primary");
        setTimeout(function () { $cau.removeClass("border-primary"); }, 1200);
    });

    // Chế độ cuộn: câu đang xem theo vị trí cuộn
    var danhDauDangXem = function () {
        if (cheDo === "tung-cau") {
            return;
        }
        var moc = $(window).scrollTop() + 160;
        $cacCau.each(function (i) {
            if (!$(this).hasClass("d-none") && $(this).offset().top <= moc) {
                viTri = i;
            }
        });
        veOCauDangXem();
        $("#btnCauTruoc").prop("disabled", timCau(viTri - 1, -1) < 0);
        $("#btnCauSau").prop("disabled", timCau(viTri + 1, 1) < 0);
    };

    // ===== Nộp bài =====
    var nopNgay = function (tuDong) {
        if (biDinhChi) {
            return;
        }
        dangNopBai = true;
        $("#nopTuDong").val(tuDong ? "true" : "false");
        $("#frmNopBai")[0].submit();
    };

    var soThuTu = function (loc) {
        return $cacCau.filter(function () { return khopLoc($(this), loc); })
            .map(function () { return $(this).data("thu-tu"); }).get();
    };

    var guiBaiNop = function () {
        if (navigator.onLine === false) {
            $("#btnXacNhanNop, #btnNopBai, #btnNopBaiDuoi, #btnNopBaiCuoi").prop("disabled", false);
            Swal.fire("Chưa nộp được", "Đang mất kết nối mạng. Kiểm tra mạng rồi bấm Nộp bài lại.", "error");
            return;
        }
        nopNgay(false);
    };

    // Hộp thoại xác nhận: tổng số câu, đã làm, chưa làm, đánh dấu xem lại
    var $mdNop = $("#mdNopBai");
    var mdNop = $mdNop.length ? bootstrap.Modal.getOrCreateInstance($mdNop[0]) : null;

    var xacNhanNopBai = function () {
        if (dangNopBai || biDinhChi || hetGio) {
            return;
        }
        luuHet();
        var chuaLam = soThuTu("chua-lam");
        var xemLai = soThuTu("danh-dau");
        $mdNop.find('[data-tk="tong"]').text(soCau);
        $mdNop.find('[data-tk="da-lam"]').text(soCau - chuaLam.length);
        $mdNop.find('[data-tk="chua-lam"]').text(chuaLam.length);
        $mdNop.find('[data-tk="danh-dau"]').text(xemLai.length);
        $("#nopDsChuaLam").toggleClass("d-none", !chuaLam.length)
            .html('<i class="bi bi-circle me-1"></i>Chưa trả lời: câu ' + chuaLam.join(", "));
        $("#nopDsDanhDau").toggleClass("d-none", !xemLai.length)
            .html('<i class="bi bi-flag-fill text-warning me-1"></i>Đang đánh dấu xem lại: câu ' + xemLai.join(", "));
        mdNop.show();
    };

    $("#btnXacNhanNop").on("click", function () {
        mdNop.hide();
        tienHanhNop();
    });

    var tienHanhNop = function () {
        if (hetGio || dangNopBai || biDinhChi) {
            return;
        }
        $("#btnXacNhanNop, #btnNopBai, #btnNopBaiDuoi, #btnNopBaiCuoi").prop("disabled", true);
        var moLai = function () { $("#btnXacNhanNop, #btnNopBai, #btnNopBaiDuoi, #btnNopBaiCuoi").prop("disabled", false); };
        // Đợi các câu đang lưu (tối đa 5 giây); còn câu chưa lưu được thì hỏi lại
        luuHet();
        choLuuXong(5000, function () {
            var conLai = cauChuaLuu();
            if (hetGio) {
                return;
            }
            if (conLai.length === 0) {
                guiBaiNop();
                return;
            }
            Swal.fire({
                title: "Còn câu chưa lưu được",
                text: "Câu " + conLai.join(", ") + " chưa gửi được lên máy chủ. Nộp bây giờ thì phần chưa lưu không được tính.",
                icon: "error",
                showCancelButton: true,
                confirmButtonColor: "#d33",
                confirmButtonText: "Vẫn nộp",
                cancelButtonText: "Đợi lưu xong",
                reverseButtons: true
            }).then(function (lai) {
                if (lai.isConfirmed) {
                    guiBaiNop();
                } else {
                    moLai();
                }
            });
        });
    };

    var tuNopBai = function () {
        if (dangNopBai || biDinhChi) {
            return;
        }
        // Gửi nốt phần vừa gõ trước khi nộp; máy chủ còn nhận trong vài giây sau khi hết giờ
        $(".lb-dap-an, .lb-tu-luan, .lb-bo-chon").prop("disabled", true);
        $("#btnNopBai, #btnNopBaiDuoi, #btnNopBaiCuoi").prop("disabled", true);
        luuHet();
        Swal.fire({
            title: "Hết giờ làm bài",
            text: "Bài của bạn đang được nộp tự động...",
            icon: "info",
            allowOutsideClick: false,
            allowEscapeKey: false,
            showConfirmButton: false
        });
        choLuuXong(6000, function () {
            if (navigator.onLine !== false) {
                nopNgay(true);
                return;
            }
            // Mất mạng: máy chủ tự nộp các câu đã lưu; có mạng lại thì mở trang kết quả
            Swal.update({ text: "Đang mất kết nối. Máy chủ sẽ tự nộp các câu đã lưu, bạn không cần làm gì thêm." });
            $(window).one("online", function () { nopNgay(true); });
        }, 1500);
    };

    $("#btnNopBai, #btnNopBaiDuoi, #btnNopBaiCuoi").on("click", xacNhanNopBai);

    // ===== Đình chỉ khi mở / chuyển sang tab khác =====
    // Ghi nhớ vi phạm trên máy: tải lại trang khi máy chủ chưa nhận được thì vẫn gửi lại
    var khoaViPham = "lb-vi-pham-" + lanThiId;

    var guiViPham = function () {
        var thuLai = function () { setTimeout(guiViPham, 3000); };
        $.ajax({
            url: "/Customer/LamBai/ViPham/" + lanThiId,
            type: "POST",
            data: { __RequestVerificationToken: token },
            success: function (res) {
                if (!res || !res.success) {
                    thuLai();
                    return;
                }
                try {
                    localStorage.removeItem(khoaViPham);
                } catch (e) { /* không dùng được localStorage: bỏ qua */ }
                if (!res.dinhChi) {
                    // Mới bị nhắc, vẫn làm bài tiếp
                    conCanhBao = res.conLai;
                    if (res.message) {
                        Swal.fire({ title: "Cảnh báo vi phạm", text: res.message, icon: "warning", confirmButtonText: "Tôi đã hiểu" });
                    }
                    return;
                }
                biDinhChi = true;
                daDong = true;
                $(".lb-dap-an, .lb-tu-luan, .lb-bo-chon, #btnNopBai, #btnNopBaiDuoi, #btnNopBaiCuoi").prop("disabled", true);
                Swal.fire({
                    title: "Không được tiếp tục thi",
                    text: res.message,
                    icon: "error",
                    allowOutsideClick: false,
                    allowEscapeKey: false,
                    confirmButtonText: "Xem kết quả"
                }).then(function () {
                    window.location.href = "/Customer/LamBai/KetQua/" + lanThiId;
                });
            },
            error: thuLai
        });
    };

    // lyDo: nội dung thông báo lỗi; choToiThieu: số mili giây chờ trước khi báo máy chủ
    var dinhChi = function (lyDo, choToiThieu) {
        lyDo = lyDo || "Bạn đã mở hoặc chuyển sang tab khác trong lúc làm bài.";
        choToiThieu = choToiThieu || 0;
        if (biDinhChi || dangNopBai || hetGio) {
            return;
        }
        // Lưu nốt phần vừa gõ trước khi khóa bài
        luuHet();
        biDinhChi = true;
        try {
            localStorage.setItem(khoaViPham, "1");
        } catch (e) { /* không dùng được localStorage: bỏ qua */ }

        $(".lb-dap-an, .lb-tu-luan, .lb-bo-chon, #btnNopBai, #btnNopBaiDuoi, #btnNopBaiCuoi").prop("disabled", true);
        Swal.fire({
            title: "Vi phạm quy chế thi",
            text: lyDo + " Bài thi đang bị khóa...",
            icon: "error",
            allowOutsideClick: false,
            allowEscapeKey: false,
            showConfirmButton: false
        });

        // Đợi các câu đang lưu xong (tối đa 3 giây) rồi mới khóa bài trên máy chủ
        choLuuXong(choToiThieu + 3000, guiViPham, choToiThieu);
    };

    // Một lần rời trang: còn lượt cảnh báo thì chỉ báo máy chủ, hết thì khóa bài ngay.
    // Chuyển tab thường kích hoạt nhiều sự kiện cùng lúc nên trong 5 giây chỉ tính một lần.
    var viPham = function (lyDo, choToiThieu) {
        if (!kiemTraTab || biDinhChi || dangNopBai || hetGio || Date.now() - lanViPhamCuoi < 5000) {
            return;
        }
        lanViPhamCuoi = Date.now();
        $trang.trigger("lb:vi-pham"); // giamsat-thi.js chụp ảnh nếu kỳ thi giám sát webcam
        if (conCanhBao <= 0) {
            dinhChi(lyDo, choToiThieu);
            return;
        }
        conCanhBao--;
        try {
            localStorage.setItem(khoaViPham, "1");
        } catch (e) { /* không dùng được localStorage: bỏ qua */ }
        guiViPham();
    };

    // Tải lại / đóng / chuyển trang cũng làm trang bị ẩn, nhưng "pagehide" chạy trước nên phân biệt được
    $(window).on("pagehide", function () { dangRoiTrang = true; })
        .on("pageshow", function () { dangRoiTrang = false; });

    document.addEventListener("visibilitychange", function () {
        if (document.visibilityState === "hidden" && !dangRoiTrang) {
            viPham();
        }
    });

    // Nhắc trước khi rời trang trong lúc đang thi (đóng tab, bấm quay lại...)
    $(window).on("beforeunload", function () {
        if (!dangNopBai && !hetGio && !biDinhChi) {
            return "Bạn đang làm bài thi. Rời trang có thể làm mất câu trả lời chưa lưu.";
        }
    });

    $(window).on("scroll", danhDauDangXem);

    // ===== Cho giamsat-thi.js (tín hiệu kết nối, toàn màn hình, webcam) =====
    var khoaDoGiamThi = function (tieuDe, noiDung) {
        if (daDong || dangNopBai) {
            return;
        }
        biDinhChi = true;
        daDong = true;
        $(".lb-dap-an, .lb-tu-luan, .lb-bo-chon, #btnNopBai, #btnNopBaiDuoi, #btnNopBaiCuoi").prop("disabled", true);
        try {
            localStorage.removeItem(khoaViPham);
        } catch (e) { /* không dùng được localStorage: bỏ qua */ }
        Swal.fire({
            title: tieuDe,
            text: noiDung,
            icon: "error",
            allowOutsideClick: false,
            allowEscapeKey: false,
            confirmButtonText: "Xem kết quả"
        }).then(function () {
            window.location.href = "/Customer/LamBai/KetQua/" + lanThiId;
        });
    };

    window.lamBai = {
        // Trang đang đóng bài: không ghi nhận sự kiện, không hiện lời nhắc chồng lên
        daDong: function () { return dangNopBai || hetGio || biDinhChi; },
        dangRoiTrang: function () { return dangRoiTrang; },
        kiemTraTab: kiemTraTab,
        hetPhien: baoHetPhien,
        khoa: khoaDoGiamThi,
        // Giờ còn lại theo máy chủ: thay đổi khi giám thị cộng giờ
        capNhatGio: function (giay) {
            if (hetGio || dangNopBai) {
                return;
            }
            var moi = Date.now() + giay * 1000;
            if (Math.abs(moi - mocHetGio) < 5000) {
                return;
            }
            mocHetGio = moi;
            daCanhBao = {};
            var d = new Date(moi);
            $("#gioNop").text(p2(d.getHours()) + ":" + p2(d.getMinutes()));
            veDongHo();
        }
    };

    // ===== Khởi tạo =====
    Object.keys(danhDau).forEach(veDanhDau);
    $cacCau.each(function () {
        muc($(this)).daGui = giaTri($(this)); // giá trị máy chủ đang giữ
        veBangCau($(this));
    });
    // Câu trả lời lần trước chưa gửi được (mất mạng, hết phiên, trình duyệt bị đóng): điền lại và gửi
    try {
        var chuaGui = JSON.parse(localStorage.getItem(khoaChuaLuu) || "{}");
        Object.keys(chuaGui).forEach(function (ma) {
            var $cau = $('.lb-cau[data-cau="' + ma + '"]');
            if (!$cau.length) {
                return;
            }
            var cu = JSON.parse(chuaGui[ma]);
            $cau.find(".lb-dap-an").each(function () { this.checked = cu[0].indexOf(this.value) >= 0; });
            $cau.find(".lb-tu-luan").val(cu[1]);
            luuCau($cau);
        });
    } catch (e) { /* dữ liệu giữ trên máy bị hỏng: bỏ qua */ }
    veHienThi();
    veDongHo();
    setInterval(veDongHo, 1000);

    var conViPham = false;
    try {
        conViPham = localStorage.getItem(khoaViPham) === "1";
    } catch (e) { /* không dùng được localStorage: bỏ qua */ }
    if (conViPham) {
        viPham();
    }

    // ===== Chặn sao chép / dán / chuột phải (chỉ hạn chế được phần nào, không thay cho giám thị) =====
    if ($trang.data("chan-sao-chep") === true) {
        var daNhac = 0;
        $trang.addClass("user-select-none");
        $(document).on("copy cut paste contextmenu dragstart drop", function (e) {
            e.preventDefault();
            if (Date.now() - daNhac > 3000) {
                daNhac = Date.now();
                toastr.warning("Kỳ thi này không cho sao chép, dán hoặc bấm chuột phải.");
            }
        });
    }

    // ===== Chỉ cho phép một tab: phát hiện tab / cửa sổ khác của hệ thống trong cùng trình duyệt =====
    // Cần thiết vì hai cửa sổ đặt cạnh nhau đều đang hiển thị nên "visibilitychange" không chạy.
    // Tab vừa mở gửi "mo-tab", tab đang thi trả lời "dang-thi" (xem thêm tabthi.js).
    if (kiemTraTab && window.BroadcastChannel) {
        var kenhTab = new BroadcastChannel("lb-tab-thi");
        var maTab = Date.now() + "-" + Math.random();

        kenhTab.onmessage = function (e) {
            if (dangNopBai || hetGio || daDong) {
                return;
            }
            if (e.data.loai === "mo-tab") {
                kenhTab.postMessage({ loai: "dang-thi", den: e.data.tu });
                viPham("Bạn đã mở thêm tab hoặc cửa sổ khác trong lúc làm bài.");
            } else if (e.data.loai === "dang-thi" && e.data.den === maTab) {
                // Tab mở sau: chờ để tab đang thi kịp lưu bài rồi mới báo máy chủ
                if (choPhep === 0) {
                    dinhChi("Bài thi đang được mở ở một tab khác, không được mở nhiều tab cùng lúc.", 4000);
                } else {
                    // Có lượt cảnh báo: tab đang thi tự tính vi phạm, tab mở sau chỉ bị khóa
                    biDinhChi = true;
                    $(".lb-dap-an, .lb-tu-luan, .lb-bo-chon, #btnNopBai, #btnNopBaiDuoi, #btnNopBaiCuoi").prop("disabled", true);
                    Swal.fire({
                        title: "Bài thi đang mở ở tab khác",
                        text: "Hãy đóng tab này và tiếp tục làm bài ở tab kia.",
                        icon: "warning",
                        allowOutsideClick: false,
                        allowEscapeKey: false,
                        showConfirmButton: false
                    });
                }
            }
        };
        kenhTab.postMessage({ loai: "mo-tab", tu: maTab });
    }
});
