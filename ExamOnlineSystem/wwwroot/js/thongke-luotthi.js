// Thống kê số lượt thi: DataTable trên bảng dựng sẵn (biểu đồ dùng thongke-truycap.js)
$(function () {
    $("#tblLichThiLuotThi").DataTable({
        // Giữ thứ tự máy chủ đã sắp: nhiều lượt thi trước
        order: [],
        pageLength: 10,
        lengthMenu: [10, 25, 50, 100],
        language: {
            search: "Tìm kiếm:",
            lengthMenu: "Hiển thị _MENU_ dòng",
            info: "Hiển thị _START_ - _END_ trong tổng số _TOTAL_ lịch thi",
            infoEmpty: "Không có dữ liệu",
            infoFiltered: "(lọc từ _MAX_ lịch thi)",
            zeroRecords: "Không tìm thấy lịch thi phù hợp",
            emptyTable: "Chưa có lượt thi nào trong khoảng thời gian này",
            paginate: { first: "Đầu", last: "Cuối", next: "Sau", previous: "Trước" }
        }
    });
});
