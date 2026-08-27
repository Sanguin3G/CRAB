> Historical source brief. This Vietnamese brief records the original
> challenge framing and targets; it is not current implementation or
> measurement truth. See `PROJECT_STATUS.md` and `evaluation.md` for the
> shipped prototype and verified results.

### Executive Summary

**Vấn đề:** Relationship Manager (RM) của Bank A đang lãng phí 2-3 giờ/ngày (tương đương 25-37% thời gian làm việc) cho các tác vụ thủ công trong CRM như tra cứu thông tin và soạn thảo giao tiếp. Điều này làm giảm hiệu suất bán hàng và khả năng xây dựng mối quan hệ sâu sắc với khách hàng.

**Nguyên nhân gốc:** Thiết kế của hệ thống CRM hiện tại ưu tiên việc lưu trữ và tổng hợp dữ liệu (system of record) hơn là tối ưu hóa quy trình làm việc của người dùng (system of intelligence). Gánh nặng nhận thức để chuyển đổi dữ liệu thành hành động đang đặt hoàn toàn lên vai RM.

**Giải pháp đề xuất:** Xây dựng một AI Agent (Co-Pilot) tích hợp vào CRM, sử dụng ngôn ngữ tự nhiên tiếng Việt để tự động hóa các tác vụ lặp lại. Điểm khác biệt kỹ thuật cốt lõi là việc ứng dụng Model Context Protocol (MCP) để duy trì và chuyển đổi ngữ cảnh liền mạch giữa các module CRM khác nhau (khách hàng, cơ hội, chiến dịch), giúp Agent có thể thực hiện các cuộc hội thoại phức tạp, đa nhiệm.

**Tác động kinh doanh:** Giải pháp thành công sẽ giúp giải phóng ít nhất 50% thời gian cho các tác vụ thủ công, cho phép RM tập trung vào hoạt động tạo ra doanh thu, tăng tỷ lệ chuyển đổi, cải thiện trải nghiệm khách hàng và tăng sự hài lòng trong công việc của nhân viên.

**Rủi ro chính:** Thách thức kỹ thuật trong việc triển khai MCP hiệu quả, đảm bảo độ chính xác và an toàn của LLM, và khả năng tích hợp sâu vào hệ thống CRM hiện có.

---

### **GIAI ĐOẠN 1 - DIAGNOSIS - HIỂU VẤN ĐỀ**

# Problem Statement
Đề bài yêu cầu xây dựng một AI Agent hoạt động như một trợ lý ảo (Co-Pilot) cho Relationship Manager (RM) của Bank A. Agent này phải được tích hợp vào hệ thống CRM hiện có, sử dụng giao diện chat bằng tiếng Việt tự nhiên để tự động hóa các công việc thủ công, lặp đi lặp lại như: tra cứu thông tin khách hàng, soạn thảo email/kịch bản gọi điện, và gợi ý các hành động tiếp theo. Yêu cầu kỹ thuật đặc biệt là phải sử dụng "Model Context Protocol" (MCP) để duy trì ngữ cảnh xuyên suốt cuộc hội thoại, ngay cả khi RM chuyển đổi giữa các module khác nhau của CRM (ví dụ: từ hồ sơ khách hàng sang cơ hội bán hàng).

# Technical Problem
1.  **Natural Language Understanding (NLU) & Generation (NLG) in Vietnamese:** Agent phải hiểu chính xác các yêu cầu bằng tiếng Việt, bao gồm cả các thuật ngữ nghiệp vụ ngân hàng và từ viết tắt (KH, RM, ĐNCV), đồng thời tạo ra các nội dung (email, script) cá nhân hóa, chuyên nghiệp và phù hợp với ngữ cảnh.
2.  **Context Management (MCP):** Làm thế nào để thiết kế và triển khai một hệ thống (MCP Server) có khả năng quản lý, duy trì và chuyển đổi trạng thái (context) của cuộc hội thoại một cách liền mạch? Ví dụ, khi RM hỏi về "cơ hội bán bảo hiểm cho anh An" ngay sau khi xem "lịch sử giao dịch của anh An", Agent phải tự động hiểu "anh An" là khách hàng đang được đề cập và chuyển ngữ cảnh sang module "Opportunity" mà không cần RM phải nhắc lại.
3.  **Real-time API Integration:** Tích hợp sâu và hiệu quả với CRM Sandbox API, có khả năng gọi đồng thời hoặc tuần tự nhiều endpoint (e.g., `/customers`, `/interactions`, `/opportunities`) để tổng hợp thông tin và đưa ra câu trả lời toàn diện, có nguồn gốc rõ ràng.
4.  **Grounded Generation & Factual Accuracy:** Đảm bảo các câu trả lời và nội dung do LLM tạo ra phải dựa hoàn toàn vào dữ liệu lấy từ CRM API (grounded), tránh "ảo giác" (hallucination). Yêu cầu độ chính xác >= 85%.
5.  **Security & Compliance:** Hệ thống phải tuân thủ nghiêm ngặt các quy định về bảo mật của ngành ngân hàng và luật pháp Việt Nam (Nghị định 13/2023, Luật An ninh mạng), bao gồm việc mã hóa dữ liệu, ghi lại nhật ký (audit log) cho mọi lệnh gọi LLM, và không làm lộ lọt thông tin nhạy cảm.
6.  **Performance:** Phản hồi của Agent phải đủ nhanh để không làm gián đoạn quy trình làm việc của RM (<= 5 giây cho câu hỏi đơn giản, <= 15 giây cho tác vụ phức tạp).

# Business Problem
1.  **Inefficiency & High Operational Cost:** Mỗi RM lãng phí từ 2-3 giờ làm việc mỗi ngày cho các công việc thủ công, không tạo ra doanh thu trực tiếp. Với một đội ngũ lớn, đây là một chi phí vận hành khổng lồ và là sự lãng phí nguồn nhân lực chất lượng cao.
2.  **Lost Revenue Opportunities:** Thời gian RM dành cho các tác vụ hành chính là thời gian họ không thể dành cho việc tư vấn, bán hàng và xây dựng mối quan hệ với khách hàng. Điều này trực tiếp dẫn đến việc bỏ lỡ các cơ hội bán chéo, bán thêm và giảm tỷ lệ chuyển đổi.
3.  **Inconsistent Customer Experience:** Việc soạn thảo giao tiếp thủ công có thể dẫn đến chất lượng không đồng đều giữa các RM, ảnh hưởng đến hình ảnh thương hiệu và trải nghiệm của khách hàng.
4.  **Scalability Issues:** Khi số lượng khách hàng tăng lên, gánh nặng hành chính cho mỗi RM cũng tăng theo, khiến mô hình hoạt động hiện tại khó có thể mở rộng một cách hiệu quả.
5.  **Competitive Disadvantage:** Các đối thủ cạnh tranh có thể đã hoặc đang áp dụng công nghệ AI để tăng hiệu suất. Việc không đổi mới sẽ khiến Bank A tụt hậu.

# Observed Symptoms
*   Relationship Manager (RM) phải xử lý 50-80 khách hàng mỗi ngày.
*   Mất 2-3 giờ mỗi ca làm việc cho việc tìm kiếm thông tin và soạn thảo thủ công.
*   RM không có đủ thời gian để tập trung vào các hoạt động cốt lõi là bán hàng và xây dựng quan hệ.

# Available Evidence
*   **Problem Brief Document:** Mô tả chi tiết bối cảnh, vấn đề, yêu cầu kỹ thuật, tiêu chí đánh giá.
*   **API Documentation:** Sự tồn tại của CRM Sandbox API với kiến trúc API-first là bằng chứng cho thấy nền tảng kỹ thuật đã sẵn sàng cho việc tích hợp.
*   **Provided Datasets:** 10,000 bản ghi tương tác, 200 mẫu email, 150 kịch bản gọi điện, và cơ sở kiến thức sản phẩm là những bằng chứng cụ thể về dữ liệu có sẵn để huấn luyện và đánh giá hệ thống.
*   **Market Analysis:** Các giải pháp hiện có (Salesforce, Microsoft) không phù hợp do chi phí, thiếu hỗ trợ tiếng Việt chuyên sâu và khả năng tích hợp.

# Unknown Information
*   **Model Context Protocol (MCP) Specification:** Đề bài đề cập đến MCP như một khái niệm cốt lõi nhưng không cung cấp một định nghĩa kỹ thuật hay đặc tả chi tiết. Đây là một khái niệm hay một tiêu chuẩn công nghiệp? Demo của Anthropic là nguồn tham khảo duy nhất, nhưng việc triển khai cụ thể cho Bank A cần được làm rõ.
*   **CRM API Performance & Schema:** Latency thực tế của Sandbox API là bao nhiêu? Cấu trúc (schema) chi tiết của các đối tượng JSON trả về từ các endpoint (customer, opportunity, interaction) là gì?
*   **RM's Current Workflow Pain Points:** Ngoài việc mất thời gian, những khó khăn cụ thể nào khác mà RM gặp phải khi sử dụng CRM hiện tại? Giao diện khó sử dụng? Phải click quá nhiều bước?
*   **Business Logic Complexity:** Các quy tắc nghiệp vụ đằng sau việc gợi ý "sản phẩm phù hợp" là gì? Mức độ phức tạp của logic này sẽ ảnh hưởng trực tiếp đến độ khó của việc lập trình cho Agent.

---

### **GIAI ĐOẠN 2 - SYSTEM UNDERSTANDING - HIỂU HỆ THỐNG**

# System Architecture
Hệ thống AI Agent được đề xuất sẽ bao gồm 3 thành phần chính, hoạt động như một lớp thông minh (intelligence layer) nằm giữa người dùng (RM) và hệ thống CRM lõi.

1.  **Frontend (AI Agent UI):**
    *   Là một giao diện chat dựa trên web (web-based), nơi RM tương tác với Agent bằng ngôn ngữ tự nhiên.
    *   Thành phần này chịu trách nhiệm gửi yêu cầu của người dùng đến Backend và hiển thị kết quả trả về.

2.  **Backend (AI Agent Server):**
    *   **Orchestrator/Agent Logic:** Là bộ não của hệ thống. Nhận yêu cầu từ Frontend, phân tích ý định (intent) của người dùng, và quyết định hành động cần thực hiện (ví dụ: gọi CRM API, gọi LLM).
    *   **MCP Server (Context Manager):** Một thành phần con chuyên biệt trong backend, chịu trách nhiệm lưu trữ, cập nhật và truy xuất ngữ cảnh của cuộc hội thoại (ví dụ: `customer_id` hiện tại, `opportunity_id` đang thảo luận). Đây là "bộ nhớ ngắn hạn" của Agent.
    *   **LLM Gateway/Proxy:** Quản lý tất cả các lệnh gọi đến Large Language Models (LLMs). Nó chịu trách nhiệm về việc tạo prompt, gửi yêu cầu, nhận kết quả, và quan trọng là ghi lại audit log cho mục đích bảo mật và tuân thủ.
    *   **CRM API Connectors:** Các module chịu trách nhiệm giao tiếp với Bank A CRM Sandbox API, xử lý việc xác thực, gửi yêu cầu và phân tích cú pháp (parse) dữ liệu JSON trả về.

3.  **Data Sources & External Services:**
    *   **Bank A CRM API:** Là nguồn chân lý (source of truth) duy nhất cho tất cả dữ liệu liên quan đến khách hàng, sản phẩm, và tương tác.
    *   **Large Language Model (LLM) Provider:** Dịch vụ bên ngoài (OpenAI, Anthropic, Google) cung cấp khả năng xử lý ngôn ngữ tự nhiên.
    *   **Vector Database (Optional but recommended):** Để lưu trữ và truy vấn thông tin từ Product Knowledge Base hoặc các mẫu email/script, giúp tìm kiếm thông tin liên quan (RAG - Retrieval-Augmented Generation) một cách hiệu quả.

# Data Flow
Một luồng xử lý điển hình cho yêu cầu "Soạn email nhắc gia hạn cho các khách hàng có sổ tiết kiệm đáo hạn tuần này":

1.  **RM Input:** RM gõ câu lệnh vào giao diện chat.
2.  **Intent Recognition:** Orchestrator phân tích câu lệnh, xác định ý định là "tìm khách hàng" (với điều kiện "sổ tiết kiệm đáo hạn tuần này") và "soạn email" (với mục đích "nhắc gia hạn").
3.  **Context Check (MCP):** MCP kiểm tra xem có ngữ cảnh nào trước đó không. Trong trường hợp này, đây là một yêu cầu mới.
4.  **API Call (Data Retrieval):** Orchestrator kích hoạt CRM Connector để gọi đến endpoint `GET /customers` với các tham số lọc phù hợp (ví dụ: `?product_type=savings&due_date_range=this_week`).
5.  **Data Processing:** CRM API trả về một danh sách các đối tượng khách hàng dưới dạng JSON.
6.  **Context Update (MCP):** MCP lưu danh sách `customer_ids` này vào trạng thái hiện tại của cuộc hội thoại.
7.  **LLM Call (Content Generation):**
    *   Orchestrator lặp qua từng khách hàng trong danh sách.
    *   Với mỗi khách hàng, nó tạo một prompt chi tiết gửi đến LLM Gateway. Prompt này bao gồm:
        *   **Instruction:** "Hãy soạn một email chuyên nghiệp..."
        *   **Context Data:** Thông tin chi tiết của khách hàng (tên, sản phẩm, số tiền, ngày đáo hạn) lấy từ API.
        *   **Knowledge (RAG):** Một vài mẫu email nhắc hạn tương tự được truy xuất từ Vector DB (nếu có).
    *   LLM tạo ra nội dung email cá nhân hóa.
8.  **Response Aggregation:** Orchestrator tổng hợp các email đã soạn và định dạng lại thành một câu trả lời mạch lạc cho RM, có thể kèm theo các nút hành động ("Gửi", "Chỉnh sửa").
9.  **Display to RM:** Frontend hiển thị danh sách khách hàng và các email nháp cho RM.

# Processing Points
*   **Điểm tạo dữ liệu:** Dữ liệu gốc được tạo ra trong hệ thống CRM của Bank A thông qua các hoạt động hàng ngày của RM.
*   **Điểm biến đổi dữ liệu:**
    *   **Backend Server:** Dữ liệu JSON thô từ CRM API được biến đổi thành ngôn ngữ tự nhiên, dễ hiểu cho RM.
    *   **LLM:** Biến đổi các chỉ thị và dữ liệu ngữ cảnh thành các nội dung sáng tạo (email, script).
*   **Điểm lọc dữ liệu:** Khi gọi CRM API, các tham số truy vấn (query parameters) hoạt động như một bộ lọc để chỉ lấy về dữ liệu liên quan.
*   **Điểm đồng bộ dữ liệu:** Không có điểm đồng bộ phức tạp. Hệ thống hoạt động theo thời gian thực, luôn lấy dữ liệu mới nhất từ CRM API.

# Potential Failure Points
1.  **MCP Failure:** Agent "quên" hoặc hiểu sai ngữ cảnh, dẫn đến câu trả lời không liên quan hoặc sai. Ví dụ: RM hỏi về "anh An" nhưng Agent lại lấy thông tin của "chị An" từ cuộc hội thoại trước đó.
2.  **LLM Hallucination:** LLM tự bịa ra thông tin không có trong dữ liệu CRM được cung cấp, vi phạm yêu cầu về tính chính xác và có nguồn gốc.
3.  **API Latency/Failure:** CRM Sandbox API phản hồi chậm hoặc bị lỗi, khiến Agent không thể truy xuất dữ liệu và phục vụ RM.
4.  **Incorrect Intent Recognition:** Agent hiểu sai ý định của RM, dẫn đến hành động sai. Ví dụ: RM muốn "ghi chú lại cuộc gọi" nhưng Agent lại hiểu thành "tạo một cuộc gọi mới".
5.  **Security Breach:** Lỗ hổng trong LLM Gateway hoặc logic của Agent có thể bị khai thác để truy cập trái phép dữ liệu khách hàng (Prompt Injection).
6.  **Data Privacy Leak:** Dữ liệu khách hàng vô tình bị ghi vào log hoặc gửi đến một dịch vụ bên thứ ba không được phép.

# Design Decisions
*   **API-First Architecture:** Bank A đã quyết định xây dựng CRM trên nền tảng API-first. Đây là một quyết định nền tảng cho phép tích hợp AI Agent một cách linh hoạt.
*   **Natural Language Interface:** Lựa chọn giao diện chat thay vì các form/button phức tạp nhằm giảm thiểu thời gian đào tạo và hạ thấp rào cản sử dụng cho RM.
*   **Stateless vs. Stateful (MCP):** Quyết định sử dụng MCP cho thấy yêu cầu về một Agent có trạng thái (stateful), có khả năng xử lý các cuộc hội thoại phức tạp, đa lượt thay vì các lệnh đơn lẻ, không trạng thái (stateless).

# Edge Cases
*   **Ambiguous Queries:** RM đưa ra yêu cầu không rõ ràng ("tìm cho tôi khách hàng tiềm năng"). Agent phải xử lý thế nào? (Nó nên đặt câu hỏi làm rõ).
*   **Conflicting Information:** Nếu RM cung cấp thông tin mâu thuẫn với dữ liệu trong CRM, Agent nên ưu tiên nguồn nào? (Luôn là CRM - a single source of truth).
*   **Permission Handling:** Nếu một RM yêu cầu thông tin về khách hàng mà họ không có quyền xem, Agent phải từ chối một cách lịch sự và an toàn.
*   **Rate Limiting:** Điều gì xảy ra khi Agent thực hiện quá nhiều lệnh gọi API và chạm đến giới hạn 100 req/min? (Cần có cơ chế xử lý lỗi và thử lại - retry mechanism).

***

### **GIAI ĐOẠN 3 - ROOT CAUSE ANALYSIS - PHÂN TÍCH NGUYÊN NHÂN GỐC**

# Investigation
Cuộc điều tra của chúng ta bắt đầu từ triệu chứng đã được quan sát: "RM mất 2-3 giờ mỗi ngày cho các công việc thủ công trong CRM". Thay vì chấp nhận đây là vấn đề, chúng ta coi nó là một dấu hiệu và truy ngược lại chuỗi nhân quả. Mục tiêu là tìm ra lý do tại sao quy trình làm việc hiện tại lại buộc các chuyên gia có kỹ năng cao phải thực hiện những công việc tốn thời gian nhưng lại có giá trị gia tăng thấp.

# 5 Whys Analysis

1.  **WHY #1: Tại sao RM mất 2-3 giờ cho các công việc thủ công?**
    *   **Trả lời:** Bởi vì họ phải tự mình thực hiện một chuỗi các hành động rời rạc cho mỗi khách hàng: (1) Mở hồ sơ khách hàng, (2) Mở lịch sử tương tác, (3) Mở danh sách cơ hội, (4) Tổng hợp thông tin trong đầu, và (5) Soạn thảo một email hoặc kịch bản gọi điện từ đầu.

2.  **WHY #2: Tại sao họ phải thực hiện các hành động rời rạc và tổng hợp thủ công?**
    *   **Trả lời:** Bởi vì hệ thống CRM hiện tại được thiết kế như một "hệ thống lưu trữ" (System of Record), không phải là một "hệ thống thông minh" (System of Intelligence). Giao diện người dùng được tối ưu hóa cho việc hiển thị dữ liệu trong các module riêng biệt (khách hàng, cơ hội, chiến dịch), chứ không phải để tổng hợp và đề xuất hành động dựa trên mối liên kết giữa các dữ liệu đó. Gánh nặng "kết nối các điểm dữ liệu" được đặt hoàn toàn lên vai người dùng.

3.  **WHY #3: Tại sao CRM lại được thiết kế như một "hệ thống lưu trữ"?**
    *   **Trả lời:** Bởi vì mục tiêu chính khi xây dựng nền tảng CRM là tạo ra một nguồn chân lý duy nhất (single source of truth), đảm bảo tính toàn vẹn và tập trung hóa dữ liệu khách hàng từ nhiều kênh khác nhau. Đây là một bước đi đúng đắn và cần thiết trong quá trình chuyển đổi số. Tuy nhiên, ưu tiên ban đầu là thu thập và cấu trúc hóa dữ liệu, chưa phải là tối ưu hóa quy trình làm việc trên lớp dữ liệu đó.

4.  **WHY #4: Tại sao việc tối ưu hóa quy trình làm việc chưa được ưu tiên?**
    *   **Trả lời:** Vì việc này đòi hỏi một lớp công nghệ phức tạp hơn, có khả năng "hiểu" được ngữ cảnh và mục đích của người dùng. Vào thời điểm xây dựng CRM, công nghệ AI và xử lý ngôn ngữ tự nhiên chưa đủ trưởng thành và dễ tiếp cận như hiện nay để có thể xây dựng một lớp thông minh hiệu quả về mặt chi phí. Do đó, việc để con người (RM) xử lý phần "thông minh" được xem là giải pháp khả thi.

5.  **WHY #5: Tại sao giải pháp "để con người xử lý" này không còn hiệu quả nữa?**
    *   **Trả lời:** Bởi vì quy mô hoạt động đã đạt đến một ngưỡng giới hạn. Khi mỗi RM phải quản lý 50-80 khách hàng mỗi ngày, tổng thời gian lãng phí do sự thiếu hiệu quả trong quy trình làm việc nhân lên và trở thành một nút thắt cổ chai lớn, trực tiếp cản trở khả năng tăng trưởng doanh thu của ngân hàng. Sự thiếu hiệu quả này không còn là một sự bất tiện nhỏ mà đã trở thành một vấn đề kinh doanh nghiêm trọng.

# Root Cause
**Nguyên nhân gốc:** Tồn tại sự **mâu thuẫn giữa thiết kế của hệ thống CRM (được tối ưu hóa như một System of Record) và nhu cầu vận hành thực tế của RM ở quy mô hiện tại (đòi hỏi một System of Intelligence).** Gánh nặng nhận thức (cognitive load) để chuyển đổi dữ liệu thô thành hành động cụ thể đang được đặt hoàn toàn lên vai người dùng cuối, dẫn đến sự thiếu hiệu quả mang tính hệ thống khi khối lượng công việc tăng cao.

# Contributing Factors
*   **Phân mảnh dữ liệu theo module:** Dữ liệu về một khách hàng bị chia cắt thành nhiều màn hình (profile, interactions, opportunities), buộc RM phải "chuyển ngữ cảnh" thủ công và tốn thời gian.
*   **Rào cản ngôn ngữ và nghiệp vụ:** Các giải pháp AI có sẵn trên thị trường không hiểu sâu về tiếng Việt và nghiệp vụ ngân hàng đặc thù của Việt Nam, khiến việc áp dụng chúng không hiệu quả.
*   **Chi phí cao:** Chi phí bản quyền của các giải pháp quốc tế quá đắt để có thể triển khai cho toàn bộ đội ngũ RM.

# Rejected Hypotheses
*   **"Vấn đề là do RM không được đào tạo kỹ."** -> Bác bỏ: Vấn đề nằm ở quy trình làm việc do hệ thống επιβάλλει, không phải do kỹ năng của cá nhân. Ngay cả RM giỏi nhất cũng sẽ bị chậm lại bởi quy trình này.
*   **"Vấn đề là do CRM chạy chậm."** -> Bác bỏ: Dù CRM có tốc độ nhanh hơn, RM vẫn phải thực hiện tuần tự các bước tìm kiếm, tổng hợp và soạn thảo thủ công. Tốc độ hệ thống chỉ là một phần nhỏ, vấn đề cốt lõi là ở thiết kế luồng công việc.

---

### **GIAI ĐOẠN 4 - GUIDING POLICY - ĐỊNH HƯỚNG GIẢI QUYẾT**

# Guiding Policy
Dựa trên phân tích nguyên nhân gốc, giải pháp không chỉ đơn thuần là một công cụ mới, mà phải là một lớp thông minh tuân thủ các nguyên tắc sau:

1.  **Lấy người dùng làm trung tâm (User-Centric):** Giải pháp phải giảm thiểu gánh nặng nhận thức cho RM. Mọi tính năng phải được thiết kế để trả lời câu hỏi "Làm thế nào để giúp RM ra quyết định và hành động nhanh hơn?".
2.  **Tăng cường, không thay thế (Augment, Don't Replace):** AI Agent là một "Co-Pilot", một trợ lý. RM phải luôn là người ra quyết định cuối cùng. Agent cung cấp bản nháp, gợi ý, và dữ liệu, nhưng RM có toàn quyền chỉnh sửa và phê duyệt.
3.  **CRM là nguồn chân lý duy nhất (CRM as the Single Source of Truth):** AI Agent không được phép có cơ sở dữ liệu riêng về thông tin khách hàng. Mọi dữ liệu phải được truy xuất trực tiếp và theo thời gian thực từ CRM API để đảm bảo tính nhất quán và chính xác.
4.  **Minh bạch và có thể kiểm chứng (Transparency & Auditability):** Mọi thông tin do Agent cung cấp phải có khả năng truy vết về nguồn gốc (ví dụ: "Thông tin này được lấy từ Lịch sử tương tác ngày X"). Mọi lệnh gọi đến LLM và API đều phải được ghi lại trong audit log.
5.  **Giao tiếp tự nhiên (Natural Language First):** Tương tác với Agent phải đơn giản như trò chuyện với một đồng nghiệp. Hạn chế tối đa việc RM phải học các câu lệnh hay cú pháp phức tạp.

# Constraints
*   **Tuân thủ pháp lý:** Giải pháp phải tuân thủ tuyệt đối Nghị định 13/2023/NĐ-CP về bảo vệ dữ liệu cá nhân và Luật An ninh mạng 2018.
*   **Bảo mật cấp ngân hàng:** Phải tuân thủ các tiêu chuẩn bảo mật nội bộ của Bank A (ví dụ: ISO 27001). Không lưu trữ lịch sử chat chưa mã hóa. Mọi kết nối phải được mã hóa.
*   **Hệ sinh thái khép kín:** Agent không được phép gọi đến bất kỳ API bên ngoài nào không nằm trong danh sách trắng (whitelist) của Bank A.
*   **Hiệu năng:** Phải đáp ứng yêu cầu về tốc độ phản hồi (<= 5s cho câu hỏi đơn giản, <= 15s cho tác vụ phức tạp) để không làm gián đoạn luồng làm việc.

# Assumptions
*   CRM Sandbox API được cung cấp phản ánh chính xác và đầy đủ về chức năng, hiệu năng và cấu trúc dữ liệu của hệ thống Production.
*   Các bộ dữ liệu mẫu (tương tác, email, script) đủ chất lượng và đại diện để xây dựng một mô hình Proof-of-Concept (POC) có ý nghĩa.
*   Các chuyên gia nghiệp vụ và kỹ thuật từ Bank A sẽ sẵn sàng hỗ trợ để làm rõ các yêu cầu và quy trình nghiệp vụ phức tạp.

# Success Criteria
Giải pháp được coi là thành công khi và chỉ khi nó đáp ứng được các tiêu chí đo lường đã được định nghĩa trong đề bài:
1.  **Độ chính xác (Accuracy):** Đạt >= 85% độ chính xác trên bộ 20 ca thử nghiệm chuẩn.
2.  **Hiệu quả (Efficiency):** Giảm >= 50% thời gian cho các tác vụ soạn thảo.
3.  **Tính liền mạch (Seamlessness):** Chuyển đổi ngữ cảnh thành công giữa ít nhất 3 module CRM khác nhau trong cùng một cuộc hội thoại.

***

### **GIAI ĐOẠN 5 - COHERENT ACTIONS - KẾ HOẠCH HÀNH ĐỘNG**

# Action Plan
Kế hoạch này được chia thành các bước logic, từ việc xây dựng nền tảng đến triển khai các tính năng phức tạp, đảm bảo một lộ trình phát triển vững chắc và có thể kiểm chứng được.

## Step 1: Foundation & API Integration
*   **Objective:** Xây dựng bộ khung (scaffolding) cho ứng dụng và thiết lập kết nối thành công, có thể xác thực với Bank A CRM Sandbox API. Đây là bước kiểm tra tính khả thi của việc kết nối.
*   **Owner:** Backend Team.
*   **Expected Result:**
    *   Một server backend đơn giản (ví dụ: FastAPI hoặc Express.js) có thể khởi chạy.
    *   Viết thành công các hàm (function) để gọi đến ít nhất 3 endpoint chính: `GET /customers`, `GET /opportunities`, `GET /interactions`.
    *   Dữ liệu trả về từ API có thể được in ra (log) một cách chính xác.
    *   Có repository trên Git, thiết lập môi trường phát triển (dev environment).
*   **Risk:** Tài liệu API không rõ ràng hoặc API key không hoạt động. -> **Mitigation:** Liên hệ ngay với chuyên gia kỹ thuật Lê Minh Trí qua Discord để được hỗ trợ.

## Step 2: Basic Chat Interface & Simple Q&A
*   **Objective:** Xây dựng giao diện chat tối thiểu và chức năng hỏi-đáp đơn giản, không cần LLM, để xác minh luồng dữ liệu end-to-end.
*   **Owner:** Frontend & Backend Team.
*   **Expected Result:**
    *   Một giao diện chat web-based cơ bản có thể gửi tin nhắn và nhận phản hồi.
    *   Khi người dùng gõ "show customer 123", backend sẽ gọi `GET /customers/123` và trả về thông tin khách hàng đã được định dạng đơn giản lên giao diện chat.
    *   Luồng dữ liệu từ trình duyệt -> backend -> CRM API -> backend -> trình duyệt hoạt động trơn tru.
*   **Risk:** Vấn đề về CORS hoặc network khi kết nối frontend với backend. -> **Mitigation:** Cấu hình đúng CORS policy trên backend server.

## Step 3: Implementing the LLM Gateway & Grounded Generation (RAG)
*   **Objective:** Tích hợp LLM vào hệ thống một cách an toàn và đảm bảo câu trả lời của nó dựa trên dữ liệu thực tế từ CRM.
*   **Owner:** AI/Backend Team.
*   **Expected Result:**
    *   Một module LLM Gateway được xây dựng, có chức năng ghi lại nhật ký (audit log) cho mỗi lần gọi đến LLM (ví dụ: OpenAI, Anthropic).
    *   Triển khai kỹ thuật Retrieval-Augmented Generation (RAG) cơ bản:
        1.  Người dùng hỏi: "Thông tin về khách hàng Nguyễn Văn An?".
        2.  Hệ thống gọi `GET /customers?name=NguyenVanAn` để lấy dữ liệu.
        3.  Hệ thống tạo một prompt: "Dựa vào dữ liệu JSON sau đây: {data_from_api}, hãy tóm tắt thông tin của khách hàng Nguyễn Văn An."
        4.  Gửi prompt này qua LLM Gateway và hiển thị kết quả.
    *   Đạt được tiêu chí "phản hồi có nguồn gốc".
*   **Risk:** LLM "ảo giác" (hallucinate) hoặc trả lời không đúng định dạng. -> **Mitigation:** Kỹ thuật Prompt Engineering cẩn thận, yêu cầu LLM trả lời dựa duy nhất vào context đã cung cấp và có thể yêu cầu output dưới dạng JSON để dễ xử lý.

## Step 4: Developing the Model Context Protocol (MCP) Server
*   **Objective:** Xây dựng trái tim của hệ thống - thành phần quản lý ngữ cảnh, cho phép Agent thực hiện các cuộc hội thoại phức tạp, đa lượt.
*   **Owner:** AI/Backend Team.
*   **Expected Result:**
    *   Một lớp (class) hoặc module `ContextManager` được tạo ra.
    *   Nó có khả năng lưu trữ trạng thái của mỗi cuộc hội thoại (ví dụ: trong một dictionary với `session_id` làm key). Trạng thái này chứa các thông tin như `current_customer_id`, `last_mentioned_opportunity_id`, v.v.
    *   Thử nghiệm kịch bản:
        1.  User: "Cho tôi xem thông tin khách hàng ID 123". -> `ContextManager` lưu `current_customer_id = 123`.
        2.  User: "Anh ấy có những cơ hội nào?". -> Hệ thống sử dụng `current_customer_id` từ context để gọi `GET /opportunities?customer_id=123`.
    *   Đạt được tiêu chí "chuyển nguyên mạch giữa các context".
*   **Risk:** Thiết kế MCP quá phức tạp hoặc không hiệu quả, khó mở rộng. -> **Mitigation:** Bắt đầu với một cấu trúc state đơn giản (key-value) và mở rộng dần khi cần thiết. Lấy cảm hứng từ demo của Anthropic nhưng điều chỉnh cho phù hợp với bài toán.

## Step 5: Advanced Generation - Email & Script Drafting
*   **Objective:** Triển khai tính năng tự động soạn thảo email và kịch bản gọi điện, giải quyết trực tiếp pain point lớn nhất của RM.
*   **Owner:** AI/Backend Team.
*   **Expected Result:**
    *   Xây dựng một hệ thống RAG nâng cao, sử dụng Vector Database (ví dụ: FAISS, ChromaDB) để index 200 mẫu email và 150 call script đã cho.
    *   Khi RM yêu cầu "soạn email follow-up cho cơ hội XYZ", hệ thống sẽ:
        1.  Lấy thông tin chi tiết về cơ hội XYZ và khách hàng liên quan từ CRM API.
        2.  Tìm kiếm trong Vector DB các mẫu email tương tự nhất.
        3.  Tạo một prompt phức tạp bao gồm: (1) Dữ liệu khách hàng, (2) Dữ liệu cơ hội, (3) Các mẫu email tương tự.
        4.  LLM sẽ tạo ra một bản nháp email cá nhân hóa và chất lượng cao.
    *   Đạt được tiêu chí "giảm >= 50% thời gian soạn thảo".
*   **Risk:** Chất lượng nội dung do LLM tạo ra không đạt yêu cầu (quá chung chung, sai văn phong). -> **Mitigation:** Cải thiện chất lượng các mẫu trong Vector DB và tinh chỉnh prompt (few-shot prompting).

## Step 6: Testing, Documentation & Final Polish
*   **Objective:** Đảm bảo hệ thống hoạt động ổn định, đáp ứng tất cả các tiêu chí và chuẩn bị đầy đủ tài liệu để trình bày.
*   **Owner:** All Team Members.
*   **Expected Result:**
    *   Hệ thống vượt qua thành công bộ 20 ca thử nghiệm do Bank A cung cấp.
    *   Hoàn thành Architecture Documentation và Integration Proposal.
    *   Source code được dọn dẹp, có README rõ ràng.
    *   Chuẩn bị kịch bản demo ấn tượng, thể hiện rõ các tính năng nổi bật.
*   **Risk:** Phát hiện lỗi nghiêm trọng vào phút chót. -> **Mitigation:** Thực hiện kiểm thử liên tục (continuous testing) sau mỗi bước, không đợi đến cuối cùng.

---

### **GIAI ĐOẠN 6 - IMPACT ANALYSIS - PHÂN TÍCH TÁC ĐỘNG**

# Current Impact
*   **Financial:** Lãng phí chi phí nhân sự tương đương 25-37% thời gian làm việc của mỗi RM cho các công việc có giá trị gia tăng thấp.
*   **Operational:** Quy trình làm việc không hiệu quả, tạo ra nút thắt cổ chai khi mở rộng quy mô kinh doanh.
*   **Employee:** RM cảm thấy quá tải với công việc hành chính, giảm sự hài lòng và động lực trong công việc, có thể dẫn đến tỷ lệ nghỉ việc cao.
*   **Customer:** Trải nghiệm khách hàng không nhất quán, thời gian phản hồi chậm do RM bận rộn với các tác vụ thủ công.

# Future Risk (If Not Addressed)
*   **Stagnation:** Không thể mở rộng đội ngũ RM hoặc danh mục khách hàng một cách hiệu quả. Chi phí vận hành sẽ tăng tuyến tính với doanh thu.
*   **Competitive Loss:** Các đối thủ nhanh nhạy hơn trong việc áp dụng AI sẽ có được lợi thế cạnh tranh về hiệu suất bán hàng và chi phí vận hành, dần chiếm lĩnh thị phần.
*   **Talent Drain:** Môi trường làm việc kém hiệu quả và công cụ lạc hậu sẽ khiến Bank A khó thu hút và giữ chân các RM tài năng.

# Expected Benefit (After Implementation)
*   **Financial:**
    *   **Tiết kiệm chi phí trực tiếp:** Giải phóng 2-3 giờ/ngày cho mỗi RM, tương đương với việc tăng năng suất của đội ngũ lên 25-37% mà không cần tuyển thêm người.
    *   **Tăng doanh thu:** RM có thêm thời gian để tập trung vào các hoạt động bán hàng, tư vấn và chăm sóc khách hàng VIP, dự kiến tăng tỷ lệ chuyển đổi và doanh số.
*   **Operational:** Quy trình làm việc được tự động hóa và thông minh hơn, cho phép ngân hàng mở rộng quy mô một cách bền vững.
*   **Employee:** Cải thiện đáng kể trải nghiệm làm việc của RM. Họ được giải phóng khỏi các công việc nhàm chán, có thể tập trung vào chuyên môn, từ đó tăng sự hài lòng và gắn bó.
*   **Customer:** Khách hàng nhận được sự chăm sóc cá nhân hóa, kịp thời và nhất quán hơn, nâng cao sự trung thành và giá trị vòng đời khách hàng (Customer Lifetime Value).

# Rollback Plan
Trong trường hợp triển khai pilot gặp sự cố nghiêm trọng, kế hoạch rút lui rất đơn giản vì AI Agent là một lớp ứng dụng riêng biệt.
1.  **Immediate Action:** Vô hiệu hóa quyền truy cập vào giao diện web của AI Agent.
2.  **Communication:** Thông báo cho 50 RM tham gia pilot về việc tạm dừng hệ thống và quay trở lại quy trình làm việc trên CRM như cũ.
3.  **Data Integrity:** Vì Agent chỉ đọc dữ liệu từ CRM (trừ các hành động như POST draft-email đã được người dùng xác nhận), không có nguy cơ làm hỏng dữ liệu gốc trong CRM. Hệ thống CRM lõi không bị ảnh hưởng.
4.  **Post-mortem:** Phân tích log và nguyên nhân sự cố để khắc phục trước khi tái triển khai.

---
Tuyệt vời. Đây là giai đoạn cuối cùng trong quy trình phân tích của chúng ta. Mục tiêu là để đảm bảo rằng bạn không chỉ có một giải pháp, mà còn thực sự làm chủ được vấn đề và có thể trình bày một cách thuyết phục.

***

### **GIAI ĐOẠN 7 - KNOWLEDGE VERIFICATION - XÁC MINH HIỂU BIẾT**

# Knowledge Checklist
Hãy sử dụng checklist này như một công cụ tự kiểm tra. Trước khi bắt đầu viết dòng code đầu tiên hoặc trình bày với ban giám khảo, hãy đảm bảo bạn có thể tự tin trả lời "Có" cho tất cả các mục dưới đây.

**[ ] Hiểu vấn đề (The "What")**
*   [ ] Bạn có thể tóm tắt vấn đề kinh doanh cốt lõi của Bank A trong một câu không? (Ví dụ: "Lãng phí năng suất của RM do quy trình làm việc thủ công trên CRM, cản trở khả năng tăng trưởng.")
*   [ ] Bạn có thể giải thích tại sao các giải pháp hiện có như Salesforce Einstein không phù hợp với Bank A không? (Gợi ý: Chi phí, ngôn ngữ, tích hợp, nghiệp vụ địa phương).
*   [ ] Bạn có thể liệt kê 3 kết quả mong đợi chính và cách đo lường chúng không? (Gợi ý: Độ chính xác, giảm thời gian, chuyển đổi ngữ cảnh).

**[ ] Hiểu nguyên nhân (The "Why")**
*   [ ] Bạn có thể giải thích tại sao vấn đề này lại tồn tại không? Nguyên nhân gốc rễ là gì? (Gợi ý: Mâu thuẫn giữa thiết kế "System of Record" của CRM và nhu cầu "System of Intelligence" của người dùng ở quy mô lớn).
*   [ ] Tại sao việc giải quyết vấn đề này lại cấp thiết vào thời điểm hiện tại? (Gợi ý: Đạt ngưỡng giới hạn về quy mô, sự trưởng thành của công nghệ AI, nền tảng API-first đã sẵn sàng).
*   [ ] Nếu không giải quyết, rủi ro lớn nhất cho Bank A là gì? (Gợi ý: Mất lợi thế cạnh tranh, chi phí vận hành tăng cao, không thể mở rộng).

**[ ] Hiểu kiến trúc (The "How - System")**
*   [ ] Bạn có thể vẽ một sơ đồ kiến trúc đơn giản gồm 3 thành phần chính của giải pháp không? (Frontend, Backend, External Services).
*   [ ] Bạn có thể chỉ ra đâu là "bộ não" của hệ thống và đâu là "bộ nhớ" của nó không? (Gợi ý: Orchestrator là bộ não, MCP Server là bộ nhớ).
*   [ ] Tại sao việc có một LLM Gateway/Proxy lại quan trọng trong môi trường ngân hàng? (Gợi ý: Bảo mật, audit log, tuân thủ).

**[ ] Hiểu luồng dữ liệu (The "How - Flow")**
*   [ ] Bạn có thể mô tả các bước mà hệ thống thực hiện khi RM đưa ra một yêu cầu phức tạp như "soạn email cho khách hàng tiềm năng nhất"?
*   [ ] "Model Context Protocol" (MCP) đóng vai trò gì trong luồng dữ liệu đó? Nó giải quyết vấn đề gì cụ thể? (Gợi ý: Duy trì trạng thái, cho phép hội thoại đa lượt, tránh việc người dùng phải lặp lại thông tin).
*   [ ] Dữ liệu khách hàng được lấy từ đâu và vào lúc nào? (Gợi ý: Luôn lấy từ CRM API theo thời gian thực).

**[ ] Hiểu giải pháp (The "Solution")**
*   [ ] Tại sao việc sử dụng RAG (Retrieval-Augmented Generation) lại quan trọng hơn là chỉ dùng LLM thuần túy? (Gợi ý: Đảm bảo tính chính xác, có nguồn gốc, tránh "ảo giác").
*   [ ] Kế hoạch hành động của bạn được chia thành các bước logic nào? Bước nào là nền tảng và rủi ro nhất? (Gợi ý: Bước 1 - Foundation & API Integration là nền tảng; Bước 4 - MCP là thách thức kỹ thuật cốt lõi).
*   [ ] Giải pháp của bạn đáp ứng các tiêu chí chấm điểm đặc thù (MCP Implementation, CRM Integration Depth) như thế nào?

**[ ] Hiểu rủi ro (The "What If")**
*   [ ] Rủi ro kỹ thuật lớn nhất của dự án là gì? (Gợi ý: LLM Hallucination, MCP Failure).
*   [ ] Kế hoạch rollback của bạn là gì nếu pilot thất bại? Tại sao nó an toàn? (Gợi ý: Vô hiệu hóa Agent, CRM lõi không bị ảnh hưởng).
*   [ ] Bạn sẽ xử lý thế nào nếu một RM đưa ra một yêu cầu mơ hồ? (Gợi ý: Agent phải đặt câu hỏi làm rõ).

**[ ] Có thể giải thích lại cho người khác**
*   [ ] Bạn đã sẵn sàng để trình bày một bản "executive summary" dài 30 giây cho CEO của Bank A chưa?
*   [ ] Bạn có thể giải thích khái niệm MCP cho một người không rành về kỹ thuật (ví dụ: chuyên gia nghiệp vụ Nguyễn Phương Linh) không? (Ví dụ: "Nó giống như trí nhớ ngắn hạn của người trợ lý, giúp anh/chị không phải nhắc lại tên khách hàng khi đang nói chuyện").
*   [ ] Bạn có tự tin trả lời các câu hỏi từ ban giám khảo về các quyết định thiết kế của mình không?
