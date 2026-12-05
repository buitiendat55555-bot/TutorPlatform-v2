import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/forbidden_screen.dart';
import 'package:tutorplatform/app/main_shell.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/app/splash_screen.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/features/account/presentation/account_screen.dart';
import 'package:tutorplatform/features/account/presentation/admin_screen.dart';
import 'package:tutorplatform/features/ai/domain/document_view.dart';
import 'package:tutorplatform/features/ai/presentation/ai_assistant_screen.dart';
import 'package:tutorplatform/features/ai/presentation/ai_thread_screen.dart';
import 'package:tutorplatform/features/ai/presentation/document_viewer_screen.dart';
import 'package:tutorplatform/features/ai/presentation/documents_screen.dart';
import 'package:tutorplatform/features/ai/presentation/homework_screen.dart';
import 'package:tutorplatform/features/ai/presentation/session_review_screen.dart';
import 'package:tutorplatform/features/ai/presentation/study_item_screen.dart';
import 'package:tutorplatform/features/ai/presentation/study_items_screen.dart';
import 'package:tutorplatform/features/ai/presentation/tutor_match_screen.dart';
import 'package:tutorplatform/features/ai/presentation/voice_ask_screen.dart';
import 'package:tutorplatform/features/assignments/presentation/assignment_detail_screen.dart';
import 'package:tutorplatform/features/assignments/presentation/assignments_screen.dart';
import 'package:tutorplatform/features/auth/presentation/check_email_screen.dart';
import 'package:tutorplatform/features/auth/presentation/forgot_password_screen.dart';
import 'package:tutorplatform/features/auth/presentation/login_screen.dart';
import 'package:tutorplatform/features/auth/presentation/register_screen.dart';
import 'package:tutorplatform/features/blog/presentation/blog_list_screen.dart';
import 'package:tutorplatform/features/blog/presentation/blog_post_screen.dart';
import 'package:tutorplatform/features/booking/presentation/booking_wizard_screen.dart';
import 'package:tutorplatform/features/booking/presentation/checkout_screen.dart';
import 'package:tutorplatform/features/bookings/presentation/booking_detail_screen.dart';
import 'package:tutorplatform/features/bookings/presentation/my_bookings_screen.dart';
import 'package:tutorplatform/features/chat/presentation/chat_screen.dart';
import 'package:tutorplatform/features/chat/presentation/conversations_screen.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_screen.dart';
import 'package:tutorplatform/features/focus/presentation/focus_screen.dart';
import 'package:tutorplatform/features/gamification/presentation/achievements_screen.dart';
import 'package:tutorplatform/features/group_classes/presentation/group_classes_screen.dart';
import 'package:tutorplatform/features/home/home_screen.dart';
import 'package:tutorplatform/features/notifications/presentation/notifications_screen.dart';
import 'package:tutorplatform/features/payments/presentation/payment_result_screen.dart';
import 'package:tutorplatform/features/payments/presentation/payment_web_view_screen.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/battle_screen.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/lobby_screen.dart';
import 'package:tutorplatform/features/tutor_home/presentation/tutor_bookings_screen.dart';
import 'package:tutorplatform/features/tutor_home/presentation/tutor_home_screen.dart';
import 'package:tutorplatform/features/tutor_home/presentation/withdrawals_screen.dart';
import 'package:tutorplatform/features/tutors/presentation/search_screen.dart';
import 'package:tutorplatform/features/tutors/presentation/tutor_profile_screen.dart';
import 'package:tutorplatform/features/wallet/presentation/wallet_screen.dart';

export 'package:tutorplatform/app/route_guard.dart' show AppRoutes;

/// Router của ứng dụng. `redirect` đọc trạng thái phiên (xem
/// [computeRedirect]); mỗi lần phiên đổi, router được yêu cầu chạy lại
/// `redirect`.
final routerProvider = Provider<GoRouter>((ref) {
  final refresh = ValueNotifier<int>(0);
  ref
    ..listen(authControllerProvider, (_, _) => refresh.value++)
    ..onDispose(refresh.dispose);

  final router = GoRouter(
    refreshListenable: refresh,
    redirect: (context, state) =>
        computeRedirect(ref.read(authControllerProvider), state.uri),
    routes: [
      GoRoute(
        path: AppRoutes.splash,
        builder: (context, state) => const SplashScreen(),
      ),
      GoRoute(
        path: AppRoutes.login,
        builder: (context, state) => const LoginScreen(),
      ),
      GoRoute(
        path: AppRoutes.register,
        builder: (context, state) => const RegisterScreen(),
      ),
      GoRoute(
        path: AppRoutes.forgotPassword,
        builder: (context, state) => const ForgotPasswordScreen(),
      ),
      GoRoute(
        path: AppRoutes.checkEmail,
        builder: (context, state) => CheckEmailScreen(
          email: state.uri.queryParameters['email'] ?? '',
          confirmed: state.uri.queryParameters['confirmed'] == '1',
        ),
      ),
      GoRoute(
        path: AppRoutes.forbidden,
        builder: (context, state) => const ForbiddenScreen(),
      ),
      GoRoute(
        path: AppRoutes.admin,
        builder: (context, state) => const AdminScreen(),
      ),
      GoRoute(
        path: AppRoutes.search,
        builder: (context, state) => SearchScreen(
          initialQuery: state.uri.queryParameters['q'],
          initialSubjectId: state.uri.queryParameters['subjectId'],
        ),
      ),
      GoRoute(
        path: '/gia-su/:id',
        builder: (context, state) =>
            TutorProfileScreen(tutorId: state.pathParameters['id']!),
      ),
      GoRoute(
        path: '/dat-lich/:tutorId',
        builder: (context, state) =>
            BookingWizardScreen(tutorId: state.pathParameters['tutorId']!),
      ),
      GoRoute(
        path: '/bookings/:id/thanh-toan',
        builder: (context, state) =>
            CheckoutScreen(bookingId: state.pathParameters['id']!),
      ),
      GoRoute(
        path: '/bookings/:id',
        builder: (context, state) =>
            BookingDetailScreen(bookingId: state.pathParameters['id']!),
      ),
      GoRoute(
        path: AppRoutes.withdrawals,
        builder: (context, state) => const WithdrawalsScreen(),
      ),
      GoRoute(
        path: AppRoutes.aiAssistant,
        builder: (context, state) => const AiAssistantScreen(),
      ),
      GoRoute(
        path: AppRoutes.aiDocuments,
        builder: (context, state) =>
            DocumentsScreen(bookingId: state.uri.queryParameters['bookingId']),
      ),
      GoRoute(
        path: '${AppRoutes.aiDocuments}/:id',
        builder: (context, state) => DocumentViewerScreen(
          args: DocumentViewArgs(
            documentId: state.pathParameters['id']!,
            chunkIds: [
              for (final s in (state.uri.queryParameters['chunks'] ?? '').split(
                ',',
              ))
                if (s.isNotEmpty) s,
            ],
            focusChunkId: state.uri.queryParameters['focus'],
          ),
        ),
      ),
      GoRoute(
        path: AppRoutes.focus,
        builder: (context, state) => const FocusScreen(),
      ),
      GoRoute(
        path: AppRoutes.aiVoice,
        builder: (context, state) => const VoiceAskScreen(),
      ),
      GoRoute(
        path: AppRoutes.aiHomework,
        builder: (context, state) => const HomeworkScreen(),
      ),
      GoRoute(
        path: '${AppRoutes.sessionReview}/:sessionId',
        builder: (context, state) => SessionReviewScreen(
          sessionId: state.pathParameters['sessionId']!,
          title: state.uri.queryParameters['title'],
        ),
      ),
      GoRoute(
        path: AppRoutes.aiStudy,
        builder: (context, state) => const StudyItemsScreen(),
      ),
      GoRoute(
        path: '${AppRoutes.aiStudy}/:id',
        builder: (context, state) =>
            StudyItemScreen(itemId: state.pathParameters['id']!),
      ),
      GoRoute(
        path: '/tro-giang/:id',
        builder: (context, state) =>
            AiThreadScreen(conversationId: state.pathParameters['id']!),
      ),
      GoRoute(
        path: AppRoutes.aiTutorMatch,
        builder: (context, state) => const TutorMatchScreen(),
      ),
      GoRoute(
        path: '/thong-bao',
        builder: (context, state) => const NotificationsScreen(),
      ),
      GoRoute(
        path: '/tin-nhan/:id',
        builder: (context, state) =>
            ChatScreen(conversationId: state.pathParameters['id']!),
      ),
      GoRoute(
        path: '/phong-hoc/:sessionId',
        builder: (context, state) =>
            ClassroomScreen(sessionId: state.pathParameters['sessionId']!),
      ),
      GoRoute(
        path: AppRoutes.achievements,
        builder: (context, state) => const AchievementsScreen(),
      ),
      GoRoute(
        path: AppRoutes.blog,
        builder: (context, state) => const BlogListScreen(),
      ),
      GoRoute(
        path: '/blog/:slug',
        builder: (context, state) =>
            BlogPostScreen(slug: state.pathParameters['slug']!),
      ),
      GoRoute(
        path: AppRoutes.quizBattle,
        builder: (context, state) => const QuizBattleLobbyScreen(),
      ),
      GoRoute(
        path: '/dau-tri/tran/:matchId',
        builder: (context, state) =>
            BattleScreen(matchId: state.pathParameters['matchId']!),
      ),
      GoRoute(
        path: AppRoutes.groupClasses,
        builder: (context, state) => const GroupClassesScreen(),
      ),
      GoRoute(
        path: AppRoutes.assignments,
        builder: (context, state) => const AssignmentsScreen(),
      ),
      GoRoute(
        path: '/bai-tap/:id',
        builder: (context, state) =>
            AssignmentDetailScreen(assignmentId: state.pathParameters['id']!),
      ),
      GoRoute(
        path: '/payments/gateway',
        builder: (context, state) => PaymentWebViewScreen(
          args: state.extra is PaymentWebViewArgs
              ? state.extra! as PaymentWebViewArgs
              : null,
        ),
      ),
      GoRoute(
        path: '/payments/result',
        builder: (context, state) =>
            PaymentResultScreen(txnRef: state.uri.queryParameters['txnRef']),
      ),
      StatefulShellRoute.indexedStack(
        builder: (context, state, shell) => MainShell(navigationShell: shell),
        branches: [
          // Thứ tự khớp ShellBranch.
          _branch(AppRoutes.home, (_, _) => const HomeScreen()),
          _branch(
            AppRoutes.studentSchedule,
            (_, _) => const MyBookingsScreen(),
          ),
          _branch(AppRoutes.tutorHome, (_, _) => const TutorHomeScreen()),
          _branch(
            AppRoutes.tutorSchedule,
            (_, _) => const TutorBookingsScreen(),
          ),
          _branch(AppRoutes.messages, (_, _) => const ConversationsScreen()),
          _branch(AppRoutes.wallet, (_, _) => const WalletScreen()),
          _branch(AppRoutes.account, (_, _) => const AccountScreen()),
        ],
      ),
    ],
  );
  ref.onDispose(router.dispose);
  return router;
});

StatefulShellBranch _branch(
  String path,
  Widget Function(BuildContext, GoRouterState) builder,
) => StatefulShellBranch(
  routes: [GoRoute(path: path, builder: builder)],
);
