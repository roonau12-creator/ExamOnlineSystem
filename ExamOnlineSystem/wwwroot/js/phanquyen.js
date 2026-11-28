// Trang Phân quyền (/Admin/PhanQuyen): tự tích quyền kèm theo, hỏi lại trước khi lưu thay đổi nhạy cảm
$(function () {
    var $form = $("#frmPhanQuyen");
    if ($form.length === 0) {
        return;
    }

    function o(vaiTro, quyen) {
        return $form.find('.o-quyen[data-vai-tro="' + vaiTro + '"][data-quyen="' + quyen + '"]');
    }

    function kemTheo(el) {
        return (el.getAttribute("data-kem") || "").split(",").filter(Boolean);
    }

    $form.on("change", ".o-quyen", function () {
        var vaiTro = this.getAttribute("data-vai-tro");
        var quyen = this.getAttribute("data-quyen");
        if (this.checked) {
            kemTheo(this).forEach(function (q) { o(vaiTro, q).prop("checked", true); });
        } else {
            // Bỏ quyền nền thì bỏ luôn các quyền cần đến nó (nếu không máy chủ sẽ cấp lại)
            $form.find('.o-quyen[data-vai-tro="' + vaiTro + '"]:checked').each(function () {
                if (kemTheo(this).indexOf(quyen) >= 0) {
                    $(this).prop("checked", false);
                }
            });
        }
    });

    function xacNhan(tieuDe, noiDung, dongY) {
        return Swal.fire({
            title: tieuDe,
            text: noiDung,
            icon: "warning",
            showCancelButton: true,
            confirmButtonText: dongY,
            cancelButtonText: "Hủy",
            reverseButtons: true
        });
    }

    var daXacNhan = false;
    $form.on("submit", function (e) {
        if (daXacNhan || $form.find('.o-quyen[data-nhay-cam="true"]:checked').length === 0) {
            return;
        }
        e.preventDefault();
        xacNhan("Cấp quyền quản trị cho người dự thi?",
            "Sinh viên hoặc thí sinh đang được tích quyền quản trị. Họ có thể xem đề thi, đáp án hoặc điểm của người khác.",
            "Vẫn lưu").then(function (r) {
                if (r.isConfirmed) {
                    daXacNhan = true;
                    $form[0].submit();
                }
            });
    });

    $("#frmKhoiPhuc").on("submit", function (e) {
        e.preventDefault();
        var form = this;
        xacNhan("Khôi phục quyền mặc định?", "Mọi thay đổi phân quyền hiện tại sẽ bị thay thế.", "Khôi phục")
            .then(function (r) {
                if (r.isConfirmed) {
                    form.submit();
                }
            });
    });
});
