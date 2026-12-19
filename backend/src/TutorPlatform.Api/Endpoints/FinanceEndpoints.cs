using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Admin.Finance;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Đối soát tài chính cho admin (GD3 — P13): giao dịch cổng, tổng hợp theo khoảng ngày, kiểm tra toàn vẹn sổ cái.
/// Ngày (<c>from</c>/<c>to</c>, dạng <c>yyyy-MM-dd</c>) hiểu theo giờ Việt Nam, gồm cả hai đầu.
/// </summary>
public sealed class FinanceEndpoints : IEndpointGroup
{
    public const string PaymentsPath = "/api/admin/payments";
    public const string FinancePath = "/api/admin/finance";

    public void Map(IEndpointRouteBuilder app)
    {
        app.MapGroup(PaymentsPath)
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin)
            .MapGet(
                "",
                async (
                    PaymentStatus? status,
                    DateOnly? from,
                    DateOnly? to,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListAdminPaymentsQuery(
                                status,
                                from,
                                to,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("AdminListPayments")
            .WithSummary(
                "Giao dịch cổng thanh toán, mới nhất trước, lọc trạng thái (Pending | Succeeded | Failed) và ngày tạo; kèm"
                    + " lịch đặt, học viên, gia sư, số tiền, mã giao dịch phía cổng. Khoảng ngày sai/quá 366 ngày → 400."
            )
            .Produces<PagedResult<AdminPaymentDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        var finance = app.MapGroup(FinancePath)
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        finance
            .MapGet(
                "/summary",
                async (DateOnly? from, DateOnly? to, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetFinanceSummaryQuery(from, to), ct)).ToHttpResult()
            )
            .WithName("AdminFinanceSummary")
            .WithSummary(
                "Tổng hợp tài chính theo khoảng ngày (mặc định 30 ngày tới hôm nay, tối đa 366 ngày): tiền vào qua cổng, "
                    + "trả bằng ví, đã giải ngân cho gia sư, phí nền tảng, hoàn tiền, đã rút; cùng escrow đang giữ và rút "
                    + "đang chờ hiện tại."
            )
            .Produces<FinanceSummaryDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        finance
            .MapGet(
                "/trend",
                async (DateOnly? from, DateOnly? to, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetFinanceTrendQuery(from, to), ct)).ToHttpResult()
            )
            .WithName("AdminFinanceTrend")
            .WithSummary(
                "Xu hướng tài chính theo ngày giờ VN (mặc định 30 ngày tới hôm nay, tối đa 90 ngày) cho biểu đồ: tiền "
                    + "vào qua cổng, đã giải ngân cho gia sư, phí nền tảng; ngày không có giao dịch trả 0."
            )
            .Produces<FinanceTrendDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        finance
            .MapGet(
                "/integrity",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new CheckLedgerIntegrityQuery(), ct)).ToHttpResult()
            )
            .WithName("AdminLedgerIntegrity")
            .WithSummary(
                "Kiểm tra toàn vẹn sổ cái → {ok, checks:[{name, ok, detail}]}: tổng số dư = 0, số dư = tổng bút toán (liệt"
                    + " kê ≤ 20 tài khoản lệch), journal cân bằng, giao dịch thành công có đúng 1 journal nạp tiền, không "
                    + "tài khoản người dùng âm, tổng Escrow = tiền các buổi đang giữ."
            )
            .Produces<IntegrityReportDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }
}
