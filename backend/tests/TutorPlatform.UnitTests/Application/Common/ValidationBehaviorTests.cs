using FluentValidation;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application;
using TutorPlatform.Application.Common.Behaviors;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.UnitTests.Application.Common;

public class ValidationBehaviorTests
{
    public sealed record CreateThing(string Name, int Quantity) : ICommand<Result<int>>;

    public sealed record DeleteThing(string Name) : ICommand<Result>;

    private sealed class CreateThingValidator : AbstractValidator<CreateThing>
    {
        public CreateThingValidator()
        {
            RuleFor(x => x.Name).NotEmpty().WithMessage("Tên bắt buộc.");
            RuleFor(x => x.Quantity).GreaterThan(0).WithMessage("Số lượng phải > 0.");
        }
    }

    private sealed class CreateThingNameLengthValidator : AbstractValidator<CreateThing>
    {
        public CreateThingNameLengthValidator()
        {
            RuleFor(x => x.Name).MaximumLength(3).WithMessage("Tên tối đa 3 ký tự.");
        }
    }

    private sealed class DeleteThingValidator : AbstractValidator<DeleteThing>
    {
        public DeleteThingValidator()
        {
            RuleFor(x => x.Name).NotEmpty().WithMessage("Tên bắt buộc.");
        }
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task InvalidMessage_ReturnsValidationResult_WithoutCallingHandler()
    {
        var behavior = new ValidationBehavior<CreateThing, Result<int>>([
            new CreateThingValidator(),
        ]);
        var handlerCalls = 0;

        var result = await behavior.Handle(
            new CreateThing("", 0),
            (_, _) =>
            {
                handlerCalls++;
                return ValueTask.FromResult<Result<int>>(1);
            },
            Ct
        );

        handlerCalls.ShouldBe(0);
        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Validation);
        result.Error.ValidationErrors.ShouldNotBeNull();
        result.Error.ValidationErrors["Name"].ShouldBe(["Tên bắt buộc."]);
        result.Error.ValidationErrors["Quantity"].ShouldBe(["Số lượng phải > 0."]);
    }

    [Fact]
    public async Task MultipleValidators_AggregateErrorsPerProperty()
    {
        var behavior = new ValidationBehavior<CreateThing, Result<int>>([
            new CreateThingValidator(),
            new CreateThingNameLengthValidator(),
        ]);

        var result = await behavior.Handle(
            new CreateThing("abcdef", 0),
            (_, _) => ValueTask.FromResult<Result<int>>(1),
            Ct
        );

        result.Error!.ValidationErrors!.Keys.ShouldBe(["Name", "Quantity"], ignoreOrder: true);
        result.Error.ValidationErrors["Name"].ShouldBe(["Tên tối đa 3 ký tự."]);
    }

    [Fact]
    public async Task ValidMessage_CallsHandler_AndReturnsItsResult()
    {
        var behavior = new ValidationBehavior<CreateThing, Result<int>>([
            new CreateThingValidator(),
        ]);

        var result = await behavior.Handle(
            new CreateThing("abc", 2),
            (msg, _) => ValueTask.FromResult<Result<int>>(msg.Quantity * 10),
            Ct
        );

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(20);
    }

    [Fact]
    public async Task NoValidators_CallsHandler()
    {
        var behavior = new ValidationBehavior<CreateThing, Result<int>>([]);

        var result = await behavior.Handle(
            new CreateThing("", 0),
            (_, _) => ValueTask.FromResult<Result<int>>(7),
            Ct
        );

        result.Value.ShouldBe(7);
    }

    [Fact]
    public async Task NonGenericResult_InvalidMessage_ReturnsValidationFailure()
    {
        var behavior = new ValidationBehavior<DeleteThing, Result>([new DeleteThingValidator()]);

        var result = await behavior.Handle(
            new DeleteThing(""),
            (_, _) => ValueTask.FromResult(Result.Success()),
            Ct
        );

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Validation);
    }

    [Fact]
    public void AddApplication_RegistersMediator()
    {
        using var provider = new ServiceCollection()
            .AddApplication()
            .BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetService<ISender>().ShouldNotBeNull();
        scope.ServiceProvider.GetService<IMediator>().ShouldNotBeNull();
    }
}
