using ValidadeCerta.Domain.Common;
using ValidadeCerta.Domain.ValueObjects;

namespace ValidadeCerta.Domain.Tests.ValueObjects;

public class ReservationCodeTests
{
    [Fact]
    public void Generated_code_has_six_digits()
    {
        for (var i = 0; i < 1000; i++)
        {
            var code = ReservationCode.Generate();

            Assert.Equal(6, code.Value.Length);
            Assert.All(code.Value, c => Assert.True(char.IsAsciiDigit(c)));
        }
    }

    [Fact]
    public void Small_numbers_are_left_padded_with_zeros()
        => Assert.Equal("000042", ReservationCode.Generate(null, () => 42).Value);

    [Fact]
    public void Generation_skips_codes_in_use()
    {
        var sequence = new Queue<int>([123456, 123456, 654321]);
        var inUse = new HashSet<string> { "123456" };

        var code = ReservationCode.Generate(inUse, sequence.Dequeue);

        Assert.Equal("654321", code.Value);
    }

    [Fact]
    public void Generation_fails_when_no_unique_code_is_found()
        => Assert.Throws<DomainException>(
            () => ReservationCode.Generate(new HashSet<string> { "000001" }, () => 1));

    [Theory]
    [InlineData("12345")]
    [InlineData("1234567")]
    [InlineData("12a456")]
    [InlineData("")]
    public void Invalid_codes_are_rejected(string value)
        => Assert.Throws<DomainException>(() => new ReservationCode(value));

    [Fact]
    public void Codes_with_same_value_are_equal()
        => Assert.Equal(new ReservationCode("012345"), new ReservationCode("012345"));
}
