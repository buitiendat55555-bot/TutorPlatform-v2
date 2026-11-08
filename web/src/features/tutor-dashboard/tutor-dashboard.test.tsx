import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import type { components } from '@/api/generated/schema'
import { authStore } from '@/features/auth'
import { authResponse, meResponse, tutorUser } from '@/test/fixtures/auth'
import { catalogHandlers } from '@/test/fixtures/tutors'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { cellsToSlots, gridRows, normalizeSlots, slotsToCells } from './availability'
import { isAllowedVideoUrl, validateCertificateFile } from './schemas'

type Profile = components['schemas']['MyTutorProfileDto']
type Slot = components['schemas']['AvailabilitySlotDto']

const PROFILE_URL = '/gia-su-cua-toi/ho-so'
const AVAILABILITY_URL = '/gia-su-cua-toi/lich-ranh'

function signInTutor() {
  authStore.setSession(authResponse(tutorUser))
  server.use(
    http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))),
    http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse(tutorUser))),
  )
}

function profile(overrides: Partial<Profile> = {}): Profile {
  return {
    id: 'tp-1',
    status: 'Approved',
    rejectionReason: null,
    hourlyRate: 250000,
    teachingMode: 'Online',
    bio: 'Dạy Toán THPT.',
    yearsOfExperience: 5,
    area: null,
    introVideoUrl: null,
    ratingAverage: 4.8,
    reviewCount: 12,
    subjects: [
      {
        subjectId: 'sub-toan',
        subjectName: 'Toán',
        gradeLevelId: 'grade-thpt',
        gradeLevelName: 'THPT',
      },
    ],
    certificates: [],
    createdAt: '2026-10-01T00:00:00Z',
    updatedAt: null,
    ...overrides,
  }
}

function mockProfile(p: Profile | null) {
  server.use(
    http.get(apiUrl('/api/tutors/me/profile'), () =>
      p ? HttpResponse.json(p) : problem(404, 'tutor.profile_not_found'),
    ),
  )
}

function setDesktop(desktop: boolean) {
  window.matchMedia = (query: string) =>
    ({
      matches: desktop && query.includes('min-width: 768px'),
      media: query,
      onchange: null,
      addEventListener: () => {},
      removeEventListener: () => {},
      addListener: () => {},
      removeListener: () => {},
      dispatchEvent: () => false,
    }) as MediaQueryList
}
const originalMatchMedia = window.matchMedia

beforeEach(() => {
  signInTutor()
})

afterEach(() => {
  window.matchMedia = originalMatchMedia
})

describe('availability (thuần)', () => {
  it('gộp ô liền kề thành một khung, khung muộn nhất kết thúc 23:30', () => {
    const cells = slotsToCells([
      { dayOfWeek: 'Monday', startTime: '19:00:00', endTime: '21:00:00' },
      { dayOfWeek: 'Monday', startTime: '21:00:00', endTime: '23:30:00' },
      { dayOfWeek: 'Sunday', startTime: '08:00:00', endTime: '09:00:00' },
    ])
    expect(cellsToSlots(cells)).toEqual<Slot[]>([
      { dayOfWeek: 'Monday', startTime: '19:00:00', endTime: '23:30:00' },
      { dayOfWeek: 'Sunday', startTime: '08:00:00', endTime: '09:00:00' },
    ])
    // Ô 23:30 (sẽ kết thúc 24:00 — không hợp lệ với TimeOnly) bị bỏ.
    cells.add('1:1410')
    expect(cellsToSlots(cells)[0]!.endTime).toBe('23:30:00')
  })

  it('khung lệch bước 30 phút/quá 23:30 ⇒ làm tròn vào trong và được báo (không mất âm thầm)', () => {
    const { cells, adjusted } = normalizeSlots([
      { dayOfWeek: 'Monday', startTime: '08:15:00', endTime: '09:45:00' },
      { dayOfWeek: 'Tuesday', startTime: '22:00:00', endTime: '23:59:00' },
      { dayOfWeek: 'Wednesday', startTime: '10:10:00', endTime: '10:40:00' },
      { dayOfWeek: 'Thursday', startTime: '07:00:00', endTime: '08:00:00' },
    ])
    expect(cellsToSlots(cells)).toEqual<Slot[]>([
      { dayOfWeek: 'Monday', startTime: '08:30:00', endTime: '09:30:00' },
      { dayOfWeek: 'Tuesday', startTime: '22:00:00', endTime: '23:30:00' },
      { dayOfWeek: 'Thursday', startTime: '07:00:00', endTime: '08:00:00' },
    ])
    expect(adjusted).toEqual([
      { day: 1, original: { start: 495, end: 585 }, rounded: { start: 510, end: 570 } },
      { day: 2, original: { start: 1320, end: 1439 }, rounded: { start: 1320, end: 1410 } },
      { day: 3, original: { start: 610, end: 640 }, rounded: null },
    ])
  })

  it('lưới bắt đầu 06:00, sớm hơn nếu có khung sớm; dòng cuối 23:00', () => {
    expect(gridRows(new Set())[0]).toBe(360)
    expect(gridRows(new Set())).toContain(1380)
    expect(gridRows(new Set()).at(-1)).toBe(1380)
    expect(gridRows(new Set(['2:300']))[0]).toBe(300)
  })

  it('video chỉ nhận https YouTube/Vimeo; tệp sai loại/quá cỡ bị chặn', () => {
    expect(isAllowedVideoUrl('https://www.youtube.com/watch?v=abc123')).toBe(true)
    expect(isAllowedVideoUrl('https://youtu.be/abc123')).toBe(true)
    expect(isAllowedVideoUrl('http://www.youtube.com/watch?v=abc123')).toBe(false)
    expect(isAllowedVideoUrl('https://evil.example/watch')).toBe(false)
    expect(isAllowedVideoUrl('https://youtube.com:8443/x')).toBe(false)
    const pdf = new File(['x'], 'bang.pdf', { type: 'application/pdf' })
    expect(validateCertificateFile(pdf)).toBeNull()
    expect(
      validateCertificateFile(new File(['x'], 'a.exe', { type: 'application/x-msdownload' })),
    ).toMatch(/không phải PDF/)
    const big = new File([new Uint8Array(5 * 1024 * 1024 + 1)], 'to.png', { type: 'image/png' })
    expect(validateCertificateFile(big)).toMatch(/lớn hơn 5 MB/)
  })
})

describe('TutorProfileEditPage', () => {
  it('hồ sơ Pending ⇒ thông điệp chờ duyệt', async () => {
    mockProfile(profile({ status: 'Pending' }))
    renderRoute(PROFILE_URL)
    expect(await screen.findByText('Hồ sơ đang chờ duyệt')).toBeInTheDocument()
    expect(screen.getAllByText('Chờ duyệt').length).toBeGreaterThan(0)
  })

  it('hồ sơ bị từ chối ⇒ lý do nổi bật + nút gửi duyệt lại', async () => {
    mockProfile(profile({ status: 'Rejected', rejectionReason: 'Bằng cấp mờ, <b>chụp lại</b>.' }))
    renderRoute(PROFILE_URL)
    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('Hồ sơ chưa được duyệt')
    // Lý do hiển thị dạng chữ, không render HTML.
    expect(within(alert).getByText('Bằng cấp mờ, <b>chụp lại</b>.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Lưu và gửi duyệt lại' })).toBeInTheDocument()
  })

  it('chưa có hồ sơ: validate học phí/kinh nghiệm/khu vực/URL video phía client', async () => {
    mockProfile(null)
    let calls = 0
    server.use(
      http.put(apiUrl('/api/tutors/me/profile'), () => {
        calls += 1
        return HttpResponse.json(profile({ status: 'Pending' }), { status: 201 })
      }),
    )
    renderRoute(PROFILE_URL)
    expect(await screen.findByText('Bạn chưa có hồ sơ gia sư')).toBeInTheDocument()
    expect(screen.getByRole('tab', { name: 'Môn dạy' })).toBeDisabled()

    await userEvent.type(screen.getByLabelText('Học phí mỗi giờ (VND)'), '0')
    const exp = screen.getByLabelText('Số năm kinh nghiệm')
    await userEvent.clear(exp)
    await userEvent.type(exp, '99')
    await userEvent.click(screen.getByRole('radio', { name: /Tại nhà/ }))
    await userEvent.type(
      screen.getByLabelText('Video giới thiệu (không bắt buộc)'),
      'http://evil.example/v',
    )
    await userEvent.click(screen.getByRole('button', { name: 'Tạo hồ sơ và gửi duyệt' }))

    expect(await screen.findByText(/Nhập học phí từ 1 ₫ tới 10\.000\.000 ₫/)).toBeInTheDocument()
    expect(screen.getByText('Nhập số năm từ 0 tới 80.')).toBeInTheDocument()
    expect(screen.getByText('Nhập khu vực khi nhận dạy tại nhà.')).toBeInTheDocument()
    expect(screen.getByText('Chỉ nhận đường dẫn https từ YouTube hoặc Vimeo.')).toBeInTheDocument()
    expect(calls).toBe(0)
  })

  it('tạo hồ sơ: học phí có dấu chấm ⇒ số nguyên; lỗi server đổ vào đúng trường', async () => {
    mockProfile(null)
    const bodies: unknown[] = []
    server.use(
      http.put(apiUrl('/api/tutors/me/profile'), async ({ request }) => {
        bodies.push(await request.json())
        if (bodies.length === 1)
          return problem(400, undefined, { errors: { HourlyRate: ['Học phí vượt mức cho phép.'] } })
        return problem(400, 'tutor.invalid_intro_video')
      }),
    )
    renderRoute(PROFILE_URL)
    await userEvent.type(await screen.findByLabelText('Học phí mỗi giờ (VND)'), '250.000')
    await userEvent.click(screen.getByRole('button', { name: 'Tạo hồ sơ và gửi duyệt' }))
    expect(await screen.findByText('Học phí vượt mức cho phép.')).toBeInTheDocument()
    expect(bodies[0]).toEqual({
      hourlyRate: 250000,
      teachingMode: 'Online',
      yearsOfExperience: 0,
      area: null,
      bio: null,
      introVideoUrl: null,
    })
    expect(screen.getByLabelText('Học phí mỗi giờ (VND)')).toHaveAttribute('aria-invalid', 'true')

    await userEvent.click(screen.getByRole('button', { name: 'Tạo hồ sơ và gửi duyệt' }))
    expect(
      await screen.findByText('Đường dẫn video chỉ nhận YouTube hoặc Vimeo.'),
    ).toBeInTheDocument()
    expect(screen.getByLabelText('Video giới thiệu (không bắt buộc)')).toHaveAttribute(
      'aria-invalid',
      'true',
    )
  })

  it('lỗi tải hồ sơ ⇒ thử lại', async () => {
    server.use(http.get(apiUrl('/api/tutors/me/profile'), () => problem(403)))
    renderRoute(PROFILE_URL)
    expect(await screen.findByText('Chưa tải được hồ sơ gia sư')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Thử lại' })).toBeInTheDocument()
  })

  it('môn dạy: thêm cặp, chặn trùng, lưu thay toàn bộ', async () => {
    mockProfile(profile())
    let body: unknown
    server.use(
      ...catalogHandlers,
      http.put(apiUrl('/api/tutors/me/subjects'), async ({ request }) => {
        body = await request.json()
        return HttpResponse.json([])
      }),
    )
    renderRoute(`${PROFILE_URL}?muc=mon-day`)
    const subject = await screen.findByLabelText('Môn học')
    await userEvent.selectOptions(subject, 'sub-toan')
    await userEvent.selectOptions(screen.getByLabelText('Cấp học'), 'grade-thpt')
    await userEvent.click(screen.getByRole('button', { name: 'Thêm môn' }))
    expect(screen.getByRole('alert')).toHaveTextContent('đã có trong danh sách')
    await userEvent.selectOptions(subject, 'sub-ielts')
    await userEvent.selectOptions(screen.getByLabelText('Cấp học'), 'grade-thcs')
    await userEvent.click(screen.getByRole('button', { name: 'Thêm môn' }))
    expect(screen.getByText('IELTS · THCS')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Lưu môn dạy' }))
    await waitFor(() =>
      expect(body).toEqual({
        items: [
          { subjectId: 'sub-toan', gradeLevelId: 'grade-thpt' },
          { subjectId: 'sub-ielts', gradeLevelId: 'grade-thcs' },
        ],
      }),
    )
  })

  it('bằng cấp: sai loại/quá cỡ bị chặn trước khi gửi; hợp lệ ⇒ multipart', async () => {
    mockProfile(profile())
    const uploads: string[] = []
    server.use(
      http.post(apiUrl('/api/tutors/me/certificates'), async ({ request }) => {
        uploads.push(request.headers.get('content-type') ?? '')
        return HttpResponse.json(
          {
            id: 'c1',
            title: 'Cử nhân',
            fileName: 'bang.pdf',
            contentType: 'application/pdf',
            sizeBytes: 3,
            uploadedAt: '2026-11-08T00:00:00Z',
          },
          { status: 201 },
        )
      }),
    )
    renderRoute(`${PROFILE_URL}?muc=bang-cap`)
    const input = await screen.findByLabelText('Chọn tệp bằng cấp để tải lên')
    await userEvent.type(screen.getByLabelText('Tên bằng cấp'), 'Cử nhân')

    await userEvent.upload(
      input,
      new File(['x'], 'virus.exe', { type: 'application/x-msdownload' }),
      { applyAccept: false },
    )
    expect(
      await screen.findByText(/"virus\.exe" không phải PDF, JPEG hoặc PNG/),
    ).toBeInTheDocument()
    await userEvent.upload(
      screen.getByLabelText('Chọn tệp bằng cấp để tải lên'),
      new File([new Uint8Array(5 * 1024 * 1024 + 1)], 'to.png', { type: 'image/png' }),
    )
    expect(await screen.findByText(/"to\.png" lớn hơn 5 MB/)).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Tải lên' }))
    expect(await screen.findByText('Chọn một tệp để tải lên.')).toBeInTheDocument()
    expect(uploads).toHaveLength(0)

    await userEvent.upload(
      screen.getByLabelText('Chọn tệp bằng cấp để tải lên'),
      new File(['pdf'], 'bang.pdf', { type: 'application/pdf' }),
    )
    await userEvent.click(screen.getByRole('button', { name: 'Tải lên' }))
    await waitFor(() => expect(uploads).toHaveLength(1))
    expect(uploads[0]).toMatch(/^multipart\/form-data; boundary=/)
    expect(await screen.findByText('Đã tải lên bằng cấp.')).toBeInTheDocument()
  })

  it('đủ 10 tệp ⇒ ẩn form tải lên; xoá qua hộp thoại xác nhận', async () => {
    const certs = Array.from({ length: 10 }, (_, i) => ({
      id: `c${i}`,
      title: `Chứng chỉ ${i}`,
      fileName: `cc${i}.pdf`,
      contentType: 'application/pdf',
      sizeBytes: 2048,
      uploadedAt: '2026-11-01T00:00:00Z',
    }))
    mockProfile(profile({ certificates: certs }))
    let deleted = ''
    server.use(
      http.delete(apiUrl('/api/tutors/me/certificates/:id'), ({ params }) => {
        deleted = String(params.id)
        return new HttpResponse(null, { status: 204 })
      }),
    )
    renderRoute(`${PROFILE_URL}?muc=bang-cap`)
    expect(await screen.findByText(/Đã đủ 10 tệp/)).toBeInTheDocument()
    expect(screen.queryByLabelText('Chọn tệp bằng cấp để tải lên')).not.toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Xoá Chứng chỉ 3' }))
    const dialog = await screen.findByRole('alertdialog')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Xoá tệp' }))
    await waitFor(() => expect(deleted).toBe('c3'))
  })
})

describe('AvailabilityPage', () => {
  it('chọn ô liền kề rồi lưu ⇒ PUT khung đã gộp tới 23:30', async () => {
    setDesktop(true)
    mockProfile(profile())
    let body: unknown
    server.use(
      http.get(apiUrl('/api/tutors/me/availability'), () =>
        HttpResponse.json([{ dayOfWeek: 'Monday', startTime: '19:00:00', endTime: '22:30:00' }]),
      ),
      http.put(apiUrl('/api/tutors/me/availability'), async ({ request }) => {
        body = await request.json()
        return HttpResponse.json((body as { slots: Slot[] }).slots)
      }),
    )
    renderRoute(AVAILABILITY_URL)
    expect(await screen.findByText('19:00–22:30')).toBeInTheDocument()
    expect(screen.getByText(/1 khung · 3,5 giờ mỗi tuần/)).toBeInTheDocument()

    await userEvent.click(screen.getByRole('gridcell', { name: 'Thứ Hai 22:30, không rảnh' }))
    const last = screen.getByRole('gridcell', { name: 'Thứ Hai 23:00, không rảnh' })
    last.focus()
    await userEvent.keyboard(' ')
    expect(screen.getByText('19:00–23:30')).toBeInTheDocument()
    expect(screen.queryByRole('gridcell', { name: /^Thứ Hai 23:30/ })).not.toBeInTheDocument()

    await userEvent.click(screen.getByRole('button', { name: 'Lưu thay đổi' }))
    await waitFor(() =>
      expect(body).toEqual({
        slots: [{ dayOfWeek: 'Monday', startTime: '19:00:00', endTime: '23:30:00' }],
      }),
    )
    await waitFor(() =>
      expect(screen.queryByRole('button', { name: 'Lưu thay đổi' })).not.toBeInTheDocument(),
    )
  })

  it('hoàn tác bỏ thay đổi; lỗi chồng lấn từ server hiển thị', async () => {
    setDesktop(true)
    mockProfile(profile())
    server.use(
      http.get(apiUrl('/api/tutors/me/availability'), () => HttpResponse.json([])),
      http.put(apiUrl('/api/tutors/me/availability'), () =>
        problem(400, 'tutor.overlapping_availability'),
      ),
    )
    renderRoute(AVAILABILITY_URL)
    expect(await screen.findByText(/Chưa có khung rảnh nào/)).toBeInTheDocument()
    await userEvent.click(screen.getByRole('gridcell', { name: 'Chủ Nhật 08:00, không rảnh' }))
    expect(screen.getByRole('gridcell', { name: /^Chủ Nhật 08:00, đang rảnh/ })).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Lưu thay đổi' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('chồng lên nhau')
    await userEvent.click(screen.getByRole('button', { name: 'Hoàn tác' }))
    expect(screen.getByRole('gridcell', { name: 'Chủ Nhật 08:00, không rảnh' })).toBeInTheDocument()
  })

  it('khung đã lưu lệch bước ⇒ cảnh báo đã làm tròn trước khi lưu', async () => {
    setDesktop(true)
    mockProfile(profile())
    server.use(
      http.get(apiUrl('/api/tutors/me/availability'), () =>
        HttpResponse.json([{ dayOfWeek: 'Monday', startTime: '08:15:00', endTime: '09:45:00' }]),
      ),
    )
    renderRoute(AVAILABILITY_URL)
    expect(await screen.findByText(/không theo bước 30 phút/)).toBeInTheDocument()
    expect(screen.getByText('Thứ Hai: 08:15–09:45 → 08:30–09:30')).toBeInTheDocument()
  })

  it('kéo chọn bị trình duyệt huỷ (pointercancel) ⇒ bỏ vùng kéo, không đổi lịch', async () => {
    setDesktop(true)
    mockProfile(profile())
    server.use(http.get(apiUrl('/api/tutors/me/availability'), () => HttpResponse.json([])))
    renderRoute(AVAILABILITY_URL)
    const cell = await screen.findByRole('gridcell', { name: 'Chủ Nhật 08:00, không rảnh' })
    expect(screen.getByRole('grid')).toHaveClass('touch-none')
    fireEvent.pointerDown(cell, { pointerId: 1 })
    fireEvent(window, new Event('pointercancel'))
    fireEvent(window, new Event('pointerup'))
    expect(screen.getByRole('gridcell', { name: 'Chủ Nhật 08:00, không rảnh' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Lưu thay đổi' })).not.toBeInTheDocument()
  })

  it('mobile: danh sách theo thứ, thêm khung bằng 2 ô chọn giờ', async () => {
    setDesktop(false)
    mockProfile(profile())
    server.use(http.get(apiUrl('/api/tutors/me/availability'), () => HttpResponse.json([])))
    renderRoute(AVAILABILITY_URL)
    const buttons = await screen.findAllByRole('button', { name: 'Thêm khung' })
    await userEvent.click(buttons[0]!)
    const to = screen.getByLabelText('Đến')
    await userEvent.selectOptions(to, '1410')
    await userEvent.click(within(to.closest('li')!).getByRole('button', { name: 'Thêm khung' }))
    expect(screen.getByText('18:00–23:30')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Bỏ khung 18:00–23:30' })).toBeInTheDocument()
  })

  it('chưa có hồ sơ ⇒ hướng dẫn tạo hồ sơ', async () => {
    mockProfile(null)
    renderRoute(AVAILABILITY_URL)
    expect(await screen.findByRole('link', { name: 'Tạo hồ sơ' })).toHaveAttribute(
      'href',
      PROFILE_URL,
    )
  })
})
