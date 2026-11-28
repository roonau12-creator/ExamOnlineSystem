// Trang đã truy cập: DataTable trên bảng dựng sẵn
$(function () {
    $("#tblTrangDaTruyCap").DataTable({
        // Giữ thứ tự máy chủ đã sắp: truy cập gần nhất trước
        order: [],
        pageLength: 25,
        lengthMenu: [10, 25, 50, 100],
        language: {
            search: "Tìm kiếm:",
            lengthMenu: "Hiển thị _MENU_ dòng",
            info: "Hiển thị _START_ - _END_ trong tổng số _TOTAL_ trang",
            infoEmpty: "Không có dữ liệu",
            infoFiltered: "(lọc từ _MAX_ trang)",
            zeroRecords: "Không tìm thấy trang phù hợp",
            emptyTable: "Chưa có trang nào được truy cập trong khoảng thời gian này",
            paginate: { first: "Đầu", last: "Cuối", next: "Sau", previous: "Trước" }
        }
    });
});
