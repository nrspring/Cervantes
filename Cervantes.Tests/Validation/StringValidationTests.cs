using Cervantes.Validation;
using Cervantes.Validation.Extensions;

namespace Cervantes.Tests.Validation;

public class StringValidationTests
{
    private sealed class Person
    {
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Born { get; set; }
        public string? Score { get; set; }
        public int Age { get; set; }
    }

    private static Validator<Person> For(Person person) => new(person);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NotNull_RejectsMissingOrBlank(string? name)
    {
        var v = For(new Person { Name = name });

        v.ValidateField<string?>(x => x.Name).NotNull();

        var error = Assert.Single(v.ValidatorErrors);
        Assert.Equal("Name", error.Field);
        Assert.Equal("Name is a required field.", error.Message);
    }

    [Fact]
    public void NotNull_AcceptsText()
    {
        var v = For(new Person { Name = "Ada" });

        v.ValidateField<string?>(x => x.Name).NotNull();

        Assert.Empty(v.ValidatorErrors);
    }

    [Fact]
    public void NotNull_UsesTheCustomMessage()
    {
        var v = For(new Person());

        v.ValidateField<string?>(x => x.Name).NotNull("Say who you are.");

        Assert.Equal("Say who you are.", Assert.Single(v.ValidatorErrors).Message);
    }

    [Fact]
    public void SetFieldDescription_ChangesTheWordingOfTheError()
    {
        var v = For(new Person());

        v.ValidateField<string?>(x => x.Name).SetFieldDescription("Full name").NotNull();

        Assert.Equal("Full name is a required field.", Assert.Single(v.ValidatorErrors).Message);
    }

    [Fact]
    public void ALaterRuleIsSkippedOnceAnEarlierOneFails()
    {
        var v = For(new Person { Name = null });

        v.ValidateField<string?>(x => x.Name).NotNull().MinLength(5);

        Assert.Single(v.ValidatorErrors);
    }

    [Theory]
    [InlineData("abcde", false)]
    [InlineData("abcdef", true)]
    public void MaxLength_FailsOnlyPastTheLimit(string value, bool fails)
    {
        var v = For(new Person { Name = value });

        v.ValidateField<string?>(x => x.Name).NotNull().MaxLength(5);

        Assert.Equal(fails, v.ValidatorErrors.Count == 1);
    }

    [Theory]
    [InlineData("abc", true)]
    [InlineData("abcd", false)]
    public void MinLength_FailsOnlyBelowTheLimit(string value, bool fails)
    {
        var v = For(new Person { Name = value });

        v.ValidateField<string?>(x => x.Name).NotNull().MinLength(4);

        Assert.Equal(fails, v.ValidatorErrors.Count == 1);
    }

    [Theory]
    [InlineData("nick@example.com", true)]
    [InlineData("a.b-c_d@sub.example.org", true)]
    [InlineData("not-an-email", false)]
    [InlineData("missing@tld", false)]
    [InlineData("@example.com", false)]
    public void MatchEmail(string value, bool valid)
    {
        var v = For(new Person { Email = value });

        v.ValidateField<string?>(x => x.Email).NotNull().MatchEmail();

        Assert.Equal(valid, v.ValidatorErrors.Count == 0);
    }

    [Theory]
    [InlineData("555-1234", true)]
    [InlineData("555-555-1234", true)]
    [InlineData("(555) 555-1234", true)]
    [InlineData("12345", false)]
    public void MatchPhone(string value, bool valid)
    {
        var v = For(new Person { Phone = value });

        v.ValidateField<string?>(x => x.Phone).NotNull().MatchPhone();

        Assert.Equal(valid, v.ValidatorErrors.Count == 0);
    }

    [Theory]
    [InlineData("2020-02-29", true)]
    [InlineData("not a date", false)]
    [InlineData("", true)] // blank is left to NotNull
    public void IsDate(string value, bool valid)
    {
        var v = For(new Person { Born = value });

        v.ValidateField<string?>(x => x.Born).NotNull("").IsDate();
        v.ValidatorErrors.RemoveAll(e => e.Message == "");

        Assert.Equal(valid, v.ValidatorErrors.Count == 0);
    }

    [Theory]
    [InlineData("12", true)]
    [InlineData("-3.5", true)]
    [InlineData("twelve", false)]
    public void IsNumber(string value, bool valid)
    {
        var v = For(new Person { Score = value });

        v.ValidateField<string?>(x => x.Score).NotNull().IsNumber();

        Assert.Equal(valid, v.ValidatorErrors.Count == 0);
    }

    [Fact]
    public void ValidateField_ByName_ReadsTheProperty()
    {
        var v = For(new Person { Name = "" });

        v.ValidateField<string?>("Name").NotNull();

        Assert.Equal("Name", Assert.Single(v.ValidatorErrors).Field);
    }

    [Fact]
    public void ValidateField_RejectsAnExpressionThatIsNotAProperty()
    {
        var v = For(new Person());

        Assert.Throws<ArgumentException>(() => v.ValidateField(x => x.Age + 1));
    }

    [Fact]
    public void ValidateByFunction_ReportsWhenTheFunctionSaysNo()
    {
        var v = For(new Person { Name = "Bob" });

        v.ValidateField<string?>(x => x.Name).ValidateByFunction(i => i.FieldValue == "Alice", "Must be Alice.");

        Assert.Equal("Must be Alice.", Assert.Single(v.ValidatorErrors).Message);
    }
}
