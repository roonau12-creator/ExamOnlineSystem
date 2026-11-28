// Giám sát trên trang làm bài (chạy sau lambai.js): gửi tín hiệu kết nối, nhận lời nhắc / giờ cộng thêm /
// đình chỉ từ giám thị, báo sự kiện bất thường, giữ toàn màn hình và chụp ảnh webcam nếu kỳ thi yêu cầu.
// Chỉ ghi nhận và báo: không việc nào ở đây tự đình chỉ thí sinh.
$(function () {
    var $trang = $("#trangLamBai");
    var lamBai = window.lamBai;
    if (!$trang.length || !lamBai) {
        return;
    }

    var lanThiId = parseInt($trang.data("lan-thi-id"), 10);
    var token = $('#frmNopBai input[name="__RequestVerificationToken"]').val();
    var chanSaoChep = $trang.data("chan-sao-chep") === true;
    var CHU_KY = 15000;

    // Mã của trình duyệt này: máy chủ so giữa các tín hiệu để biết bài được mở ở nơi khác
    var maNgauNhien = function () {
        return Date.now().toString(36) + "-" + Math.random().toString(36).slice(2, 12);
    };
    var thietBi = maNgauNhien();
    try {
        thietBi = localStorage.getItem("lb-thiet-bi") || thietBi;
        localStorage.setItem("lb-thiet-bi", thietBi);
    } catch (e) { /* không dùng được localStorage: mã chỉ giữ trong lần mở trang này */ }

    var camera = 0; // 0: chưa rõ, 1: đang bật, 2: không bật được

    // ===== Tín hiệu =====
    var dangGui = false;
    var daXem = [];          // lời nhắc đã bấm xem, chờ báo máy chủ
    var daHien = {};         // lời nhắc đã đưa vào hàng đợi hiển thị
    var hangNhac = [];
    var dangNhac = false;

    var hienNhac = function () {
        if (dangNhac || !hangNhac.length || lamBai.daDong()) {
            return;
        }
        dangNhac = true;
        var n = hangNhac[0];
        Swal.fire({
            title: n.laCanhBao ? "Giám thị nhắc nhở" : "Thông báo từ giám thị",
            text: n.noiDung,
            icon: n.laCanhBao ? "warning" : "info",
            allowOutsideClick: false,
            confirmButtonText: "Tôi đã hiểu"
        }).then(function (kq) {
            dangNhac = false;
            // Bị hộp thoại khác đè mất thì hiện lại, không tính là đã xem
            if (kq.isConfirmed) {
                hangNhac.shift();
                daXem.push(n.id);
                guiTinHieu();
            }
            setTimeout(hienNhac, 1000);
        });
    };

    var nhan = function (res) {
        if (res.trangThai !== 0) {
            if (!lamBai.daDong()) {
                if (res.trangThai === 3) {
                    lamBai.khoa("Bạn đã bị đình chỉ thi", res.lyDoDinhChi || "Bài thi đã bị khóa.");
                } else {
                    lamBai.khoa("Bài thi đã đóng", res.trangThai === 2
                        ? "Đã hết giờ làm bài, bài của bạn được nộp tự động."
                        : "Bài này đã được nộp, có thể từ một cửa sổ hoặc thiết bị khác.");
                }
            }
            return;
        }
        lamBai.capNhatGio(res.conLaiGiay);
        res.thongBao.forEach(function (n) {
            if (!daHien[n.id]) {
                daHien[n.id] = true;
                hangNhac.push(n);
            }
        });
        hienNhac();
    };

    var guiTinHieu = function () {
        if (dangGui) {
            return;
        }
        dangGui = true;
        var gui = daXem.slice();
        $.ajax({
            url: "/Customer/LamBai/TinHieu/" + lanThiId,
            type: "POST",
            timeout: 10000,
            traditional: true,
            data: { thietBi: thietBi, camera: camera, daXem: gui, __RequestVerificationToken: token },
            success: function (res) {
                if (!res || !res.success) {
                    return;
                }
                daXem = daXem.filter(function (id) { return gui.indexOf(id) < 0; });
                nhan(res);
                guiSuKienCho();
            },
            error: function (xhr) {
                if (xhr.status === 401) {
                    lamBai.hetPhien();
                }
                // Mất mạng: không cần làm gì, máy chủ thấy tín hiệu ngừng và tự ghi nhận
            },
            complete: function () {
                dangGui = false;
            }
        });
    };

    // ===== Sự kiện bất thường =====
    var lanGui = {};       // mã -> lúc gửi gần nhất
    var suKienCho = [];    // chưa gửi được (mất mạng)

    var guiSuKienCho = function () {
        var ds = suKienCho.splice(0);
        ds.forEach(guiSuKien);
    };

    var guiSuKien = function (ma) {
        $.ajax({
            url: "/Customer/LamBai/SuKien/" + lanThiId,
            type: "POST",
            timeout: 10000,
            data: { ma: ma, __RequestVerificationToken: token },
            error: function () {
                if (suKienCho.length < 20) {
                    suKienCho.push(ma);
                }
            }
        });
    };

    var suKien = function (ma) {
        if (lamBai.daDong() || Date.now() - (lanGui[ma] || 0) < 10000) {
            return;
        }
        lanGui[ma] = Date.now();
        guiSuKien(ma);
    };

    // Rời cửa sổ (chuyển sang ứng dụng khác, bấm sang cửa sổ đặt bên cạnh): trang vẫn hiển thị nên
    // "visibilitychange" không chạy. Chờ một chút để bỏ qua việc mất tiêu điểm trong chớp mắt
    var dangXinCamera = false;
    $(window).on("blur", function () {
        setTimeout(function () {
            if (!document.hasFocus() && document.visibilityState === "visible" &&
                !lamBai.dangRoiTrang() && !dangXinCamera && !lamBai.daDong()) {
                suKien("roi-cua-so");
                chupAnh(2);
            }
        }, 1500);
    });

    document.addEventListener("visibilitychange", function () {
        if (document.visibilityState === "visible") {
            guiTinHieu();
        } else if (!lamBai.kiemTraTab && !lamBai.dangRoiTrang()) {
            // Kỳ thi có kiểm tra rời tab thì lambai.js đã báo máy chủ
            suKien("roi-cua-so");
        }
    });

    var theoDoi = { copy: "sao-chep", cut: "sao-chep", paste: "dan" };
    if (chanSaoChep) {
        theoDoi.contextmenu = "chuot-phai";
    }
    Object.keys(theoDoi).forEach(function (loai) {
        document.addEventListener(loai, function () { suKien(theoDoi[loai]); }, true);
    });

    // ===== Toàn màn hình =====
    var $nen = $("#lbToanManHinh");
    if ($trang.data("toan-man-hinh") === true) {
        var goc = document.documentElement;
        if (!goc.requestFullscreen || !document.fullscreenEnabled) {
            // Vd Safari trên iPhone: không chặn thí sinh, chỉ báo giám thị
            suKien("khong-toan-man-hinh");
        } else {
            $nen.toggleClass("d-none", !!document.fullscreenElement);
            $("#btnToanManHinh").on("click", function () {
                goc.requestFullscreen().catch(function () {
                    toastr.warning("Trình duyệt chưa cho vào toàn màn hình, hãy bấm lại.");
                });
            });
            document.addEventListener("fullscreenchange", function () {
                if (document.fullscreenElement) {
                    $nen.addClass("d-none");
                } else if (!lamBai.daDong() && !lamBai.dangRoiTrang()) {
                    suKien("thoat-toan-man-hinh");
                    chupAnh(2);
                    $nen.removeClass("d-none");
                }
            });
        }
    }

    // ===== Webcam =====
    var coWebcam = $trang.data("webcam") === true;
    var chuKyChup = (parseInt($trang.data("phut-chup"), 10) || 3) * 60000;
    var video = document.getElementById("lbVideo");
    var luong = null;
    var lanChupCuoi = 0;
    var lanChupDinhKy = 0;

    var datCamera = function (trangThai, chu) {
        camera = trangThai;
        var bat = trangThai === 1;
        $("#lbCameraChu").toggleClass("text-success", bat).toggleClass("text-danger", !bat).removeClass("text-muted")
            .html('<i class="bi ' + (bat ? "bi-camera-video-fill" : "bi-camera-video-off") + '"></i> ')
            .append(document.createTextNode(chu));
        $("#btnBatCamera").toggleClass("d-none", bat);
        guiTinHieu();
    };

    var chupAnh = function (lyDo) {
        if (!coWebcam || camera !== 1 || !video.videoWidth || lamBai.daDong() || Date.now() - lanChupCuoi < 9000) {
            return;
        }
        lanChupCuoi = Date.now();
        if (lyDo !== 2) {
            lanChupDinhKy = lanChupCuoi;
        }
        var khung = document.createElement("canvas");
        khung.width = 320;
        khung.height = Math.round(320 * video.videoHeight / video.videoWidth);
        khung.getContext("2d").drawImage(video, 0, 0, khung.width, khung.height);
        khung.toBlob(function (anh) {
            if (!anh) {
                return;
            }
            var form = new FormData();
            form.append("anh", anh, "webcam.jpg");
            form.append("lyDo", lyDo);
            form.append("__RequestVerificationToken", token);
            $.ajax({
                url: "/Customer/LamBai/AnhGiamSat/" + lanThiId,
                type: "POST",
                data: form,
                processData: false,
                contentType: false,
                timeout: 15000
            });
        }, "image/jpeg", 0.6);
    };

    var batCamera = function () {
        if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            datCamera(2, "Trình duyệt không cho dùng camera (cần HTTPS)");
            return;
        }
        dangXinCamera = true;
        navigator.mediaDevices.getUserMedia({ video: { width: { ideal: 320 }, height: { ideal: 240 } }, audio: false })
            .then(function (s) {
                luong = s;
                s.getVideoTracks()[0].onended = function () {
                    datCamera(2, "Camera đã bị tắt");
                };
                video.onloadeddata = function () {
                    datCamera(1, "Camera đang bật");
                    // Chờ camera chỉnh sáng rồi chụp ảnh đầu tiên
                    setTimeout(function () { chupAnh(0); }, 1500);
                };
                video.srcObject = s;
            })
            .catch(function () {
                datCamera(2, "Chưa bật được camera");
                toastr.warning("Chưa bật được camera. Giám thị được báo; hãy cho phép dùng camera rồi bấm \"Bật lại camera\".");
            })
            .finally(function () {
                setTimeout(function () { dangXinCamera = false; }, 2000);
            });
    };

    $trang.on("lb:vi-pham", function () { chupAnh(2); });
    $("#btnBatCamera").on("click", function () {
        if (luong) {
            luong.getTracks().forEach(function (t) { t.stop(); });
        }
        batCamera();
    });

    // ===== Nhịp =====
    var nhip = function () {
        if (coWebcam && camera === 1) {
            if (!luong || luong.getVideoTracks()[0].readyState !== "live") {
                datCamera(2, "Camera đã bị tắt");
            } else if (Date.now() - lanChupDinhKy >= chuKyChup - 1000) {
                chupAnh(1);
            }
        }
        guiTinHieu();
    };

    // Đồng hồ trong Web Worker không bị trình duyệt làm chậm khi tab nằm nền, nên không bị tưởng là mất kết nối
    try {
        var tho = new Worker(URL.createObjectURL(new Blob(
            ["setInterval(function () { postMessage(0); }, " + CHU_KY + ");"], { type: "text/javascript" })));
        tho.onmessage = nhip;
    } catch (e) {
        setInterval(nhip, CHU_KY);
    }
    $(window).on("online", guiTinHieu);

    if (coWebcam) {
        batCamera();
    }
    guiTinHieu();
});
