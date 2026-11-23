using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.QuizBattle;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

internal sealed class QuizBattleQuestionConfiguration : IEntityTypeConfiguration<QuizBattleQuestion>
{
    public void Configure(EntityTypeBuilder<QuizBattleQuestion> builder)
    {
        builder.ToTable(
            "quiz_battle_questions",
            t =>
            {
                t.HasCheckConstraint(
                    "ck_quiz_battle_questions_correct_index",
                    "correct_index >= 0 AND correct_index <= 3"
                );
                t.HasCheckConstraint(
                    "ck_quiz_battle_questions_options",
                    "cardinality(options) = 4"
                );
            }
        );
        builder.HasKey(q => q.Id);
        builder
            .Property(q => q.SubjectKey)
            .HasMaxLength(QuizBattleQuestion.KeyMaxLength)
            .IsRequired();
        builder.Property(q => q.GradeLevelKey).HasMaxLength(QuizBattleQuestion.KeyMaxLength);
        builder.Property(q => q.Text).HasMaxLength(QuizBattleQuestion.TextMaxLength).IsRequired();
        builder.Property(q => q.Options).HasColumnType("text[]").IsRequired();
        builder
            .Property(q => q.Explanation)
            .HasMaxLength(QuizBattleQuestion.ExplanationMaxLength)
            .IsRequired();

        // Seed idempotent theo nội dung + chặn trùng khi admin thêm.
        builder.HasIndex(q => q.Text).IsUnique();
        builder.HasIndex(q => new { q.SubjectKey, q.IsActive });
    }
}

internal sealed class QuizBattleMatchConfiguration : IEntityTypeConfiguration<QuizBattleMatch>
{
    public void Configure(EntityTypeBuilder<QuizBattleMatch> builder)
    {
        builder.ToTable(
            "quiz_battle_matches",
            t =>
                t.HasCheckConstraint(
                    "ck_quiz_battle_matches_question_count",
                    "question_count >= 1 AND question_count <= 20"
                )
        );
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Code).HasMaxLength(QuizBattleMatch.CodeLength).IsRequired();
        builder.Property(m => m.SubjectKey).HasMaxLength(QuizBattleQuestion.KeyMaxLength);
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder
            .Property(m => m.EndReason)
            .HasConversion<string>()
            .HasMaxLength(EnumColumn.MaxLength);

        builder.HasIndex(m => m.Code).IsUnique();
        // Hàng đợi ghép nhanh + dọn trận hết hạn: lọc theo trạng thái, cũ nhất trước.
        builder.HasIndex(m => new { m.Status, m.CreatedAt });
        builder.HasIndex(m => m.HostUserId);

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(m => m.HostUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class QuizBattleParticipantConfiguration
    : IEntityTypeConfiguration<QuizBattleParticipant>
{
    public void Configure(EntityTypeBuilder<QuizBattleParticipant> builder)
    {
        builder.ToTable(
            "quiz_battle_participants",
            t =>
            {
                t.HasCheckConstraint("ck_quiz_battle_participants_seat", "seat IN (1, 2)");
                t.HasCheckConstraint(
                    "ck_quiz_battle_participants_score",
                    "score >= 0 AND correct_count >= 0"
                );
            }
        );
        builder.HasKey(p => p.Id);

        // Mỗi người một lần mỗi trận; mỗi suất một người (chặn vào phòng song song).
        builder.HasIndex(p => new { p.MatchId, p.UserId }).IsUnique();
        builder.HasIndex(p => new { p.MatchId, p.Seat }).IsUnique();
        // Lịch sử của tôi + bảng xếp hạng gom theo người.
        builder.HasIndex(p => new { p.UserId, p.CreatedAt });

        builder
            .HasOne<QuizBattleMatch>()
            .WithMany()
            .HasForeignKey(p => p.MatchId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class QuizBattleAnswerConfiguration : IEntityTypeConfiguration<QuizBattleAnswer>
{
    public void Configure(EntityTypeBuilder<QuizBattleAnswer> builder)
    {
        builder.ToTable(
            "quiz_battle_answers",
            t =>
                t.HasCheckConstraint(
                    "ck_quiz_battle_answers_choice",
                    "choice IS NULL OR (choice >= 0 AND choice <= 3)"
                )
        );
        builder.HasKey(a => a.Id);

        builder
            .HasIndex(a => new
            {
                a.MatchId,
                a.UserId,
                a.QuestionIndex,
            })
            .IsUnique();
        builder.HasIndex(a => a.QuestionId);

        builder
            .HasOne<QuizBattleMatch>()
            .WithMany()
            .HasForeignKey(a => a.MatchId)
            .OnDelete(DeleteBehavior.Cascade);
        builder
            .HasOne<QuizBattleQuestion>()
            .WithMany()
            .HasForeignKey(a => a.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
