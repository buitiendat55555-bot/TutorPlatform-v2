using System.Linq.Expressions;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TutorPlatform.Application.Common.Querying;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>
/// Viết lại lời gọi <see cref="TextSearch.ILike"/> (hàm đánh dấu của Application) thành
/// <c>EF.Functions.ILike(value, pattern, "\")</c> của Npgsql trước khi EF dịch truy vấn → SQL
/// <c>value ILIKE pattern ESCAPE '\'</c>. Chạy một lần mỗi lần biên dịch truy vấn (kết quả được cache).
/// </summary>
public sealed class TextSearchQueryInterceptor : IQueryExpressionInterceptor
{
    public static TextSearchQueryInterceptor Instance { get; } = new();

    private static readonly MethodInfo NpgsqlILike = typeof(NpgsqlDbFunctionsExtensions).GetMethod(
        nameof(NpgsqlDbFunctionsExtensions.ILike),
        [typeof(DbFunctions), typeof(string), typeof(string), typeof(string)]
    )!;

    private TextSearchQueryInterceptor() { }

    public Expression QueryCompilationStarting(
        Expression queryExpression,
        QueryExpressionEventData eventData
    ) => new Rewriter().Visit(queryExpression);

    private sealed class Rewriter : ExpressionVisitor
    {
        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method != TextSearch.ILikeMethod)
            {
                return base.VisitMethodCall(node);
            }

            return Expression.Call(
                NpgsqlILike,
                Expression.Constant(EF.Functions),
                Visit(node.Arguments[0]),
                Visit(node.Arguments[1]),
                Expression.Constant(TextSearch.EscapeCharacter)
            );
        }
    }
}
