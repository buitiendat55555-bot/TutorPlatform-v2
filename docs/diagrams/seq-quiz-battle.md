# Sequence: Quiz Battle, tạo phòng, vào, câu hỏi, kết quả, lưu

Mã nguồn: `Api/Endpoints/QuizBattleEndpoints.cs`, hub `/hubs/quiz-battle`, `Application/QuizBattle/QuizBattleEngine.cs`, `QuizBattleStoreCommands.cs`. Hợp đồng: [realtime-contract.md](../realtime-contract.md) mục 4; quyết định: [ADR 0018](../adr/0018-quiz-battle.md). Chỉ vai trò Student.

## 1. Vào phòng và chơi

```mermaid
sequenceDiagram
    autonumber
    actor A as Học viên A (chủ phòng)
    actor B as Học viên B
    participant API as REST /api/quiz-battle
    participant Hub as Hub quiz-battle
    participant E as QuizBattleEngine
    participant DB as PostgreSQL

    A->>API: POST /matches (subjectKey) hoặc /matches/quick
    API->>DB: INSERT quiz_battle_matches (Waiting, mã 6 ký tự), participant ghế 1
    API-->>A: MatchTicketDto (code)
    A->>Hub: JoinMatch
    B->>API: POST /matches/join (code)
    API->>DB: INSERT participant ghế 2 (UK match_id, seat, người thua cuộc đua nhận 409)
    API-->>B: MatchTicketDto
    B->>Hub: JoinMatch
    Hub-->>A: OpponentJoined
    A->>Hub: Ready
    B->>Hub: Ready
    Hub->>E: cả hai sẵn sàng, bắt đầu trận
    E-->>A: MatchStarted
    E-->>B: MatchStarted

    loop mỗi câu (mặc định 5 câu, 20 giây)
        E-->>A: QuestionStarted (4 lựa chọn, deadline UTC, không có đáp án)
        E-->>B: QuestionStarted
        A->>Hub: SubmitAnswer (questionIndex, choice)
        Hub->>E: nhận lần đầu và trước hạn, chấm 100 + thưởng tốc độ tới 50
        E-->>B: OpponentAnswered (không lộ lựa chọn)
        B->>Hub: SubmitAnswer
        E->>E: đóng câu khi cả hai đã trả lời hoặc hết giờ
        E-->>A: QuestionResult (đáp án đúng, giải thích, điểm)
        E-->>B: QuestionResult
    end
```

## 2. Kết thúc, lưu một lần, mất kết nối

```mermaid
sequenceDiagram
    autonumber
    participant E as QuizBattleEngine
    participant C as CompleteQuizBattleMatchCommand
    participant DB as PostgreSQL
    participant Hub as Hub quiz-battle
    actor A as Học viên A
    actor B as Học viên B

    E->>C: hết câu cuối, gửi điểm và đáp án từng câu
    C->>DB: BEGIN
    C->>DB: UPDATE match Finished, participants (điểm, hạng, is_winner)
    C->>DB: INSERT quiz_battle_answers, xp_events (chơi +10, thắng +25), user_badges first_battle_win
    C->>DB: COMMIT (idempotent: trận đã kết thúc thì trả lại kết quả đã lưu)
    C-->>E: kết quả
    E->>Hub: phát sau commit
    Hub-->>A: MatchFinished
    Hub-->>B: MatchFinished
    Note over C,DB: lưu lỗi thì thử lại 3 lần rồi báo ServerError, không XP

    alt một bên mất kết nối quá 30 giây giữa trận
        E->>C: xử thua, end_reason OpponentDisconnected, trận Abandoned
        Note over C: người còn lại thắng nhưng không cộng XP và không vào bảng xếp hạng (chống farm bằng hai tài khoản)
        E->>Hub: MatchFinished cho người còn lại
    else nối lại trong 30 giây
        A->>Hub: JoinMatch lại, nhận ảnh chụp trạng thái và câu đang mở
    end
```

Giới hạn: trạng thái sống chỉ ở bộ nhớ một instance; khởi động lại API giữa trận thì trận bị đóng `Abandoned` (không XP). Tối đa 3 trận mở mỗi người; hub giới hạn 20 thao tác mỗi 10 giây.
