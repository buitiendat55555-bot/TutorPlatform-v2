using NSubstitute;
using TutorPlatform.Application.Admin.Users.Abstractions;
using TutorPlatform.Application.Admin.Users.ListUsers;
using TutorPlatform.Application.Common.Paging;

namespace TutorPlatform.UnitTests.Application.Admin;

public class ListUsersQueryTests
{
    private static readonly ListUsersQueryValidator Validator = new();

    private readonly IUserReadService _users = Substitute.For<IUserReadService>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Student")]
    [InlineData("tutor")]
    [InlineData(" ADMIN ")]
    public void Validator_KnownOrEmptyRole_Passes(string? role) =>
        Validator.Validate(new ListUsersQuery(Role: role)).IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("Hacker")]
    [InlineData("Students")]
    public void Validator_UnknownRole_Fails(string role) =>
        Validator
            .Validate(new ListUsersQuery(Role: role))
            .Errors.ShouldContain(e => e.PropertyName == nameof(ListUsersQuery.Role));

    [Fact]
    public void Validator_TooLongSearch_Fails() =>
        Validator
            .Validate(
                new ListUsersQuery(
                    Search: new string('a', ListUsersQueryValidator.SearchMaxLength + 1)
                )
            )
            .Errors.ShouldContain(e => e.PropertyName == nameof(ListUsersQuery.Search));

    [Fact]
    public async Task Handler_NormalizesCriteria_AndClampsPage()
    {
        var expected = new PagedResult<UserSummaryDto>([], 1, PageRequest.MaxPageSize, 0);
        _users
            .ListAsync(
                Arg.Any<UserListCriteria>(),
                Arg.Any<PageRequest>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(expected);

        var result = await new ListUsersQueryHandler(_users).Handle(
            new ListUsersQuery(Page: 0, PageSize: 1000, Search: "  trần ", Role: " tutor "),
            Ct
        );

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBeSameAs(expected);
        await _users
            .Received(1)
            .ListAsync(
                new UserListCriteria("trần", "Tutor"),
                new PageRequest(1, PageRequest.MaxPageSize),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Handler_BlankSearchAndRole_BecomeNull()
    {
        _users
            .ListAsync(
                Arg.Any<UserListCriteria>(),
                Arg.Any<PageRequest>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(new PagedResult<UserSummaryDto>([], 1, 20, 0));

        await new ListUsersQueryHandler(_users).Handle(
            new ListUsersQuery(Search: " ", Role: ""),
            Ct
        );

        await _users
            .Received(1)
            .ListAsync(
                new UserListCriteria(null, null),
                new PageRequest(),
                Arg.Any<CancellationToken>()
            );
    }
}
