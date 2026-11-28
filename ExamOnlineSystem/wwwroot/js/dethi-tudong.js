// Trang Tạo đề tự động: dựng ma trận chủ đề × mức độ, tính tổng, gửi các ô có số câu dưới dạng O[i].*
$(function () {
    var $form = $("#frmTaoTuDong");
    if ($form.length === 0) {
        return;
    }

    var $monHoc = $("#MonHocId");
    var $loaiDe = $("#LoaiDeThi");
    var $khung = $("#maTran");
    var lanTai = 0;

    function escapeHtml(value) {
        return $("<div>").text(value == null ? "" : value).html();
    }

    function khoa(danhMucId, mucDo) {
        return (danhMucId == null ? "" : danhMucId) + "_" + (mucDo == null ? "" : mucDo);
    }

    // Số đã nhập, giữ lại khi đổi loại đề hoặc khi máy chủ trả form về
    var daNhap = {};
    ($khung.data("chon") || []).forEach(function (o) {
        daNhap[khoa(o.danhMucId, o.mucDo)] = o.soCau;
    });

    function o(h, mucDo, co) {
        var k = khoa(h.danhMucId, mucDo);
        if (co === 0 && !daNhap[k]) {
            return '<td class="text-center text-muted">—</td>';
        }
        return '<td class="text-center">' +
            '<input type="number" min="0" class="form-control form-control-sm text-center o-ma-tran mx-auto" style="max-width:80px"' +
            ' data-danh-muc="' + (h.danhMucId == null ? "" : h.danhMucId) + '" data-muc-do="' + (mucDo == null ? "" : mucDo) + '"' +
            ' data-co="' + co + '" value="' + (daNhap[k] || "") + '"' +
            ' aria-label="' + escapeHtml(h.ten) + '" />' +
            '<div class="small text-muted">có ' + co + '</div></td>';
    }

    function ve(res) {
        if (res.hang.length === 0) {
            $khung.html('<div class="alert alert-warning mb-0">Môn này chưa có câu hỏi dùng được cho loại đề đã chọn.</div>');
            capNhat();
            return;
        }
        var dau = '<tr><th class="bg-primary text-white-50">Chủ đề</th>' +
            res.mucDos.map(function (m) {
                return '<th class="text-center"><span class="badge text-bg-' + escapeHtml(m.mau) + '">' + escapeHtml(m.ten) + '</span></th>';
            }).join("") +
            '<th class="text-center bg-light">Bất kỳ</th><th class="text-center bg-light">Tổng chọn</th></tr>';
        var than = res.hang.map(function (h) {
            var thutLe = h.cap > 1 ? " ".repeat((h.cap - 1) * 4) + "└ " : "";
            var dam = h.danhMucId == null ? ' class="table-secondary"' : "";
            return "<tr" + dam + "><td>" + thutLe + escapeHtml(h.ten) + ' <span class="small text-muted">(' + h.tongCo + " câu)</span></td>" +
                res.mucDos.map(function (m, i) { return o(h, m.id, h.co[i]); }).join("") +
                o(h, null, h.tongCo) +
                '<td class="text-center fw-semibold tong-hang">0</td></tr>';
        }).join("");
        $khung.html('<table class="table table-bordered align-middle mb-0"><thead>' + dau + "</thead><tbody>" + than + "</tbody></table>");
        capNhat();
    }

    function tai() {
        var mon = $monHoc.val();
        var lan = ++lanTai;
        if (!mon || mon === "0") {
            $khung.html('<div class="text-muted">Chọn môn học để hiện ma trận.</div>');
            capNhat();
            return;
        }
        $khung.html('<div class="text-muted">Đang tải...</div>');
        $.getJSON("/Admin/DeThi/MaTran", { monHocId: mon, loaiDe: $loaiDe.val() })
            .done(function (res) {
                if (lan === lanTai) { // bỏ kết quả của lần chọn cũ
                    ve(res);
                }
            })
            .fail(function () {
                $khung.html('<div class="text-danger">Không tải được ma trận đề.</div>');
            });
    }

    function soCua(el) {
        return Math.max(0, parseInt(el.value, 10) || 0);
    }

    function capNhat() {
        var tong = 0;
        $khung.find("tbody tr").each(function () {
            var hang = 0;
            $(this).find(".o-ma-tran").each(function () {
                var n = soCua(this);
                hang += n;
                $(this).toggleClass("is-invalid", n > +this.dataset.co);
            });
            $(this).find(".tong-hang").text(hang);
            tong += hang;
        });
        var diem = parseFloat($("#TongDiem").val()) || 0;
        var chiTiet = tong > 0 && $("#CachChiaDiem").val() === "Deu" ? " · khoảng " + (Math.round(diem / tong * 100) / 100) + " điểm/câu" : "";
        $("#tongMaTran").text(tong === 0 ? "Chưa chọn câu nào" : "Mỗi đề " + tong + " câu" + chiTiet);
    }

    $khung.on("input change", ".o-ma-tran", function () {
        daNhap[khoa(this.dataset.danhMuc || null, this.dataset.mucDo || null)] = soCua(this);
        capNhat();
    });
    $monHoc.on("change", function () {
        daNhap = {}; // chủ đề của môn cũ không dùng được nữa
        tai();
    });
    $loaiDe.on("change", tai);
    $("#TongDiem, #CachChiaDiem").on("input change", capNhat);

    $form.on("submit", function (e) {
        var chon = $khung.find(".o-ma-tran").filter(function () { return soCua(this) > 0; }).toArray();
        if (chon.length === 0) {
            e.preventDefault();
            toastr.error("Vui lòng nhập số câu cần rút vào ma trận đề");
            return;
        }
        $("#oAn").html(chon.map(function (el, i) {
            var ten = 'name="O[' + i + '].';
            return (el.dataset.danhMuc ? '<input type="hidden" ' + ten + 'DanhMucId" value="' + el.dataset.danhMuc + '" />' : "") +
                (el.dataset.mucDo ? '<input type="hidden" ' + ten + 'MucDo" value="' + el.dataset.mucDo + '" />' : "") +
                '<input type="hidden" ' + ten + 'SoCau" value="' + soCua(el) + '" />';
        }).join(""));
    });

    tai();
});
