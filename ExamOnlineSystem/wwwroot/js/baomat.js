// Trang bảo mật: DataTable trên các bảng dựng sẵn, hỏi lại trước khi chặn / gỡ chặn
$(function () {
    // data-ten: danh từ cho mỗi dòng của bảng, dùng trong các câu thông báo
    $("table[data-ten]").each(function () {
        const tenDong = this.dataset.ten;
        $(this).DataTable({
            // Giữ thứ tự máy chủ đã sắp
            order: [],
            pageLength: 25,
            lengthMenu: [10, 25, 50, 100],
            language: {
                search: "Tìm kiếm:",
                lengthMenu: "Hiển thị _MENU_ dòng",
                info: "Hiển thị _START_ - _END_ trong tổng số _TOTAL_ " + tenDong,
                infoEmpty: "Không có dữ liệu",
                infoFiltered: "(lọc từ _MAX_ " + tenDong + ")",
                zeroRecords: "Không tìm thấy " + tenDong + " phù hợp",
                emptyTable: "Chưa có dữ liệu",
                paginate: { first: "Đầu", last: "Cuối", next: "Sau", previous: "Trước" }
            }
        });
    });

    // Gắn ở document vì DataTable gỡ các dòng ngoài trang hiện tại khỏi DOM
    $(document).on("submit", "form[data-hoi]", function (e) {
        e.preventDefault();
        const form = this;
        Swal.fire({
            title: form.dataset.hoi,
            icon: "warning",
            showCancelButton: true,
            confirmButtonText: form.dataset.nut,
            cancelButtonText: "Hủy"
        }).then(function (ketQua) {
            if (ketQua.isConfirmed) {
                // submit() của form không phát lại sự kiện submit
                form.submit();
            }
        });
    });
});
