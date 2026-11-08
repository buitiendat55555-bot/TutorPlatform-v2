using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Classroom;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Phòng học (GD4 — R8, R9): thông tin vào phòng cho học viên/gia sư của booking (khác ⇒ 404, kiểm ở handler). Realtime:
/// <c>/hubs/classroom</c> (bảng trắng + signaling WebRTC), xem <c>docs/realtime-contract.md</c>.
/// </summary>
public sealed class ClassroomEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/classroom";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath).WithTags("Classroom").RequireAuthorization();

        group
            .MapGet(
                "/sessions/{sessionId:guid}",
                async (Guid sessionId, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetClassroomSessionQuery(sessionId), ct)).ToHttpResult()
            )
            .WithName("GetClassroomSession")
            .WithSummary(
                "Thông tin vào phòng học của một buổi: môn, giờ, đối phương, iceServers cho WebRTC, fallbackMeetingUrl"
                    + " (link phòng dự phòng ổn định, null nếu không cấu hình), cửa sổ vào lớp canJoinFrom/Until (UTC) và"
                    + " canJoinNow. Không phải học viên/gia sư của booking → 404 classroom.session_not_found; booking"
                    + " chưa xác nhận hoặc buổi không còn diễn ra → 400 classroom.session_unavailable."
            )
            .Produces<ClassroomSessionDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
