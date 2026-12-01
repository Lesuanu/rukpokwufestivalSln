using FluentValidation.TestHelper;
using rukpokwufestivalapi.Features.Pageants.PostApplication;
using Xunit;

namespace rukpokwufestivalapi.test.Unit.Pageants;

public class SubmitPageantValidatorTests
{
    private readonly SubmitPageantValidator _validator;

    public SubmitPageantValidatorTests()
    {
        _validator = new SubmitPageantValidator();
    }

    [Fact]
    public void Should_Have_Error_When_Category_Is_Invalid()
    {
        var model = new SubmitPageantRequest(
                    "Invalid Category",
                    "John Doe",
                    "test@test.com",
                    "1234567890",
                    25,
                    "This is a valid statement that is long enough.",
                    new List<string>(), // Argument 7: Images
                    true                // Argument 8: AgreeToTerms
                );
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Category);
    }

    [Fact]
    public void Should_Have_Error_When_FullName_Is_Too_Short()
    {
        var model = new SubmitPageantRequest(
                "Invalid Category",
                "John Doe",
                "test@test.com",
                "1234567890",
                25,
                "This is a valid statement that is long enough.",
                new List<string>(), // Argument 7: Images
                true                // Argument 8: AgreeToTerms
            );
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.FullName);
    }

    [Fact]
    public void Should_Have_Error_When_Age_Is_Under_18()
    {
        var model = new SubmitPageantRequest(
                "Invalid Category",
                "John Doe",
                "test@test.com",
                "1234567890",
                25,
                "This is a valid statement that is long enough.",
                new List<string>(), // Argument 7: Images
                true                // Argument 8: AgreeToTerms
            );
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Age);
    }

    [Fact]
    public void Should_Have_Error_When_Statement_Is_Too_Short()
    {
        var model = new SubmitPageantRequest(
                "Invalid Category",
                "John Doe",
                "test@test.com",
                "1234567890",
                25,
                "This is a valid statement that is long enough.",
                new List<string>(), // Argument 7: Images
                true                // Argument 8: AgreeToTerms
            );
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.Statement);
    }

    [Fact]
    public void Should_Have_Error_When_Terms_Not_Agreed()
    {
        var model = new SubmitPageantRequest(
                "Invalid Category",
                "John Doe",
                "test@test.com",
                "1234567890",
                25,
                "This is a valid statement that is long enough.",
                new List<string>(), // Argument 7: Images
                true                // Argument 8: AgreeToTerms
            );
        var result = _validator.TestValidate(model);
        result.ShouldHaveValidationErrorFor(x => x.AgreeToTerms);
    }

    [Fact]
    public void Should_Not_Have_Errors_When_Model_Is_Valid()
    {
        var model = new SubmitPageantRequest(
                "Invalid Category",
                "John Doe",
                "test@test.com",
                "1234567890",
                25,
                "This is a valid statement that is long enough.",
                new List<string>(), // Argument 7: Images
                true                // Argument 8: AgreeToTerms
            );
        var result = _validator.TestValidate(model);
        result.ShouldNotHaveAnyValidationErrors();
    }
}