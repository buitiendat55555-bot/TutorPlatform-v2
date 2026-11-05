using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Domain.Withdrawals;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Infrastructure.Persistence.Configurations;

/// <summary>Cấu hình chung cho cột tiền và concurrency token của giai đoạn 3.</summary>
internal static class MoneyColumn
{
    public const int Precision = 18;
    public const int Scale = 2;
}

internal sealed class LedgerAccountConfiguration : IEntityTypeConfiguration<LedgerAccount>
{
    public const string TableName = "ledger_accounts";

    /// <summary>Tên CHECK chặn số dư âm của tài khoản người dùng (P12).</summary>
    public const string NonNegativeUserBalanceConstraint =
        "ck_ledger_accounts_user_balance_non_negative";

    public void Configure(EntityTypeBuilder<LedgerAccount> builder)
    {
        builder.ToTable(
            TableName,
            t =>
            {
                t.HasCheckConstraint(
                    NonNegativeUserBalanceConstraint,
                    "owner_user_id IS NULL OR balance >= 0"
                );
                // Tài khoản người dùng có chủ, tài khoản hệ thống không có chủ.
                t.HasCheckConstraint(
                    "ck_ledger_accounts_owner_matches_type",
                    "(owner_user_id IS NOT NULL) = (type IN ('Available', 'Escrow', 'WithdrawalHold'))"
                );
            }
        );
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Type).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(a => a.Balance).HasPrecision(MoneyColumn.Precision, MoneyColumn.Scale);
        builder.Ignore(a => a.IsSystem);
        builder.Property<uint>(BookingConfiguration.RowVersionProperty).IsRowVersion();

        // Mỗi (chủ, loại) đúng một tài khoản; NULLS NOT DISTINCT để tài khoản hệ thống (chủ null) cũng duy nhất theo loại.
        builder.HasIndex(a => new { a.OwnerUserId, a.Type }).IsUnique().AreNullsDistinct(false);

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(a => a.OwnerUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class JournalConfiguration : IEntityTypeConfiguration<Journal>
{
    public void Configure(EntityTypeBuilder<Journal> builder)
    {
        builder.ToTable("ledger_journals");
        builder.HasKey(j => j.Id);
        builder.Property(j => j.Type).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(j => j.Description).HasMaxLength(Journal.DescriptionMaxLength);

        builder.HasIndex(j => j.BookingId);
        builder.HasIndex(j => j.PaymentId);
        builder.HasIndex(j => j.WithdrawalId);
        // Đối soát theo khoảng ngày + loại (P13).
        builder.HasIndex(j => new { j.CreatedAt, j.Type });

        builder
            .HasOne<Booking>()
            .WithMany()
            .HasForeignKey(j => j.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Payment>()
            .WithMany()
            .HasForeignKey(j => j.PaymentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Withdrawal>()
            .WithMany()
            .HasForeignKey(j => j.WithdrawalId)
            .OnDelete(DeleteBehavior.Restrict);

        // Bút toán bất biến: không xoá dây chuyền.
        builder
            .HasMany(j => j.Entries)
            .WithOne()
            .HasForeignKey(e => e.JournalId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Navigation(j => j.Entries).HasField("_entries");
    }
}

internal sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable(
            "ledger_entries",
            t => t.HasCheckConstraint("ck_ledger_entries_amount_non_zero", "amount <> 0")
        );
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Amount).HasPrecision(MoneyColumn.Precision, MoneyColumn.Scale);
        builder
            .Property(e => e.BalanceAfter)
            .HasPrecision(MoneyColumn.Precision, MoneyColumn.Scale);

        // Lịch sử giao dịch của một tài khoản (id UUID v7 tăng theo thời gian).
        builder.HasIndex(e => new { e.AccountId, e.Id });

        builder
            .HasOne<LedgerAccount>()
            .WithMany()
            .HasForeignKey(e => e.AccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable(
            "payments",
            t => t.HasCheckConstraint("ck_payments_amount_positive", "amount > 0")
        );
        builder.HasKey(p => p.Id);
        builder
            .Property(p => p.Provider)
            .HasConversion<string>()
            .HasMaxLength(EnumColumn.MaxLength);
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(p => p.TxnRef).HasMaxLength(Payment.TxnRefMaxLength);
        builder.Property(p => p.Amount).HasPrecision(MoneyColumn.Precision, MoneyColumn.Scale);
        builder.Property(p => p.ProviderTxnNo).HasMaxLength(Payment.ProviderTxnNoMaxLength);
        builder.Property(p => p.ResponseCode).HasMaxLength(Payment.ResponseCodeMaxLength);
        // Tham số phản hồi gốc của cổng (không kèm chữ ký) để đối soát.
        builder.Property(p => p.ProviderResponse).HasColumnType("jsonb");
        builder.Property<uint>(BookingConfiguration.RowVersionProperty).IsRowVersion();

        builder.HasIndex(p => p.TxnRef).IsUnique();
        builder.HasIndex(p => p.BookingId);
        builder.HasIndex(p => new { p.Status, p.CreatedAt });

        builder
            .HasOne<Booking>()
            .WithMany()
            .HasForeignKey(p => p.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class WithdrawalConfiguration : IEntityTypeConfiguration<Withdrawal>
{
    public void Configure(EntityTypeBuilder<Withdrawal> builder)
    {
        builder.ToTable(
            "withdrawals",
            t => t.HasCheckConstraint("ck_withdrawals_amount_positive", "amount > 0")
        );
        builder.HasKey(w => w.Id);
        builder.Property(w => w.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(w => w.Amount).HasPrecision(MoneyColumn.Precision, MoneyColumn.Scale);
        builder.Property(w => w.BankName).HasMaxLength(Withdrawal.BankNameMaxLength);
        builder.Property(w => w.BankAccount).HasMaxLength(Withdrawal.BankAccountMaxLength);
        builder.Property(w => w.AccountHolder).HasMaxLength(Withdrawal.AccountHolderMaxLength);
        builder.Property(w => w.RejectionReason).HasMaxLength(Withdrawal.ReasonMaxLength);
        builder.Property(w => w.PayoutReference).HasMaxLength(Withdrawal.PayoutReferenceMaxLength);
        builder.Ignore(w => w.MaskedBankAccount);
        builder.Property<uint>(BookingConfiguration.RowVersionProperty).IsRowVersion();

        builder.HasIndex(w => new { w.UserId, w.CreatedAt });
        builder.HasIndex(w => new { w.Status, w.CreatedAt });
        // Tối đa một yêu cầu đang chờ duyệt cho mỗi người dùng (P11) — chốt cuối khi hai yêu cầu song song.
        builder
            .HasIndex(w => w.UserId)
            .IsUnique()
            .HasDatabaseName("ux_withdrawals_user_requested")
            .HasFilter("status = 'Requested'");

        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(w => w.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(w => w.ProcessedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class SessionDisputeConfiguration : IEntityTypeConfiguration<SessionDispute>
{
    public void Configure(EntityTypeBuilder<SessionDispute> builder)
    {
        builder.ToTable("session_disputes");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(EnumColumn.MaxLength);
        builder.Property(d => d.Reason).HasMaxLength(SessionDispute.ReasonMaxLength);
        builder.Property(d => d.ResolutionNote).HasMaxLength(SessionDispute.NoteMaxLength);
        builder.Property<uint>(BookingConfiguration.RowVersionProperty).IsRowVersion();

        // Mỗi buổi tối đa một khiếu nại (P10).
        builder.HasIndex(d => d.SessionId).IsUnique();
        builder.HasIndex(d => d.BookingId);
        builder.HasIndex(d => new { d.Status, d.CreatedAt });

        builder
            .HasOne<Booking>()
            .WithMany()
            .HasForeignKey(d => d.BookingId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<BookingSession>()
            .WithMany()
            .HasForeignKey(d => d.SessionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(d => d.StudentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(d => d.ResolvedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
