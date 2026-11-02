namespace TutorPlatform.Domain.Common;

/// <summary>Lớp gốc của entity có khoá <see cref="Guid"/> (UUID v7: tăng dần theo thời gian, thân thiện index).</summary>
public abstract class Entity
{
    protected Entity()
        : this(Guid.CreateVersion7()) { }

    protected Entity(Guid id)
    {
        DomainGuard.NotEmpty(id, "entity.invalid_id", "Id không hợp lệ.");
        Id = id;
    }

    public Guid Id { get; private set; }
}

/// <summary>Entity có thời điểm tạo/cập nhật; Infrastructure gán giá trị (UTC, qua <c>TimeProvider</c>) khi lưu.</summary>
public abstract class AuditableEntity : Entity, IAuditable
{
    protected AuditableEntity() { }

    protected AuditableEntity(Guid id)
        : base(id) { }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }
}
