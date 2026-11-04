namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Một nhóm endpoint (thường ứng với một module, vd. <c>/api/auth</c>). Các lớp cài interface này trong
/// assembly Api được đăng ký tự động qua <see cref="EndpointGroupExtensions.AddEndpointGroups"/> và map
/// bằng <see cref="EndpointGroupExtensions.MapEndpointGroups"/>.
/// </summary>
public interface IEndpointGroup
{
    void Map(IEndpointRouteBuilder app);
}
