using TutorPlatform.Application.Ai.Homework;
using static TutorPlatform.Application.Ai.Homework.HomeworkMath;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Đợt 6: máy tính nhỏ giải phương trình model lập (thay cho model tính nhẩm) — đọc biểu thức, giải hệ, thế lại.</summary>
public class HomeworkMathTests
{
    private static Dictionary<string, double> Values(params (string Name, double Value)[] pairs) =>
        pairs.ToDictionary(p => p.Name, p => p.Value, StringComparer.Ordinal);

    [Theory]
    [InlineData("2*(x + 3)", 18)]
    [InlineData("2(x + 3)", 18)]
    [InlineData("2x + 3", 15)]
    [InlineData("x^2 - 5*x + 6", 12)]
    [InlineData("x²", 36)]
    [InlineData("-x^2", -36)]
    [InlineData("2^3^2", 512)]
    [InlineData("x/4 + 1/2", 2)]
    [InlineData("250000 * (100 - 20)%", 200000)]
    [InlineData("0,8 * 10", 8)]
    [InlineData("(x + 1)(x - 1)", 35)]
    [InlineData("3 × x − 1", 17)]
    [InlineData("sqrt(x + 10)", 4)]
    [InlineData("[x + 4] : 2", 5)]
    public void Expression_Evaluates(string text, double expected)
    {
        TryParseExpression(text, out var expression, out var error).ShouldBeTrue(error);

        expression!.Evaluate(Values(("x", 6))).ShouldBe(expected, 1e-9);
    }

    [Theory]
    [InlineData("", "rỗng")]
    [InlineData("2 * ", "thiếu")]
    [InlineData("(x + 1", "')'")]
    [InlineData("x + 1)", "thừa")]
    [InlineData("x $ 2", "không hỗ trợ")]
    [InlineData("250.000 * x", "mơ hồ")]
    [InlineData("1.250.000", "nhiều dấu")]
    [InlineData("chiều_dài + 1", "không hỗ trợ")]
    public void Expression_RejectsWithMessage(string text, string fragment)
    {
        TryParseExpression(text, out var expression, out var error).ShouldBeFalse();

        expression.ShouldBeNull();
        error.ShouldContain(fragment);
    }

    [Fact]
    public void Expression_RejectsTooLongAndTooDeep()
    {
        TryParseExpression(new string('1', MaxExpressionChars + 1), out _, out var tooLong)
            .ShouldBeFalse();
        tooLong.ShouldContain("dài");
        TryParseExpression(new string('(', 60) + "1" + new string(')', 60), out _, out var deep)
            .ShouldBeFalse();
        deep.ShouldContain("lồng");
    }

    [Fact]
    public void Expression_DecimalWithLeadingZero_IsNotThousands()
    {
        TryParseExpression("0.125 * 8", out var expression, out _).ShouldBeTrue();
        expression!.Evaluate(Values()).ShouldBe(1);
    }

    [Fact]
    public void Expression_HugePowerAndDivisionByZero_AreNaN_NotExceptions()
    {
        TryParseExpression("2^99999", out var power, out _).ShouldBeTrue();
        double.IsNaN(power!.Evaluate(Values())).ShouldBeTrue();
        TryParseExpression("1/(x - 6)", out var division, out _).ShouldBeTrue();
        double.IsNaN(division!.Evaluate(Values(("x", 6)))).ShouldBeTrue();
    }

    [Theory]
    [InlineData("x = 1 = 2")]
    [InlineData("x + 1")]
    public void Equation_NeedsExactlyOneEqualsSign(string text) =>
        TryParseEquation(text, out _, out var error).ShouldBeFalse(error);

    private static IReadOnlyList<Equation> Equations(params string[] texts) =>
        [
            .. texts.Select(t =>
            {
                TryParseEquation(t, out var e, out var error).ShouldBeTrue(error);
                return e!;
            }),
        ];

    private static IReadOnlyDictionary<string, double> SolveOne(
        string[] equations,
        params Unknown[] unknowns
    )
    {
        var result = Solve(Equations(equations), unknowns);
        result.IsSuccess.ShouldBeTrue(result.IsFailure ? result.Error!.Description : null);
        result.Value.Solutions.Count.ShouldBe(1);
        return result.Value.Solutions[0];
    }

    [Fact]
    public void Solve_RectangleWordProblem_FromDot5() =>
        SolveOne(["2*(x + x + 3) = 30"], new Unknown("x", Condition.Positive))["x"].ShouldBe(6);

    [Fact]
    public void Solve_LinearSystem_ChickensAndDogs()
    {
        var s = SolveOne(
            ["x + y = 36", "2*x + 4*y = 100"],
            new Unknown("x", Condition.PositiveInteger),
            new Unknown("y", Condition.PositiveInteger)
        );

        s["x"].ShouldBe(22);
        s["y"].ShouldBe(14);
    }

    [Fact]
    public void Solve_RationalEquations()
    {
        SolveOne(["x/50 + x/40 = 9"], new Unknown("x", Condition.Any))["x"].ShouldBe(200);
        SolveOne(["1/10 + 1/y = 1/6"], new Unknown("y", Condition.Positive))["y"].ShouldBe(15);
        SolveOne(["120/v - 120/(v + 10) = 1"], new Unknown("v", Condition.Positive))["v"]
            .ShouldBe(30);
    }

    [Fact]
    public void Solve_Quadratic_PositiveConditionDropsNegativeRoot() =>
        SolveOne(["x*(x + 4) = 96"], new Unknown("x", Condition.Positive))["x"].ShouldBe(8);

    [Fact]
    public void Solve_Quadratic_AnyCondition_ReturnsBothRootsSorted()
    {
        var result = Solve(Equations("2*x^2 - 7*x + 3 = 0"), [new Unknown("x", Condition.Any)]);

        result.Value.Solutions.Select(s => s["x"]).ShouldBe([0.5, 3]);
    }

    [Fact]
    public void Solve_Digits_ThreeUnknownsWithAuxiliary()
    {
        var s = SolveOne(
            ["n = 10*a + b", "a + b = 11", "(10*b + a) - (10*a + b) = 27"],
            new Unknown("a", Condition.Digit),
            new Unknown("b", Condition.Digit),
            new Unknown("n", Condition.Any)
        );

        s["n"].ShouldBe(47);
    }

    [Fact]
    public void Solve_FractionalRoot_SnapsToExactFraction()
    {
        var x = SolveOne(["3*x = 7"], new Unknown("x", Condition.Any))["x"];

        x.ShouldBe(7.0 / 3);
        Format(x).ShouldBe("7/3");
    }

    [Fact]
    public void Solve_IrrationalRoot_KeptAsDecimal()
    {
        var x = SolveOne(["x^2 = 2"], new Unknown("x", Condition.Positive))["x"];

        x.ShouldBe(Math.Sqrt(2), 1e-9);
        Format(x).ShouldBe("1,4142");
    }

    [Fact]
    public void Solve_FourUnknowns_UsesSampledStarts()
    {
        var s = SolveOne(
            ["a + b + c + d = 10", "a - b = 1", "c = 2*d", "b + d = 3"],
            new Unknown("a", Condition.Any),
            new Unknown("b", Condition.Any),
            new Unknown("c", Condition.Any),
            new Unknown("d", Condition.Any)
        );

        (s["a"], s["b"], s["c"], s["d"]).ShouldBe((1.0, 0.0, 6.0, 3.0));
    }

    [Fact]
    public void Solve_Inconsistent_IsRejectedWithHint()
    {
        // 3B Đợt 6 viết "x = 250000*0.8; x = x*0.9" (một ẩn cho hai đại lượng).
        var result = Solve(
            Equations("x = 250000*0.8", "y = y*0.9"),
            [new Unknown("x", Condition.Positive), new Unknown("y", Condition.Positive)]
        );

        result.IsFailure.ShouldBeTrue();
        result.Error!.Description.ShouldContain("không có nghiệm");
    }

    [Fact]
    public void Solve_CountMismatchAndUnusedUnknown_AreRejected()
    {
        Solve(
            Equations("x + y = 3"),
            [new Unknown("x", Condition.Any), new Unknown("y", Condition.Any)]
        )
            .Error!.Description.ShouldContain("số phương trình (1) phải bằng số ẩn (2");
        Solve(
            Equations("x = 3", "x + 1 = 4"),
            [new Unknown("x", Condition.Any), new Unknown("y", Condition.Any)]
        )
            .Error!.Description.ShouldContain("ẩn y không có");
        Solve(Equations("x = 1"), []).Error!.Description.ShouldContain("cần từ 1");
    }

    [Fact]
    public void Solve_NegativeLengthOnly_IsRejected() =>
        Solve(Equations("x + 10 = 4"), [new Unknown("x", Condition.Positive)])
            .IsFailure.ShouldBeTrue();

    [Fact]
    public void Solve_PositiveIntegerCondition_RejectsFraction() =>
        Solve(Equations("2*x = 7"), [new Unknown("x", Condition.PositiveInteger)])
            .IsFailure.ShouldBeTrue();

    [Fact]
    public void Substitute_ShowsMultiplicationForImplicitProducts()
    {
        TryParseEquation("2(x + 3) = 2x + 6", out var e, out _).ShouldBeTrue();
        var values = Values(("x", 6));

        e!.Left.Substitute(values).ShouldBe("2 · (6 + 3)");
        e.Right.Substitute(values).ShouldBe("2 · 6 + 6");
    }

    [Fact]
    public void Substitute_WrapsNegativesAndFractions()
    {
        TryParseExpression("x - y", out var e, out _).ShouldBeTrue();

        e!.Substitute(Values(("x", -2), ("y", 0.5))).ShouldBe("(-2) - (1/2)");
    }

    [Theory]
    [InlineData("Diện tích là 54 cm².", 54, true)]
    [InlineData("Giá cuối: 180 000 đồng", 180000, true)]
    [InlineData("Giá cuối: 180.000 đồng", 180000, true)]
    [InlineData("Giá cuối: 180000 đồng", 180000, true)]
    [InlineData("Diện tích là 540 cm²", 54, false)]
    [InlineData("x = 5,4", 54, false)]
    [InlineData("nghiệm $x = \\frac{1}{2}$", 0.5, true)]
    [InlineData("nghiệm x = 1/2", 0.5, true)]
    [InlineData("nghiệm x = 0,5", 0.5, true)]
    [InlineData("nghiệm x = 0.5", 0.5, true)]
    [InlineData("nghiệm x = 1/20", 0.5, false)]
    [InlineData("x = -3", 3, false)]
    [InlineData("x = -3", -3, true)]
    [InlineData("x ≈ 1,41", 1.41421356, true)]
    [InlineData("hai giá trị 2 - 3", 3, true)]
    [InlineData("", 1, false)]
    public void Mentions_RecognisesVietnameseNumberForms(
        string text,
        double value,
        bool expected
    ) => Mentions(text, value).ShouldBe(expected);
}
