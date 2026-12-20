// Đợt 19 — kịch bản video giới thiệu: lời thoại + thao tác theo từng nhịp (beat).
//
// Mỗi nhịp đi theo trình tự thuyết trình trực tiếp: nói xong câu thì mới bấm.
//   say    câu thoại (đọc bằng edge-tts; cũng là phụ đề)
//   pre    lệnh chạy TRƯỚC khi nhịp bắt đầu (vd. chờ AI) — khi dựng được tua nhanh, có ghi thời gian thật
//   wait   nhãn hiện lúc tua nhanh phần `pre` (vd. "AI đang soạn câu hỏi")
//   show   phần tử được đóng khung + mũi tên trong lúc đọc câu
//   run    lệnh chạy ngay đầu nhịp, song song với lời đọc (vd. gõ chữ)
//   tap    bấm phần tử `show` (true) hoặc phần tử khác SAU khi đọc xong câu
//   then   lệnh chạy sau khi bấm (vẫn thuộc nhịp này)
//   audio  âm thanh mẫu phát kèm (lời giảng, câu hỏi giọng nói) — tên tệp trong out/media
//   hold   giây giữ thêm sau lời đọc
//   audioAtTap  âm thanh mẫu bắt đầu đúng lúc bấm ở nhịp trước (luồng ghi âm chạy từ lúc đó)
//   blur   phần tử cần làm mờ (khoá máy chiếu) từ lúc bấm ở nhịp trước tới nhịp có `unblur`
// Thiết bị: A = máy ảo học viên (bên phải), B = máy ảo gia sư (bên trái), G = điện thoại khách (web),
// P = màn trình chiếu (web). Cảnh `card` là thẻ chữ trên nền Vở ô li, không quay.

const t = (value, extra = {}) => ({ by: 'text', value, ...extra })
const tc = (value, extra = {}) => ({ by: 'textContains', value, ...extra })
const tip = (value, extra = {}) => ({ by: 'tooltip', value, ...extra })
const tipPre = (value, extra = {}) => ({ by: 'tooltipPrefix', value, ...extra })
const sem = (value, extra = {}) => ({ by: 'sem', value, ...extra })
const semRe = (value, extra = {}) => ({ by: 'semRegex', value, ...extra })

const A = (op, o = {}) => ({ dev: 'A', op, ...o })
const B = (op, o = {}) => ({ dev: 'B', op, ...o })
const G = (op, o = {}) => ({ dev: 'G', op, ...o })
const P = (op, o = {}) => ({ dev: 'P', op, ...o })
const W = (op, o = {}) => ({ dev: 'W', op, ...o })

export const TEAM = ['Bùi Tiến Đạt', 'Võ Minh Huân', 'Nguyễn Nhật Minh Khang']

export const ACCOUNTS = {
  minhAnh: 'minhanh.nguyen@demo.tutorplatform.local',
  giaBao: 'giabao.tran@demo.tutorplatform.local',
  huy: 'huy.bui@demo.tutorplatform.local',
  lan: 'lan.nguyen@demo.tutorplatform.local',
}

/** Số kiểm thử mới nhất (Đợt 21, chạy trên máy dev) — điền theo kết quả thật trong BAO-CAO-DOT-21.md (mobile, web: Đợt 20, không sửa). */
export const TESTS = {
  unit: 2247,
  integration: 1151,
  aiEval: 49,
  mobile: 1235,
  web: 694,
}

export const scenes = [
  // ───────────────────────────── 0. Mở đầu ─────────────────────────────
  {
    id: '00-mo-dau',
    title: 'Gia Sư Việt',
    layout: 'card',
    card: 'intro',
    beats: [
      { say: 'Xin chào thầy cô và các bạn.', card: 'intro' },
      {
        say: 'Đây là đồ án Nền tảng kết nối gia sư trực tuyến, tích hợp ứng dụng di động và trợ giảng AI chạy cục bộ, tên ứng dụng là Gia Sư Việt.',
        card: 'intro',
      },
      {
        say: 'Đồ án của nhóm lớp 23DTHA7, trường HUTECH, giảng viên hướng dẫn: thạc sĩ Võ Phạm Thành Luân.',
        card: 'intro-gvhd',
      },
      { say: 'Nhóm gồm ba thành viên.', card: 'team-0' },
      { say: 'Bùi Tiến Đạt.', card: 'team-1' },
      { say: 'Võ Minh Huân.', card: 'team-2' },
      { say: 'Nguyễn Nhật Minh Khang.', card: 'team-3' },
      {
        say: 'Điểm khác biệt lớn nhất: trợ giảng AI, kể cả nhận dạng giọng nói, chạy ngay trên máy của lớp học, dữ liệu của học sinh không ra Internet.',
        card: 'diff',
      },
      { say: 'Mời thầy cô cùng xem ứng dụng hoạt động.', card: 'diff' },
    ],
  },

  // ─────────────────────────── 1. Giao diện Vở ô li ───────────────────────────
  {
    id: '01-giao-dien',
    title: 'Giao diện "Vở ô li" sáng và tối',
    layout: 'one',
    devices: ['A'],
    setup: [A('home'), A('tab', { label: 'Tài khoản' }), A('tap', { target: t('Sáng'), scroll: true }), A('idle', { ms: 1200 }), A('home'), A('wait', { any: [tc('Chào')] })],
    beats: [
      {
        say: 'Vấn đề đầu tiên: nhiều ứng dụng học tập trông giống nhau và khá khô cứng với học sinh.',
      },
      {
        say: 'Đây là trang chủ của học viên Minh Anh, lấy cảm hứng từ cuốn vở ô li: giấy kẻ ô, lề đỏ, lời nhắn viết tay mực tím.',
        show: A('locate', { target: t('Hôm nay học gì?') }),
      },
      {
        say: 'Bên dưới là các môn học, mỗi môn một màu, và lối tắt tới trợ giảng AI.',
        show: A('locate', { target: t('Môn học') }),
      },
      {
        say: 'Muốn học buổi tối cho dịu mắt, Minh Anh vào tab Tài khoản.',
        show: A('locate', { target: t('Tài khoản', { inNav: true }) }),
        tap: A('tab', { label: 'Tài khoản' }),
      },
      {
        say: 'Chọn mục Giao diện, rồi chọn Tối.',
        show: A('locate', { target: t('Tối'), scroll: true }),
        tap: true,
        hold: 1.2,
      },
      {
        say: 'Cả ứng dụng chuyển sang kiểu bảng đen phấn trắng, nhận diện riêng của nhóm.',
        then: [A('idle', { ms: 1200 }), A('home'), A('idle', { ms: 1000 })],
        hold: 1.5,
      },
      {
        say: 'Chuyển lại chế độ sáng để tiếp tục.',
        run: [A('idle', { ms: 600 }), A('tab', { label: 'Tài khoản' }), A('idle', { ms: 900 })],
        show: A('locate', { target: t('Sáng'), scroll: true }),
        tap: true,
      },
    ],
  },

  // ──────────────────── 2. Tìm gia sư, đặt lịch, thanh toán ────────────────────
  {
    id: '02-tim-dat-thanh-toan',
    title: 'Tìm gia sư bằng câu tự nhiên, đặt lịch, thanh toán',
    layout: 'one',
    devices: ['A'],
    setup: [A('home')],
    beats: [
      {
        say: 'Phụ huynh thường không biết lọc gia sư từ đâu: môn gì, cấp nào, giá bao nhiêu.',
      },
      {
        say: 'Vì vậy Minh Anh mở trợ giảng.',
        show: A('locate', { target: t('Mở trợ giảng'), scroll: true }),
        tap: true,
      },
      {
        say: 'Và chọn ô Gợi ý gia sư.',
        show: A('locate', { target: t('Gợi ý gia sư'), scroll: true }),
        tap: true,
      },
      {
        say: 'Em gõ đúng như mình nghĩ: em lớp 9, yếu phương trình, học buổi tối, dưới ba trăm nghìn.',
        run: [
          A('type', {
            target: { by: 'type', value: 'TextField', index: 0 },
            text: 'em lớp 9 yếu phương trình, học tối, dưới 300 nghìn',
          }),
        ],
      },
      {
        say: 'Rồi bấm Tìm gia sư.',
        show: A('locate', { target: t('Tìm gia sư') }),
        tap: true,
      },
      {
        pre: [A('wait', { any: [t('Phù hợp vì'), tc('Chưa có gia sư khớp')], timeout: 240 })],
        wait: 'AI đang so khớp nhu cầu với hồ sơ gia sư',
        say: 'Kết quả là các gia sư phù hợp, kèm lý do cho từng người.',
        show: A('locate', { target: t('Phù hợp vì') }),
      },
      {
        say: 'Câu mô tả được mô hình embedding chạy cục bộ so với hồ sơ gia sư, rồi lọc theo giá và lịch rảnh, không cần đúng từ khoá.',
      },
      {
        say: 'Minh Anh mở hồ sơ cô Lan ở trang Khám phá.',
        run: [A('back'), A('back'), A('tab', { label: 'Khám phá' })],
        show: A('locate', { target: semRe('^Nguyễn Thị Lan'), scroll: true }),
        tap: true,
      },
      {
        say: 'Hồ sơ có môn dạy, học phí và đánh giá của học viên trước. Em bấm Đặt lịch.',
        show: A('locate', { target: t('Đặt lịch') }),
        tap: true,
      },
      {
        say: 'Chọn cấp học, hình thức học online, rồi bấm Tiếp tục.',
        run: [A('tap', { target: t('THPT') }), A('tap', { target: t('Học online') })],
        show: A('locate', { target: t('Tiếp tục') }),
        tap: true,
      },
      {
        say: 'Lịch chỉ hiện giờ gia sư còn trống, nên không thể đặt trùng. Em chọn một ô giờ.',
        pre: [A('wait', { any: [t('Chọn giờ bắt đầu')] }), A('ensureFreeSlot')],
        show: A('locate', { target: semRe('còn trống$'), scroll: true }),
        tap: true,
      },
      {
        say: 'Bấm Tiếp tục, xem lại thông tin, rồi bấm Đặt lịch.',
        run: [A('tap', { target: t('Tiếp tục') }), A('wait', { any: [t('Xem lại lịch của bạn')] })],
        show: A('locate', { target: { by: 'buttonText', value: 'Đặt lịch', last: true }, scroll: true }),
        tap: true,
      },
      {
        say: 'Đến bước thanh toán. Em chọn VNPay.',
        show: A('locate', { target: tc('VNPay'), scroll: true }),
        tap: true,
      },
      {
        say: 'Và bấm Thanh toán.',
        show: A('locate', { target: tc('Thanh toán 3'), scroll: true }),
        tap: true,
      },
      {
        pre: [A('wait', { any: [t('Cổng thanh toán')], timeout: 30 }), A('idle', { ms: 3000 })],
        say: 'Bản demo dùng cổng giả lập thay cho VNPay sandbox, không có tiền thật được chuyển. Em bấm Thanh toán thành công.',
        tap: A('webTap', { text: 'Thanh toán thành công' }),
      },
      {
        pre: [A('wait', { any: [t('Thanh toán thành công')], timeout: 60 })],
        say: 'Thanh toán xong. Tiền được giữ trong ví ký quỹ, chỉ giải ngân khi buổi học hoàn thành; huỷ đúng chính sách thì được hoàn.',
        show: A('locate', { target: t('Thanh toán thành công') }),
        hold: 1.5,
      },
    ],
  },

  // ─────────────────────────── 3. Phòng học 1-1 ───────────────────────────
  {
    id: '03-phong-hoc-1-1',
    title: 'Phòng học 1-1: mức hiểu bài, bảng trắng, giải lao',
    layout: 'two',
    devices: ['B', 'A'],
    labels: { B: 'Gia sư — thầy Huy', A: 'Học viên — Minh Anh' },
    setup: [B('toLobby'), A('toLobby')],
    beats: [
      {
        say: 'Đến giờ học, thầy Huy và Minh Anh vào lớp. Cả hai tắt camera vì máy ảo không có camera thật.',
        run: [
          B('tap', { target: { by: 'buttonText', value: 'Vào lớp', last: true } }),
          A('tap', { target: { by: 'buttonText', value: 'Vào lớp', last: true } }),
        ],
        hold: 1.5,
      },
      {
        pre: [B('wait', { any: [tc('Bảng trắng')], timeout: 60 }), A('wait', { any: [tc('Bảng trắng')], timeout: 60 })],
        say: 'Người tắt camera hiện chân dung vẽ tay, không phải một khung đen.',
        show: A('locate', { target: t('Chưa bật camera') }),
      },
      {
        say: 'Vấn đề của học trực tuyến: gia sư khó biết học sinh có đang theo kịp hay không.',
      },
      {
        say: 'Trên máy học viên có các nút phản hồi nhanh. Minh Anh bấm Đã hiểu.',
        show: A('locate', { target: t('Đã hiểu') }),
        tap: true,
      },
      {
        say: 'Bên máy thầy Huy, thanh Mức hiểu bài cập nhật ngay qua SignalR.',
        show: B('locate', { target: tc('Mức hiểu bài') }),
        hold: 1,
      },
      {
        say: 'Thầy chuyển sang bảng trắng cộng tác và chọn công cụ Chữ.',
        run: [B('tap', { target: t('Bảng trắng') }), A('tap', { target: t('Bảng trắng') })],
        show: B('locate', { target: tip('Chữ') }),
        tap: true,
      },
      {
        say: 'Chạm lên bảng, gõ công thức Δ rồi bấm Thêm. Chữ hiện ngay trên máy học viên.',
        run: [
          B('tap', { target: sem('Bảng trắng cộng tác') }),
          B('wait', { any: [t('Nhập chữ')] }),
          B('type', { target: { by: 'type', value: 'TextField', inDialog: true }, text: 'Δ = b² − 4ac', charMs: 120 }),
        ],
        tap: B('tap', { target: t('Thêm') }),
        hold: 2,
      },
      {
        say: 'Học lâu dễ mất tập trung, nên thầy mở Công cụ lớp, chọn Đồng hồ giải lao.',
        run: [B('tap', { target: t('Video') }), A('tap', { target: t('Video') }), B('tap', { target: tip('Công cụ lớp') })],
        show: B('locate', { target: t('Đồng hồ giải lao') }),
        tap: true,
      },
      {
        say: 'Chọn một phút học, một phút nghỉ để thử nhanh, rồi bấm Bắt đầu.',
        run: [B('tap', { target: t('1 / 1 · thử nhanh') })],
        show: B('locate', { target: t('Bắt đầu') }),
        tap: true,
      },
      {
        pre: [A('wait', { any: [t('Đang học')], timeout: 20 })],
        say: 'Đồng hồ chạy đồng bộ trên hai máy. Hết giờ học, máy reo, rung và hiện bài tập cho mắt.',
        show: A('locate', { target: t('Đang học') }),
        hold: 1,
      },
      {
        pre: [A('wait', { any: [t('Nhìn xa')], timeout: 90 }), A('recCut')],
        wait: 'Chờ hết một phút học',
        say: 'Bài Nhìn xa: nhìn một vật cách sáu mét trong hai mươi giây.',
        show: A('locate', { target: t('Nhìn xa') }),
      },
      {
        say: 'Thầy cho cả lớp quay lại học.',
        run: [A('tap', { target: t('Quay lại lớp') })],
        show: B('locate', { target: t('Quay lại lớp') }),
        tap: true,
        hold: 1,
      },
    ],
  },

  // ───── 3b (Đợt 21). Chậm lại, Giơ tay, ký hiệu toán trên bảng trắng (cùng phòng 1-1, quay ngay trước 04) ─────
  {
    id: '03b-phan-hoi-ky-hieu',
    title: 'Chậm lại, Giơ tay và bảng ký hiệu toán',
    layout: 'two',
    devices: ['B', 'A'],
    setup: [B('ensureInClass'), A('ensureInClass'), B('stopBreak')],
    beats: [
      {
        say: 'Ngoài Đã hiểu, Minh Anh còn có nút Chậm lại khi thầy giảng nhanh.',
        show: A('locate', { target: t('Chậm lại') }),
        tap: true,
      },
      {
        say: 'Máy thầy Huy đếm ngay số lần xin chậm lại.',
        show: B('locate', { target: tc('chậm lại (5 phút') }),
        hold: 0.8,
      },
      {
        say: 'Muốn hỏi thì em bấm Giơ tay.',
        show: A('locate', { target: t('Giơ tay') }),
        tap: true,
      },
      {
        say: 'Thầy thấy tên người đang giơ tay để mời phát biểu.',
        show: B('locate', { target: tc('đang giơ tay') }),
        hold: 0.8,
      },
      {
        say: 'Trên bảng trắng, thầy chèn ký hiệu toán từ bảng ký hiệu, không cần bàn phím đặc biệt.',
        run: [
          B('tap', { target: t('Bảng trắng') }),
          A('tap', { target: t('Bảng trắng') }),
          B('tap', { target: tip('Chữ') }),
          B('tap', { target: sem('Bảng trắng cộng tác') }),
          B('wait', { any: [t('Nhập chữ')] }),
          B('tap', { target: t('Δ', { inDialog: true }) }),
          B('type', { target: { by: 'type', value: 'TextField', inDialog: true }, text: 'Δ ', charMs: 150 }),
          B('tap', { target: t('≥', { inDialog: true }) }),
          B('type', { target: { by: 'type', value: 'TextField', inDialog: true }, text: 'Δ ≥ 0 thì có nghiệm', charMs: 90 }),
        ],
        show: B('locate', { target: t('√', { inDialog: true }) }),
        tap: B('tap', { target: t('Thêm') }),
        hold: 1.5,
      },
      {
        say: 'Chữ và ký hiệu hiện ngay trên máy học viên.',
        show: A('locate', { target: sem('Bảng trắng cộng tác') }),
        hold: 1,
        then: [B('tap', { target: t('Video') }), A('tap', { target: t('Video') })],
      },
    ],
  },

  // ─────────── 4. Lời giảng Whisper + "Em chưa hiểu" + kiểm tra nhanh (cùng phòng 1-1) ───────────
  {
    id: '04-loi-giang-whisper',
    title: 'Lời giảng thành chữ bằng Whisper, "Em chưa hiểu", kiểm tra nhanh',
    layout: 'two',
    devices: ['B', 'A'],
    labels: { B: 'Gia sư — thầy Huy', A: 'Học viên — Minh Anh' },
    // Quay riêng sau --reset (prompt kiểm tra nhanh ngắn) hoặc ngay sau cảnh 03: cả hai cách đều vào lớp trước.
    setup: [B('ensureInClass'), A('ensureInClass'), B('stopBreak')],
    beats: [
      {
        say: 'Vấn đề tiếp theo: học sinh hay lỡ mất một đoạn giảng, và thường ngại hỏi lại.',
      },
      {
        say: 'Giọng giảng trong video là bản ghi mẫu đưa vào luồng ghi âm; phần chép thành chữ vẫn chạy thật qua Whisper trên máy chủ của lớp.',
        note: 'Âm thanh lời giảng: bản ghi mẫu (giọng tổng hợp)',
      },
      {
        say: 'Thầy Huy mở Công cụ lớp, chọn Ghi lời giảng.',
        run: [B('tap', { target: tip('Công cụ lớp') })],
        show: B('locate', { target: t('Ghi lời giảng') }),
        tap: true,
      },
      {
        say: '',
        audio: 'loi-giang',
        audioAtTap: true,
        caption: 'Lời giảng mẫu đang phát vào luồng ghi âm',
        // Máy học viên hỏi đồng ý trước khi nghe lời giảng: bấm ngay để không che phụ đề.
        // Hộp này chỉ hiện lần đầu (lưu trên máy): đã đồng ý ở lần quay trước thì bỏ qua.
        run: [A('idle', { ms: 1500 }), A('tapIf', { target: t('Đã hiểu, vào học') })],
      },
      {
        pre: [A('wait', { any: [tc('Δ')], timeout: 150 })],
        wait: 'Whisper chép từng khúc khoảng 15 giây',
        say: 'Lời giảng hiện dần thành chữ trên máy học viên, ký hiệu toán được chuẩn hoá: Δ, số mũ hai.',
        show: A('locate', { target: tc('Δ') }),
        hold: 1,
      },
      {
        say: 'Ứng dụng chỉ giữ chữ, không lưu âm thanh. Thầy dừng ghi.',
        run: [B('tap', { target: tip('Công cụ lớp') })],
        show: B('locate', { target: t('Dừng ghi lời giảng') }),
        tap: true,
      },
      {
        say: 'Minh Anh chưa hiểu đoạn vừa giảng, nên bấm Em chưa hiểu.',
        show: A('locate', { target: tc('Em chưa hiểu'), scroll: true }),
        tap: true,
      },
      {
        pre: [A('wait', { any: [tip('Sao chép')], timeout: 400 }), A('idle', { ms: 2500 })], // nút Sao chép chỉ hiện khi đã trả lời xong (đáp án có công thức nằm trong RichText, textContains không thấy)
        wait: 'Trợ giảng AI đang đọc lời giảng gần nhất',
        say: 'Trợ giảng đọc lời giảng gần nhất rồi giải thích lại từng bước, riêng cho em, cả lớp không bị gián đoạn.',
        show: A('locate', { target: t('Trợ giảng · Buổi này') }),
        hold: 1.5,
      },
      {
        // --fast-quiz: nạp 3B trước (vừa dùng 7B cho "Em chưa hiểu"); đoạn chờ này được tua nhanh khi dựng.
        // Đợt 21: quay bằng 7B mặc định (stack không --fast-quiz), model đã nạp sẵn từ "Em chưa hiểu".
        say: 'Muốn biết cả lớp hiểu đến đâu, thầy mở Kiểm tra nhanh.',
        run: [A('tap', { target: tip('Đóng trợ giảng') }), B('tap', { target: tip('Công cụ lớp') })],
        show: B('locate', { target: t('Kiểm tra nhanh') }),
        tap: true,
      },
      {
        pre: [B('waitQuiz', { timeout: 400 }), A('wait', { any: [tc('Câu 1/')], timeout: 120 })], // Đợt 21: 3B hỏng ~1/4 lượt → gia sư bấm Thử lại
        wait: 'AI cục bộ đang soạn câu hỏi từ lời giảng (kể cả lần gia sư bấm Thử lại)',
        // Bản quay chạy demo-local.sh --fast-quiz (3B): 7B mất 98–150 s trên GPU 4 GB. Ghi rõ trên hình.
        caption: 'Model mặc định qwen2.5 7B, GPU 4 GB: đoạn chờ được tua, ghi thời gian thật',
        say: 'AI soạn câu trắc nghiệm từ chính lời giảng vừa rồi, hiện ngay trên máy học viên.',
        show: A('locate', { target: t('Từ lời giảng vừa rồi') }),
      },
      {
        say: 'Minh Anh chọn đáp án.',
        show: A('locate', { target: t('A') }),
        tap: true,
        hold: 1,
      },
      {
        say: 'Thầy bấm Dừng. Điểm chấm ngay, bảng xếp hạng hiện trên cả hai máy.',
        show: B('locate', { target: t('Dừng') }),
        tap: true,
        hold: 2.5,
      },
    ],
  },

  // ─────────────────────── 4b. Bài ôn từ buổi học ───────────────────────
  {
    id: '05-bai-on',
    title: 'Tạo bài ôn từ chính buổi học',
    layout: 'one',
    devices: ['A'],
    setup: [A('home'), A('tab', { label: 'Lịch học' })],
    beats: [
      {
        say: 'Sau buổi học, Minh Anh muốn ôn lại. Em mở tab Lịch học, mục Đã xong.',
        run: [A('tap', { target: t('Đã xong'), timeout: 10 })],
        show: A('locate', { target: tc('Nguyễn Thị Lan'), scroll: true }),
      },
      {
        say: 'Chọn khoá Toán với cô Lan đã hoàn thành.',
        show: A('locate', { target: tc('Nguyễn Thị Lan'), scroll: true }),
        tap: true,
      },
      {
        say: 'Ở buổi gần nhất, ngày 11 tháng 12, em bấm Tạo bài ôn từ buổi này.',
        show: A('locate', { target: t('Tạo bài ôn từ buổi này', { last: true }), scroll: true }),
        tap: true,
      },
      {
        say: 'Trợ giảng sẽ đọc lời giảng Whisper đã ghi và bản tóm tắt của chính buổi đó. Em bấm tạo bài ôn.',
        show: A('locate', { target: t('Tạo bài ôn từ buổi này'), scroll: true }),
        tap: true,
      },
      {
        say: 'Tiến trình thật hiện từng bước. Việc chạy nền, xong sẽ có thông báo.',
        hold: 1,
      },
      {
        pre: [A('wait', { any: [t('Lật thẻ ôn ngay')], timeout: 400 })],
        wait: 'AI đang soạn bài ôn từ lời giảng',
        say: 'Bài ôn gồm tóm tắt, tám thẻ ghi nhớ và bốn câu trắc nghiệm, soạn từ chính lời giảng.',
        show: A('locate', { target: t('Lật thẻ ôn ngay') }),
        tap: true,
      },
      {
        say: 'Nội dung có luật kiểm kiến thức, ví dụ điều kiện có nghiệm luôn là Δ lớn hơn hoặc bằng không.',
        show: A('locate', { target: t('Chạm để lật thẻ') }),
        tap: true,
        hold: 1.5,
      },
    ],
  },

  // ─────────────────────────── 5. Lớp nhóm ───────────────────────────
  {
    id: '06-lop-nhom',
    title: 'Lớp học nhóm: 1 gia sư, tối đa 4 học viên',
    layout: 'two',
    devices: ['B', 'A'],
    labels: { B: 'Gia sư — cô Lan', A: 'Học viên — Gia Bảo' },
    setup: [B('toLobby', { group: true }), A('toLobby', { group: true })],
    beats: [
      {
        say: 'Học nhóm nhỏ giúp giảm học phí, nhưng gia sư cần quản lý cả lớp.',
      },
      {
        say: 'Cô Lan vào lớp nhóm Ôn tập phương trình bậc hai, học viên Gia Bảo cũng vào.',
        run: [
          B('tap', { target: { by: 'buttonText', value: 'Vào lớp', last: true } }),
          A('tap', { target: { by: 'buttonText', value: 'Vào lớp', last: true } }),
        ],
        hold: 1.5,
      },
      {
        pre: [B('wait', { any: [tc('Bảng trắng')], timeout: 60 }), A('wait', { any: [tc('Bảng trắng')], timeout: 60 })],
        say: 'Lưới video hiện từng thành viên: ai tắt camera hiện chân dung, ai chưa vào lớp thì mờ đi.',
        show: B('locate', { target: t('Chưa vào lớp') }),
        hold: 1,
      },
      {
        say: 'Công cụ của phòng 1-1 đều dùng được ở đây. Cô Lan bật Ghi lời giảng.',
        run: [B('tap', { target: tip('Công cụ lớp') })],
        show: B('locate', { target: t('Ghi lời giảng') }),
        tap: true,
        then: [A('tap', { target: t('Đã hiểu, vào học') })],
      },
      {
        pre: [A('wait', { any: [tc('Δ')], timeout: 150 })],
        wait: 'Whisper chép lời giảng (bản ghi mẫu, không phát lại trong video)',
        say: 'Lời giảng hiện trên máy mọi học viên trong nhóm.',
        show: A('locate', { target: tc('Δ') }),
      },
      {
        say: 'Video nối trực tiếp giữa các máy theo mô hình mesh, tối đa năm người.',
        run: [B('tap', { target: tip('Công cụ lớp') }), B('tap', { target: t('Dừng ghi lời giảng') })],
        hold: 0.5,
      },
    ],
  },

  // ───────────── 6. Khách quét QR, Kahoot, hỏi đáp, bình chọn, máy chiếu ─────────────
  {
    id: '07-khach-qr',
    title: 'Mời khách bằng mã QR: kiểm tra nhanh, hỏi đáp, bình chọn, màn trình chiếu',
    layout: 'web',
    devices: ['B', 'G', 'P'],
    labels: { B: 'Gia sư — app', G: 'Điện thoại khách — web', P: 'Màn trình chiếu' },
    beats: [
      {
        say: 'Muốn phụ huynh hay hội đồng cùng xem lớp, mà không phải cài ứng dụng hay tạo tài khoản?',
      },
      {
        say: 'Cô Lan mở Công cụ lớp, chọn Mời khách.',
        run: [B('tap', { target: tip('Công cụ lớp') })],
        show: B('locate', { target: t('Mời khách (mã QR)') }),
        tap: true,
      },
      {
        pre: [B('wait', { any: [t('Mời khách xem lớp')], timeout: 30 }), B('readInvite')],
        blur: B('locate', { target: tc('/trinh-chieu/') }),
        say: 'Ứng dụng tạo mã QR và mã sáu số có hạn dùng, tối đa mười khách. Đường dẫn máy chiếu có khoá riêng của gia sư nên được làm mờ.',
        show: B('locate', { target: t('Mã vào lớp') }),
      },
      {
        say: 'Mở đường dẫn đó trên máy chiếu: mã QR hiện cỡ lớn.',
        run: [P('openPresenter')],
        hold: 1.5,
      },
      {
        say: 'Khách quét mã, ghi tên rồi bấm Vào lớp ngay trên trang web.',
        run: [G('openGuest'), G('typeName', { text: 'Thầy Hùng' })],
        show: G('locate', { target: 'join' }),
        tap: true,
      },
      {
        pre: [G('waitText', { text: 'Bạn là Thầy Hùng', timeout: 30 }), B('idle', { ms: 2500 })],
        say: 'Khách đã vào, số khách trên app gia sư tự cập nhật.',
        show: B('locate', { target: tc('khách đã vào') }),
      },
      {
        say: 'Bây giờ cô Lan bắt đầu Kiểm tra nhanh kiểu Kahoot.',
        run: [B('back'), B('tap', { target: tip('Công cụ lớp') })],
        show: B('locate', { target: t('Kiểm tra nhanh') }),
        tap: true,
        unblur: true,
      },
      {
        pre: [G('waitText', { text: 'Câu 1', timeout: 400 })],
        wait: 'AI cục bộ đang soạn câu hỏi từ lời giảng',
        say: 'Điện thoại khách hiện câu hỏi với bốn ô màu, mỗi ô có thêm hình riêng.',
        hold: 0.5,
      },
      {
        say: 'Trả lời đúng và càng nhanh thì càng nhiều điểm.',
        show: G('locate', { target: 'answer0' }),
        tap: true,
      },
      {
        say: 'Cô dừng bài. Bảng xếp hạng chung của học viên và khách hiện trên máy chiếu.',
        run: [B('tap', { target: t('Dừng') })],
        hold: 2,
      },
      {
        say: 'Tiếp theo là hỏi đáp ẩn danh. Khách gõ câu hỏi ngay trên trang.',
        run: [B('closeQuiz'), G('openQna'), G('typeQuestion', { text: 'Khi nào phương trình có nghiệm kép ạ?' })],
        show: G('locate', { target: 'qnaSend' }),
        tap: true,
      },
      {
        say: 'Mọi người thả tim để đẩy câu hay lên đầu, câu nổi bật hiện trên máy chiếu. Không ai thấy tên người hỏi, kể cả gia sư.',
        run: [G('likeFirst')],
        hold: 1.5,
      },
      {
        say: 'Cuối cùng, cô Lan mở Bình chọn nhanh và nhập các lựa chọn.',
        run: [B('openPoll')],
        hold: 0.5,
      },
      {
        pre: [G('waitPoll', { timeout: 30 })],
        say: 'Khách bấm chọn, thanh phần trăm trên máy chiếu nhích lên theo từng phiếu.',
        show: G('locate', { target: 'poll1' }),
        tap: true,
        hold: 1.5,
      },
      {
        say: 'Khách chỉ xem, thả cảm xúc, trả lời, hỏi và bình chọn; không có camera, micro hay chat.',
        run: [B('closePoll')],
        hold: 0.5,
      },
    ],
  },

  // ───────────────────── 7. Trợ giảng: chụp bài + giọng nói ─────────────────────
  {
    id: '08-tro-giang-ai',
    title: 'Trợ giảng AI: chụp bài tập, hỏi bằng giọng nói',
    layout: 'one',
    devices: ['A'],
    setup: [A('home')],
    beats: [
      {
        say: 'Khi bí bài tập, học sinh hay chép đáp án mà không hiểu cách làm.',
      },
      {
        say: 'Ngay trên trang chủ, Minh Anh chọn Chụp bài.',
        show: A('locate', { target: t('Chụp bài') }),
        tap: true,
      },
      {
        say: 'Em chọn ảnh đề bài có sẵn: một bài toán hình chữ nhật lớp 8.',
        show: A('locate', { target: t('Chọn ảnh có sẵn') }),
        tap: true,
      },
      {
        pre: [A('wait', { any: [t('Xin gợi ý từng bước')], timeout: 300 })],
        wait: 'Mô hình thị giác cục bộ đang đọc đề',
        say: 'Mô hình thị giác chạy cục bộ đọc đề từ ảnh. Em kiểm tra lại đề, rồi bấm Xin gợi ý từng bước.',
        show: A('locate', { target: t('Xin gợi ý từng bước'), scroll: true }),
        tap: true,
      },
      {
        pre: [A('wait', { any: [tc('Gợi ý tiếp')], timeout: 400 })],
        wait: 'AI lập phương trình, máy giải và thế lại, rồi viết gợi ý',
        say: 'Gợi ý mở dần từng bước, không đưa thẳng đáp án. Em bấm Gợi ý tiếp khi cần.',
        show: A('locate', { target: tc('Gợi ý tiếp') }),
        tap: true,
      },
      {
        say: 'Xem hết gợi ý thì mới mở được đáp án.',
        run: [A('tapUntilGone', { target: tc('Gợi ý tiếp') })],
        show: A('locate', { target: t('Xem đáp án') }),
        tap: true,
      },
      {
        // Đáp án có được máy kiểm lại hay không tuỳ lần chạy (model 7B): lời thoại nói đúng điều đang hiện.
        choose: [
          {
            if: A('exists', { target: tc('Máy đã giải lại') }),
            say: 'Dòng dưới đáp án cho biết máy đã tự giải lại và thế đáp số vào từng câu của đề, kết quả khớp. Khi chưa kiểm được, ứng dụng nói rõ để em tự kiểm tra.',
            show: A('locate', { target: tc('Máy đã giải lại'), scroll: true }),
          },
          {
            if: A('exists', { target: tc('Máy chưa chắc') }),
            say: 'Lần này máy chưa tự kiểm được cách lập, nên ứng dụng nói thẳng: em hãy tự thế đáp số vào đề. Trợ giảng không giả vờ chắc chắn khi chưa kiểm được.',
            show: A('locate', { target: tc('Máy chưa chắc'), scroll: true }),
          },
          {
            say: 'Đáp án chỉ hiện sau cùng, kèm lời nhắc tự kiểm tra lại.',
            show: A('locate', { target: t('Đáp án'), scroll: true }),
          },
        ],
        hold: 1,
      },
      {
        say: 'Không muốn gõ? Minh Anh chọn Hỏi bằng giọng.',
        run: [A('back'), A('home')],
        show: A('locate', { target: t('Hỏi bằng giọng') }),
        tap: true,
      },
      {
        say: 'Em giữ nút micro và hỏi.',
        show: A('locate', { target: t('Giữ nút để nói') }),
      },
      {
        say: '',
        audio: 'cau-hoi',
        caption: 'Câu hỏi giọng nói (bản ghi mẫu)',
        run: [A('hold', { target: sem('Giữ để nói câu hỏi'), ms: 3600 })],
      },
      {
        pre: [
          A('wait', { any: [tc('nghiệm kép')], timeout: 120 }),
          A('waitGone', { target: tc('Đang trả lời'), timeout: 400 }),
          A('idle', { ms: 1500 }),
        ],
        wait: 'Whisper chép câu hỏi, trợ giảng đang trả lời',
        say: 'Whisper chép câu hỏi thành chữ, trợ giảng trả lời từng bước và đọc to.',
        hold: 2,
      },
    ],
  },

  // ─────────────── 8. Học tập trung, thẻ ôn, huy hiệu, widget ───────────────
  {
    id: '09-tap-trung-the-on',
    title: 'Học tập trung, thẻ ôn, huy hiệu và widget',
    layout: 'one',
    devices: ['A'],
    setup: [A('home')],
    beats: [
      {
        say: 'Cuối cùng là thói quen học: điện thoại dễ làm học sinh mất tập trung nhất.',
      },
      {
        say: 'Minh Anh chọn Tập trung.',
        show: A('locate', { target: t('Tập trung') }),
        tap: true,
      },
      {
        pre: [A('wait', { any: [t('Khu vườn của bạn')] })],
        say: 'Mỗi phiên học trồng một cây, bản demo rút còn một phút. Rời ứng dụng quá mười giây thì cây héo.',
        show: A('locate', { target: t('Khu vườn của bạn'), scroll: true }),
        hold: 1,
      },
      {
        say: 'Thẻ ôn dùng phương pháp Leitner: nhớ thì thẻ lên hộp, quên thì quay lại hộp đầu.',
        run: [A('back'), A('home'), A('tap', { target: t('Thẻ ôn') })],
        show: A('locate', { target: t('Thẻ ôn buổi học: Toán (bài ôn mẫu)'), scroll: true }),
        tap: true,
      },
      {
        say: 'Chạm để lật thẻ, rồi chấm Đã nhớ.',
        show: A('locate', { target: t('Chạm để lật thẻ') }),
        tap: true,
        then: [A('idle', { ms: 1500 }), A('tap', { target: t('Đã nhớ') })],
      },
      {
        say: 'Điểm kinh nghiệm, cấp độ và huy hiệu ghi nhận việc học đều đặn.',
        run: [A('toShell'), A('tab', { label: 'Tài khoản' }), A('tap', { target: t('Thành tích') })],
        hold: 1.5,
      },
      {
        say: 'Ngoài màn hình chính, widget Buổi học tới nhắc lịch mà không cần mở ứng dụng.',
        run: [A('showWidget')],
        hold: 2,
      },
    ],
  },

  // ───────────── 9b (Đợt 21). Web quản trị (desktop, đã đăng nhập sẵn ngoài lúc quay) ─────────────
  {
    id: '09b-quan-tri-web',
    title: 'Trang quản trị trên web',
    layout: 'desk',
    devices: ['W'],
    beats: [
      {
        say: 'Phía quản trị dùng trang web. Trang tổng quan gom việc cần làm và dòng tiền ba mươi ngày.',
        run: [W('goto', { path: '/quan-tri' }), W('idle', { ms: 1500 })],
        show: W('locate', { target: 'chart' }),
        hold: 0.6,
      },
      {
        say: 'Hồ sơ gia sư mới được quản trị xem bằng cấp rồi mới duyệt.',
        run: [W('goto', { path: '/quan-tri/gia-su' }), W('idle', { ms: 1200 })],
        show: W('locate', { target: 'firstRow' }),
        hold: 0.6,
      },
      {
        say: 'Thanh toán, khiếu nại, rút tiền và mã giảm giá đều đối soát tại đây.',
        run: [W('goto', { path: '/quan-tri/tai-chinh' }), W('idle', { ms: 1500 })],
        hold: 0.8,
      },
    ],
  },

  // ───────────────────────────── 9. Kiểm thử ─────────────────────────────
  {
    id: '10-kiem-thu',
    title: 'Kiểm thử',
    layout: 'card',
    beats: [
      {
        say: 'Mỗi tính năng đều có kiểm thử tự động, chạy lại sau mỗi đợt sửa.',
        card: 'tests',
      },
      {
        say: `Backend có ${TESTS.unit} kiểm thử đơn vị, ${TESTS.integration} kiểm thử tích hợp trên PostgreSQL thật, và ${TESTS.aiEval} kiểm thử đánh giá AI.`,
        card: 'tests',
      },
      {
        say: `Ứng dụng di động có ${TESTS.mobile} kiểm thử, web có ${TESTS.web}. Toàn bộ kịch bản demo còn chạy tự động trên máy ảo Android.`,
        card: 'tests',
      },
    ],
  },

  // ─────────────────────────────── 10. Kết ───────────────────────────────
  {
    id: '11-ket',
    title: 'Gia Sư Việt',
    layout: 'card',
    beats: [
      {
        say: 'Tóm lại, Gia Sư Việt kết nối học viên với gia sư, quản lý lịch học và thanh toán an toàn, và đưa trợ giảng AI chạy cục bộ vào ngay trong buổi học.',
        card: 'end',
      },
      {
        say: 'Cảm ơn thầy cô và các bạn đã theo dõi.',
        card: 'end',
        hold: 1.5,
      },
    ],
  },
]

/** Lời giảng mẫu (cô/thầy đọc, giọng HoaiMy) và câu hỏi giọng nói mẫu. */
export const MEDIA_SPEECH = {
  'loi-giang': {
    voice: 'vi-VN-HoaiMyNeural',
    rate: '-8%',
    text: 'Các em chú ý nhé. Với phương trình bậc hai a x bình phương cộng b x cộng c bằng không, ta tính đen ta bằng b bình phương trừ bốn a c. Nếu đen ta lớn hơn không, phương trình có hai nghiệm phân biệt. Nếu đen ta bằng không, phương trình có nghiệm kép. Còn nếu đen ta nhỏ hơn không thì phương trình vô nghiệm. Vậy phương trình có nghiệm khi đen ta lớn hơn hoặc bằng không.',
  },
  'cau-hoi': {
    voice: 'vi-VN-HoaiMyNeural',
    rate: '+0%',
    text: 'Khi nào phương trình bậc hai có nghiệm kép?',
  },
}

/** Giọng đọc lời thoại. */
export const NARRATOR = { voice: 'vi-VN-NamMinhNeural', rate: '+6%' }
