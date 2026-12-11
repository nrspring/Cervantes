using Cervantes.Validation;
using Cervantes.Validation.Extensions;

namespace Cervantes.Tests.Validation;

public class NumberAndFingerprintTests
{
    private sealed class Thing
    {
        public int Count { get; set; }
        public string? Label { get; set; }
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(11, true)]
    public void MaxValue_FailsOnlyAboveTheLimit(int value, bool fails)
    {
        var v = new Validator<Thing>(new Thing { Count = value });

        v.ValidateField(x => x.Count).MaxValue(10);

        Assert.Equal(fails, v.ValidatorErrors.Count == 1);
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(0, true)]
    public void MinValue_FailsOnlyBelowTheLimit(int value, bool fails)
    {
        var v = new Validator<Thing>(new Thing { Count = value });

        v.ValidateField(x => x.Count).MinValue(1);

        Assert.Equal(fails, v.ValidatorErrors.Count == 1);
    }

    [Fact]
    public void Fingerprint_ChangesWhenAFieldChanges()
    {
        var thing = new Thing { Count = 1, Label = "a" };
        string Print() => new Fingerprint<Thing>(thing).AddField(x => x.Count).AddField(x => x.Label).GetFingerprint();

        var before = Print();
        thing.Label = "b";

        Assert.NotEqual(before, Print());
    }

    [Fact]
    public void Fingerprint_IsStableForTheSameValues()
    {
        var a = new Fingerprint<Thing>(new Thing { Count = 3, Label = "x" }).AddField(x => x.Count).AddField(x => x.Label);
        var b = new Fingerprint<Thing>(new Thing { Count = 3, Label = "x" }).AddField(x => x.Count).AddField(x => x.Label);

        Assert.Equal(a.GetFingerprint(), b.GetFingerprint());
    }

    [Fact]
    public void Fingerprint_CopesWithANullField()
    {
        var print = new Fingerprint<Thing>(new Thing { Label = null }).AddField(x => x.Label).GetFingerprint();

        Assert.Equal("Label", print);
    }
}
