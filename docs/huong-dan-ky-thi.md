# Hướng dẫn tổ chức kỳ thi

**Kỳ thi** (vd "Thi cuối kỳ CSDL") có một môn và quy tắc chung. Mỗi kỳ thi gồm nhiều **ca thi** khác giờ, khác lớp.
Ca thi chính là một **Lịch thi**. Vẫn tạo được lịch thi riêng lẻ không thuộc kỳ thi nào.

## 1. Chuẩn bị đề thi

1. **Quản trị → Đề thi → Thêm đề thi**: chọn môn, thời gian làm bài, tổng điểm, chọn câu hỏi.
   Hoặc **Đề thi → Tạo đề tự động**: điền ma trận (hàng là chủ đề, cột là mức độ, ô là số câu cần rút),
   chọn số mã đề và cách chia điểm.
2. Mở chi tiết đề, bấm **Xem trước** để kiểm tra, rồi **Phát hành**. Chỉ đề đã phát hành mới dùng được cho ca thi.

## 2. Tạo kỳ thi

**Quản trị → Kỳ thi → Tạo kỳ thi**.

| Chức năng | Ô cần điền | Ghi chú |
|---|---|---|
| Tên kỳ thi | Tên kỳ thi | Bắt buộc |
| Môn thi | Môn thi | Không đổi được sau khi đã có ca thi |
| Thời gian làm bài | Thời gian làm bài (phút) | Để trống = theo đề |
| Số lượng câu hỏi | Số câu hỏi mỗi lượt thi | Để trống = toàn bộ đề. Ít hơn đề: mỗi lượt rút ngẫu nhiên |
| Tổng điểm | Tổng điểm | Để trống = theo đề. Điểm từng câu quy đổi theo tỷ lệ |
| Điểm đạt | Điểm đạt (thang 10) | Mặc định 5 |
| Số lần được thi | Số lượt được thi | 1–10, lấy điểm cao nhất |
| Trộn câu hỏi / đáp án | Hai ô tích | Mỗi lượt thi một thứ tự riêng; câu đúng/sai không trộn |
| Quy tắc thi | Rời tab, số lần cảnh báo, chặn sao chép, nội quy | Có nội quy thì thí sinh phải tích đồng ý |

## Lập lịch thi: phòng, ca, thí sinh, giám thị

**Chuẩn bị một lần** (quản trị viên, cán bộ quản lý thi):

- **Quản trị → Phòng thi**: mã phòng, tên, địa điểm, sức chứa. Phòng đã gắn lịch thì không xóa được, bỏ ô
  **Đang sử dụng** để ngừng dùng.
- **Quản trị → Ca thi**: các khung giờ trong ngày. Có sẵn Ca 1–4, sửa theo trường của bạn.

**Lập lịch** (**Lịch thi → Tạo lịch thi**):

1. Chọn đề, **Ngày thi** và **Ca thi** (giờ bắt đầu, kết thúc tự điền; vẫn sửa tay được).
2. Chọn lớp và phòng (phòng không bắt buộc). Tổng sức chứa phải đủ cho số sinh viên.
3. Bấm **Tạo và công bố**, hoặc **Lưu nháp** nếu chưa muốn sinh viên thấy.

Hệ thống chặn trùng giờ của lớp, phòng, giám thị và thí sinh được thêm riêng. Số báo danh được đánh theo lớp,
mã sinh viên và xếp lần lượt vào các phòng.

**Trang chi tiết lịch thi**:

| Việc | Cách làm |
|---|---|
| Thêm thí sinh (thi lại, học ghép) | Nhập mã sinh viên → **Thêm thí sinh**; nhận số báo danh kế tiếp và phòng còn chỗ |
| Loại thí sinh không đủ điều kiện | Nút bớt ở cuối dòng, ghi lý do; thêm lại ở mục **Đã loại khỏi danh sách** |
| Đánh lại số báo danh | **Chia phòng và đánh số báo danh**, tùy chọn chia đều các phòng |
| Giám thị theo phòng | Mục **Giám thị**: tích người, chọn phòng, **Lưu giám thị** |
| In danh sách | **Xuất danh sách thi**: Excel mỗi phòng một trang, có cột ký tên |

**Trạng thái**

| Trạng thái | Ý nghĩa |
|---|---|
| Nháp | Sinh viên chưa thấy. Bấm **Công bố** khi sẵn sàng |
| Sắp diễn ra / Đang diễn ra / Đã kết thúc | Đã công bố, tính theo giờ |
| Đã hủy | Sinh viên thấy kèm lý do, không vào thi được. **Khôi phục** sẽ đưa về nháp |

Đã có người vào thi thì không hủy, không chuyển về nháp và không chia lại phòng.

## 3. Thêm ca thi

1. Ở trang chi tiết kỳ thi, bấm **Thêm ca thi**.
2. Chọn **đề** (chỉ hiện đề đúng môn), **giờ bắt đầu**, **giờ kết thúc**, **lớp**.
3. Nếu cần, đặt **mật khẩu vào thi** cho riêng ca này.
4. Bấm tạo. Lặp lại cho các ca khác.

Khung giờ phải dài ít nhất bằng thời gian làm bài, và một lớp không được trùng giờ giữa hai ca.

Phân công giám thị: mở chi tiết ca thi, mục **Giám thị** (tài khoản phải có vai trò Giám thị).

## 4. Chỉnh sửa và xóa

| Việc | Cách làm | Giới hạn |
|---|---|---|
| Sửa quy tắc chung | Chi tiết kỳ thi → **Sửa** | Chỉ áp dụng cho ca **chưa** diễn ra |
| Sửa giờ, lớp, đề của ca | Chi tiết ca → **Sửa** | Ca đang diễn ra chỉ đổi tên, ghi chú, kéo dài giờ, mật khẩu |
| Xóa ca thi | Chi tiết ca → **Xóa** | Chỉ ca chưa diễn ra |
| Xóa kỳ thi | Chi tiết kỳ thi → **Xóa** | Phải xóa hết ca thi trước |

Giảng viên chỉ sửa được kỳ thi và ca thi của mình; quản trị viên và cán bộ quản lý thi sửa được tất cả.

## 5. Thí sinh vào thi

1. Đăng nhập → **Lịch thi** → chọn ca → **Vào thi**.
2. Kiểm tra thông tin, nhập mật khẩu (nếu có), tích đồng ý quy định, bấm **Bắt đầu làm bài**.
3. Trong lúc làm bài:
   - Câu trả lời **tự lưu**. Mất mạng thì trang báo "Chưa lưu", tự gửi lại khi có mạng; đừng đóng trình duyệt
     khi còn câu chưa lưu.
   - Chuyển câu bằng **bảng câu hỏi**, hoặc chọn **Từng câu** rồi dùng **Câu trước / Câu sau**.
   - Lọc **Đã trả lời / Chưa trả lời / Đánh dấu**. Dấu đánh dấu chỉ lưu trên máy đang làm bài.
4. Bấm **Nộp bài**. Hết giờ bài **tự nộp**, kể cả khi đã đóng trình duyệt (máy chủ nộp sau chưa tới một phút,
   gồm các câu đã lưu).

## Giám sát thi

**Cấu hình** (ở kỳ thi hoặc lịch thi, khóa khi đã diễn ra như các quy tắc khác):

| Ô | Tác dụng |
|---|---|
| Kiểm tra việc mở / chuyển sang tab khác | Cảnh báo rồi **tự đình chỉ** khi quá số lần cho phép |
| Yêu cầu làm bài toàn màn hình | Thoát ra thì ghi nhận, không tự đình chỉ |
| Giám sát qua webcam, chụp ảnh mỗi N phút | Thí sinh phải đồng ý; chụp khi vào thi, định kỳ và khi có vi phạm |

**Theo dõi**: **Quản trị → Giám sát thi** → chọn lịch → **Theo dõi** (tự làm mới 5 giây).

- Trạng thái từng thí sinh: chưa vào, đang làm, **mất kết nối**, đã nộp, hết giờ, đình chỉ; số câu đã trả lời,
  giờ còn lại, giờ đăng nhập, IP, trình duyệt, ảnh mới nhất.
- Cảnh báo vi phạm mới hiện thông báo góc màn hình và trong danh sách bên dưới.
- Nút nhật ký ở cuối dòng: **lịch sử thao tác**, ảnh webcam, 20 lần đăng nhập gần nhất.

**Được ghi nhận**: rời tab, rời cửa sổ, thoát toàn màn hình, sao chép / dán / chuột phải, đổi IP, mở bài trên
trình duyệt hay thiết bị khác, mất kết nối (im lặng quá 45 giây), camera không bật được. Trừ **rời tab** theo quy
tắc ở trên, các sự kiện khác **chỉ ghi và báo**, giám thị quyết định.

**Thao tác của giám thị**

| Việc | Ghi chú |
|---|---|
| Gửi nhắc nhở | Thí sinh thấy trong khoảng 15 giây; nhật ký ghi lúc thí sinh bấm đã xem |
| Cộng thêm giờ | Bắt buộc ghi lý do; được tính cả khi vượt giờ đóng lịch thi; tối đa 600 phút một lượt |
| Đình chỉ | Bắt buộc ghi lý do (thí sinh thấy); phần đã lưu vẫn được chấm |
| Cho thi tiếp | Hủy đình chỉ, bù phút; không làm được khi đã xác nhận kết quả hoặc đã chấm tay |

**Ai được làm**: quản trị viên, cán bộ quản lý thi, giảng viên phụ trách (mọi thí sinh); giám thị được phân công
(thí sinh phòng mình và thí sinh chưa xếp phòng). Người khác có quyền xem lịch chỉ xem trạng thái, không thấy IP,
đăng nhập, ảnh hay nhật ký.

**Webcam và dữ liệu cá nhân**

- Trình duyệt chỉ cho dùng camera qua **HTTPS** (hoặc `localhost`).
- Thí sinh không bật được camera vẫn làm bài; giám thị thấy "Không bật camera" và quyết định.
- Ảnh nằm ở `App_Data/AnhGiamSat` trên máy chủ, **không tự xóa**. Xóa sau khi hết cần: nút **Xóa ảnh webcam**
  trên trang theo dõi. Nhớ sao lưu thư mục này nếu cần giữ.

**Giới hạn**: đây là hạn chế và ghi vết, không chống được hoàn toàn gian lận. Thí sinh rành kỹ thuật có thể can
thiệp trình duyệt; che camera hoặc dùng thiết bị thứ hai bên ngoài thì hệ thống không biết.

## Chấm thi, xác nhận và phúc khảo

**Chấm tự động** ngay khi nộp: trắc nghiệm, đúng/sai và nhiều đáp án. Câu nhiều đáp án mặc định phải chọn đúng
hết; tích **Câu nhiều đáp án: tính điểm từng phần** ở kỳ thi hoặc ca thi thì điểm = (số ý chọn đúng − số ý chọn
sai) / số đáp án đúng × điểm câu, thấp nhất 0. Phải chọn trước khi thí sinh thi.

**Chấm tự luận**

1. Phân công giám khảo (không bắt buộc): chi tiết ca thi → **Giám khảo chấm bài**. Tài khoản cần vai trò
   **Giám khảo**. Giảng viên phụ trách, cán bộ quản lý thi và quản trị viên chấm được mà không cần phân công.
2. **Quản trị → Chấm bài** → chọn ca → **Chấm**. Nhập điểm, nhận xét, **Lưu điểm**.
3. Đổi điểm đã chấm (kể cả điểm trắc nghiệm) phải ghi lý do; mọi lần đổi nằm trong **Lịch sử điểm**.

**Xác nhận kết quả**: **Theo dõi kết quả thi** → chọn ca → **Xác nhận kết quả**. Chỉ làm được khi ca đã kết thúc,
không còn bài đang làm hay chờ chấm. Sau đó điểm bị khóa và sinh viên mới thấy điểm. Người xác nhận là giảng viên
phụ trách, cán bộ quản lý thi hoặc quản trị viên; **Hủy xác nhận** chỉ hai vai trò sau.

**Phúc khảo** (trong 7 ngày kể từ khi xác nhận, mỗi lượt thi một lần):

| Bước | Ai làm | Cách làm | Trạng thái sau đó |
|---|---|---|---|
| 1. Gửi đơn, ghi lý do | Sinh viên | Chi tiết kỳ thi → **Gửi phúc khảo lượt này** | Chờ tiếp nhận |
| 2. Tiếp nhận | Giám khảo của ca | **Quản trị → Phúc khảo** → mở đơn → **Tiếp nhận** | Đang chấm lại |
| 3. Xem lại bài, đề xuất | Người đã nhận | Sửa điểm → **Đề xuất điều chỉnh điểm** hoặc **Đề xuất giữ nguyên điểm**, ghi phản hồi | Chờ phê duyệt |
| 4. Phê duyệt | Giảng viên phụ trách, cán bộ quản lý thi, quản trị viên | **Phê duyệt**, hoặc **Trả lại** kèm lý do | Đã điều chỉnh điểm / Giữ nguyên điểm |

- Điểm chỉ đổi khi được **phê duyệt**. Người đề xuất **không tự duyệt** được, nên cần ít nhất hai người.
- Người đã nhận có thể **Trả đơn**; người phê duyệt có thể **Thu hồi** để người khác nhận.
- Sinh viên theo dõi ở menu **Phúc khảo**; không thấy đề xuất, ghi chú nội bộ hay tên người chấm.

## Xem, tra cứu và xuất kết quả

**Sinh viên** (menu **Kết quả thi**, chỉ thấy điểm sau khi được công bố):

- Điểm, **Đạt / Không đạt**, số câu đúng, sai, thời gian làm và lịch sử các lượt thi.
- **Xem bài**: điểm từng câu, lựa chọn và bài tự luận của mình, nhận xét. Không hiện đáp án đúng.
- Lọc theo môn, kết quả, ngày thi → **Xuất Excel** hoặc **Xuất PDF** bảng điểm cá nhân.

**Cán bộ**:

- **Quản trị → Tra cứu kết quả**: tìm theo mã sinh viên, họ tên, lớp, môn, đạt hay không, khoảng ngày.
  Trang hiện tối đa 500 dòng; file xuất gồm mọi dòng khớp (PDF tối đa 3000 dòng).
- Trang kết quả của một ca thi → **Excel** hoặc **PDF** bảng điểm.
- Xuất file cần quyền **Xem bài làm chi tiết, xuất bảng điểm**; giám thị chỉ tra cứu được ca mình coi.

File PDF dùng phông Arial của máy chủ (máy Linux cần cài DejaVu hoặc Liberation).

## Thống kê kết quả thi

**Quản trị → Kết quả thi** (nhóm Thống kê, cần quyền xem thống kê): tổng số thí sinh, kỳ thi, lượt thi, số bài đạt
và không đạt, điểm trung bình, tỷ lệ đạt; biểu đồ và bảng **theo khoa, theo môn học, theo kỳ thi**; lọc theo khoa,
môn, kỳ thi, ngày thi; **Xuất Excel / PDF**.

Cách đếm:

- Chỉ tính lịch thi đã công bố (không tính nháp, đã hủy).
- **Đạt / không đạt đếm theo bài thi**: mỗi sinh viên ở mỗi lịch thi một bài, lấy điểm cao nhất. Tỷ lệ đạt tính
  trên số bài có điểm.
- **Thí sinh** đếm mỗi người một lần; **lượt thi** đếm mọi lần làm bài.
- Mặc định điểm chỉ lấy từ ca **đã xác nhận kết quả**; chọn **Mọi bài có điểm** để xem sớm. Dashboard cũ vẫn tính
  mọi bài có điểm nên số có thể khác.
- **Theo khoa** là khoa của sinh viên.

## 6. Theo dõi kết quả

**Quản trị → Theo dõi kết quả thi** → chọn ca: tiến độ, điểm, tỉ lệ đạt, xem bài làm từng lượt, xuất Excel.

## Lưu ý

- Rút ngẫu nhiên số câu nghĩa là mỗi thí sinh có thể nhận bộ câu khó dễ khác nhau. Muốn công bằng, đề nên có các câu cùng mức độ.
- Đề có câu tự luận thì điểm tổng chỉ có sau khi chấm xong.
- Chặn sao chép chỉ hạn chế được phần nào, không thay được giám thị.
