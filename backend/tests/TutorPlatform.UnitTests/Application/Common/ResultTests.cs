using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.UnitTests.Application.Common;

public class ResultTests
{
    [Fact]
    public void Success_HasNoError()
    {
        var result = Result.Success();

        result.IsSuccess.ShouldBeTrue();
        result.IsFailure.ShouldBeFalse();
        result.Error.ShouldBeNull();
    }

    [Fact]
    public void ImplicitFromError_IsFailure()
    {
        Result result = Error.NotFound("user.not_found", "Không tìm thấy người dùng.");

        result.IsFailure.ShouldBeTrue();
        result.Error.ShouldNotBeNull();
        result.Error.Type.ShouldBe(ErrorType.NotFound);
        result.Error.Code.ShouldBe("user.not_found");
    }

    [Fact]
    public void GenericImplicitFromValue_IsSuccessWithValue()
    {
        Result<int> result = 42;

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(42);
        result.Error.ShouldBeNull();
    }

    [Fact]
    public void GenericImplicitFromError_IsFailure_AndValueThrows()
    {
        Result<string> result = Error.Conflict("email.taken", "Email đã được sử dụng.");

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Conflict);
        Should.Throw<InvalidOperationException>(() => _ = result.Value);
    }

    [Fact]
    public void Failure_WithNullError_Throws()
    {
        Should.Throw<ArgumentNullException>(() => Result.Failure(null!));
        Should.Throw<ArgumentNullException>(() => Result<int>.Failure(null!));
    }

    [Fact]
    public void ValidationError_CarriesErrorsDictionary()
    {
        var error = Error.Validation(
            new Dictionary<string, string[]> { ["Email"] = ["Email không hợp lệ."] }
        );

        error.Type.ShouldBe(ErrorType.Validation);
        error.Code.ShouldBe(Error.ValidationCode);
        error.ValidationErrors.ShouldNotBeNull();
        error.ValidationErrors["email"].ShouldBe(["Email không hợp lệ."]);
    }

    [Theory]
    [InlineData("Email", "email")]
    [InlineData("IdToken", "idToken")]
    [InlineData("Items[0].ProductName", "items[0].productName")]
    [InlineData("Address.City", "address.city")]
    [InlineData("password", "password")]
    public void ValidationError_KeysAreCamelCase(string key, string expected)
    {
        var error = Error.Validation(new Dictionary<string, string[]> { [key] = ["x"] });

        error.ValidationErrors!.Keys.ShouldBe([expected]);
    }

    [Fact]
    public void ValidationError_KeysCollidingAfterCamelCase_AreMerged()
    {
        var error = Error.Validation(
            new Dictionary<string, string[]> { ["Email"] = ["a", "b"], ["email"] = ["b", "c"] }
        );

        error.ValidationErrors!["email"].ShouldBe(["a", "b", "c"], ignoreOrder: true);
        error.ValidationErrors.Count.ShouldBe(1);
    }

    [Theory]
    [InlineData(ErrorType.Unauthorized)]
    [InlineData(ErrorType.Forbidden)]
    [InlineData(ErrorType.Failure)]
    public void Factories_SetType(ErrorType type)
    {
        var error = type switch
        {
            ErrorType.Unauthorized => Error.Unauthorized("c", "d"),
            ErrorType.Forbidden => Error.Forbidden("c", "d"),
            _ => Error.Failure("c", "d"),
        };

        error.Type.ShouldBe(type);
        error.ValidationErrors.ShouldBeNull();
    }

    [Fact]
    public void StaticFailureFactory_CreatesFailedResult()
    {
        var error = Error.Failure("x", "y");

        CreateFailure<Result>(error).Error.ShouldBe(error);
        CreateFailure<Result<Guid>>(error).Error.ShouldBe(error);
    }

    private static T CreateFailure<T>(Error error)
        where T : IFailureFactory<T> => T.Failure(error);
}
