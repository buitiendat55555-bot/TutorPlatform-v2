using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Wallet;
using TutorPlatform.Application.Withdrawals;
using TutorPlatform.Domain.Withdrawals;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Ví và rút tiền (GD3 — P11): học viên/gia sư xem số dư, lịch sử bút toán, tạo/huỷ yêu cầu rút; admin duyệt (đã
/// chuyển khoản thủ công) hoặc từ chối. Số tài khoản ngân hàng luôn che trong danh sách (cả admin); chỉ
/// <c>GET /api/admin/withdrawals/{id}</c> trả đầy đủ cho admin chuyển khoản. Quyền sở hữu kiểm ở handler (của người
/// khác → 404).
/// </summary>
public sealed class WalletEndpoints : IEndpointGroup
{
    public const string WalletPath = "/api/wallet";
    public const string WithdrawalsPath = "/api/withdrawals";
    public const string AdminWithdrawalsPath = "/api/admin/withdrawals";

    public void Map(IEndpointRouteBuilder app)
    {
        var wallet = app.MapGroup(WalletPath)
            .WithTags("Wallet")
            .RequireAuthorization(Policies.WalletUser);

        wallet
            .MapGet(
                "",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetWalletQuery(), ct)).ToHttpResult()
            )
            .WithName("GetWallet")
            .WithSummary(
                "Số dư ví của mình (VND): available (dùng được), escrow (đang giữ chờ buổi học), withdrawalHold (chờ duyệt"
                    + " rút). Chưa có tài khoản ⇒ 0."
            )
            .Produces<WalletDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        wallet
            .MapGet(
                "/transactions",
                async (int? page, int? pageSize, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new ListWalletTransactionsQuery(
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListWalletTransactions")
            .WithSummary(
                "Lịch sử bút toán trên các tài khoản của mình, mới nhất trước: loại journal, tài khoản, số tiền (âm = trừ),"
                    + " số dư sau, lịch đặt/yêu cầu rút liên quan, mô tả tiếng Việt."
            )
            .Produces<PagedResult<WalletTransactionDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        var withdrawals = app.MapGroup(WithdrawalsPath)
            .WithTags("Wallet")
            .RequireAuthorization(Policies.WalletUser);

        withdrawals
            .MapPost(
                "",
                async (CreateWithdrawalRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new CreateWithdrawalCommand(
                                request.Amount,
                                request.BankName,
                                request.BankAccount,
                                request.AccountHolder
                            ),
                            ct
                        )
                    ).ToHttpResult(dto => TypedResults.Created((string?)null, dto))
            )
            .RequireRateLimiting(RateLimiting.WithdrawalCreatePolicy)
            .WithName("CreateWithdrawal")
            .WithSummary(
                "Yêu cầu rút tiền từ số dư available (≥ Payments:MinWithdrawal, mặc định 50.000đ, số nguyên VND); số tài "
                    + "khoản 6–20 chữ số. Tiền chuyển sang withdrawalHold chờ admin duyệt. Thiếu số dư → 400 "
                    + "wallet.insufficient_funds; đã có yêu cầu chờ duyệt → 409 withdrawal.already_pending; rate limit "
                    + "theo người dùng (429). Số tài khoản trả về đã che."
            )
            .Produces<WithdrawalDto>(StatusCodes.Status201Created)
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        withdrawals
            .MapGet(
                "",
                async (int? page, int? pageSize, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new ListMyWithdrawalsQuery(
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListMyWithdrawals")
            .WithSummary("Yêu cầu rút tiền của mình, mới nhất trước (số tài khoản đã che).")
            .Produces<PagedResult<WithdrawalDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        withdrawals
            .MapPost(
                "/{id:guid}/cancel",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new CancelWithdrawalCommand(id), ct)).ToHttpResult()
            )
            .WithName("CancelWithdrawal")
            .WithSummary(
                "Huỷ yêu cầu rút còn chờ duyệt của mình (tiền trả lại available). Đã xử lý → 409 withdrawal.invalid_status;"
                    + " của người khác → 404."
            )
            .Produces<WithdrawalDto>()
            .ProducesActionErrors();

        var admin = app.MapGroup(AdminWithdrawalsPath)
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        admin
            .MapGet(
                "",
                async (
                    WithdrawalStatus? status,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListAdminWithdrawalsQuery(
                                status,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("AdminListWithdrawals")
            .WithSummary(
                "Danh sách yêu cầu rút, mới nhất trước, lọc trạng thái (Requested | Paid | Rejected | Cancelled); kèm họ "
                    + "tên/email người rút. Số tài khoản đã che — xem đầy đủ ở GET /api/admin/withdrawals/{id}."
            )
            .Produces<PagedResult<AdminWithdrawalDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        admin
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetAdminWithdrawalQuery(id), ct)).ToHttpResult()
            )
            .WithName("AdminGetWithdrawal")
            .WithSummary(
                "Chi tiết một yêu cầu rút, kèm số tài khoản ĐẦY ĐỦ (bankAccount) để admin chuyển khoản thủ công."
            )
            .Produces<AdminWithdrawalDetailDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        admin
            .MapPost(
                "/{id:guid}/approve",
                async (
                    Guid id,
                    ApproveWithdrawalRequest? request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new ApproveWithdrawalCommand(id, request?.Reference), ct)
                    ).ToHttpResult()
            )
            .WithName("AdminApproveWithdrawal")
            .WithSummary(
                "Xác nhận đã chuyển khoản: yêu cầu → Paid, ghi admin và mã chuyển khoản (reference, tuỳ chọn ≤ 100 ký tự);"
                    + " withdrawalHold → PayoutClearing. Đã xử lý → 409 withdrawal.invalid_status."
            )
            .Produces<AdminWithdrawalDto>()
            .ProducesActionErrors();

        admin
            .MapPost(
                "/{id:guid}/reject",
                async (
                    Guid id,
                    RejectWithdrawalRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new RejectWithdrawalCommand(id, request.Reason), ct)
                    ).ToHttpResult()
            )
            .WithName("AdminRejectWithdrawal")
            .WithSummary(
                "Từ chối yêu cầu rút (lý do bắt buộc ≤ 1000 ký tự): tiền trả lại available người rút. Đã xử lý → 409 "
                    + "withdrawal.invalid_status."
            )
            .Produces<AdminWithdrawalDto>()
            .ProducesActionErrors();
    }
}
