using NSubstitute;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Querying;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Application.Tutors.Public;
using TutorPlatform.Application.Tutors.Search;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.UnitTests.Application.Tutors;

/// <summary>Validator/handler tìm kiếm và tra cứu công khai, tiện ích rút gọn/che tên, và nhánh 409 khi tạo hồ sơ trùng.</summary>
public class TutorSearchTests
{
    private static readonly SearchTutorsQueryValidator SearchValidator = new();
    private static readonly GetTutorBusySlotsQueryValidator BusyValidator = new();

    private readonly TutorTestContext _ctx = new();
    private readonly IUserDirectory _users = Substitute.For<IUserDirectory>();
    private readonly List<DirectoryUser> _directory = [];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public TutorSearchTests() => _users.Users.Returns(_ => _directory.AsQueryable());

    private TutorProfile Approved(
        string name,
        decimal rate = 200_000m,
        string? bio = null,
        bool disabled = false
    )
    {
        var userId = Guid.CreateVersion7();
        var profile = TutorProfile.Create(userId, rate, TeachingMode.Online, bio);
        profile.Approve();
        _ctx.Profiles.Add(profile);
        _directory.Add(
            new DirectoryUser
            {
                Id = userId,
                FullName = name,
                Email = $"{userId:N}@example.test",
                IsDisabled = disabled,
            }
        );
        return profile;
    }

    // ---------- Validator ----------

    [Theory]
    [InlineData(null)]
    [InlineData("rating")]
    [InlineData("price_asc")]
    [InlineData("PRICE_DESC")]
    [InlineData(" experience ")]
    [InlineData("newest")]
    public void SearchValidator_KnownSort_Passes(string? sort) =>
        SearchValidator.Validate(new SearchTutorsQuery(Sort: sort)).IsValid.ShouldBeTrue();

    [Fact]
    public void SearchValidator_UnknownSort_Fails() =>
        SearchValidator
            .Validate(new SearchTutorsQuery(Sort: "cheapest"))
            .Errors.ShouldHaveSingleItem()
            .PropertyName.ShouldBe(nameof(SearchTutorsQuery.Sort));

    [Fact]
    public void SearchValidator_MinRateAboveMaxRate_Fails() =>
        SearchValidator
            .Validate(new SearchTutorsQuery(MinRate: 300_000m, MaxRate: 200_000m))
            .Errors.ShouldHaveSingleItem()
            .PropertyName.ShouldBe(nameof(SearchTutorsQuery.MinRate));

    [Theory]
    [InlineData(-0.1)]
    [InlineData(5.01)]
    public void SearchValidator_MinRatingOutOfRange_Fails(double minRating) =>
        SearchValidator
            .Validate(new SearchTutorsQuery(MinRating: (decimal)minRating))
            .IsValid.ShouldBeFalse();

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public void SearchValidator_MinRatingBounds_Pass(int minRating) =>
        SearchValidator
            .Validate(new SearchTutorsQuery(MinRating: minRating))
            .IsValid.ShouldBeTrue();

    [Fact]
    public void SearchValidator_KeywordTooLong_Fails() =>
        SearchValidator
            .Validate(new SearchTutorsQuery(Q: new string('a', 101)))
            .IsValid.ShouldBeFalse();

    [Fact]
    public void SearchValidator_UndefinedMode_Fails() =>
        SearchValidator
            .Validate(new SearchTutorsQuery(Mode: (TeachingMode)7))
            .IsValid.ShouldBeFalse();

    [Fact]
    public void BusyValidator_Rules()
    {
        var from = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
        var id = Guid.CreateVersion7();

        BusyValidator
            .Validate(new GetTutorBusySlotsQuery(id, from, from.AddDays(31)))
            .IsValid.ShouldBeTrue();
        BusyValidator
            .Validate(new GetTutorBusySlotsQuery(id, from, from.AddDays(31).AddTicks(1)))
            .IsValid.ShouldBeFalse();
        BusyValidator.Validate(new GetTutorBusySlotsQuery(id, from, from)).IsValid.ShouldBeFalse();
        BusyValidator
            .Validate(new GetTutorBusySlotsQuery(id, from, from.AddHours(-1)))
            .IsValid.ShouldBeFalse();
        BusyValidator.Validate(new GetTutorBusySlotsQuery(id, null, from)).IsValid.ShouldBeFalse();
        BusyValidator.Validate(new GetTutorBusySlotsQuery(id, from, null)).IsValid.ShouldBeFalse();
    }

    // ---------- Handler (dữ liệu trong bộ nhớ) ----------

    [Fact]
    public async Task Search_ExcludesNonApprovedAndDisabled_AndHidesEmail()
    {
        var visible = Approved("Nguyễn Văn A");
        Approved("Bị khoá", disabled: true);
        _ctx.AddProfile(Guid.CreateVersion7(), TutorStatus.Pending);

        var result = await new SearchTutorsQueryHandler(
            _ctx.Db,
            _users,
            _ctx.Executor,
            TimeProvider.System,
            BookingSettings.CreateDefault()
        ).Handle(new SearchTutorsQuery(), Ct);

        var item = result.Value.Items.ShouldHaveSingleItem();
        item.Id.ShouldBe(visible.Id);
        item.FullName.ShouldBe("Nguyễn Văn A");
        typeof(TutorSummaryDto).GetProperty("Email").ShouldBeNull();
        typeof(TutorSummaryDto).GetProperty("UserId").ShouldBeNull();
    }

    [Fact]
    public async Task Search_Keyword_IsCaseInsensitive_AndEscapesWildcards()
    {
        var byName = Approved("Trần HOA");
        var byBio = Approved("Lê Nam", bio: "Đỗ 100% học sinh");
        Approved("Phạm Minh", bio: "Đỗ 1000 học sinh");
        var handler = new SearchTutorsQueryHandler(
            _ctx.Db,
            _users,
            _ctx.Executor,
            TimeProvider.System,
            BookingSettings.CreateDefault()
        );

        (await handler.Handle(new SearchTutorsQuery(Q: " hoa "), Ct))
            .Value.Items.Select(i => i.Id)
            .ShouldBe([byName.Id]);
        (await handler.Handle(new SearchTutorsQuery(Q: "100%"), Ct))
            .Value.Items.Select(i => i.Id)
            .ShouldBe([byBio.Id]);
    }

    [Fact]
    public async Task Search_SortPriceAsc_TiesBrokenById()
    {
        var a = Approved("A", rate: 300_000m);
        var b = Approved("B", rate: 100_000m);
        var c = Approved("C", rate: 100_000m);

        var result = await new SearchTutorsQueryHandler(
            _ctx.Db,
            _users,
            _ctx.Executor,
            TimeProvider.System,
            BookingSettings.CreateDefault()
        ).Handle(new SearchTutorsQuery(Sort: "price_asc"), Ct);

        var tied = new[] { b.Id, c.Id }.Order().ToArray();
        result.Value.Items.Select(i => i.Id).ShouldBe([tied[0], tied[1], a.Id]);
    }

    [Fact]
    public async Task PublicDetail_PendingProfile_ReturnsNotFound()
    {
        var pending = _ctx.AddProfile(Guid.CreateVersion7(), TutorStatus.Pending);

        var result = await new GetPublicTutorProfileQueryHandler(
            _ctx.Db,
            _users,
            _ctx.Executor,
            TimeProvider.System,
            BookingSettings.CreateDefault()
        ).Handle(new GetPublicTutorProfileQuery(pending.Id), Ct);

        result.Error!.Code.ShouldBe("tutor.not_found");
    }

    // ---------- Tiện ích ----------

    [Theory]
    [InlineData("Nguyễn Văn An", "Nguyễn V. A.")]
    [InlineData("  Trần   Bình ", "Trần B.")]
    [InlineData("An", "A.")]
    [InlineData("lê thị ánh", "lê T. Á.")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void DisplayName_Abbreviate(string? input, string expected) =>
        DisplayName.Abbreviate(input).ShouldBe(expected);

    [Fact]
    public void TutorBio_Summarize()
    {
        TutorBio.Summarize(null).ShouldBeNull();
        TutorBio.Summarize("   ").ShouldBeNull();
        TutorBio.Summarize(" Ngắn gọn ").ShouldBe("Ngắn gọn");
        var exact = new string('a', TutorBio.SummaryLength);
        TutorBio.Summarize(exact).ShouldBe(exact);

        var words = string.Join(' ', Enumerable.Repeat("từngữ", 60));
        var summary = TutorBio.Summarize(words)!;
        summary.ShouldEndWith("…");
        summary.Length.ShouldBeLessThanOrEqualTo(TutorBio.SummaryLength + 1);
        summary.TrimEnd('…').Split(' ').ShouldAllBe(w => w == "từngữ");
    }

    [Theory]
    [InlineData("abc", "%abc%")]
    [InlineData("100%", "%100\\%%")]
    [InlineData("a_b", "%a\\_b%")]
    [InlineData("c:\\x", "%c:\\\\x%")]
    public void TextSearch_ContainsPattern_EscapesWildcards(string term, string expected) =>
        TextSearch.ContainsPattern(term).ShouldBe(expected);

    [Theory]
    [InlineData("Cầu Giấy, Hà Nội", "%cầu giấy%", true)]
    [InlineData("a_b", "%a\\_b%", true)]
    [InlineData("axb", "%a\\_b%", false)]
    [InlineData("axb", "%a_b%", true)]
    [InlineData(null, "%a%", false)]
    public void TextSearch_ILike_InMemory(string? value, string pattern, bool expected) =>
        TextSearch.ILike(value, pattern).ShouldBe(expected);
}
