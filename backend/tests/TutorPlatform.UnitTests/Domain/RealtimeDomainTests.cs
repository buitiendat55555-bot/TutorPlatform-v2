using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Notifications;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Domain;

public class ConversationTests
{
    private static readonly Guid Student = Guid.CreateVersion7();
    private static readonly Guid Tutor = Guid.CreateVersion7();

    private static Conversation NewConversation() => Conversation.Start(Student, Tutor, Now);

    private static ChatAttachment Upload(
        Conversation conversation,
        Guid? uploader = null,
        string contentType = "image/png",
        long size = 1024
    ) =>
        ChatAttachment.Upload(
            conversation,
            uploader ?? Student,
            Guid.NewGuid().ToString("N"),
            "anh.png",
            contentType,
            size,
            Now
        );

    [Fact]
    public void Start_CreatesTwoParticipants()
    {
        var conversation = NewConversation();

        conversation.StudentId.ShouldBe(Student);
        conversation.TutorId.ShouldBe(Tutor);
        conversation.CreatedAt.ShouldBe(Now.ToUniversalTime());
        conversation.LastMessageAt.ShouldBeNull();
        conversation
            .Participants.Select(p => p.UserId)
            .ShouldBe([Student, Tutor], ignoreOrder: true);
        conversation.Participants.ShouldAllBe(p =>
            p.ConversationId == conversation.Id && p.LastReadAt == null
        );
        conversation.OtherParticipant(Student).ShouldBe(Tutor);
        conversation.OtherParticipant(Tutor).ShouldBe(Student);
    }

    [Fact]
    public void Start_SameUserOrEmpty_Throws()
    {
        Should
            .Throw<DomainException>(() => Conversation.Start(Student, Student, Now))
            .Code.ShouldBe("chat.invalid_participants");
        Should
            .Throw<DomainException>(() => Conversation.Start(Guid.Empty, Tutor, Now))
            .Code.ShouldBe("chat.invalid_participants");
    }

    [Fact]
    public void PostText_StoresVerbatim_AndUpdatesLastMessageAt()
    {
        var conversation = NewConversation();

        var message = conversation.PostMessage(
            Student,
            MessageType.Text,
            "  <b>Chào thầy</b>  ",
            null,
            Now
        );

        message.ConversationId.ShouldBe(conversation.Id);
        message.SenderId.ShouldBe(Student);
        message.Type.ShouldBe(MessageType.Text);
        message.Content.ShouldBe("  <b>Chào thầy</b>  ");
        message.AttachmentId.ShouldBeNull();
        message.SentAt.ShouldBe(Now.ToUniversalTime());
        conversation.LastMessageAt.ShouldBe(Now.ToUniversalTime());
    }

    [Fact]
    public void Post_OlderTimestamp_DoesNotMoveLastMessageAtBack()
    {
        var conversation = NewConversation();
        conversation.PostMessage(Student, MessageType.Text, "a", null, Now);

        conversation.PostMessage(Tutor, MessageType.Text, "b", null, Now.AddSeconds(-5));

        conversation.LastMessageAt.ShouldBe(Now.ToUniversalTime());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void PostText_Empty_Throws(string? content)
    {
        Should
            .Throw<DomainException>(() =>
                NewConversation().PostMessage(Student, MessageType.Text, content, null, Now)
            )
            .Code.ShouldBe("chat.invalid_content");
    }

    [Fact]
    public void Post_ContentAtLimit_Ok_OverLimit_Throws()
    {
        var conversation = NewConversation();
        conversation
            .PostMessage(
                Student,
                MessageType.Text,
                new string('a', Message.ContentMaxLength),
                null,
                Now
            )
            .Content!.Length.ShouldBe(Message.ContentMaxLength);

        Should
            .Throw<DomainException>(() =>
                conversation.PostMessage(
                    Student,
                    MessageType.Text,
                    new string('a', Message.ContentMaxLength + 1),
                    null,
                    Now
                )
            )
            .Code.ShouldBe("chat.invalid_content");
    }

    [Fact]
    public void Post_NonParticipant_Throws()
    {
        Should
            .Throw<DomainException>(() =>
                NewConversation()
                    .PostMessage(Guid.CreateVersion7(), MessageType.Text, "hi", null, Now)
            )
            .Code.ShouldBe("chat.not_participant");
    }

    [Fact]
    public void Post_UndefinedType_Throws()
    {
        Should
            .Throw<DomainException>(() =>
                NewConversation().PostMessage(Student, (MessageType)99, "hi", null, Now)
            )
            .Code.ShouldBe("chat.invalid_message_type");
    }

    [Fact]
    public void PostImage_WithOwnAttachment_MarksAttached_AndKeepsOptionalCaption()
    {
        var conversation = NewConversation();
        var attachment = Upload(conversation);

        var message = conversation.PostMessage(Student, MessageType.Image, " ", attachment, Now);

        message.Type.ShouldBe(MessageType.Image);
        message.AttachmentId.ShouldBe(attachment.Id);
        message.Content.ShouldBeNull();
        attachment.AttachedAt.ShouldBe(Now.ToUniversalTime());
    }

    [Fact]
    public void PostFile_WithPdf_Ok()
    {
        var conversation = NewConversation();
        var attachment = Upload(conversation, Tutor, "application/pdf");

        conversation
            .PostMessage(Tutor, MessageType.File, "Đề bài", attachment, Now)
            .Content.ShouldBe("Đề bài");
    }

    [Fact]
    public void PostImage_NonImageFile_Throws()
    {
        var conversation = NewConversation();
        var pdf = Upload(conversation, contentType: "application/pdf");

        Should
            .Throw<DomainException>(() =>
                conversation.PostMessage(Student, MessageType.Image, null, pdf, Now)
            )
            .Code.ShouldBe("chat.invalid_attachment");
    }

    [Fact]
    public void PostAttachment_FromOtherConversation_Throws()
    {
        var conversation = NewConversation();
        var other = Conversation.Start(Student, Guid.CreateVersion7(), Now);
        var foreign = Upload(other);

        Should
            .Throw<DomainException>(() =>
                conversation.PostMessage(Student, MessageType.Image, null, foreign, Now)
            )
            .Code.ShouldBe("chat.invalid_attachment");
        foreign.AttachedAt.ShouldBeNull();
    }

    [Fact]
    public void PostAttachment_UploadedByOtherParticipant_Throws()
    {
        var conversation = NewConversation();
        var tutorsFile = Upload(conversation, Tutor);

        Should
            .Throw<DomainException>(() =>
                conversation.PostMessage(Student, MessageType.Image, null, tutorsFile, Now)
            )
            .Code.ShouldBe("chat.invalid_attachment");
    }

    [Fact]
    public void PostAttachment_UsedTwice_Throws()
    {
        var conversation = NewConversation();
        var attachment = Upload(conversation);
        conversation.PostMessage(Student, MessageType.Image, null, attachment, Now);

        Should
            .Throw<DomainException>(() =>
                conversation.PostMessage(Student, MessageType.Image, null, attachment, Now)
            )
            .Code.ShouldBe("chat.invalid_attachment");
    }

    [Fact]
    public void PostAttachmentType_WithoutAttachment_Or_TextWithAttachment_Throws()
    {
        var conversation = NewConversation();
        Should
            .Throw<DomainException>(() =>
                conversation.PostMessage(Student, MessageType.File, "x", null, Now)
            )
            .Code.ShouldBe("chat.invalid_attachment");
        Should
            .Throw<DomainException>(() =>
                conversation.PostMessage(Student, MessageType.Text, "x", Upload(conversation), Now)
            )
            .Code.ShouldBe("chat.invalid_attachment");
    }

    [Fact]
    public void MarkRead_OnlyMovesForward()
    {
        var conversation = NewConversation();

        conversation.MarkRead(Student, Now).ShouldBeTrue();
        conversation.MarkRead(Student, Now.AddMinutes(-1)).ShouldBeFalse();
        conversation.MarkRead(Student, Now).ShouldBeFalse();
        conversation.Participants.Single(p => p.UserId == Student).LastReadAt.ShouldBe(Now);

        conversation.MarkRead(Student, Now.AddMinutes(1)).ShouldBeTrue();
        conversation
            .Participants.Single(p => p.UserId == Student)
            .LastReadAt.ShouldBe(Now.AddMinutes(1));
        conversation.Participants.Single(p => p.UserId == Tutor).LastReadAt.ShouldBeNull();
    }

    [Fact]
    public void MarkRead_NonParticipant_Throws()
    {
        Should
            .Throw<DomainException>(() => NewConversation().MarkRead(Guid.CreateVersion7(), Now))
            .Code.ShouldBe("chat.not_participant");
    }
}

public class ChatAttachmentTests
{
    private static readonly Guid Student = Guid.CreateVersion7();
    private static readonly Conversation Conversation = Conversation.Start(
        Student,
        Guid.CreateVersion7(),
        Now
    );

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(ChatAttachment.MaxFileSizeBytes + 1)]
    public void Upload_InvalidSize_Throws(long size)
    {
        Should
            .Throw<DomainException>(() =>
                ChatAttachment.Upload(
                    Conversation,
                    Student,
                    "key",
                    "a.pdf",
                    "application/pdf",
                    size,
                    Now
                )
            )
            .Code.ShouldBe("chat.attachment_too_large");
    }

    [Fact]
    public void Upload_NonParticipant_Throws()
    {
        Should
            .Throw<DomainException>(() =>
                ChatAttachment.Upload(
                    Conversation,
                    Guid.CreateVersion7(),
                    "key",
                    "a.pdf",
                    "application/pdf",
                    10,
                    Now
                )
            )
            .Code.ShouldBe("chat.not_participant");
    }

    [Theory]
    [InlineData("C:\\Users\\a\\bai-tap.pdf", "bai-tap.pdf")]
    [InlineData("../../etc/passwd", "passwd")]
    [InlineData("  ", ChatAttachment.DefaultFileName)]
    [InlineData(null, ChatAttachment.DefaultFileName)]
    [InlineData("a\u0000b.txt", "ab.txt")]
    [InlineData("anh‮gpj.exe", "anhgpj.exe")]
    [InlineData("bai​-tap﻿.pdf", "bai-tap.pdf")]
    [InlineData("‎‏⁦", ChatAttachment.DefaultFileName)]
    public void SanitizeFileName_KeepsOnlyName(string? input, string expected)
    {
        ChatAttachment.SanitizeFileName(input).ShouldBe(expected);
    }

    [Fact]
    public void Upload_StoresMetadata()
    {
        var attachment = ChatAttachment.Upload(
            Conversation,
            Student,
            "abc",
            "dir/anh.webp",
            "image/webp",
            ChatAttachment.MaxFileSizeBytes,
            Now
        );

        attachment.ConversationId.ShouldBe(Conversation.Id);
        attachment.UploaderId.ShouldBe(Student);
        attachment.FileName.ShouldBe("anh.webp");
        attachment.IsImage.ShouldBeTrue();
        attachment.AttachedAt.ShouldBeNull();
        attachment.UploadedAt.ShouldBe(Now.ToUniversalTime());
    }
}

public class NotificationTests
{
    private static readonly Guid User = Guid.CreateVersion7();

    [Fact]
    public void Create_StoresFields_AndMarkReadIsIdempotent()
    {
        var n = Notification.Create(
            User,
            NotificationType.BookingPaid,
            " Lịch mới ",
            "Học viên đã thanh toán.",
            """{"bookingId":"x"}""",
            Now
        );

        n.Title.ShouldBe("Lịch mới");
        n.Data.ShouldBe("""{"bookingId":"x"}""");
        n.IsRead.ShouldBeFalse();
        n.MarkRead(Now.AddMinutes(1)).ShouldBeTrue();
        n.MarkRead(Now.AddMinutes(5)).ShouldBeFalse();
        n.ReadAt.ShouldBe(Now.AddMinutes(1));
    }

    [Theory]
    [InlineData("[1,2]")]
    [InlineData("khong-phai-json")]
    [InlineData("\"chuoi\"")]
    public void Create_DataNotJsonObject_Throws(string data)
    {
        Should
            .Throw<DomainException>(() =>
                Notification.Create(User, NotificationType.NewMessage, "t", "b", data, Now)
            )
            .Code.ShouldBe("notification.invalid_data");
    }

    [Fact]
    public void Create_InvalidInputs_Throw()
    {
        Should
            .Throw<DomainException>(() =>
                Notification.Create(Guid.Empty, NotificationType.NewMessage, "t", "b", null, Now)
            )
            .Code.ShouldBe("notification.invalid_user");
        Should
            .Throw<DomainException>(() =>
                Notification.Create(User, (NotificationType)999, "t", "b", null, Now)
            )
            .Code.ShouldBe("notification.invalid_type");
        Should
            .Throw<DomainException>(() =>
                Notification.Create(
                    User,
                    NotificationType.NewMessage,
                    new string('a', Notification.TitleMaxLength + 1),
                    "b",
                    null,
                    Now
                )
            )
            .Code.ShouldBe("notification.invalid_title");
        Should
            .Throw<DomainException>(() =>
                Notification.Create(User, NotificationType.NewMessage, "t", " ", null, Now)
            )
            .Code.ShouldBe("notification.invalid_body");
    }
}

public class WhiteboardSnapshotTests
{
    [Fact]
    public void Create_ValidJson_Ok()
    {
        var snapshot = WhiteboardSnapshot.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            WhiteboardSnapshotReason.Cleared,
            """{"strokes":[]}""",
            0,
            Now
        );

        snapshot.Reason.ShouldBe(WhiteboardSnapshotReason.Cleared);
        snapshot.CreatedAt.ShouldBe(Now.ToUniversalTime());
    }

    [Theory]
    [InlineData("{}", -1)]
    [InlineData("{}", WhiteboardSnapshot.MaxStrokes + 1)]
    [InlineData("", 0)]
    [InlineData("khong-json", 0)]
    public void Create_Invalid_Throws(string data, int strokes)
    {
        Should
            .Throw<DomainException>(() =>
                WhiteboardSnapshot.Create(
                    Guid.CreateVersion7(),
                    Guid.CreateVersion7(),
                    WhiteboardSnapshotReason.Manual,
                    data,
                    strokes,
                    Now
                )
            )
            .Code.ShouldBe("classroom.invalid_snapshot");
    }
}

public class LectureSegmentTests
{
    [Fact]
    public void Create_TrimsText_StoresUtcTimes()
    {
        var start = Now.ToOffset(TimeSpan.FromHours(7));
        var segment = LectureSegment.Create(
            Guid.CreateVersion7(),
            Guid.CreateVersion7(),
            start,
            start.AddSeconds(15),
            "  Đạo hàm của x bình phương là hai x.  ",
            Now
        );

        segment.Text.ShouldBe("Đạo hàm của x bình phương là hai x.");
        segment.StartedAt.Offset.ShouldBe(TimeSpan.Zero);
        (segment.EndedAt - segment.StartedAt).ShouldBe(TimeSpan.FromSeconds(15));
    }

    [Theory]
    [InlineData("", 15)]
    [InlineData("   ", 15)]
    [InlineData("chữ", 0)]
    [InlineData("chữ", -5)]
    [InlineData("chữ", 61)]
    public void Create_Invalid_Throws(string text, int seconds)
    {
        Should
            .Throw<DomainException>(() =>
                LectureSegment.Create(
                    Guid.CreateVersion7(),
                    Guid.CreateVersion7(),
                    Now,
                    Now.AddSeconds(seconds),
                    text,
                    Now
                )
            )
            .Code.ShouldBe("classroom.invalid_lecture_segment");
    }

    [Fact]
    public void Create_TextTooLong_Throws() =>
        Should
            .Throw<DomainException>(() =>
                LectureSegment.Create(
                    Guid.CreateVersion7(),
                    Guid.CreateVersion7(),
                    Now,
                    Now.AddSeconds(10),
                    new string('a', LectureSegment.TextMaxLength + 1),
                    Now
                )
            )
            .Code.ShouldBe("classroom.invalid_lecture_segment");
}
