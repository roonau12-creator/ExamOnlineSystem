// Thao tác của giám thị (nhắc nhở, đình chỉ, cho thi tiếp, cộng giờ): dùng ở trang theo dõi và trang nhật ký
window.giamSat = (function () {
    var cacViec = {
        CanhBao: { ten: "Gửi nhắc nhở", chu: "Nội dung nhắc (thí sinh sẽ thấy)", nut: "Gửi", mau: "btn-warning",
            ghiChu: "Hiện trên trang làm bài trong khoảng 15 giây.", mau_chu: "Đề nghị bạn tập trung làm bài, không trao đổi với người khác." },
        DinhChi: { ten: "Đình chỉ bài thi", chu: "Lý do đình chỉ (thí sinh sẽ thấy)", nut: "Đình chỉ", mau: "btn-danger",
            ghiChu: "Bài bị khóa ngay, phần đã lưu vẫn được chấm. Thí sinh không được thi tiếp trừ khi bạn mở lại." },
        ChoThiTiep: { ten: "Cho thi tiếp", chu: "Lý do mở lại bài", nut: "Mở lại bài", mau: "btn-success",
            ghiChu: "Hủy đình chỉ, thí sinh làm tiếp đúng bài đó và được tính lại số lần cảnh báo rời tab.",
            phut: "Số phút bù (gợi ý: thời gian bài bị khóa)", phutTu: 0 },
        CongGio: { ten: "Cộng thêm giờ", chu: "Lý do cộng giờ (thí sinh sẽ thấy)", nut: "Cộng giờ", mau: "btn-primary",
            ghiChu: "Giờ cộng thêm được tính cả khi vượt giờ đóng của lịch thi.", phut: "Số phút cộng thêm", phutTu: 1 }
    };
    var viec = null;
    var xong = function () { };

    var mo = function (ma, lanThiId, thiSinh, phutGoiY) {
        var v = cacViec[ma];
        viec = ma;
        $("#hopThaoTacTen").text(v.ten);
        $("#frmThaoTac [name=lanThiId]").val(lanThiId);
        $("#ttThiSinh").text(thiSinh);
        $("#ttGhiChu").text(v.ghiChu);
        $("#ttNhomPhut").toggleClass("d-none", !v.phut);
        $("#ttNhanPhut").text(v.phut || "");
        $("#ttPhut").prop({ disabled: !v.phut, required: !!v.phut, min: v.phutTu || 0 }).val(v.phut ? (phutGoiY || (v.phutTu ? 10 : 0)) : "");
        $("#ttNhanChu").text(v.chu);
        $("#ttChu").val(v.mau_chu || "");
        $("#ttGui").text(v.nut).attr("class", "btn " + v.mau).prop("disabled", false);
        bootstrap.Modal.getOrCreateInstance("#hopThaoTac").show();
    };

    $(function () {
        $("#frmThaoTac").on("submit", function (e) {
            e.preventDefault();
            var chu = $("#ttChu").val();
            var du = $(this).serializeArray();
            du.push({ name: viec === "CanhBao" ? "noiDung" : "lyDo", value: chu });
            $("#ttGui").prop("disabled", true);
            $.ajax({ url: "/Admin/GiamSat/" + viec, type: "POST", data: $.param(du) })
                .done(function (res) {
                    if (!res || !res.success) {
                        toastr.error((res && res.message) || "Không thực hiện được");
                        $("#ttGui").prop("disabled", false);
                        return;
                    }
                    bootstrap.Modal.getOrCreateInstance("#hopThaoTac").hide();
                    toastr.success(res.message);
                    xong();
                })
                .fail(function (xhr) {
                    toastr.error(xhr.status === 401 ? "Phiên đăng nhập đã hết, hãy tải lại trang." : "Không gửi được yêu cầu, hãy thử lại.");
                    $("#ttGui").prop("disabled", false);
                });
        });
    });

    return {
        mo: mo,
        khiXong: function (f) { xong = f; }
    };
})();
