// Trang Người dùng online: tải lại phần số liệu mỗi 30 giây
(function () {
    const khung = document.getElementById('noi-dung-online');
    const canhBao = document.getElementById('canh-bao-online');
    if (!khung) {
        return;
    }

    async function capNhat() {
        // Tab đang ẩn thì không tải
        if (document.hidden) {
            return;
        }
        try {
            const phanHoi = await fetch(khung.dataset.url, { cache: 'no-store' });
            // Bị chuyển hướng: hết phiên đăng nhập hoặc mất quyền, tải lại cả trang
            if (phanHoi.redirected) {
                window.location.reload();
                return;
            }
            if (!phanHoi.ok) {
                throw new Error(phanHoi.status);
            }
            khung.innerHTML = await phanHoi.text();
            canhBao.classList.add('d-none');
        } catch (loi) {
            canhBao.classList.remove('d-none');
        }
    }

    setInterval(capNhat, 30000);
    // Quay lại tab thì cập nhật ngay
    document.addEventListener('visibilitychange', capNhat);
})();
