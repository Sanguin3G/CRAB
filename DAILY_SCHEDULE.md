# Lịch làm việc theo Ngày/Giờ — 30 Ngày

> Historical schedule baseline. For implemented functionality and current
> milestone status, see `docs/PROJECT_STATUS.md`.

Stack không bắt buộc cụ thể — chọn **1 trong 3**: Java (Spring Boot), .NET (ASP.NET Core), hoặc Python (FastAPI). Các bước, mốc output không đổi theo ngôn ngữ; chỉ khác ở tên framework khi code. RAG tự xây (chunking, embedding, vector DB, retrieval) và giao tiếp với LLM provider đều qua HTTP/SQL chuẩn nên dùng chung cho cả 3 lựa chọn — **không dùng nền tảng RAG có sẵn (Dify)**.

30 ngày dưới đây là **giai đoạn xây dựng**. Lịch rehearsal + demo chính thức nằm **ngoài phạm vi tháng này**, xem mục "Lịch Demo" ở cuối file.

## Khung giờ mẫu (áp dụng mỗi ngày làm việc, Thứ 2 - Thứ 6)

| Giờ | Hoạt động |
|---|---|
| 09:00 - 09:15 | Daily stand-up: hôm qua đã làm gì, hôm nay làm gì, có blocker không |
| 09:15 - 11:30 | Deep work block 1 — task chính trong ngày (xem bảng theo ngày bên dưới) |
| 11:30 - 12:00 | Commit code, viết note tiến độ, code review (nếu làm nhóm) |
| 12:00 - 13:30 | Nghỉ trưa |
| 13:30 - 15:30 | Deep work block 2 — tiếp tục task chính hoặc task phụ |
| 15:30 - 15:45 | Nghỉ ngắn |
| 15:45 - 17:00 | Testing / fix bug / viết tài liệu cho phần vừa code |
| 17:00 - 17:30 | Wrap-up: cập nhật task board, push code, ghi lại vấn đề tồn đọng cho hôm sau |

Thứ 7/Chủ nhật: buffer tự do — dùng để bù tiến độ trễ, đọc thêm tài liệu, hoặc nghỉ nếu đã bắt kịp kế hoạch.

---

## Tuần 1 — Foundation & API Integration + Basic Chat

| Ngày | Task chính (block 1+2) | Testing/Docs (block 3) |
|---|---|---|
| 1 | Cài đặt môi trường (JDK/.NET SDK/Python), Docker, Postman. Đọc CRM Sandbox API docs, test bằng Postman. | Tạo repo GitHub, dựng khung thư mục theo `docs/repo-structure.md` |
| 2 | Scaffold project backend (Spring Boot / ASP.NET Core / FastAPI). Cấu hình HTTP client gọi CRM API. | Viết `.env.example`, cấu hình CORS ban đầu |
| 3 | Viết `CrmConnector`: hàm gọi `GET /customers` | Unit test cho `/customers` (mock server) |
| 4 | Viết `CrmConnector`: hàm gọi `GET /opportunities`, `GET /interactions` | Unit test 2 endpoint còn lại |
| 5 | Dựng chat UI tối giản (input + hiển thị tin nhắn) | Nối UI với endpoint `POST /chat` (chưa có logic, trả echo) |
| 6 | Logic `/chat`: parse lệnh dạng "show customer 123" → gọi CRM API → trả JSON format đơn giản | Test luồng E2E: Browser → Backend → CRM API → Backend → Browser |
| 7 | Buffer + setup CI (GitHub Actions build/test) | Review nội bộ Tuần 1 (không cần demo chính thức) |

## Tuần 2 — RAG Engine tự xây + LLM Gateway + Grounded Generation

| Ngày | Task chính (block 1+2) | Testing/Docs (block 3) |
|---|---|---|
| 8 | Dựng `vector-db` (pgvector) qua `docker-compose` trong `vectorstore/` | Kiểm tra kết nối tới `vector-db` từ backend |
| 9 | Viết pipeline **chunking**: cắt product KB + 200 mẫu email + 150 script thành đoạn 300-800 token, có overlap | Test chunking với vài file mẫu, kiểm tra không cắt giữa câu |
| 10 | Viết module **embedding**: gọi API embedding của LLM provider cho từng chunk | Test embedding trả về vector đúng chiều, lưu thử vào `vector-db` |
| 11 | Viết hàm **retrieval**: embed câu hỏi, tìm top-k đoạn gần nhất (cosine/L2 similarity) | Test retrieval trả về đúng đoạn liên quan cho vài câu hỏi mẫu |
| 12 | Viết module `LlmGateway`: gọi thẳng LLM provider (OpenAI/Anthropic/Google), ghi audit log request/response/timestamp/user | Test audit log ghi đủ, không rò rỉ dữ liệu ra ngoài log không cần thiết |
| 13 | Ghép luồng grounded generation: `/chat` → CRM API + retrieval từ vector DB → build prompt kèm context → gửi LLM Gateway | Viết system prompt ràng buộc ("chỉ trả lời dựa trên context, nếu không có nói không biết") |
| 14 | Hoàn thiện hiển thị câu trả lời kèm trích nguồn trên UI, fix case hallucination phát hiện được | Test với 5-10 câu hỏi mẫu, ghi nhận accuracy sơ bộ |

## Tuần 3 — MCP Context Manager + Advanced Generation

| Ngày | Task chính (block 1+2) | Testing/Docs (block 3) |
|---|---|---|
| 15 | Thiết kế schema state cho `ContextManager` (session_id, current_customer_id, last_opportunity_id...) | Chọn nơi lưu: in-memory map (POC) hoặc Redis |
| 16 | Code `ContextManager`: lưu/đọc/cập nhật state sau mỗi turn hội thoại | Unit test context lưu đúng qua nhiều lượt |
| 17 | Tích hợp `ContextManager` vào Orchestrator: dùng context để tự điền tham số khi gọi CRM API | Test kịch bản "xem KH 123" → "cơ hội của anh ấy?" |
| 18 | Test chuyển ngữ cảnh giữa 3 module (customer → opportunity → interaction) | Fix bug context bị "quên" hoặc nhầm khách hàng |
| 19 | Advanced generation: kết hợp retrieval (email/script mẫu) + CRM data + context → sinh nội dung | Test soạn email follow-up cho 1 cơ hội cụ thể |
| 20 | Thêm UI: hiển thị bản nháp kèm nút "Gửi"/"Chỉnh sửa" (chỉ RM xác nhận mới POST thật) | Test luồng xác nhận, đảm bảo không tự động gửi khi chưa duyệt |
| 21 | Buffer, fix bug tồn đọng | Review nội bộ giữa kỳ (không cần demo chính thức) |

## Tuần 4 — Testing, Security, Docs, Chuẩn bị nộp bài

| Ngày | Task chính (block 1+2) | Testing/Docs (block 3) |
|---|---|---|
| 22 | Chạy 10 ca đầu trong bộ 20 test case chuẩn, ghi nhận kết quả | Phân loại lỗi: sai do CRM connector / do retrieval / do prompt / do context |
| 23 | Chạy 10 ca còn lại, tính accuracy tổng, fix bug ưu tiên cao | Đo thời gian phản hồi (≤5s đơn giản, ≤15s phức tạp) |
| 24 | Rà soát mã hóa dữ liệu (TLS, encrypt at rest cho chat history) | Kiểm tra không log dữ liệu nhạy cảm sai chỗ |
| 25 | Rà soát audit log đầy đủ cho 100% lệnh gọi LLM/API | Viết và test thử Rollback Plan (tắt Agent, kiểm tra CRM gốc không ảnh hưởng) |
| 26 | Viết Architecture Documentation + Integration Proposal | Review chéo tài liệu |
| 27 | Hoàn thiện README, API docs (Swagger/OpenAPI) | Dọn dẹp code, xóa code chết, kiểm tra `.gitignore` không lọt secret |
| 28 | Viết kịch bản demo (`docs/demo-script.md`) theo Knowledge Checklist | Chuẩn bị slide executive summary 30s |
| 29 | Đóng gói bản build cuối, kiểm tra checklist nộp bài trong `docs/repo-structure.md` | Chạy lại toàn bộ 20 test case lần cuối |
| 30 | Final commit, tag `v1.0`, push GitHub | Ghi chú bàn giao: những gì đã xong, những gì còn rủi ro, để chuẩn bị rehearsal |

**Kết thúc Ngày 30: dự án đã hoàn chỉnh và nộp code lên GitHub — chưa demo.**

---

## Lịch Demo (sau khi kết thúc 30 ngày)

Rehearsal và demo chính thức được tách riêng khỏi giai đoạn xây dựng, để có thời gian ôn tập/chỉnh sửa mà không bị áp lực deadline code chồng lấn.

### Ngày 31 — Rehearsal nội bộ (30-45 phút)

| Thời gian | Nội dung |
|---|---|
| 09:00 - 09:20 | Dry-run full demo có bấm giờ (Q&A grounded → chuyển ngữ cảnh 3 module → soạn email/script → xem audit log) |
| 09:20 - 09:35 | Trình bày thử Executive Summary + kiến trúc, tự đánh giá theo Knowledge Checklist trong `docs/hackathon.md` |
| 09:35 - 09:45 | Liệt kê điểm cần chỉnh sửa (kịch bản, timing, câu trả lời Q&A dự kiến) |

### Ngày 32 — Chỉnh sửa sau rehearsal

- Sửa các điểm phát hiện ở Ngày 31 (kịch bản demo, slide, bug nhỏ nếu có)
- Chuẩn bị bản dự phòng offline/video quay màn hình phòng khi API/mạng lỗi giữa chừng

### Ngày 33 — Demo chính thức

| Thời gian | Nội dung |
|---|---|
| 08:30 - 09:00 | Setup thiết bị, kiểm tra kết nối mạng, mở sẵn CRM Sandbox + ứng dụng, chuẩn bị dữ liệu demo |
| 09:00 - 09:15 | Dry-run cuối cùng (không có ban giám khảo) |
| 09:15 - 09:30 | **Executive Summary**: vấn đề, nguyên nhân gốc, giải pháp, tác động — trình bày 2-3 phút, còn lại là buffer |
| 09:30 - 09:50 | **Live demo**: (1) Q&A grounded có trích nguồn, (2) chuyển ngữ cảnh qua 3 module, (3) soạn email/script tự động, (4) cho xem audit log |
| 09:50 - 10:05 | Trình bày kiến trúc (Frontend / Backend: Orchestrator, MCP, LLM Gateway, RAG Engine, CRM Connector / External Services) và kết quả đo được so với Success Criteria |
| 10:05 - 10:20 | Q&A với ban giám khảo |
| 10:20 - 10:30 | Buffer dự phòng sự cố kỹ thuật |
