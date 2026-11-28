// Danh sách IP truy cập: DataTable trên các bảng dựng sẵn
$(function () {
    // tenDong: danh từ cho mỗi dòng của bảng, dùng trong các câu thông báo
    function taoBang(chon, tenDong, oTim) {
        $(chon).DataTable({
            // Giữ thứ tự máy chủ đã sắp: mới nhất trước
            order: [],
            pageLength: 25,
            lengthMenu: [10, 25, 50, 100],
            language: {
                search: oTim,
                lengthMenu: "Hiển thị _MENU_ dòng",
                info: "Hiển thị _START_ - _END_ trong tổng số _TOTAL_ " + tenDong,
                infoEmpty: "Không có dữ liệu",
                infoFiltered: "(lọc từ _MAX_ " + tenDong + ")",
                zeroRecords: "Không tìm thấy " + tenDong + " phù hợp",
                emptyTable: "Chưa có lượt truy cập nào trong khoảng thời gian này",
                paginate: { first: "Đầu", last: "Cuối", next: "Sau", previous: "Trước" }
            }
        });
    }

    taoBang("#tblDiaChiIp", "địa chỉ IP", "Tìm kiếm IP:");
    taoBang("#tblIpTheoNgay", "ngày", "Tìm kiếm:");
});
