# Tổ chức nhân sự dự án ExamOnlineSystem

## 1. Cơ cấu nhân sự

Dự án có 14 người: 2 lãnh đạo, 9 người phát triển phần mềm, 3 người kiểm thử và sản phẩm.

| Nhóm | Vị trí | Số người | Chuyên môn |
| --- | --- | :---: | --- |
| Ban lãnh đạo | CEO | 1 | Giám đốc điều hành |
| Ban lãnh đạo | CTO | 1 | Giám đốc công nghệ |
| Phát triển phần mềm | Backend Developer | 3 | ASP.NET Core MVC, C#, SQL |
| Phát triển phần mềm | Frontend Developer | 3 | HTML, CSS, Bootstrap |
| Phát triển phần mềm | Full-stack Developer | 1 | Backend và frontend |
| Phát triển phần mềm | UI/UX Designer | 1 | Giao diện và trải nghiệm người dùng |
| Phát triển phần mềm | DevOps Engineer | 1 | Triển khai và vận hành |
| Kiểm thử và sản phẩm | QA/QC Tester | 1 | Kiểm thử, đảm bảo chất lượng |
| Kiểm thử và sản phẩm | Business Analyst (BA) | 1 | Phân tích nghiệp vụ và yêu cầu |
| Kiểm thử và sản phẩm | Project Manager (PM) | 1 | Quản lý tiến độ và nguồn lực |

## 2. Sơ đồ tổ chức

Quan hệ báo cáo dưới đây là đề xuất, cần nhóm xác nhận.

```mermaid
flowchart TD
    CEO["CEO - Giám đốc điều hành"]
    CTO["CTO - Giám đốc công nghệ"]
    PM["PM - Quản lý dự án"]
    DEV["Đội phát triển phần mềm (9 người)<br/>3 Backend Developer<br/>3 Frontend Developer<br/>1 Full-stack Developer<br/>1 UI/UX Designer<br/>1 DevOps Engineer"]
    BA["1 Business Analyst"]
    QA["1 QA/QC Tester"]

    CEO --> CTO
    CEO --> PM
    CTO --> DEV
    PM --> BA
    PM --> QA
```

## 3. Phân công nhiệm vụ

Phân công dưới đây là đề xuất. Mỗi mảng chức năng được nhóm theo các controller hiện có trong mã nguồn.

### 3.1. Theo mảng chức năng

| Mảng | Chức năng | Backend | Frontend |
| --- | --- | --- | --- |
| Danh mục và người dùng | Khoa, bộ môn, môn học, học phần, lớp, lớp học phần, năm học, giáo viên, sinh viên, tài khoản, phân quyền, bảo mật | Backend 1 | Frontend 1 |
| Ngân hàng câu hỏi và đề thi | Danh mục câu hỏi, câu hỏi, đáp án, mức độ khó, đề thi, sinh đề tự động | Backend 2 | Frontend 1 |
| Tổ chức thi và làm bài | Kỳ thi, ca thi, phòng thi, lịch thi, làm bài, giám sát thi | Backend 3 | Frontend 2 |
| Kết quả và báo cáo | Chấm thi, phúc khảo, kết quả thi, thống kê, thông báo, hồ sơ | Full-stack | Frontend 3 |

### 3.2. Các vị trí làm việc xuyên suốt

| Vị trí | Nhiệm vụ |
| --- | --- |
| CEO | Định hướng, phê duyệt ngân sách và phạm vi |
| CTO | Quyết định kiến trúc, công nghệ, duyệt mã phần quan trọng |
| PM | Lập kế hoạch, theo dõi tiến độ, quản lý rủi ro |
| BA | Thu thập yêu cầu, viết đặc tả nghiệp vụ |
| QA/QC Tester | Viết kịch bản kiểm thử, kiểm thử, theo dõi lỗi |
| UI/UX Designer | Thiết kế luồng thao tác và giao diện mẫu |
| DevOps Engineer | CI/CD, môi trường triển khai, sao lưu, giám sát hệ thống |
