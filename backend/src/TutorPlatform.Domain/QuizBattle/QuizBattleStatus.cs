namespace TutorPlatform.Domain.QuizBattle;

/// <summary>Trạng thái trận đấu trắc nghiệm; lưu dạng chuỗi.</summary>
public enum QuizBattleStatus
{
    /// <summary>Đã tạo phòng, chờ đủ hai người và cả hai sẵn sàng.</summary>
    Waiting = 0,

    /// <summary>Đang chơi (trạng thái sống nằm trong bộ nhớ của một instance).</summary>
    InProgress = 1,

    /// <summary>Đã chơi hết các câu; có kết quả, XP và tính vào bảng xếp hạng.</summary>
    Finished = 2,

    /// <summary>Bị bỏ dở (người chơi ngắt kết nối quá hạn, phòng hết hạn chờ, server khởi động lại); không cộng XP.</summary>
    Abandoned = 3,
}

/// <summary>Lý do kết thúc trận (<c>null</c> khi chưa kết thúc); lưu dạng chuỗi.</summary>
public enum QuizBattleEndReason
{
    /// <summary>Chơi hết các câu.</summary>
    Completed = 0,

    /// <summary>Một người ngắt kết nối quá thời hạn chờ nối lại, người còn lại thắng.</summary>
    OpponentDisconnected = 1,

    /// <summary>Phòng chờ quá lâu mà không bắt đầu, hoặc trận đang chơi bị bỏ rơi quá lâu.</summary>
    Expired = 2,

    /// <summary>Lỗi phía server (không lưu được kết quả, mất trạng thái phòng khi khởi động lại).</summary>
    ServerError = 3,
}
