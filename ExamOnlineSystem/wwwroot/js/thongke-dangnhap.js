// Thống kê sinh viên đăng nhập: DataTable trên bảng dựng sẵn (biểu đồ dùng thongke-truycap.js)
$(function () {
    $("#tblSinhVienDangNhap").DataTable({
        // Giữ thứ tự máy chủ đã sắp: đăng nhập nhiều trước
        order: [],
        pageLength: 10,
        lengthMenu: [10, 25, 50, 100],
        language: {
            search: "Tìm kiếm:",
            lengthMenu: "Hiển thị _MENU_ dòng",
            info: "Hiển thị _START_ - _END_ trong tổng số _TOTAL_ sinh viên",
            infoEmpty: "Không có dữ liệu",
            infoFiltered: "(lọc từ _MAX_ sinh viên)",
            zeroRecords: "Không tìm thấy sinh viên phù hợp",
            emptyTable: "Chưa có sinh viên nào",
            paginate: { first: "Đầu", last: "Cuối", next: "Sau", previous: "Trước" }
        }
    });
});
