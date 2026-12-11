# Lời giảng mẫu cho demo (tuỳ chọn)

Đặt tệp `loi-giang-mau.wav` vào thư mục này rồi build lại APK để gia sư có nút
**"Dùng lời giảng mẫu"** khi micro không thu được tiếng (máy ảo Android chưa
nối micro laptop). Âm thanh vẫn đi trọn đường thật: tải khúc → Whisper → phụ đề
→ "Em chưa hiểu" — chỉ thay micro bằng bản ghi.

Yêu cầu: giọng người thật đọc một đoạn giảng (60–120 giây), WAV PCM 16-bit,
16 kHz, mono. Chuyển từ bản ghi điện thoại (m4a/mp3) bằng:

```bash
ai/scripts/chuan-bi-loi-giang-mau.sh duong-dan/ban-ghi.m4a
```

Không có tệp ⇒ nút không hiện; app vẫn chạy bình thường.
