# Kế hoạch Đào tạo & Output — 1 Tháng

> Historical training plan. It records the original one-month learning path;
> it is not a statement of the shipped CRAB scope or current implementation.
> See `docs/PROJECT_STATUS.md` for verified product truth.

## Dự án: CRM AI Co-Pilot cho Bank A

Stack đề xuất: **Java (Spring Boot) / .NET (ASP.NET Core) / Python (FastAPI)** — chọn 1, các bước dưới đây không đổi. Backend gồm Orchestrator, MCP (Context Manager), LLM Gateway, CRM Connector và **RAG Engine tự xây** (không dùng nền tảng RAG có sẵn như Dify). **PostgreSQL** (kèm extension `pgvector` cho vector search) + Redis cho lưu trữ/session, frontend chat tối giản (React hoặc HTML+JS).

Nguyên tắc: mỗi tuần kết thúc bằng **1 output kiểm chứng được + 1 commit/PR** lên GitHub theo cấu trúc ở `docs/repo-structure.md`. Toàn bộ 30 ngày là **giai đoạn xây dựng**; lịch demo chính thức nằm **ngoài phạm vi tháng này**, xem `DAILY_SCHEDULE.md`.

---

## Tuần 1 — Foundation & API Integration + Basic Chat
*(map Step 1 + Step 2 trong Action Plan)*

| Ngày | Việc cần làm |
|---|---|
| 1-2 | Cài môi trường (JDK/.NET SDK/Python), Docker, Postman. Khởi tạo repo GitHub theo cấu trúc chuẩn. Đọc kỹ CRM Sandbox API docs, test bằng Postman. |
| 3-4 | Scaffold backend project. Viết `CrmConnector` service gọi `GET /customers`, `/opportunities`, `/interactions`. Unit test (mock server). |
| 5-6 | Chat UI tối giản. Endpoint `POST /chat`: RM gõ "show customer 123" → gọi CRM API → trả JSON format đơn giản lên UI. Đảm bảo luồng Browser → Backend → CRM API → Backend → Browser chạy trơn tru. |
| 7 | Review nội bộ luồng cơ bản. Setup CI (GitHub Actions: build + test). |

**Output tuần 1:** Backend chạy được, gọi thành công 3 endpoint CRM, chat UI cơ bản hoạt động, CI xanh.

---

## Tuần 2 — RAG Engine tự xây + LLM Gateway + Grounded Generation
*(map Step 3 + phần Vector DB của Step 5)*

| Ngày | Việc cần làm |
|---|---|
| 8-9 | Dựng `vector-db` (pgvector qua `docker-compose`, xem `vectorstore/`). Viết pipeline **chunking** (300-800 token, overlap) cho product knowledge base + 200 mẫu email + 150 call script. |
| 10-11 | Viết module **embedding**: gọi API embedding của LLM provider (OpenAI/Anthropic/Google) cho từng chunk, lưu vector vào `vector-db`. Viết hàm **retrieval** (top-k similarity search). |
| 12-13 | Xây module `LlmGateway`: gọi thẳng LLM provider (không qua nền tảng trung gian), ghi audit log cho **mọi** lệnh gọi (request, response, timestamp, user) vào DB. Ghép luồng grounded generation: RM hỏi → CRM API lấy data + retrieval từ vector DB → build prompt kèm context → gửi LLM → trả lời kèm trích nguồn. |
| 14 | Viết system prompt ràng buộc (chỉ trả lời dựa trên context, trả lời "không biết" nếu thiếu). Test với các câu hỏi mẫu, đo độ chính xác, ghi nhận case hallucination còn sót. |

**Output tuần 2:** RAG Engine tự xây chạy được (chunking → embedding → vector DB → retrieval), `LlmGateway` có audit log đầy đủ, demo Q&A "grounded" kèm trích nguồn.

---

## Tuần 3 — MCP Context Manager + Advanced Generation
*(map Step 4 + phần còn lại của Step 5)*

| Ngày | Việc cần làm |
|---|---|
| 15-16 | Thiết kế & code `ContextManager` (MCP): lưu state theo `session_id` (Redis hoặc in-memory map) — `current_customer_id`, `last_opportunity_id`... |
| 17-18 | Test đa lượt: "Cho tôi xem KH 123" → "Anh ấy có cơ hội nào?" → hệ thống tự dùng context để gọi đúng API. Đảm bảo chuyển ngữ cảnh mượt giữa **≥ 3 module** (customer/opportunity/interaction) — đúng Success Criteria #3. |
| 19-20 | Advanced generation — soạn email/script: kết hợp kết quả retrieval từ RAG Engine (email/script mẫu) + CRM data + context hiện tại → sinh nội dung cá nhân hóa. UI hiển thị bản nháp + nút "Gửi"/"Chỉnh sửa" (chỉ RM xác nhận mới thực sự POST). |
| 21 | Buffer + review nội bộ full flow, ghi nhận feedback để chỉnh sửa. |

**Output tuần 3:** MCP hoạt động xuyên suốt 3 module, tính năng soạn email/script tự động chạy end-to-end.

---

## Tuần 4 — Testing, Security, Docs, Chuẩn bị nộp bài
*(map Step 6)*

| Ngày | Việc cần làm |
|---|---|
| 22-23 | Chạy toàn bộ 20 ca test chuẩn. Đo: Accuracy ≥ 85%, giảm ≥ 50% thời gian soạn thảo, seamlessness ≥ 3 module. Fix bug phát hiện. |
| 24-25 | Security & Compliance: mã hóa dữ liệu (TLS, encrypt at rest cho chat history), rà soát audit log đầy đủ, kiểm thử Rollback Plan (tắt Agent, CRM gốc không bị ảnh hưởng). |
| 26-27 | Documentation: Architecture Doc, Integration Proposal, README cài đặt/chạy, API docs (OpenAPI/Swagger). |
| 28-29 | Viết kịch bản demo (dựa theo Knowledge Checklist trong `hackathon.md`), chuẩn bị slide executive summary 30s. |
| 30 | Final commit, tag release `v1.0`, push GitHub, nộp bài. **Không demo trong ngày này** — rehearsal và demo chính thức dời sang sau khi kết thúc tháng, xem `DAILY_SCHEDULE.md`. |

**Output tuần 4:** Repo hoàn chỉnh, pass 20 test case, docs đầy đủ, sẵn sàng cho rehearsal/demo ở giai đoạn kế tiếp.

---

## Bảng tổng hợp Success Criteria cần đạt cuối tháng

| Tiêu chí | Mục tiêu | Đo ở tuần |
|---|---|---|
| Accuracy | ≥ 85% trên 20 test case | Tuần 4 |
| Efficiency | Giảm ≥ 50% thời gian soạn thảo | Tuần 3-4 |
| Seamlessness | Chuyển ngữ cảnh giữa ≥ 3 module CRM | Tuần 3 |
| Security & Audit log | 100% lệnh gọi LLM/API được ghi log | Tuần 2-4 |
| Performance | ≤ 5s câu hỏi đơn giản, ≤ 15s tác vụ phức tạp | Tuần 4 |
