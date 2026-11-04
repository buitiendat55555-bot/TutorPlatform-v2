using FluentValidation;
using Mediator;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Common.Behaviors;

/// <summary>
/// Chạy mọi <see cref="IValidator{T}"/> của message trước handler. Lỗi được trả về dưới dạng
/// <see cref="Result"/> lỗi <see cref="ErrorType.Validation"/> thay vì ném exception.
/// </summary>
/// <remarks>
/// Ràng buộc <c>TResponse : IFailureFactory&lt;TResponse&gt;</c> (static abstract) cho phép tạo kết quả lỗi
/// generic không cần reflection; source generator của Mediator chỉ gắn behavior này cho message có kiểu
/// trả về thoả ràng buộc (<see cref="Result"/> / <see cref="Result{T}"/>), message khác không bị ảnh hưởng.
/// </remarks>
public sealed class ValidationBehavior<TMessage, TResponse>(
    IEnumerable<IValidator<TMessage>> validators
) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : notnull, IMessage
    where TResponse : IFailureFactory<TResponse>
{
    private readonly IValidator<TMessage>[] _validators = validators.ToArray();

    public async ValueTask<TResponse> Handle(
        TMessage message,
        MessageHandlerDelegate<TMessage, TResponse> next,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(next);

        if (_validators.Length == 0)
        {
            return await next(message, cancellationToken);
        }

        var context = new ValidationContext<TMessage>(message);
        var failures = new List<FluentValidation.Results.ValidationFailure>();

        // Chạy tuần tự: validator async có thể dùng chung DbContext (không an toàn khi chạy song song).
        foreach (var validator in _validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken);
            failures.AddRange(result.Errors);
        }

        if (failures.Count == 0)
        {
            return await next(message, cancellationToken);
        }

        // Khoá được chuẩn hoá camelCase (kể cả đường dẫn lồng items[0].name) trong Error.Validation.
        var errors = failures
            .GroupBy(f => f.PropertyName, StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.Select(f => f.ErrorMessage).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal
            );

        return TResponse.Failure(Error.Validation(errors));
    }
}
