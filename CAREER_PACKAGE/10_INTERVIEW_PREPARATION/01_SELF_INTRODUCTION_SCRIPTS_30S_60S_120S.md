# Kịch Bản Giới Thiệu Bản Thân (30s, 60s & 120s — Tiếng Việt & Tiếng Anh)

*(Được thiết kế đúng 100% với thế mạnh thật của bạn: dẫn dắt câu chuyện về phía **C++ Core, DSA, Sparse-Set ECS, Toán vật lý 2D và Kiến trúc OOP**, chủ động tránh kéo người phỏng vấn vào phần UI/VFX Unity do AI hỗ trợ).*

---

## 1. Bản 30 Giây (Elevator Pitch — Khi HR hỏi nhanh hoặc gặp ở Career Fair)

### Tiếng Việt (~75 từ)
> "Em chào anh/chị, em là Cao Minh Thành, sinh viên CNTT trường PTIT và hiện là Cộng tác viên Phát triển Game tại Viện CDIT. Thế mạnh chính của em là **C++, Cấu trúc dữ liệu & Giải thuật và lập trình lõi vật lý Gameplay 2D**. Gần đây em tự xây dựng từ đầu một thư viện mô phỏng bóng chuyền C++20 theo kiến trúc Sparse-Set ECS chạy đa nền tảng và đã phát hành game **Volley Ace 2D** lên Google Play Store. Em rất mong được ứng tuyển vị trí C++ / Gameplay Programmer tại Hà Nội."

### Tiếng Anh (~70 words)
> "Hi, I'm Cao Minh Thanh, an IT student at PTIT and currently a Game Developer Collaborator at CDIT in Hanoi. My core strengths are **C++, Data Structures & Algorithms, and 2D gameplay physics**. Recently, I built an engine-agnostic C++20 Sparse-Set ECS simulation core from scratch and shipped **Volley Ace 2D** live on Google Play Store. I'm excited to apply my C++ and gameplay systems skills to your engineering team."

---

## 2. Bản 60 Giây (Chuẩn Mở Đầu Vòng Phỏng Vấn Kỹ Thuật)

### Tiếng Việt (~150 từ)
> "Em chào các anh, em là Cao Minh Thành, học CNTT tại PTIT và hiện đang làm Cộng tác viên Phát triển Game tại Viện CDIT.
> Định hướng từ đầu của em là làm sâu về **lõi Gameplay, C++ và kiến trúc hệ thống** thay vì chỉ kéo thả giao diện trên Engine. Cụ thể qua hai dự án lớn nhất của em:
> Thứ nhất là **Volley Ace 2D** — tựa game bóng chuyền 2D đã phát hành trên Google Play. Ban đầu em viết bằng C++ trên Axmol Engine, sau đó tách hẳn thành một thư viện C++20 độc lập theo kiến trúc **Sparse-Set ECS**, tách riêng `ComponentStorage` và `IntentStorage`, tự giải quỹ đạo parabol và xử lý va chạm lưới ở tốc độ `1.134 micro-giây/tick`, rồi mới xuất thư viện `.dll` và `.so` lên tầng hiển thị.
> Thứ hai là **Contrast** tại Viện CDIT — game giải đố mô phỏng quang học Vân tròn Newton, nơi em phối hợp cùng Game Designer, tự viết hoàn toàn bộ giải va chạm AABB 2D để xử lý đảo pha màu sắc và thiết kế toàn bộ kiến trúc OOP. Em rất tự tin vào nền tảng C++, DSA và toán gameplay của mình để đóng góp cho team."

### Tiếng Anh (~140 words)
> "Hello everyone, I'm Cao Minh Thanh. I study Information Technology at PTIT and work as a Game Developer Collaborator at CDIT in Hanoi.
> My main engineering interest lies in **core C++ gameplay architecture, deterministic physics, and clean OOP design**. Across my two main projects:
> First, for **Volley Ace 2D**—which is published on Google Play Store—I originally prototyped in Axmol C++ and extracted an engine-agnostic **C++20 Sparse-Set ECS core** separating persistent `ComponentStorage` from per-tick `IntentStorage`. I wrote the parabolic trajectory math, rule-based AI, and net collision solver running at 1.134 microseconds per tick, compiled to Windows `.dll` and Android `.so` plugins.
> Second, at CDIT, I programmed **Contrast** alongside a Game Designer, bypassing Unity's built-in `Physics2D` to write a custom deterministic AABB collision and overlap-escape solver and maintaining Unity 6 and Unity 2019.4 LTS compatibility."

---

## 3. Bản 120 Giây (Phỏng Vấn Chuyên Sâu với Tech Lead / Senior Gameplay Programmer)

### Tiếng Việt (~290 từ)
> "Em chào anh/chị, em là Cao Minh Thành (CNTT - PTIT), hiện là Cộng tác viên Phát triển Game tại Viện CDIT.
> Nếu tóm tắt bản thân dưới góc độ kỹ thuật, em tập trung vào 3 trụ cột: **C++ hệ thống, Cấu trúc dữ liệu & Giải thuật, và tự cài đặt toán vật lý Gameplay 2D**.
>
> Sản phẩm tâm đắc nhất của em là **Volley Ace 2D**, hiện đã có mặt trên Google Play Store. Điểm đặc biệt là toàn bộ logic trận đấu không nằm trong script Unity. Xuất phát từ lúc làm trên Axmol (nhánh C++20 của Cocos2d-x), em tự thiết kế `ComponentPool<T>` theo cấu trúc **Sparse-Set ECS** trên mảng bộ nhớ liền kề, tách bạch `ComponentStorage` giữ trạng thái bền vững với `IntentStorage` được xóa sạch đầu mỗi nhịp `1/60 giây`. Toàn bộ 16 bước xử lý — từ sinh Intent, giải phương trình quỹ đạo bóng parabol, xét luật 3 chạm cho tới đánh giá ghi điểm — chỉ mất `1.134 µs/tick`. Kỷ niệm em nhớ nhất là tự ngồi debug suốt 4 tiếng lỗi bóng bị kẹt phản xạ vô hạn trên lưới mỏng do vận tốc đảo dấu liên tục khi AABB chưa thoát khỏi vùng chồng lấn, từ đó em thiết kế lại cơ chế kẹp đoạn quét ngang và đẩy thoát theo mặt va chạm.
>
> Song song đó, tại Viện CDIT, em là lập trình viên chính làm việc cùng một bạn Game Designer trong dự án **Contrast** nhằm game hóa bài thí nghiệm giao thoa Vân tròn Newton. Vì cơ chế của game cho phép đổi màu Đen/Trắng ngay khi đang nhảy xuyên qua bệ, vật lý hộp đen của Unity bị lỗi bắn văng nhân vật, nên em tắt `Physics2D` và tự xây bộ giải AABB 2D: nếu chồng lấn dưới `50%` diện tích thì tự đẩy thoát theo trục nông nhất, từ `50%` trở lên thì xử lý kẹt chết tất định, đồng thời bảo trì tương thích mã nguồn giữa Unity 6 và Unity 2019.4 LTS cũng như tích hợp SDK log của đơn vị.
>
> Về phần giao diện hiển thị trên Unity, em chủ động đóng vai trò thiết kế khung OOP và kiểm chứng dữ liệu, còn thế mạnh thực chiến mạnh nhất mà em muốn cống hiến cho studio mình là **code C++, giải thuật và giải quyết các bài toán logic/vật lý gameplay phức tạp**."
