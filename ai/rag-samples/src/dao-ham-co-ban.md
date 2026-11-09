# Đạo hàm cơ bản (Toán 11)

## 1. Định nghĩa đạo hàm

Cho hàm số y = f(x) xác định trên khoảng (a; b) và điểm x0 thuộc khoảng đó. Đạo hàm của hàm số tại điểm x0 là giới hạn hữu hạn (nếu có) của tỉ số giữa số gia của hàm số và số gia của biến số khi số gia của biến số dần tới 0.

Kí hiệu: f'(x0) = lim khi h dần tới 0 của [f(x0 + h) - f(x0)] / h.

Hàm số có đạo hàm tại x0 thì được gọi là khả vi tại x0. Nếu hàm số có đạo hàm tại x0 thì hàm số liên tục tại x0. Điều ngược lại không đúng: hàm số y = |x| liên tục tại x = 0 nhưng không có đạo hàm tại điểm đó vì đồ thị bị gãy khúc.

Các bước tính đạo hàm bằng định nghĩa: bước 1, giả sử h là số gia của đối số tại x0, tính số gia của hàm số Δy = f(x0 + h) - f(x0). Bước 2, lập tỉ số Δy / h. Bước 3, tìm giới hạn của tỉ số đó khi h dần tới 0.
---trang---
## 2. Ý nghĩa hình học và ý nghĩa vật lí

Ý nghĩa hình học: đạo hàm của hàm số y = f(x) tại điểm x0 là hệ số góc của tiếp tuyến với đồ thị hàm số tại điểm M(x0; f(x0)). Phương trình tiếp tuyến tại M là y - f(x0) = f'(x0)(x - x0).

Ví dụ: tiếp tuyến của parabol y = x^2 tại điểm có hoành độ x0 = 1 có hệ số góc f'(1) = 2. Do f(1) = 1 nên phương trình tiếp tuyến là y = 2x - 1.

Ý nghĩa vật lí: nếu một chất điểm chuyển động theo phương trình quãng đường s = s(t) thì đạo hàm s'(t0) là vận tốc tức thời của chất điểm tại thời điểm t0. Đạo hàm của vận tốc theo thời gian là gia tốc tức thời: a(t) = v'(t) = s''(t).

Ví dụ: một vật rơi tự do có quãng đường s(t) = 5t^2 (đơn vị mét, giây). Vận tốc tại thời điểm t = 2 giây là v(2) = s'(2) = 10 × 2 = 20 m/s.
---trang---
## 3. Các quy tắc tính đạo hàm

Đạo hàm của hàm hằng bằng 0: (c)' = 0. Đạo hàm của hàm số y = x là 1. Với số nguyên dương n, đạo hàm của hàm luỹ thừa là (x^n)' = n × x^(n-1). Đạo hàm của căn bậc hai: (sqrt(x))' = 1 / (2sqrt(x)) với x > 0.

Cho u = u(x) và v = v(x) là các hàm số có đạo hàm. Khi đó:
- Quy tắc tổng và hiệu: (u ± v)' = u' ± v'.
- Quy tắc nhân với hằng số: (k × u)' = k × u'.
- Quy tắc tích: (u × v)' = u' × v + u × v'.
- Quy tắc thương: (u / v)' = (u' × v - u × v') / v^2 với v khác 0.

Ví dụ: đạo hàm của y = 5x^4 là y' = 20x^3. Đạo hàm của y = x^3 - 3x^2 + 2 là y' = 3x^2 - 6x.

Lưu ý khi dùng quy tắc tích: không được lấy đạo hàm từng thừa số rồi nhân với nhau, vì (u × v)' khác u' × v'.
---trang---
## 4. Đạo hàm của hàm hợp

Cho hàm số y = f(u) với u = g(x). Hàm hợp y = f(g(x)) có đạo hàm theo x bằng tích của đạo hàm của y theo u và đạo hàm của u theo x: y'x = y'u × u'x. Quy tắc này còn gọi là quy tắc dây chuyền.

Hệ quả: (u^n)' = n × u^(n-1) × u' và (sqrt(u))' = u' / (2sqrt(u)).

Ví dụ 1: tính đạo hàm của y = (2x + 1)^5. Đặt u = 2x + 1 thì u' = 2. Vậy y' = 5 × (2x + 1)^4 × 2 = 10(2x + 1)^4.

Ví dụ 2: tính đạo hàm của y = sqrt(x^2 + 1). Đặt u = x^2 + 1 thì u' = 2x. Vậy y' = 2x / (2sqrt(x^2 + 1)) = x / sqrt(x^2 + 1).

Sai lầm thường gặp là quên nhân thêm u' khi lấy đạo hàm hàm hợp. Hãy luôn xác định hàm bên trong u trước, rồi mới áp dụng quy tắc dây chuyền.
---trang---
## 5. Đạo hàm của các hàm số lượng giác

Các công thức cơ bản: (sin x)' = cos x; (cos x)' = -sin x; (tan x)' = 1 / cos^2 x với cos x khác 0; (cot x)' = -1 / sin^2 x với sin x khác 0.

Với hàm hợp, ta nhân thêm u': (sin u)' = u' × cos u; (cos u)' = -u' × sin u; (tan u)' = u' / cos^2 u.

Ví dụ: đạo hàm của y = sin(3x) là y' = 3cos(3x). Đạo hàm của y = x × cos x được tính bằng quy tắc tích: y' = cos x - x × sin x.

Giới hạn quan trọng dùng để chứng minh công thức: lim khi x dần tới 0 của (sin x) / x bằng 1. Công thức (sin x)' = cos x chỉ đúng khi x tính bằng radian, không đúng khi x tính bằng độ.
---trang---
## 6. Bài tập mẫu có lời giải

Bài 1. Tính đạo hàm của hàm số y = x^3 - 3x^2 + 2 và giải phương trình y' = 0.
Lời giải: y' = 3x^2 - 6x = 3x(x - 2). Phương trình y' = 0 có hai nghiệm x = 0 và x = 2.

Bài 2. Viết phương trình tiếp tuyến của đồ thị y = x^2 + 1 tại điểm có hoành độ x0 = 2.
Lời giải: y' = 2x nên hệ số góc k = y'(2) = 4. Tung độ tiếp điểm là y(2) = 5. Phương trình tiếp tuyến: y = 4(x - 2) + 5 = 4x - 3.

Bài 3. Một vật chuyển động có phương trình s(t) = t^3 - 6t^2 + 9t (mét, giây). Tìm thời điểm vật dừng lại.
Lời giải: vận tốc v(t) = s'(t) = 3t^2 - 12t + 9 = 3(t - 1)(t - 3). Vật dừng lại khi v = 0, tức là tại t = 1 giây và t = 3 giây.
---trang---
## 7. Ứng dụng: tính đơn điệu và cực trị

Định lí về tính đơn điệu: nếu f'(x) > 0 với mọi x thuộc một khoảng thì hàm số đồng biến trên khoảng đó; nếu f'(x) < 0 với mọi x thuộc khoảng thì hàm số nghịch biến trên khoảng đó.

Điều kiện cần của cực trị: nếu hàm số đạt cực trị tại x0 và có đạo hàm tại x0 thì f'(x0) = 0. Tuy nhiên f'(x0) = 0 chưa chắc là cực trị, ví dụ y = x^3 có y'(0) = 0 nhưng không có cực trị tại 0.

Điều kiện đủ: nếu f'(x) đổi dấu từ dương sang âm khi đi qua x0 thì hàm số đạt cực đại tại x0. Nếu f'(x) đổi dấu từ âm sang dương thì hàm số đạt cực tiểu tại x0.

Ví dụ: với y = x^3 - 3x^2 + 2 ta có y' = 3x(x - 2). Bảng xét dấu cho thấy y' đổi dấu từ dương sang âm tại x = 0 nên hàm đạt cực đại tại x = 0 với giá trị y = 2; y' đổi dấu từ âm sang dương tại x = 2 nên hàm đạt cực tiểu tại x = 2 với giá trị y = -2.
