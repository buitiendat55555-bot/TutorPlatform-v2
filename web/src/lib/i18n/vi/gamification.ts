/** Thành tích: XP, cấp độ, huy hiệu (trang /thanh-tich, chip ở chân sidebar). */
export const gamification = {
  title: 'Thành tích',
  description: 'Điểm kinh nghiệm, cấp độ và huy hiệu bạn nhận được khi học và dạy.',
  errorTitle: 'Chưa tải được thành tích',
  loading: 'Đang tải thành tích…',
  level: {
    label: 'Cấp độ hiện tại',
    value: 'Cấp {level}',
    totalXp: '{xp} XP',
    totalXpLabel: 'Tổng điểm',
    progressLabel: 'Tiến độ lên cấp {next}',
    progressValue: '{into} / {width} XP',
    remaining: 'Còn {remaining} XP nữa để lên cấp {next}.',
    howTo: 'Hoàn thành buổi học, viết đánh giá và nộp bài tập để nhận thêm điểm.',
  },
  chip: {
    text: 'Cấp {level} · {xp} XP',
    label: 'Thành tích: cấp {level}, {xp} XP',
  },
  badges: {
    title: 'Huy hiệu',
    summary: 'Đã đạt {earned}/{total}',
    earnedOn: 'Đạt ngày {date}',
    notEarned: 'Chưa đạt',
    earnedLabel: 'Đã đạt',
    emptyTitle: 'Chưa có huy hiệu nào',
    emptyBody: 'Huy hiệu dành cho vai trò của bạn sẽ hiện ở đây.',
  },
  recent: {
    title: 'Hoạt động gần đây',
    points: '+{points} XP',
    emptyTitle: 'Chưa có điểm nào',
    emptyBody: 'Sau buổi học đầu tiên, điểm kinh nghiệm của bạn sẽ được ghi ở đây.',
    kinds: {
      SessionCompleted: 'Hoàn thành buổi học',
      ReviewGiven: 'Viết đánh giá',
      AssignmentSubmitted: 'Nộp bài tập',
      AssignmentGraded: 'Bài tập được chấm',
    },
    kindFallback: 'Cộng điểm',
  },
} as const
