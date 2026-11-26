using TaskTracker.Api.Http;

namespace TaskTracker.Tests;

/// <summary>Formatting versions as ETags and reading If-Match headers. No database needed.</summary>
public class ETagTests
{
    private static readonly byte[] Version = [0, 0, 0, 0, 0, 0, 0x07, 0xD1];

    [Fact]
    public void A_version_is_its_bytes_in_hex_and_the_ETag_is_that_in_quotes()
    {
        Assert.Equal("00000000000007D1", ETags.Version(Version));
        Assert.Equal("\"00000000000007D1\"", ETags.Header(Version));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("*")]
    [InlineData("\"00000000000007D1\"")]
    [InlineData("\"00000000000007d1\"")]
    [InlineData("00000000000007D1")]
    [InlineData("\"0000000000000001\", \"00000000000007D1\"")]
    public void If_Match_allows_the_write(string? ifMatch) =>
        Assert.True(ETags.IfMatchAllows(ifMatch, Version));

    [Theory]
    [InlineData("\"0000000000000001\"")]
    [InlineData("W/\"00000000000007D1\"")]
    [InlineData("\"\"")]
    [InlineData("\"00000000000007D1")]
    [InlineData("garbage")]
    public void If_Match_refuses_the_write(string ifMatch) =>
        Assert.False(ETags.IfMatchAllows(ifMatch, Version));
}
