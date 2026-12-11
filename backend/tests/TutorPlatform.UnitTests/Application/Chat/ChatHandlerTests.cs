using System.IO.Compression;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Chat.Abstractions;
using TutorPlatform.Application.Chat.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Files;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.UnitTests.Application.Auth;
using TutorPlatform.UnitTests.Domain;

namespace TutorPlatform.UnitTests.Application.Chat;

/// <summary>CSDL trong bộ nhớ cho handler chat: hồ sơ gia sư, người dùng, lịch đặt, hội thoại, tin, đính kèm.</summary>
internal sealed class ChatTestContext
{
    public ChatTestContext()
    {
        CurrentUser.UserId.Returns(_ => CurrentUserId);
        CurrentUser.IsInRole(Arg.Any<string>()).Returns(ci => CurrentRole == ci.Arg<string>());
        Db.TutorProfiles.Returns(_ => Profiles.AsQueryable());
        Db.Bookings.Returns(_ => Bookings.AsQueryable());
        Db.Conversations.Returns(_ => Conversations.AsQueryable());
        Db.ConversationParticipants.Returns(_ =>
            Conversations.SelectMany(c => c.Participants).AsQueryable()
        );
        Db.Messages.Returns(_ => Messages.AsQueryable());
        Db.ChatAttachments.Returns(_ => Attachments.AsQueryable());
        Db.When(d => d.Add(Arg.Any<Conversation>()))
            .Do(ci => Conversations.Add(ci.Arg<Conversation>()));
        Db.When(d => d.Remove(Arg.Any<Conversation>()))
            .Do(ci => Conversations.Remove(ci.Arg<Conversation>()));
        Db.When(d => d.Add(Arg.Any<Message>())).Do(ci => Messages.Add(ci.Arg<Message>()));
        Db.When(d => d.Add(Arg.Any<ChatAttachment>()))
            .Do(ci => Attachments.Add(ci.Arg<ChatAttachment>()));
        Db.When(d => d.Remove(Arg.Any<ChatAttachment>()))
            .Do(ci => Attachments.Remove(ci.Arg<ChatAttachment>()));
        Users.Users.Returns(_ => DirectoryUsers.AsQueryable());
        Users
            .GetByIdsAsync(Arg.Any<IReadOnlyCollection<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(ci =>
                (IReadOnlyDictionary<Guid, DirectoryUser>)
                    DirectoryUsers
                        .Where(u => ci.Arg<IReadOnlyCollection<Guid>>().Contains(u.Id))
                        .ToDictionary(u => u.Id)
            );
        Chats
            .GetConversationAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(ci => Conversations.Find(c => c.Id == ci.Arg<Guid>()));
        Limiter = new ChatMessageRateLimiter(Settings, Time);
        ReadLimiter = new ChatReadRateLimiter(Settings, Time);
        Typing = new ChatTypingThrottle(Settings, Time);
        Chats
            .AdvanceLastReadAtAsync(
                Arg.Any<Guid>(),
                Arg.Any<Guid>(),
                Arg.Any<DateTimeOffset>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(ci =>
                Conversations
                    .Find(c => c.Id == ci.ArgAt<Guid>(0))!
                    .MarkRead(ci.ArgAt<Guid>(1), ci.ArgAt<DateTimeOffset>(2))
            );
    }

    public FakeTimeProvider Time { get; } = new(DomainTestData.Now);

    public ChatSettings Settings { get; set; } =
        new(messagePermitLimit: 3, messageWindowSeconds: 10, orphanAttachmentHours: 24);

    public ChatMessageRateLimiter Limiter { get; set; }

    public Guid? CurrentUserId { get; set; }

    public string CurrentRole { get; set; } = Roles.Student;

    public ICurrentUser CurrentUser { get; } = Substitute.For<ICurrentUser>();

    public IAppDbContext Db { get; } = Substitute.For<IAppDbContext>();

    public IUserDirectory Users { get; } = Substitute.For<IUserDirectory>();

    public IChatRepository Chats { get; } = Substitute.For<IChatRepository>();

    public IRealtimePublisher Realtime { get; } = Substitute.For<IRealtimePublisher>();

    public IQueryExecutor Executor { get; } = new EfQueryExecutor();

    public List<TutorProfile> Profiles { get; } = [];

    public List<Booking> Bookings { get; } = [];

    public List<Conversation> Conversations { get; } = [];

    public List<Message> Messages { get; } = [];

    public List<ChatAttachment> Attachments { get; } = [];

    public List<DirectoryUser> DirectoryUsers { get; } = [];

    public TutorProfile Tutor(bool approved = true, bool disabled = false)
    {
        var tutor = approved
            ? DomainTestData.ApprovedTutor()
            : TutorProfile.Create(Guid.CreateVersion7(), 200_000m, TeachingMode.Online);
        Profiles.Add(tutor);
        DirectoryUsers.Add(
            new DirectoryUser
            {
                Id = tutor.UserId,
                FullName = "Gia sư Bình",
                IsDisabled = disabled,
            }
        );
        return tutor;
    }

    public Guid Student(string name = "Học viên An", bool disabled = false)
    {
        var id = Guid.CreateVersion7();
        DirectoryUsers.Add(
            new DirectoryUser
            {
                Id = id,
                FullName = name,
                IsDisabled = disabled,
            }
        );
        return id;
    }

    public Conversation Conversation(Guid student, Guid tutorUser)
    {
        var conversation = TutorPlatform.Domain.Chat.Conversation.Start(
            student,
            tutorUser,
            Time.GetUtcNow()
        );
        Conversations.Add(conversation);
        return conversation;
    }

    public ChatAttachment Attachment(
        Conversation conversation,
        Guid uploader,
        string type = "image/png"
    )
    {
        var attachment = ChatAttachment.Upload(
            conversation,
            uploader,
            $"chat/{Guid.NewGuid():N}.bin",
            "a.png",
            type,
            100,
            Time.GetUtcNow()
        );
        Attachments.Add(attachment);
        return attachment;
    }

    public void As(Guid userId, string role)
    {
        CurrentUserId = userId;
        CurrentRole = role;
    }

    public StartConversationCommandHandler StartHandler() =>
        new(Db, Executor, Users, CurrentUser, new ConversationReader(Db, Executor, Users), Time);

    public SendMessageCommandHandler SendHandler() =>
        new(
            Chats,
            Db,
            Executor,
            CurrentUser,
            Limiter,
            Realtime,
            Time,
            Presence,
            Users,
            Notifications,
            UnitOfWork
        );

    public TutorPlatform.Infrastructure.Realtime.InMemoryPresenceTracker Presence { get; } = new();

    public Notifications.RecordingNotificationService Notifications { get; } = new();

    public PassThroughUnitOfWork UnitOfWork { get; } = new();

    public ChatReadRateLimiter ReadLimiter { get; set; }

    public ChatTypingThrottle Typing { get; set; }

    public MarkConversationReadCommandHandler ReadHandler() =>
        new(Chats, Db, Executor, CurrentUser, Realtime, ReadLimiter, UnitOfWork);

    public NotifyTypingCommandHandler TypingHandler() => new(Db, Executor, CurrentUser, Typing);

    public ListMessagesQueryHandler ListMessagesHandler() => new(Chats, Db, Executor, CurrentUser);
}

public class StartConversationHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ChatTestContext _c = new();

    [Fact]
    public async Task Student_WithApprovedTutor_CreatesConversation_ThenReturnsExisting()
    {
        var tutor = _c.Tutor();
        var student = _c.Student();
        _c.As(student, Roles.Student);

        var first = await _c.StartHandler()
            .Handle(new StartConversationCommand(tutor.Id, null), Ct);
        var second = await _c.StartHandler()
            .Handle(new StartConversationCommand(tutor.Id, null), Ct);

        first.IsSuccess.ShouldBeTrue();
        first.Value.Created.ShouldBeTrue();
        first.Value.Conversation.Counterpart.Id.ShouldBe(tutor.UserId);
        first.Value.Conversation.Counterpart.TutorProfileId.ShouldBe(tutor.Id);
        first.Value.Conversation.Counterpart.Role.ShouldBe(Roles.Tutor);
        second.Value.Created.ShouldBeFalse();
        second.Value.Conversation.Id.ShouldBe(first.Value.Conversation.Id);
        _c.Conversations.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task Student_WithUnapprovedOrLockedTutor_GetsNotFound(bool approved, bool disabled)
    {
        var tutor = _c.Tutor(approved, disabled);
        _c.As(_c.Student(), Roles.Student);

        var result = await _c.StartHandler()
            .Handle(new StartConversationCommand(tutor.Id, null), Ct);

        result.Error!.Code.ShouldBe("chat.tutor_not_found");
        _c.Conversations.ShouldBeEmpty();
    }

    [Fact]
    public async Task Tutor_NeedsPaidBookingWithThatStudent()
    {
        var tutor = _c.Tutor();
        var student = _c.Student();
        _c.As(tutor.UserId, Roles.Tutor);

        // Chưa có lịch, rồi lịch chưa trả (AwaitingPayment) → 404.
        (
            await _c.StartHandler().Handle(new StartConversationCommand(null, student), Ct)
        ).Error!.Code.ShouldBe("chat.student_not_found");
        _c.Bookings.Add(DomainTestData.NewBooking(tutor, student));
        (
            await _c.StartHandler().Handle(new StartConversationCommand(null, student), Ct)
        ).Error!.Code.ShouldBe("chat.student_not_found");
        // Lịch đã trả với gia sư KHÁC không tính.
        _c.Bookings.Add(DomainTestData.NewPaidBooking(DomainTestData.ApprovedTutor(), student));
        (
            await _c.StartHandler().Handle(new StartConversationCommand(null, student), Ct)
        ).Error!.Code.ShouldBe("chat.student_not_found");

        _c.Bookings.Add(DomainTestData.NewPaidBooking(tutor, student));
        var result = await _c.StartHandler()
            .Handle(new StartConversationCommand(null, student), Ct);

        result.Value.Created.ShouldBeTrue();
        result.Value.Conversation.Counterpart.Id.ShouldBe(student);
        result.Value.Conversation.Counterpart.TutorProfileId.ShouldBeNull();
    }

    [Theory]
    [InlineData(Roles.Student, false)]
    [InlineData(Roles.Tutor, true)]
    [InlineData(Roles.Admin, true)]
    public async Task WrongTargetForRole_IsInvalid(string role, bool sendTutorId)
    {
        _c.As(Guid.CreateVersion7(), role);
        var command = sendTutorId
            ? new StartConversationCommand(Guid.CreateVersion7(), null)
            : new StartConversationCommand(null, Guid.CreateVersion7());

        var result = await _c.StartHandler().Handle(command, Ct);

        result.Error!.Code.ShouldBe("chat.invalid_target");
    }

    [Fact]
    public async Task ParallelCreate_UniqueViolation_ReturnsWinnersConversation()
    {
        var tutor = _c.Tutor();
        var student = _c.Student();
        _c.As(student, Roles.Student);
        Conversation? winner = null;
        _c.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns<int>(_ =>
            {
                // Bên kia commit trước: thay bản của mình bằng hội thoại của bên thắng.
                _c.Conversations.Clear();
                winner = _c.Conversation(student, tutor.UserId);
                throw new UniqueConstraintViolationException();
            });

        var result = await _c.StartHandler()
            .Handle(new StartConversationCommand(tutor.Id, null), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Created.ShouldBeFalse();
        result.Value.Conversation.Id.ShouldBe(winner!.Id);
    }
}

public class SendMessageHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ChatTestContext _c = new();
    private readonly Guid _student;
    private readonly TutorProfile _tutor;
    private readonly Conversation _conversation;

    public SendMessageHandlerTests()
    {
        _tutor = _c.Tutor();
        _student = _c.Student();
        _conversation = _c.Conversation(_student, _tutor.UserId);
        _c.As(_student, Roles.Student);
    }

    private ValueTask<Result<MessageDto>> SendAsync(
        string? content = "Xin chào",
        MessageType type = MessageType.Text,
        Guid? attachmentId = null,
        Guid? conversationId = null,
        string? clientMessageId = null
    ) =>
        _c.SendHandler()
            .Handle(
                new SendMessageCommand(
                    conversationId ?? _conversation.Id,
                    type,
                    content,
                    attachmentId,
                    clientMessageId ?? $"tmp-{Guid.NewGuid():N}"
                ),
                Ct
            );

    [Fact]
    public async Task Member_SendsText_SavesAndQueuesEventToBothParticipants()
    {
        var result = await SendAsync(clientMessageId: "tmp-1");

        result.IsSuccess.ShouldBeTrue();
        result.Value.ClientMessageId.ShouldBe("tmp-1");
        result.Value.SenderId.ShouldBe(_student);
        _c.Messages.ShouldHaveSingleItem().Id.ShouldBe(result.Value.Id);
        _conversation.LastMessageAt.ShouldBe(_c.Time.GetUtcNow());
        await _c.Db.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        _c.Realtime.Received(1)
            .ToUsers(
                Arg.Is<IEnumerable<Guid>>(ids =>
                    ids.Order().SequenceEqual(new[] { _student, _tutor.UserId }.Order())
                ),
                RealtimeEvents.MessageReceived,
                result.Value
            );
    }

    [Fact]
    public async Task RecipientWithoutOpenChatConnection_GetsNewMessageNotification()
    {
        var result = await SendAsync("Thầy ơi");

        var sent = _c.Notifications.Sent.ShouldHaveSingleItem();
        sent.UserId.ShouldBe(_tutor.UserId);
        sent.Type.ShouldBe(TutorPlatform.Domain.Notifications.NotificationType.NewMessage);
        sent.Args.ActorName.ShouldBe("Học viên An");
        sent.Args.ConversationId.ShouldBe(_conversation.Id);
        sent.Args.MessageId.ShouldBe(result.Value.Id);
    }

    [Fact]
    public async Task RecipientWithOpenChatConnection_GetsNoNotification_ConnectionOnOtherHubDoesNotCount()
    {
        _c.Presence.Connected(RealtimeHub.Notifications, _tutor.UserId, "n1");
        (await SendAsync()).IsSuccess.ShouldBeTrue();
        _c.Notifications.Sent.Count.ShouldBe(1);

        _c.Presence.Connected(RealtimeHub.Chat, _tutor.UserId, "c1");
        (await SendAsync()).IsSuccess.ShouldBeTrue();
        _c.Notifications.Sent.Count.ShouldBe(1);
    }

    [Fact]
    public async Task NonMember_OrUnknownConversation_GetsNotFound_AndNothingIsQueued()
    {
        _c.As(_c.Student("Người ngoài"), Roles.Student);

        (await SendAsync()).Error!.Code.ShouldBe("chat.conversation_not_found");
        (await SendAsync(conversationId: Guid.CreateVersion7())).Error!.Code.ShouldBe(
            "chat.conversation_not_found"
        );

        _c.Messages.ShouldBeEmpty();
        _c.Realtime.DidNotReceiveWithAnyArgs().ToUsers(default!, default!, default!);
    }

    [Fact]
    public async Task RateLimit_RejectsBeyondPermit_UntilWindowSlides()
    {
        for (var i = 0; i < 3; i++)
        {
            (await SendAsync()).IsSuccess.ShouldBeTrue();
        }

        var limited = await SendAsync();
        limited.Error!.Type.ShouldBe(ErrorType.TooManyRequests);
        limited.Error.Code.ShouldBe("chat.rate_limited");

        _c.Time.Advance(TimeSpan.FromSeconds(11));
        (await SendAsync()).IsSuccess.ShouldBeTrue();
        _c.Messages.Count.ShouldBe(4);
    }

    [Fact]
    public async Task Attachment_MustBelongToConversation_AndSender_AndImageForImageType()
    {
        _c.Limiter = new ChatMessageRateLimiter(new ChatSettings(100, 10), _c.Time);
        var other = _c.Conversation(_student, _c.Tutor().UserId);
        var foreign = _c.Attachment(other, _student);
        var tutorsOwn = _c.Attachment(_conversation, _tutor.UserId);
        var pdf = _c.Attachment(_conversation, _student, "application/pdf");

        (await SendAsync(null, MessageType.Image, foreign.Id)).Error!.Code.ShouldBe(
            "chat.invalid_attachment"
        );
        (await SendAsync(null, MessageType.Image, tutorsOwn.Id)).Error!.Code.ShouldBe(
            "chat.invalid_attachment"
        );
        (await SendAsync(null, MessageType.Image, pdf.Id)).Error!.Code.ShouldBe(
            "chat.invalid_attachment"
        );
        (await SendAsync(null, MessageType.Image, Guid.CreateVersion7())).Error!.Code.ShouldBe(
            "chat.invalid_attachment"
        );

        var file = await SendAsync("Đề cương", MessageType.File, pdf.Id);
        file.IsSuccess.ShouldBeTrue();
        file.Value.Attachment!.Id.ShouldBe(pdf.Id);
        pdf.AttachedAt.ShouldNotBeNull();
    }

    [Fact]
    public async Task TextWithoutContent_IsInvalid()
    {
        (await SendAsync("   ")).Error!.Code.ShouldBe("chat.invalid_content");
    }

    [Fact]
    public async Task Resend_WithSameClientId_ReturnsStoredMessage_WithoutSavingAgain()
    {
        // Đợt 10: gửi lại sau lỗi mơ hồ (server đã lưu) không tạo tin trùng.
        var first = await SendAsync("Em chào thầy", clientMessageId: "c-1");
        var again = await SendAsync("Em chào thầy", clientMessageId: "c-1");

        again.Value.Id.ShouldBe(first.Value.Id);
        _c.Messages.ShouldHaveSingleItem().ClientMessageId.ShouldBe("c-1");
        (await SendAsync("Câu khác", clientMessageId: "c-2")).Value.Id.ShouldNotBe(first.Value.Id);
        _c.Messages.Count.ShouldBe(2);
    }

    [Fact]
    public async Task ConcurrentReuseOfAttachment_MapsUniqueViolationTo400()
    {
        var image = _c.Attachment(_conversation, _student);
        _c.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Throws(new UniqueConstraintViolationException());

        var result = await SendAsync(null, MessageType.Image, image.Id);

        result.Error!.Code.ShouldBe("chat.invalid_attachment");
    }

    [Fact]
    public void Validator_RejectsMissingType_LongContent_LongClientId()
    {
        var validator = new SendMessageCommandValidator();

        validator
            .Validate(new SendMessageCommand(Guid.Empty, null, "x", null, null))
            .IsValid.ShouldBeFalse();
        validator
            .Validate(
                new SendMessageCommand(
                    Guid.Empty,
                    MessageType.Text,
                    new string('a', Message.ContentMaxLength + 1),
                    null,
                    null
                )
            )
            .IsValid.ShouldBeFalse();
        validator
            .Validate(
                new SendMessageCommand(Guid.Empty, MessageType.Text, "x", null, new string('c', 65))
            )
            .IsValid.ShouldBeFalse();
        validator
            .Validate(new SendMessageCommand(Guid.Empty, MessageType.Text, "x", null, "c"))
            .IsValid.ShouldBeTrue();
    }
}

public class ReadTypingAndHistoryHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ChatTestContext _c = new();
    private readonly Guid _student;
    private readonly TutorProfile _tutor;
    private readonly Conversation _conversation;

    public ReadTypingAndHistoryHandlerTests()
    {
        _tutor = _c.Tutor();
        _student = _c.Student();
        _conversation = _c.Conversation(_student, _tutor.UserId);
    }

    [Fact]
    public async Task MarkRead_PublishesToCounterpartOnlyWhenChanged()
    {
        var message = _conversation.PostMessage(
            _student,
            MessageType.Text,
            "Hi",
            null,
            _c.Time.GetUtcNow()
        );
        _c.Messages.Add(message);
        _c.As(_tutor.UserId, Roles.Tutor);

        var first = await _c.ReadHandler()
            .Handle(new MarkConversationReadCommand(_conversation.Id, message.Id), Ct);
        var again = await _c.ReadHandler()
            .Handle(new MarkConversationReadCommand(_conversation.Id, null), Ct);

        first.Value.LastReadAt.ShouldBe(message.SentAt);
        again.Value.LastReadAt.ShouldBe(message.SentAt);
        _c.Realtime.Received(1).ToUser(_student, RealtimeEvents.ConversationRead, first.Value);
        // Mốc cập nhật bằng UPDATE có điều kiện trong giao dịch (không qua SaveChanges).
        await _c.Db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        _c.UnitOfWork.Calls.ShouldBe(2);
    }

    [Fact]
    public async Task MarkRead_MessageOfOtherConversation_IsRejected_AndNonMember404()
    {
        var other = _c.Conversation(_student, _c.Tutor().UserId);
        var foreign = other.PostMessage(_student, MessageType.Text, "x", null, _c.Time.GetUtcNow());
        _c.Messages.Add(foreign);
        _c.As(_tutor.UserId, Roles.Tutor);

        (
            await _c.ReadHandler()
                .Handle(new MarkConversationReadCommand(_conversation.Id, foreign.Id), Ct)
        ).Error!.Code.ShouldBe("chat.message_not_found");

        _c.As(_c.Student(), Roles.Student);
        (
            await _c.ReadHandler()
                .Handle(new MarkConversationReadCommand(_conversation.Id, null), Ct)
        ).Error!.Code.ShouldBe("chat.conversation_not_found");
        _c.Realtime.DidNotReceiveWithAnyArgs().ToUser(default, default!, default!);
    }

    [Fact]
    public async Task Typing_ReturnsCounterpartAsRecipient_NonMemberNotFound()
    {
        var handler = _c.TypingHandler();
        _c.As(_student, Roles.Student);

        var notice = await handler.Handle(new NotifyTypingCommand(_conversation.Id, true), Ct);

        notice.Value!.RecipientId.ShouldBe(_tutor.UserId);
        notice.Value!.Payload.ShouldBe(new TypingChangedDto(_conversation.Id, _student, true));

        _c.As(_c.Student(), Roles.Student);
        (
            await handler.Handle(new NotifyTypingCommand(_conversation.Id, true), Ct)
        ).Error!.Code.ShouldBe("chat.conversation_not_found");
    }

    [Fact]
    public async Task Typing_ThrottledPerConversation_SilentlyWithoutDbQuery_StopAfterStartPasses()
    {
        var handler = _c.TypingHandler();
        _c.As(_student, Roles.Student);
        (
            await handler.Handle(new NotifyTypingCommand(_conversation.Id, true), Ct)
        ).Value.ShouldNotBeNull();
        _c.Db.ClearReceivedCalls();

        // Trong 2 giây: "đang gõ" lặp lại bị bỏ qua im lặng, không chạm CSDL.
        var dropped = await handler.Handle(new NotifyTypingCommand(_conversation.Id, true), Ct);
        dropped.IsSuccess.ShouldBeTrue();
        dropped.Value.ShouldBeNull();
        _ = _c.Db.DidNotReceive().Conversations;

        // "Ngừng gõ" ngay sau "đang gõ" vẫn qua (một lần), rồi bị chặn tiếp.
        (
            await handler.Handle(new NotifyTypingCommand(_conversation.Id, false), Ct)
        ).Value!.Payload.IsTyping.ShouldBeFalse();
        (
            await handler.Handle(new NotifyTypingCommand(_conversation.Id, false), Ct)
        ).Value.ShouldBeNull();
        (
            await handler.Handle(new NotifyTypingCommand(_conversation.Id, true), Ct)
        ).Value.ShouldBeNull();

        // Hội thoại khác có nhịp riêng; hết 2 giây thì qua lại.
        var other = _c.Conversation(_student, _c.Tutor().UserId);
        (await handler.Handle(new NotifyTypingCommand(other.Id, true), Ct)).Value.ShouldNotBeNull();
        _c.Time.Advance(TimeSpan.FromSeconds(2));
        (
            await handler.Handle(new NotifyTypingCommand(_conversation.Id, true), Ct)
        ).Value.ShouldNotBeNull();
    }

    [Fact]
    public async Task MarkRead_RateLimitedPerUser()
    {
        _c.ReadLimiter = new ChatReadRateLimiter(
            new ChatSettings(readPermitLimit: 2, readWindowSeconds: 10),
            _c.Time
        );
        _c.As(_tutor.UserId, Roles.Tutor);
        for (var i = 0; i < 2; i++)
        {
            (
                await _c.ReadHandler()
                    .Handle(new MarkConversationReadCommand(_conversation.Id, null), Ct)
            ).IsSuccess.ShouldBeTrue();
        }

        var limited = await _c.ReadHandler()
            .Handle(new MarkConversationReadCommand(_conversation.Id, null), Ct);
        limited.Error!.Code.ShouldBe("chat.rate_limited");
        _c.Time.Advance(TimeSpan.FromSeconds(11));
        (
            await _c.ReadHandler()
                .Handle(new MarkConversationReadCommand(_conversation.Id, null), Ct)
        ).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task MarkRead_WithoutMessageId_UsesMaxSentAtOfMessages_NotLastMessageAt()
    {
        var older = _conversation.PostMessage(
            _student,
            MessageType.Text,
            "1",
            null,
            _c.Time.GetUtcNow()
        );
        var newer = _conversation.PostMessage(
            _student,
            MessageType.Text,
            "2",
            null,
            _c.Time.GetUtcNow().AddSeconds(5)
        );
        _c.Messages.AddRange([newer, older]);
        _c.As(_tutor.UserId, Roles.Tutor);

        var read = await _c.ReadHandler()
            .Handle(new MarkConversationReadCommand(_conversation.Id, null), Ct);

        read.Value.LastReadAt.ShouldBe(newer.SentAt);
        await _c
            .Chats.Received(1)
            .AdvanceLastReadAtAsync(
                _conversation.Id,
                _tutor.UserId,
                newer.SentAt,
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task MarkRead_NotAdvanced_NoEvent_ReturnsCurrentMark()
    {
        var message = _conversation.PostMessage(
            _student,
            MessageType.Text,
            "Hi",
            null,
            _c.Time.GetUtcNow()
        );
        _c.Messages.Add(message);
        _conversation.MarkRead(_tutor.UserId, message.SentAt.AddMinutes(1));
        _c.As(_tutor.UserId, Roles.Tutor);

        var read = await _c.ReadHandler()
            .Handle(new MarkConversationReadCommand(_conversation.Id, message.Id), Ct);

        read.Value.LastReadAt.ShouldBe(message.SentAt.AddMinutes(1));
        _c.Realtime.DidNotReceiveWithAnyArgs().ToUser(default, default!, default!);
    }

    [Fact]
    public async Task History_UsesCursorOfSameConversation_AndReportsHasMore()
    {
        _c.As(_student, Roles.Student);
        var messages = Enumerable
            .Range(0, 3)
            .Select(i =>
            {
                _c.Time.Advance(TimeSpan.FromSeconds(1));
                var m = _conversation.PostMessage(
                    _student,
                    MessageType.Text,
                    $"m{i}",
                    null,
                    _c.Time.GetUtcNow()
                );
                _c.Messages.Add(m);
                return m;
            })
            .ToList();
        var dtos = messages
            .Select(m => new MessageDto(
                m.Id,
                m.ConversationId,
                m.SenderId,
                m.Type,
                m.Content,
                null,
                m.SentAt,
                null
            ))
            .Reverse()
            .ToList();
        _c.Chats.GetMessagesAsync(_conversation.Id, null, 3, Arg.Any<CancellationToken>())
            .Returns(dtos);
        _c.Chats.GetMessagesAsync(
                _conversation.Id,
                new MessageCursor(messages[1].SentAt, messages[1].Id),
                3,
                Arg.Any<CancellationToken>()
            )
            .Returns(dtos.Skip(2).ToList());

        var first = await _c.ListMessagesHandler()
            .Handle(new ListMessagesQuery(_conversation.Id, null, 2), Ct);
        var second = await _c.ListMessagesHandler()
            .Handle(new ListMessagesQuery(_conversation.Id, first.Value.NextBefore, 2), Ct);

        first.Value.Items.Select(m => m.Id).ShouldBe([messages[2].Id, messages[1].Id]);
        first.Value.HasMore.ShouldBeTrue();
        first.Value.NextBefore.ShouldBe(messages[1].Id);
        second.Value.Items.ShouldHaveSingleItem().Id.ShouldBe(messages[0].Id);
        second.Value.HasMore.ShouldBeFalse();
        second.Value.NextBefore.ShouldBeNull();

        var other = _c.Conversation(_student, _c.Tutor().UserId);
        var foreign = other.PostMessage(_student, MessageType.Text, "x", null, _c.Time.GetUtcNow());
        _c.Messages.Add(foreign);
        (
            await _c.ListMessagesHandler()
                .Handle(new ListMessagesQuery(_conversation.Id, foreign.Id), Ct)
        ).Error!.Code.ShouldBe("chat.invalid_cursor");
    }

    [Fact]
    public void HistoryValidator_LimitsPageSize()
    {
        var validator = new ListMessagesQueryValidator();
        validator.Validate(new ListMessagesQuery(Guid.Empty, null, 0)).IsValid.ShouldBeFalse();
        validator.Validate(new ListMessagesQuery(Guid.Empty, null, 101)).IsValid.ShouldBeFalse();
        validator.Validate(new ListMessagesQuery(Guid.Empty, null, 100)).IsValid.ShouldBeTrue();
    }

    [Fact]
    public async Task ConversationList_CountsUnreadFromCounterpartAfterLastRead()
    {
        var now = _c.Time.GetUtcNow();
        var m1 = _conversation.PostMessage(_student, MessageType.Text, "1", null, now);
        _c.Time.Advance(TimeSpan.FromSeconds(1));
        var m2 = _conversation.PostMessage(
            _student,
            MessageType.Text,
            new string('x', 120),
            null,
            _c.Time.GetUtcNow()
        );
        var mine = _conversation.PostMessage(
            _tutor.UserId,
            MessageType.Text,
            "Tôi",
            null,
            _c.Time.GetUtcNow()
        );
        _c.Messages.AddRange([m1, m2, mine]);
        _conversation.MarkRead(_tutor.UserId, m1.SentAt);
        var reader = new ConversationReader(_c.Db, _c.Executor, _c.Users);

        var page = await reader.PageAsync(_tutor.UserId, new(1, 20), Ct);

        var item = page.Items.ShouldHaveSingleItem();
        item.UnreadCount.ShouldBe(1);
        item.Counterpart.Id.ShouldBe(_student);
        item.Counterpart.FullName.ShouldBe("Học viên An");
        item.LastMessage.ShouldNotBeNull();
    }

    [Fact]
    public void Preview_TruncatesLongContent()
    {
        ConversationReader.Preview(null).ShouldBeNull();
        ConversationReader.Preview("ngắn").ShouldBe("ngắn");
        ConversationReader.Preview(new string('a', 150))!.Length.ShouldBe(101);
        // Không cắt đôi cặp surrogate (emoji).
        var emoji = new string('a', 99) + "😀" + "bbb";
        ConversationReader.Preview(emoji).ShouldBe(new string('a', 99) + "…");
    }
}

public class ChatAttachmentHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly ChatTestContext _c = new();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();

    [Fact]
    public async Task Cleanup_RemovesOnlyOrphansOlderThanAge()
    {
        var tutor = _c.Tutor();
        var student = _c.Student();
        var conversation = _c.Conversation(student, tutor.UserId);
        var old = _c.Attachment(conversation, student);
        var used = _c.Attachment(conversation, student);
        conversation.PostMessage(student, MessageType.Image, null, used, _c.Time.GetUtcNow());
        _c.Time.Advance(TimeSpan.FromHours(23));
        var fresh = _c.Attachment(conversation, student);
        _c.Time.Advance(TimeSpan.FromHours(2));
        var handler = new CleanupOrphanChatAttachmentsCommandHandler(
            _c.Db,
            _c.Executor,
            new PassThroughUnitOfWork(),
            _storage,
            new ChatSettings(orphanAttachmentHours: 24),
            _c.Time,
            NullLogger<CleanupOrphanChatAttachmentsCommandHandler>.Instance
        );

        var removed = await handler.Handle(new CleanupOrphanChatAttachmentsCommand(), Ct);

        removed.ShouldBe(1);
        _c.Attachments.ShouldBe([used, fresh], ignoreOrder: true);
        await _storage.Received(1).DeleteAsync(old.StorageKey, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Cleanup_FailureOfOneFile_DoesNotStopBatch()
    {
        var tutor = _c.Tutor();
        var student = _c.Student();
        var conversation = _c.Conversation(student, tutor.UserId);
        var a = _c.Attachment(conversation, student);
        var b = _c.Attachment(conversation, student);
        _c.Time.Advance(TimeSpan.FromHours(25));
        _storage
            .DeleteAsync(a.StorageKey, Arg.Any<CancellationToken>())
            .ThrowsAsync(new IOException());
        var handler = new CleanupOrphanChatAttachmentsCommandHandler(
            _c.Db,
            _c.Executor,
            new PassThroughUnitOfWork(),
            _storage,
            new ChatSettings(orphanAttachmentHours: 24),
            _c.Time,
            NullLogger<CleanupOrphanChatAttachmentsCommandHandler>.Instance
        );

        await handler.Handle(new CleanupOrphanChatAttachmentsCommand(), Ct);

        _c.Attachments.ShouldBeEmpty();
        await _storage.Received(1).DeleteAsync(b.StorageKey, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Upload_NonMember_GetsNotFound_AndForgedFile_IsRejectedWithoutSaving()
    {
        var tutor = _c.Tutor();
        var student = _c.Student();
        var conversation = _c.Conversation(student, tutor.UserId);
        var handler = new UploadChatAttachmentCommandHandler(
            _c.Chats,
            _c.Db,
            _storage,
            _c.CurrentUser,
            _c.Time,
            NullLogger<UploadChatAttachmentCommandHandler>.Instance,
            _c.Executor,
            _c.Settings
        );
        using var html = new MemoryStream("<script>alert(1)</script>"u8.ToArray());

        _c.As(_c.Student(), Roles.Student);
        (
            await handler.Handle(
                new UploadChatAttachmentCommand(conversation.Id, html, "a.png", html.Length),
                Ct
            )
        ).Error!.Code.ShouldBe("chat.conversation_not_found");

        _c.As(student, Roles.Student);
        (
            await handler.Handle(
                new UploadChatAttachmentCommand(conversation.Id, html, "a.png", html.Length),
                Ct
            )
        ).Error!.Code.ShouldBe("chat.file_invalid_type");
        (
            await handler.Handle(
                new UploadChatAttachmentCommand(
                    conversation.Id,
                    html,
                    "a.png",
                    ChatAttachment.MaxFileSizeBytes + 1
                ),
                Ct
            )
        ).Error!.Code.ShouldBe("chat.file_too_large");
        await _storage.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!, default!, Ct);
    }

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0];

    private UploadChatAttachmentCommandHandler UploadHandler(ChatSettings settings)
    {
        _storage
            .SaveAsync(
                Arg.Any<string>(),
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(_ => $"chat/{Guid.NewGuid():N}.png");
        return new UploadChatAttachmentCommandHandler(
            _c.Chats,
            _c.Db,
            _storage,
            _c.CurrentUser,
            _c.Time,
            NullLogger<UploadChatAttachmentCommandHandler>.Instance,
            _c.Executor,
            settings
        );
    }

    private ChatAttachment Existing(Conversation conversation, Guid uploader, long size)
    {
        var attachment = ChatAttachment.Upload(
            conversation,
            uploader,
            $"chat/{Guid.NewGuid():N}.bin",
            "a.png",
            "image/png",
            size,
            _c.Time.GetUtcNow()
        );
        _c.Attachments.Add(attachment);
        return attachment;
    }

    [Fact]
    public async Task Upload_PendingQuota_CountsOnlyUnattachedFilesOfUploader()
    {
        var tutor = _c.Tutor();
        var student = _c.Student();
        var conversation = _c.Conversation(student, tutor.UserId);
        var settings = new ChatSettings(
            pendingAttachmentQuotaMegabytes: 15,
            dailyAttachmentQuotaMegabytes: 1000
        );
        var handler = UploadHandler(settings);
        Existing(conversation, student, 10 * 1024 * 1024);
        Existing(conversation, tutor.UserId, 10 * 1024 * 1024); // của người khác: không tính
        _c.As(student, Roles.Student);
        using var file = new MemoryStream(Png);

        var over = await handler.Handle(
            new UploadChatAttachmentCommand(conversation.Id, file, "a.png", 6 * 1024 * 1024),
            Ct
        );
        over.Error!.Code.ShouldBe("chat.attachment_quota_exceeded");
        over.Error.Type.ShouldBe(ErrorType.TooManyRequests);
        await _storage.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!, default!, Ct);

        // Đúng biên: 10 + 5 = 15 MB được.
        (
            await handler.Handle(
                new UploadChatAttachmentCommand(conversation.Id, file, "a.png", 5 * 1024 * 1024),
                Ct
            )
        ).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task Upload_DailyQuota_CountsAttachedToo_AndSlidesAfter24Hours()
    {
        var tutor = _c.Tutor();
        var student = _c.Student();
        var conversation = _c.Conversation(student, tutor.UserId);
        var settings = new ChatSettings(
            pendingAttachmentQuotaMegabytes: 1000,
            dailyAttachmentQuotaMegabytes: 15
        );
        var handler = UploadHandler(settings);
        var used = Existing(conversation, student, 10 * 1024 * 1024);
        conversation.PostMessage(student, MessageType.Image, null, used, _c.Time.GetUtcNow());
        _c.As(student, Roles.Student);
        using var file = new MemoryStream(Png);

        (
            await handler.Handle(
                new UploadChatAttachmentCommand(conversation.Id, file, "a.png", 6 * 1024 * 1024),
                Ct
            )
        ).Error!.Code.ShouldBe("chat.attachment_quota_exceeded");

        _c.Time.Advance(TimeSpan.FromHours(24).Add(TimeSpan.FromSeconds(1)));
        (
            await handler.Handle(
                new UploadChatAttachmentCommand(conversation.Id, file, "a.png", 6 * 1024 * 1024),
                Ct
            )
        ).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Defaults_OrphanAgeOneHour_Quotas50And200MB()
    {
        ChatSettings.Default.OrphanAttachmentAge.ShouldBe(TimeSpan.FromHours(1));
        ChatSettings.Default.PendingAttachmentQuotaBytes.ShouldBe(50L * 1024 * 1024);
        ChatSettings.Default.DailyAttachmentQuotaBytes.ShouldBe(200L * 1024 * 1024);
        ChatSettings.Default.TypingInterval.ShouldBe(TimeSpan.FromSeconds(2));
    }
}

public class ChatFileSignatureTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static async Task<string?> DetectAsync(byte[] bytes, string name)
    {
        using var stream = new MemoryStream(bytes);
        var kind = await ChatFileSignature.DetectAsync(stream, name, Ct);
        stream.Position.ShouldBe(0);
        return kind?.ContentType;
    }

    private static byte[] Zip(params string[] entries)
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var entry in entries)
            {
                using var writer = new StreamWriter(zip.CreateEntry(entry).Open());
                writer.Write("<x/>");
            }
        }

        return memory.ToArray();
    }

    [Fact]
    public async Task Images_Pdf_AreDetectedByMagicBytes_AndMustMatchExtension()
    {
        (await DetectAsync([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0], "a.PNG")).ShouldBe(
            "image/png"
        );
        (await DetectAsync([0xFF, 0xD8, 0xFF, 0xE0], "a.jpeg")).ShouldBe("image/jpeg");
        (await DetectAsync("GIF89a...."u8.ToArray(), "a.gif")).ShouldBe("image/gif");
        (await DetectAsync([.. "RIFF"u8, 1, 2, 3, 4, .. "WEBPVP8 "u8], "a.webp")).ShouldBe(
            "image/webp"
        );
        (await DetectAsync("%PDF-1.7"u8.ToArray(), "a.pdf")).ShouldBe("application/pdf");
        (await DetectAsync("%PDF-1.7"u8.ToArray(), "a.png")).ShouldBeNull();
        (await DetectAsync("GIF89a...."u8.ToArray(), "a")).ShouldBeNull();
    }

    [Fact]
    public async Task OfficeDocuments_NeedContentTypesAndMainFolder()
    {
        (await DetectAsync(Zip("[Content_Types].xml", "word/document.xml"), "a.docx")).ShouldBe(
            ChatFileSignature.Docx.ContentType
        );
        (await DetectAsync(Zip("[Content_Types].xml", "xl/workbook.xml"), "a.xlsx")).ShouldBe(
            ChatFileSignature.Xlsx.ContentType
        );
        (await DetectAsync(Zip("[Content_Types].xml", "ppt/presentation.xml"), "a.pptx")).ShouldBe(
            ChatFileSignature.Pptx.ContentType
        );
        (await DetectAsync(Zip("word/document.xml"), "a.docx")).ShouldBeNull();
        (
            await DetectAsync(Zip("[Content_Types].xml", "word/document.xml"), "a.xlsx")
        ).ShouldBeNull();
        (
            await DetectAsync(Zip("[Content_Types].xml", "word/document.xml"), "a.zip")
        ).ShouldBeNull();
        (await DetectAsync([0x50, 0x4B, 0x03, 0x04, 1, 2, 3], "a.docx")).ShouldBeNull();
    }

    [Fact]
    public async Task Text_MustBeValidUtf8WithoutNul()
    {
        (await DetectAsync("Xin chào"u8.ToArray(), "a.txt")).ShouldBe("text/plain");
        (await DetectAsync([0x61, 0x00, 0x62], "a.txt")).ShouldBeNull();
        (await DetectAsync([0xC3, 0x28], "a.txt")).ShouldBeNull();
        (await DetectAsync("<svg><script/></svg>"u8.ToArray(), "a.svg")).ShouldBeNull();
        (await DetectAsync("<html></html>"u8.ToArray(), "a.html")).ShouldBeNull();
    }
}

public class ChatMessageRateLimiterTests
{
    [Fact]
    public void SlidingWindow_PerUser()
    {
        var time = new FakeTimeProvider(DomainTestData.Now);
        var limiter = new ChatMessageRateLimiter(new ChatSettings(2, 10), time);
        var a = Guid.CreateVersion7();
        var b = Guid.CreateVersion7();

        limiter.TryAcquire(a).ShouldBeTrue();
        time.Advance(TimeSpan.FromSeconds(5));
        limiter.TryAcquire(a).ShouldBeTrue();
        limiter.TryAcquire(a).ShouldBeFalse();
        limiter.TryAcquire(b).ShouldBeTrue();

        // Lần gửi đầu hết hạn sau 10 giây → được thêm đúng một.
        time.Advance(TimeSpan.FromSeconds(5));
        limiter.TryAcquire(a).ShouldBeTrue();
        limiter.TryAcquire(a).ShouldBeFalse();
    }
}
