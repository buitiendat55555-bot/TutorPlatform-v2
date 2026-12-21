import { createBrowserRouter, type RouteObject } from 'react-router'

import { AppShellRoute, type ShellHandle } from '@/app/layouts/AppShellRoute'
import { FullscreenLayout } from '@/app/layouts/FullscreenLayout'
import { PublicLayout } from '@/app/layouts/PublicLayout'
import { NotFoundPage } from '@/app/NotFoundPage'
import { RouteError } from '@/app/RouteError'
import { RequireAuth } from '@/features/auth'

/**
 * Trang tải lười theo feature (code splitting): bundle chính chỉ còn khung, router, xác thực;
 * form (zod, react-hook-form) và từng nhóm trang nằm ở chunk riêng.
 */
const page = (load: () => Promise<{ Component: RouteObject['Component'] }>) => load

const AccountRoute = page(async () => ({
  Component: (await import('@/features/account/AccountPage')).AccountPage,
}))
const HomeRoute = page(async () => ({
  Component: (await import('@/features/public/HomePage')).HomePage,
}))
const SearchRoute = page(async () => ({
  Component: (await import('@/features/tutors/pages/SearchPage')).SearchPage,
}))
const TutorProfileRoute = page(async () => ({
  Component: (await import('@/features/tutors/pages/TutorProfilePage')).TutorProfilePage,
}))
const BookingWizardRoute = page(async () => ({
  Component: (await import('@/features/booking/pages/BookingWizardPage')).BookingWizardPage,
}))
const CheckoutRoute = page(async () => ({
  Component: (await import('@/features/payments/pages/CheckoutPage')).CheckoutPage,
}))
const PaymentResultRoute = page(async () => ({
  Component: (await import('@/features/payments/pages/PaymentResultPage')).PaymentResultPage,
}))
const MyBookingsRoute = page(async () => ({
  Component: (await import('@/features/student/pages/MyBookingsPage')).MyBookingsPage,
}))
const BookingDetailRoute = page(async () => ({
  Component: (await import('@/features/student/pages/BookingDetailPage')).BookingDetailPage,
}))
const AchievementsRoute = page(async () => ({
  Component: (await import('@/features/gamification/pages/AchievementsPage')).AchievementsPage,
}))
const AssignmentsRoute = page(async () => ({
  Component: (await import('@/features/assignments/pages/AssignmentsPage')).AssignmentsPage,
}))
const AssignmentDetailRoute = page(async () => ({
  Component: (await import('@/features/assignments/pages/AssignmentDetailPage'))
    .AssignmentDetailPage,
}))
const WalletRoute = page(async () => ({
  Component: (await import('@/features/wallet/pages/WalletPage')).WalletPage,
}))
const TutorProfileEditRoute = page(async () => ({
  Component: (await import('@/features/tutor-dashboard/pages/TutorProfileEditPage'))
    .TutorProfileEditPage,
}))
const AvailabilityRoute = page(async () => ({
  Component: (await import('@/features/tutor-dashboard/pages/AvailabilityPage')).AvailabilityPage,
}))
const TutorHomeRoute = page(async () => ({
  Component: (await import('@/features/tutor-dashboard/pages/TutorHomePage')).TutorHomePage,
}))
const TutorBookingsRoute = page(async () => ({
  Component: (await import('@/features/tutor-dashboard/pages/TutorBookingsPage')).TutorBookingsPage,
}))
const WithdrawalsRoute = page(async () => ({
  Component: (await import('@/features/wallet/pages/WithdrawalsPage')).WithdrawalsPage,
}))
const AdminTutorsRoute = page(async () => ({
  Component: (await import('@/features/admin/pages/TutorReviewListPage')).TutorReviewListPage,
}))
const AdminTutorRoute = page(async () => ({
  Component: (await import('@/features/admin/pages/TutorReviewDetailPage')).TutorReviewDetailPage,
}))
const AdminUsersRoute = page(async () => ({
  Component: (await import('@/features/admin/pages/UsersPage')).UsersPage,
}))
const AdminHomeRoute = page(async () => ({
  Component: (await import('@/features/admin/pages/AdminHomePage')).AdminHomePage,
}))
const AdminPaymentsRoute = page(async () => ({
  Component: (await import('@/features/admin/pages/PaymentsPage')).PaymentsPage,
}))
const AdminDisputesRoute = page(async () => ({
  Component: (await import('@/features/admin/pages/DisputesPage')).DisputesPage,
}))
const AdminWithdrawalsRoute = page(async () => ({
  Component: (await import('@/features/admin/pages/WithdrawalsAdminPage')).WithdrawalsAdminPage,
}))
const AdminFinanceRoute = page(async () => ({
  Component: (await import('@/features/admin/pages/FinancePage')).FinancePage,
}))
const AdminCouponsRoute = page(async () => ({
  Component: (await import('@/features/coupons/pages/AdminCouponsPage')).AdminCouponsPage,
}))
const PrivacyRoute = page(async () => ({
  Component: (await import('@/features/legal/LegalPage')).PrivacyPage,
}))
const TermsRoute = page(async () => ({
  Component: (await import('@/features/legal/LegalPage')).TermsPage,
}))
const BlogListRoute = page(async () => ({
  Component: (await import('@/features/blog/pages/BlogListPage')).BlogListPage,
}))
const BlogPostRoute = page(async () => ({
  Component: (await import('@/features/blog/pages/BlogPostPage')).BlogPostPage,
}))
const AdminBlogRoute = page(async () => ({
  Component: (await import('@/features/blog/pages/AdminBlogPage')).AdminBlogPage,
}))
const AdminAiRoute = page(async () => ({
  Component: (await import('@/features/admin/pages/AiOverviewPage')).AiOverviewPage,
}))
const NotificationsRoute = page(async () => ({
  Component: (await import('@/features/notifications/pages/NotificationsPage')).NotificationsPage,
}))
const ChatRoute = page(async () => ({
  Component: (await import('@/features/chat/pages/ChatPage')).ChatPage,
}))
const ClassroomRoute = page(async () => ({
  Component: (await import('@/features/classroom/pages/ClassroomPage')).ClassroomPage,
}))
const QuizBattleLobbyRoute = page(async () => ({
  Component: (await import('@/features/quiz-battle/pages/QuizBattleLobbyPage')).QuizBattleLobbyPage,
}))
const QuizBattleMatchRoute = page(async () => ({
  Component: (await import('@/features/quiz-battle/pages/QuizBattleMatchPage')).QuizBattleMatchPage,
}))
const AdminQuizBattleRoute = page(async () => ({
  Component: (await import('@/features/quiz-battle/pages/AdminQuizBattlePage')).AdminQuizBattlePage,
}))
const AssistantRoute = page(async () => ({
  Component: (await import('@/features/ai/pages/AssistantPage')).AssistantPage,
}))
const AiDocumentsRoute = page(async () => ({
  Component: (await import('@/features/ai/pages/DocumentsPage')).DocumentsPage,
}))
const StudyListRoute = page(async () => ({
  Component: (await import('@/features/ai/pages/StudyListPage')).StudyListPage,
}))
const StudyItemRoute = page(async () => ({
  Component: (await import('@/features/ai/pages/StudyItemPage')).StudyItemPage,
}))
const StudyPlanRoute = page(async () => ({
  Component: (await import('@/features/ai/pages/StudyPlanPage')).StudyPlanPage,
}))
const TutorMatchRoute = page(async () => ({
  Component: (await import('@/features/ai/pages/TutorMatchPage')).TutorMatchPage,
}))
const LoginRoute = page(async () => ({
  Component: (await import('@/features/auth/pages/LoginPage')).LoginPage,
}))
const RegisterRoute = page(async () => ({
  Component: (await import('@/features/auth/pages/RegisterPage')).RegisterPage,
}))
const ForgotPasswordRoute = page(async () => ({
  Component: (await import('@/features/auth/pages/ForgotPasswordPage')).ForgotPasswordPage,
}))
const ConfirmEmailRoute = page(async () => ({
  Component: (await import('@/features/auth/pages/ConfirmEmailPage')).ConfirmEmailPage,
}))
const ResetPasswordRoute = page(async () => ({
  Component: (await import('@/features/auth/pages/ResetPasswordPage')).ResetPasswordPage,
}))

const GuestRoute = page(async () => ({
  Component: (await import('@/features/guest/GuestPage')).GuestPage,
}))
const PresentRoute = page(async () => ({
  Component: (await import('@/features/guest/PresentPage')).PresentPage,
}))

/** Trang chỉ có ở môi trường phát triển (W15). */
const devRoutes: RouteObject[] = import.meta.env.DEV
  ? [
      {
        path: '/_design',
        lazy: async () => ({
          Component: (await import('@/features/design/DesignPage')).DesignPage,
        }),
      },
    ]
  : []

/**
 * Bảng route (thiết kế §2). Mỗi khung có một route con không đường dẫn mang `ErrorBoundary`
 * để lỗi trang vẫn giữ header/sidebar; route gốc có `ErrorBoundary` dự phòng.
 */
export const routes: RouteObject[] = [
  {
    id: 'root',
    ErrorBoundary: RouteError,
    // Route lười (lazy) ở lần tải đầu cần phần tử chờ; nền trang đã đủ, không vẽ gì thêm.
    HydrateFallback: () => null,
    children: [
      {
        Component: PublicLayout,
        children: [
          {
            ErrorBoundary: RouteError,
            children: [
              { index: true, lazy: HomeRoute },
              { path: '/tim-gia-su', lazy: SearchRoute },
              { path: '/gia-su/:id', lazy: TutorProfileRoute },
              { path: '/privacy', lazy: PrivacyRoute },
              { path: '/terms', lazy: TermsRoute },
              { path: '/blog', lazy: BlogListRoute },
              { path: '/blog/:slug', lazy: BlogPostRoute },
              { path: '/dang-nhap', lazy: LoginRoute },
              { path: '/dang-ky', lazy: RegisterRoute },
              { path: '/quen-mat-khau', lazy: ForgotPasswordRoute },
              { path: '/confirm-email', lazy: ConfirmEmailRoute },
              { path: '/reset-password', lazy: ResetPasswordRoute },
              ...devRoutes,
              { path: '*', Component: NotFoundPage },
            ],
          },
        ],
      },
      {
        // Sau đăng nhập: AppShell theo vai trò; từng nhóm trang chặn vai trò (W8).
        Component: AppShellRoute,
        children: [
          {
            ErrorBoundary: RouteError,
            children: [
              // Mọi vai trò đã đăng nhập.
              { path: '/thong-bao', lazy: NotificationsRoute },
              { path: '/tai-khoan', lazy: AccountRoute },
              {
                element: <RequireAuth roles={['Student', 'Tutor']} />,
                children: [
                  {
                    path: '/tin-nhan',
                    lazy: ChatRoute,
                    handle: { flush: true } satisfies ShellHandle,
                  },
                  {
                    path: '/tin-nhan/:conversationId',
                    lazy: ChatRoute,
                    handle: { flush: true, hideBottomNav: true } satisfies ShellHandle,
                  },
                  // Trợ giảng AI (GĐ7): danh sách + thread như tin nhắn; trang con thường.
                  {
                    path: '/tro-giang',
                    lazy: AssistantRoute,
                    handle: { flush: true } satisfies ShellHandle,
                  },
                  {
                    path: '/tro-giang/moi',
                    lazy: AssistantRoute,
                    handle: { flush: true, hideBottomNav: true } satisfies ShellHandle,
                  },
                  {
                    path: '/tro-giang/:conversationId',
                    lazy: AssistantRoute,
                    handle: { flush: true, hideBottomNav: true } satisfies ShellHandle,
                  },
                  { path: '/tro-giang/tai-lieu', lazy: AiDocumentsRoute },
                  { path: '/tro-giang/on-tap', lazy: StudyListRoute },
                  { path: '/tro-giang/on-tap/:id', lazy: StudyItemRoute },
                  { path: '/tro-giang/ke-hoach', lazy: StudyPlanRoute },
                ],
              },
              {
                element: <RequireAuth roles={['Student']} />,
                children: [
                  { path: '/hoc-vien/lich-hoc', lazy: MyBookingsRoute },
                  { path: '/bai-tap', lazy: AssignmentsRoute },
                  { path: '/bai-tap/:id', lazy: AssignmentDetailRoute },
                  { path: '/tim-gia-su/goi-y', lazy: TutorMatchRoute },
                  { path: '/dat-lich/:tutorId', lazy: BookingWizardRoute },
                  { path: '/bookings/:id/thanh-toan', lazy: CheckoutRoute },
                  { path: '/payments/result', lazy: PaymentResultRoute },
                  { path: '/dau-tri', lazy: QuizBattleLobbyRoute },
                ],
              },
              {
                // Dùng chung học viên và gia sư; API chỉ trả lịch của chính mình (404 nếu không).
                element: <RequireAuth roles={['Student', 'Tutor']} />,
                children: [
                  { path: '/bookings/:id', lazy: BookingDetailRoute },
                  { path: '/vi', lazy: WalletRoute },
                  { path: '/thanh-tich', lazy: AchievementsRoute },
                ],
              },
              {
                element: <RequireAuth roles={['Tutor']} />,
                children: [
                  { path: '/gia-su-cua-toi', lazy: TutorHomeRoute },
                  { path: '/gia-su-cua-toi/lich-day', lazy: TutorBookingsRoute },
                  { path: '/gia-su-cua-toi/bai-tap', lazy: AssignmentsRoute },
                  { path: '/gia-su-cua-toi/bai-tap/:id', lazy: AssignmentDetailRoute },
                  { path: '/gia-su-cua-toi/ho-so', lazy: TutorProfileEditRoute },
                  { path: '/gia-su-cua-toi/lich-ranh', lazy: AvailabilityRoute },
                  { path: '/vi/rut-tien', lazy: WithdrawalsRoute },
                ],
              },
              {
                element: <RequireAuth roles={['Admin']} />,
                children: [
                  { path: '/quan-tri', lazy: AdminHomeRoute },
                  { path: '/quan-tri/gia-su', lazy: AdminTutorsRoute },
                  { path: '/quan-tri/gia-su/:id', lazy: AdminTutorRoute },
                  { path: '/quan-tri/nguoi-dung', lazy: AdminUsersRoute },
                  { path: '/quan-tri/thanh-toan', lazy: AdminPaymentsRoute },
                  { path: '/quan-tri/khieu-nai', lazy: AdminDisputesRoute },
                  { path: '/quan-tri/rut-tien', lazy: AdminWithdrawalsRoute },
                  { path: '/quan-tri/tai-chinh', lazy: AdminFinanceRoute },
                  { path: '/quan-tri/ma-giam-gia', lazy: AdminCouponsRoute },
                  { path: '/quan-tri/blog', lazy: AdminBlogRoute },
                  { path: '/quan-tri/tro-giang', lazy: AdminAiRoute },
                  { path: '/quan-tri/dau-tri', lazy: AdminQuizBattleRoute },
                ],
              },
            ],
          },
        ],
      },
      {
        // Phòng học toàn màn hình, không shell (W10).
        Component: FullscreenLayout,
        children: [
          {
            // Khách quét mã QR vào lớp học thử (Đợt 16): công khai, không cần đăng nhập.
            ErrorBoundary: RouteError,
            children: [
              { path: '/khach/:code?', lazy: GuestRoute },
              // Màn trình chiếu cho máy chiếu (Đợt 17): QR, bảng xếp hạng, hỏi đáp nổi bật.
              { path: '/trinh-chieu/:code?', lazy: PresentRoute },
            ],
          },
          {
            ErrorBoundary: RouteError,
            element: <RequireAuth roles={['Student', 'Tutor']} />,
            children: [{ path: '/phong-hoc/:sessionId', lazy: ClassroomRoute }],
          },
          {
            // Trận Đấu trí toàn màn hình (chỉ học viên).
            ErrorBoundary: RouteError,
            element: <RequireAuth roles={['Student']} />,
            children: [{ path: '/dau-tri/:matchId', lazy: QuizBattleMatchRoute }],
          },
        ],
      },
    ],
  },
]

export function createAppRouter() {
  return createBrowserRouter(routes)
}
