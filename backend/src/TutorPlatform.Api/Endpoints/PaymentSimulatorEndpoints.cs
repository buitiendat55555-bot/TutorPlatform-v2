using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Mediator;
using Microsoft.Extensions.Options;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Api.Resources;
using TutorPlatform.Application.Payments.Callbacks;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Infrastructure.Email;
using TutorPlatform.Infrastructure.Payments;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Cổng thanh toán giả lập (P9) — CHỈ map khi <c>Payments:Provider = Simulated</c> và môi trường là Development/Testing,
/// hoặc bật rõ <c>Payments:Simulator:AllowInNonDevelopment</c> (demo công khai); không có trong OpenAPI; rate limit
/// theo IP (<c>RateLimiting:PaymentCallback</c>). <c>GET</c> hiện trang HTML tối giản (2 nút); <c>POST ?result=success|failure</c> dựng tham
/// số IPN ký bằng khoá giả lập, gửi vào CÙNG handler IPN như VNPay gọi, rồi redirect như return URL. Công cụ phát
/// triển: chỉ nối các bước có sẵn (cổng giả lập → command IPN → query return), không có nghiệp vụ riêng.
/// </summary>
public sealed class PaymentSimulatorEndpoints : IEndpointGroup
{
    /// <summary>Mã hoá HTML nhưng giữ nguyên chữ tiếng Việt (mặc định chỉ cho phép ASCII).</summary>
    private static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);

    private static readonly CompositeFormat OrderFormat = CompositeFormat.Parse(
        ApiMessages.SimulatorOrder
    );

    private const string ContentSecurityPolicyPrefix =
        "default-src 'none'; style-src 'unsafe-inline'; form-action 'self'";

    public void Map(IEndpointRouteBuilder app)
    {
        var services = app.ServiceProvider;
        var payments = services.GetRequiredService<IOptions<PaymentOptions>>().Value;
        if (!payments.IsSimulatorAllowed(services.GetRequiredService<IHostEnvironment>()))
        {
            return;
        }

        var group = app.MapGroup(SimulatedPaymentGateway.SimulatorPath)
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.PaymentCallbackPolicy)
            .ExcludeFromDescription();

        group.MapGet(
            "",
            (HttpContext http, SimulatedPaymentGateway gateway) =>
            {
                var order = gateway.ReadOrder(QueryParameters.From(http.Request));
                return order is null
                    ? Html(Page(ApiMessages.SimulatorInvalidOrder, null, null), 400)
                    : Html(Page(ApiMessages.SimulatorNotice, order, http.Request.QueryString), 200);
            }
        );

        group.MapPost(
            "",
            async (
                HttpContext http,
                string? result,
                SimulatedPaymentGateway gateway,
                ISender sender,
                IOptions<AppOptions> appOptions,
                CancellationToken ct
            ) =>
            {
                var callback = gateway.CreateCallback(
                    QueryParameters.From(http.Request),
                    success: string.Equals(result, "success", StringComparison.Ordinal)
                );
                if (callback is null)
                {
                    return Html(Page(ApiMessages.SimulatorInvalidOrder, null, null), 400);
                }

                await sender.Send(new HandlePaymentIpnCommand(callback), ct);
                return PaymentRedirects.ToWebResult(
                    appOptions.Value,
                    await sender.Send(new VerifyPaymentReturnQuery(callback), ct)
                );
            }
        );
    }

    private static HtmlResult Html(string body, int statusCode) => new HtmlResult(body, statusCode);

    private static string Page(string message, SimulatedOrder? order, QueryString? query)
    {
        var html = new StringBuilder()
            .Append("<!doctype html><html lang=\"vi\"><head><meta charset=\"utf-8\">")
            .Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">")
            .Append("<title>")
            .Append(Encoder.Encode(ApiMessages.SimulatorTitle))
            .Append(
                "</title><style>body{font-family:system-ui,sans-serif;max-width:32rem;margin:2rem auto;"
            )
            .Append(
                "padding:0 1rem;color:#1f2937}form{display:inline}button{font-size:1rem;padding:.6rem 1rem;"
            )
            .Append(
                "margin:.5rem .5rem 0 0;border:0;border-radius:.5rem;color:#fff;cursor:pointer}"
            )
            .Append(".ok{background:#15803d}.ko{background:#b91c1c}</style></head><body><h1>")
            .Append(Encoder.Encode(ApiMessages.SimulatorTitle))
            .Append("</h1><p>")
            .Append(Encoder.Encode(message))
            .Append("</p>");
        if (order is not null && query is { } q)
        {
            var amount = order.Amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));
            var action = Encoder.Encode(SimulatedPaymentGateway.SimulatorPath + q.Value);
            html.Append("<p><strong>")
                .Append(
                    Encoder.Encode(
                        string.Format(
                            CultureInfo.InvariantCulture,
                            OrderFormat,
                            order.TxnRef,
                            amount
                        )
                    )
                )
                .Append("</strong></p>")
                .Append(Button(action, "success", "ok", ApiMessages.SimulatorSucceed))
                .Append(Button(action, "failure", "ko", ApiMessages.SimulatorFail));
        }

        return html.Append("</body></html>").ToString();
    }

    private static string Button(string action, string result, string css, string label) =>
        $"<form method=\"post\" action=\"{action}&amp;result={result}\"><button class=\"{css}\" "
        + $"type=\"submit\">{Encoder.Encode(label)}</button></form>";

    /// <summary>Trang HTML kèm CSP chặt (chỉ CSS nội tuyến, form về chính origin).</summary>
    private sealed class HtmlResult(string body, int statusCode) : IResult
    {
        public Task ExecuteAsync(HttpContext httpContext)
        {
            ArgumentNullException.ThrowIfNull(httpContext);
            httpContext.Response.Headers.ContentSecurityPolicy = BuildContentSecurityPolicy(
                httpContext.RequestServices.GetRequiredService<IOptions<AppOptions>>().Value
            );
            return TypedResults
                .Content(body, "text/html; charset=utf-8", Encoding.UTF8, statusCode)
                .ExecuteAsync(httpContext);
        }

        /// <summary>
        /// <c>form-action</c> phải liệt kê cả origin web: Chrome áp nó cho cả redirect sau khi gửi form,
        /// nên thiếu origin này thì trang kết quả (<c>App:WebBaseUrl</c>) bị chặn.
        /// </summary>
        private static string BuildContentSecurityPolicy(AppOptions app)
        {
            var webOrigin = Uri.TryCreate(app.WebBaseUrl, UriKind.Absolute, out var uri)
                ? uri.GetLeftPart(UriPartial.Authority)
                : null;
            var formAction = webOrigin is null ? "'self'" : $"'self' {webOrigin}";
            return ContentSecurityPolicyPrefix.Replace(
                    "form-action 'self'",
                    $"form-action {formAction}",
                    StringComparison.Ordinal
                ) + "; frame-ancestors 'none'";
        }
    }
}
