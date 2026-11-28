// Biểu đồ đường hai chuỗi theo kỳ, dùng cho Admin > Thống kê > Lượt truy cập, Sinh viên đăng nhập và Số lượt thi.
// Dữ liệu do view nhúng vào #du-lieu-truy-cap; tên hai đường đổi được bằng data-ten-luot / data-ten-khach.
(function () {
    const nguon = document.getElementById('du-lieu-truy-cap');
    const canvas = document.getElementById('bieu-do-truy-cap');
    if (!nguon || !canvas) {
        return;
    }
    const mocs = JSON.parse(nguon.textContent);

    // Dòng phụ dưới trục X (tháng / năm) chỉ ghi khi đổi so với mốc trước
    const nhanTruc = mocs.map(function (m, i) {
        const doiNhanPhu = m.nhanPhu && (i === 0 || mocs[i - 1].nhanPhu !== m.nhanPhu);
        return doiNhanPhu ? [m.nhan, m.nhanPhu] : m.nhan;
    });

    // Hai đường khác nhau cả màu lẫn hình điểm để không chỉ phân biệt bằng màu
    function duong(ten, giaTri, mau, hinhDiem) {
        return {
            label: ten,
            data: giaTri,
            borderColor: mau,
            backgroundColor: mau,
            borderWidth: 2,
            pointStyle: hinhDiem,
            pointRadius: 4,
            pointHoverRadius: 6,
            // Điểm có giá trị 0 nằm trên trục vẫn hiện trọn
            clip: false
        };
    }

    // Vạch dọc tại mốc đang trỏ
    const vachDoc = {
        id: 'vachDoc',
        beforeDatasetsDraw: function (chart) {
            const dangChon = chart.tooltip ? chart.tooltip.getActiveElements() : [];
            if (!dangChon.length) {
                return;
            }
            const x = dangChon[0].element.x;
            const ctx = chart.ctx;
            ctx.save();
            ctx.beginPath();
            ctx.moveTo(x, chart.chartArea.top);
            ctx.lineTo(x, chart.chartArea.bottom);
            ctx.lineWidth = 1;
            ctx.strokeStyle = 'rgba(0, 0, 0, .25)';
            ctx.stroke();
            ctx.restore();
        }
    };

    new Chart(canvas, {
        type: 'line',
        data: {
            labels: nhanTruc,
            datasets: [
                duong(canvas.dataset.tenLuot || 'Lượt truy cập', mocs.map(m => m.soLuot), '#0d6efd', 'circle'),
                duong(canvas.dataset.tenKhach || 'Khách (IP khác nhau)', mocs.map(m => m.soKhach), '#fd7e14', 'rectRot')
            ]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            locale: 'vi-VN',
            // Trỏ vào bất kỳ đâu trong cột của một mốc là xem được cả hai số
            interaction: { mode: 'index', intersect: false },
            plugins: {
                legend: { position: 'top', align: 'start', labels: { usePointStyle: true, boxWidth: 8, boxHeight: 8 } },
                tooltip: {
                    usePointStyle: true,
                    callbacks: {
                        title: items => mocs[items[0].dataIndex].nhanDayDu
                    }
                }
            },
            scales: {
                x: { grid: { display: false }, ticks: { maxRotation: 0 } },
                y: { beginAtZero: true, ticks: { precision: 0 }, grid: { color: 'rgba(0, 0, 0, .07)' } }
            }
        },
        plugins: [vachDoc]
    });
})();
