using System.Text;
using Project.Services;

namespace Velsoir.Tests;

public class NoticeSignatureTests
{
    // The published example, so this is checked against something we did not write:
    // https://github.com/standard-webhooks/standard-webhooks/blob/main/libraries/csharp/StandardWebhooks.Tests/WebhookTest.cs
    private const string Secret = "whsec_MfKQ9r8GKYqrTwjUPD8ILPZIo2LaLaSw";
    private const string Id = "msg_p5jXN8AQM9LWM0D4loKWxJek";
    private const long SentAt = 1614265330;
    private const string Signature = "v1,g0hM9SsE+OTPJTGt/tmIKtSyZlE3uFJELVlNIOLJ1OE=";

    private static readonly byte[] Body = Encoding.UTF8.GetBytes("{\"test\": 2432232314}");

    [Fact]
    public void It_matches_the_published_example()
    {
        Assert.Equal(Signature, NoticeSignature.Sign(Secret, Id, SentAt, Body));
        Assert.True(IsValid());
        Assert.True(IsValid(signatures: $"v1,b3RoZXI= {Signature}"));
    }

    [Fact]
    public void Anything_changed_or_missing_is_refused()
    {
        Assert.False(IsValid(secret: NoticeSignature.NewSecret()));
        Assert.False(IsValid(id: "msg_other"));
        Assert.False(IsValid(id: null));
        Assert.False(IsValid(timestamp: (SentAt + 1).ToString()));
        Assert.False(IsValid(timestamp: "now"));
        Assert.False(IsValid(timestamp: null));
        Assert.False(IsValid(signatures: Signature.Replace("v1,", "v2,")));
        Assert.False(IsValid(signatures: ""));
        Assert.False(IsValid(signatures: null));
        Assert.False(IsValid(body: "{\"test\":2432232314}"));
    }

    [Theory]
    [InlineData(300, true)]
    [InlineData(301, false)]
    [InlineData(-300, true)]
    [InlineData(-301, false)]
    public void Old_and_future_notices_are_refused(int secondsLater, bool valid)
    {
        Assert.Equal(valid, IsValid(secondsLater: secondsLater));
    }

    private static bool IsValid(
        string secret = Secret, string? id = Id, string? timestamp = "1614265330", string? signatures = Signature,
        string? body = null, int secondsLater = 0) =>
        NoticeSignature.IsValid(
            secret, id, timestamp, signatures, body == null ? Body : Encoding.UTF8.GetBytes(body),
            DateTimeOffset.FromUnixTimeSeconds(SentAt + secondsLater));
}
