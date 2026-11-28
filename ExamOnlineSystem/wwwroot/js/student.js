// Cổng sinh viên: thu gọn thanh bên, bảng lọc / sắp xếp / phân trang phía trình duyệt,
// lịch tháng (nhỏ và lớn), hộp thoại chi tiết lịch thi.
(function ($) {
    "use strict";

    var p2 = function (n) { return String(n).padStart(2, "0"); };
    var khoaNgay = function (d) { return d.getFullYear() + "-" + p2(d.getMonth() + 1) + "-" + p2(d.getDate()); };
    var THANG = ["Tháng 1", "Tháng 2", "Tháng 3", "Tháng 4", "Tháng 5", "Tháng 6", "Tháng 7", "Tháng 8", "Tháng 9", "Tháng 10", "Tháng 11", "Tháng 12"];
    var THU = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"];
    var boDau = function (s) {
        return String(s || "").normalize("NFD").replace(/[̀-ͯ]/g, "").replace(/đ/g, "d").replace(/Đ/g, "D").toLowerCase();
    };
    var thoat = function (s) { return $("<div>").text(s == null ? "" : String(s)).html(); };

    window.sp = window.sp || {};
    window.sp.boDau = boDau;
    window.sp.thoat = thoat;

    // ===== Thu gọn thanh bên (máy tính) =====
    $("#spThuGon").on("click", function () {
        var mini = document.documentElement.classList.toggle("sp-mini");
        try { localStorage.setItem("sp-mini", mini ? "1" : "0"); } catch (e) { /* bỏ qua */ }
    });

    // ===== Thông báo toastr dùng chung =====
    if (window.toastr) {
        toastr.options = { closeButton: true, progressBar: true, positionClass: "toast-top-right", timeOut: 3500 };
    }

    // ===== Bảng có lọc, sắp xếp, phân trang =====
    // <div data-sp-table data-page-size="10">
    //   input[data-sp-search], select[data-sp-filter="ten"] (so với data-ten của dòng), input[type=date][data-sp-filter="date"]
    //   table > tbody > tr[data-row] (data-search: chữ để tìm; data-s-{khóa}: giá trị sắp xếp)
    //   [data-sp-empty], [data-sp-pager], [data-sp-count]
    $("[data-sp-table]").each(function () {
        var $goc = $(this);
        var $dong = $goc.find("tr[data-row]");
        var kichThuoc = parseInt($goc.data("page-size"), 10) || 10;
        var trang = 1;
        var sapXep = null, chieu = 1;

        $dong.each(function () {
            $(this).data("tim", boDau($(this).data("search") || $(this).text()));
        });

        var loc = function () {
            var tu = boDau($goc.find("[data-sp-search]").val() || "").trim();
            var dieuKien = $goc.find("[data-sp-filter]").map(function () {
                return { ten: $(this).data("sp-filter"), gt: String($(this).val() || "") };
            }).get().filter(function (d) { return d.gt !== ""; });

            return $dong.filter(function () {
                var $d = $(this);
                if (tu && $d.data("tim").indexOf(tu) < 0) {
                    return false;
                }
                return dieuKien.every(function (d) {
                    return String($d.data(d.ten)).split(" ").indexOf(d.gt) >= 0;
                });
            });
        };

        var ve = function () {
            var $hien = loc();
            if (sapXep) {
                var ds = $hien.get().sort(function (a, b) {
                    var x = $(a).data("s-" + sapXep), y = $(b).data("s-" + sapXep);
                    if (typeof x === "number" && typeof y === "number") {
                        return (x - y) * chieu;
                    }
                    return String(x).localeCompare(String(y), "vi") * chieu;
                });
                var $than = $dong.first().parent();
                $.each(ds, function (i, el) { $than.append(el); });
                $hien = $(ds);
            }

            var tong = $hien.length;
            var soTrang = Math.max(1, Math.ceil(tong / kichThuoc));
            trang = Math.min(trang, soTrang);
            var tu = (trang - 1) * kichThuoc;

            $dong.addClass("d-none");
            $hien.slice(tu, tu + kichThuoc).removeClass("d-none");
            $goc.find("[data-sp-empty]").toggleClass("d-none", tong > 0);
            $goc.find("[data-sp-table-wrap]").toggleClass("d-none", tong === 0);
            $goc.find("[data-sp-count]").text(tong);

            var $pager = $goc.find("[data-sp-pager]");
            if (!$pager.length) {
                $goc.trigger("sp:loc", [$hien]);
                return;
            }
            if (tong <= kichThuoc) {
                $pager.addClass("d-none");
            } else {
                var html = '<span>Hiển thị ' + (tu + 1) + "–" + Math.min(tu + kichThuoc, tong) + " / " + tong + '</span><nav aria-label="Phân trang"><ul class="pagination pagination-sm">';
                html += '<li class="page-item ' + (trang === 1 ? "disabled" : "") + '"><button type="button" class="page-link" data-trang="' + (trang - 1) + '" aria-label="Trang trước"><i class="bi bi-chevron-left"></i></button></li>';
                for (var i = 1; i <= soTrang; i++) {
                    if (soTrang > 7 && i !== 1 && i !== soTrang && Math.abs(i - trang) > 1) {
                        if (i === 2 || i === soTrang - 1) {
                            html += '<li class="page-item disabled"><span class="page-link">…</span></li>';
                        }
                        continue;
                    }
                    html += '<li class="page-item ' + (i === trang ? "active" : "") + '"><button type="button" class="page-link" data-trang="' + i + '"' + (i === trang ? ' aria-current="page"' : "") + ">" + i + "</button></li>";
                }
                html += '<li class="page-item ' + (trang === soTrang ? "disabled" : "") + '"><button type="button" class="page-link" data-trang="' + (trang + 1) + '" aria-label="Trang sau"><i class="bi bi-chevron-right"></i></button></li></ul></nav>';
                $pager.html(html).removeClass("d-none");
            }
            $goc.trigger("sp:loc", [$hien]);
        };

        $goc.on("input", "[data-sp-search]", function () { trang = 1; ve(); });
        $goc.on("change", "[data-sp-filter]", function () { trang = 1; ve(); });
        $goc.on("click", "[data-sp-reset]", function () {
            $goc.find("[data-sp-search], [data-sp-filter]").val("");
            trang = 1;
            ve();
        });
        $goc.on("click", "[data-trang]", function () {
            var t = parseInt($(this).data("trang"), 10);
            if (t >= 1) {
                trang = t;
                ve();
                var top = $goc.offset().top - 90;
                if ($(window).scrollTop() > top) {
                    $("html, body").animate({ scrollTop: top }, 150);
                }
            }
        });
        $goc.on("click", "th[data-sort]", function () {
            var khoa = $(this).data("sort");
            chieu = sapXep === khoa ? -chieu : 1;
            sapXep = khoa;
            $goc.find("th[data-sort]").removeClass("asc desc").attr("aria-sort", null);
            $(this).addClass(chieu === 1 ? "asc" : "desc").attr("aria-sort", chieu === 1 ? "ascending" : "descending");
            ve();
        });

        // Bộ lọc từ URL (?q=&status=...) – vd liên kết từ trang chủ
        var thamSo = new URLSearchParams(location.search);
        if (thamSo.get("q")) {
            $goc.find("[data-sp-search]").val(thamSo.get("q"));
        }
        $goc.find("[data-sp-filter]").each(function () {
            var v = thamSo.get($(this).data("sp-filter"));
            if (v) {
                $(this).val(v);
            }
        });
        $goc.data("ve", ve);
        ve();
    });

    // ===== Lịch tháng =====
    // <div data-sp-calendar data-source="#idJson" data-size="mini|lg" [data-table="#idBang"]>
    // JSON: [{ id, ten, mon, ngay: "yyyy-MM-dd", gio: "HH:mm", ketThuc: "HH:mm", trangThai: "upcoming|live|done|cancel", url }]
    $("[data-sp-calendar]").each(function () {
        var $lich = $(this);
        var lon = $lich.data("size") === "lg";
        var tatCa = [];
        try {
            tatCa = JSON.parse($($lich.data("source")).text() || "[]");
        } catch (e) {
            tatCa = [];
        }
        var hienCo = null; // null = tất cả; Set id khi bảng đang lọc
        var homNay = new Date();
        var dangXem = new Date(homNay.getFullYear(), homNay.getMonth(), 1);
        var ngayChon = null;

        // Mở tại tháng có kỳ thi sắp tới gần nhất nếu tháng này không có
        var keTiep = tatCa.filter(function (e) { return e.trangThai === "upcoming" || e.trangThai === "live"; })
            .sort(function (a, b) { return a.ngay.localeCompare(b.ngay); })[0];
        if (keTiep && !tatCa.some(function (e) { return e.ngay.substring(0, 7) === khoaNgay(homNay).substring(0, 7); })) {
            var nt = keTiep.ngay.split("-");
            dangXem = new Date(+nt[0], +nt[1] - 1, 1);
        }

        var theoNgay = function () {
            var m = {};
            tatCa.forEach(function (e) {
                if (hienCo && !hienCo.has(String(e.id))) {
                    return;
                }
                (m[e.ngay] = m[e.ngay] || []).push(e);
            });
            Object.keys(m).forEach(function (k) {
                m[k].sort(function (a, b) { return a.gio.localeCompare(b.gio); });
            });
            return m;
        };

        var nhanTrangThai = { upcoming: "Sắp diễn ra", live: "Đang diễn ra", done: "Đã kết thúc", cancel: "Đã hủy" };

        var veSuKien = function (ds, ngay) {
            var $o = $lich.find(".sp-cal-events");
            if (!$o.length) {
                return;
            }
            var nt = ngay.split("-");
            var tieuDe = "Ngày " + nt[2] + "/" + nt[1] + "/" + nt[0];
            if (!ds || !ds.length) {
                $o.html('<div class="small text-muted">' + tieuDe + ": không có lịch thi.</div>");
                return;
            }
            $o.html('<div class="small fw-semibold mb-1">' + tieuDe + "</div>" + ds.map(function (e) {
                return '<a class="sp-cal-event text-decoration-none text-reset" href="' + thoat(e.url) + '">' +
                    '<span class="bar" style="' + (e.trangThai === "cancel" ? "background:var(--sp-danger)" : e.trangThai === "done" ? "background:var(--sp-text-3)" : e.trangThai === "live" ? "background:var(--sp-warning)" : "") + '"></span>' +
                    '<span><span class="fw-semibold d-block">' + thoat(e.ten) + "</span>" +
                    '<span class="text-muted small">' + thoat(e.gio) + "–" + thoat(e.ketThuc) + " · " + thoat(e.mon) + " · " + nhanTrangThai[e.trangThai] + "</span></span></a>";
            }).join(""));
        };

        var ve = function () {
            var nam = dangXem.getFullYear(), thang = dangXem.getMonth();
            var dau = new Date(nam, thang, 1);
            var lechDau = (dau.getDay() + 6) % 7; // thứ Hai là cột đầu
            var batDau = new Date(nam, thang, 1 - lechDau);
            var m = theoNgay();
            var hn = khoaNgay(homNay);

            var html = '<div class="sp-cal-head">' +
                '<button type="button" class="sp-icon-btn" data-cal="-1" aria-label="Tháng trước"><i class="bi bi-chevron-left"></i></button>' +
                '<div class="sp-cal-title" aria-live="polite">' + THANG[thang] + ", " + nam + "</div>" +
                '<div class="d-flex gap-1">' + (lon ? '<button type="button" class="btn btn-light btn-sm" data-cal="0">Hôm nay</button>' : "") +
                '<button type="button" class="sp-icon-btn" data-cal="1" aria-label="Tháng sau"><i class="bi bi-chevron-right"></i></button></div></div>';
            html += '<div class="sp-cal-grid" role="grid">' + THU.map(function (t) { return '<div class="sp-cal-dow" role="columnheader">' + t + "</div>"; }).join("");

            for (var i = 0; i < 42; i++) {
                var d = new Date(batDau.getFullYear(), batDau.getMonth(), batDau.getDate() + i);
                if (i >= 35 && d.getMonth() !== thang) {
                    break; // không cần hàng thứ 6 nếu toàn ngày tháng sau
                }
                var k = khoaNgay(d);
                var ds = m[k] || [];
                var ngoai = d.getMonth() !== thang;
                if (lon) {
                    html += '<div class="sp-cal-cell' + (ngoai ? " out" : "") + (k === hn ? " today" : "") + '" role="gridcell"><span class="n">' + d.getDate() + "</span>" +
                        ds.slice(0, 3).map(function (e) {
                            return '<button type="button" class="sp-cal-pill ' + e.trangThai + '" data-id="' + thoat(e.id) + '" title="' + thoat(e.gio + " " + e.ten) + '">' + thoat(e.gio + " " + e.ten) + "</button>";
                        }).join("") +
                        (ds.length > 3 ? '<div class="small text-muted mt-1">+' + (ds.length - 3) + " lịch</div>" : "") + "</div>";
                } else {
                    var lop = ["sp-cal-day"];
                    if (ngoai) lop.push("out");
                    if (k === hn) lop.push("today");
                    if (ds.length) {
                        lop.push("has-exam");
                        if (ds.every(function (e) { return e.trangThai === "done"; })) lop.push("past");
                        if (ds.every(function (e) { return e.trangThai === "cancel"; })) lop.push("cancel");
                    }
                    if (k === ngayChon) lop.push("selected");
                    html += '<button type="button" class="' + lop.join(" ") + '" data-ngay="' + k + '" role="gridcell" aria-label="' + d.getDate() + "/" + (d.getMonth() + 1) +
                        (ds.length ? ", " + ds.length + " lịch thi" : "") + '"' + (k === ngayChon ? ' aria-selected="true"' : "") + ">" + d.getDate() + "</button>";
                }
            }
            html += "</div>";
            if (!lon) {
                html += '<div class="sp-cal-events"></div>';
            }
            $lich.html(html);

            if (!lon) {
                // Mặc định: ngày có lịch gần nhất từ hôm nay trong tháng đang xem
                var chon = ngayChon && ngayChon.substring(0, 7) === khoaNgay(dau).substring(0, 7) ? ngayChon : null;
                if (!chon) {
                    var cacNgay = Object.keys(m).filter(function (x) { return x.substring(0, 7) === khoaNgay(dau).substring(0, 7); }).sort();
                    chon = cacNgay.filter(function (x) { return x >= hn; })[0] || cacNgay[cacNgay.length - 1] || hn;
                }
                veSuKien(m[chon], chon);
            }
        };

        $lich.on("click", "[data-cal]", function () {
            var buoc = parseInt($(this).data("cal"), 10);
            dangXem = buoc === 0 ? new Date(homNay.getFullYear(), homNay.getMonth(), 1) : new Date(dangXem.getFullYear(), dangXem.getMonth() + buoc, 1);
            ve();
        });
        $lich.on("click", "[data-ngay]", function () {
            ngayChon = $(this).data("ngay");
            ve();
        });
        $lich.on("click", ".sp-cal-pill", function () {
            var id = String($(this).data("id"));
            var e = tatCa.filter(function (x) { return String(x.id) === id; })[0];
            var $nut = $('[data-sp-detail][data-id="' + id + '"]').first();
            if ($nut.length) {
                $nut.trigger("click");
            } else if (e) {
                location.href = e.url;
            }
        });

        // Lịch đi theo bộ lọc của bảng cùng trang
        var bang = $lich.data("table");
        if (bang) {
            $(bang).on("sp:loc", function (ev, $hien) {
                hienCo = new Set($hien.map(function () { return String($(this).data("id")); }).get());
                ve();
            });
        }
        ve();
    });

    // ===== Hộp thoại chi tiết =====
    // Nút [data-sp-detail="#idModal"] mang data-detail='{"khoa": "giá trị", ...}'; trong modal: [data-f="khoa"], a[data-f-href="khoa"],
    // [data-f-show="khoa"] (ẩn khi giá trị rỗng / false)
    $(document).on("click", "[data-sp-detail]", function () {
        var $modal = $($(this).data("sp-detail"));
        var d = $(this).data("detail") || {};
        $modal.find("[data-f]").each(function () {
            var v = d[$(this).data("f")];
            $(this).text(v == null || v === "" ? "—" : v);
        });
        $modal.find("[data-f-html]").each(function () {
            $(this).html(d[$(this).data("f-html")] || "");
        });
        $modal.find("[data-f-href]").each(function () {
            $(this).attr("href", d[$(this).data("f-href")] || "#");
        });
        $modal.find("[data-f-show]").each(function () {
            var v = d[$(this).data("f-show")];
            $(this).toggleClass("d-none", !v);
        });
        $modal.find("[data-f-class]").each(function () {
            var goc = $(this).data("goc-class");
            if (goc === undefined) {
                goc = $(this).attr("class") || "";
                $(this).data("goc-class", goc);
            }
            $(this).attr("class", goc + " " + (d[$(this).data("f-class")] || ""));
        });
        bootstrap.Modal.getOrCreateInstance($modal[0]).show();
    });

    // ===== Nút gửi form: chặn bấm hai lần, hiện trạng thái đang xử lý =====
    $(document).on("submit", "form[data-sp-busy]", function (e) {
        var $form = $(this);
        var $nut = $form.find('[type="submit"]').first();
        // Kiểm tra phía trình duyệt (jquery-validation) chặn gửi thì không khóa nút
        if (e.isDefaultPrevented() || ($form.data("validator") && !$form.valid())) {
            return;
        }
        $nut.prop("disabled", true).data("html", $nut.html())
            .html('<span class="spinner-border spinner-border-sm me-1" aria-hidden="true"></span>' + ($form.data("sp-busy") || "Đang xử lý..."));
    });
})(jQuery);
