using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.Tests;

public class QrScannerUnavailableExceptionTests
{
    [Fact]
    public void A_failure_worth_another_try_keeps_its_text_and_says_so()
    {
        var failure = new QrScannerUnavailableException("Kamera belegt.", canRetry: true);

        Assert.Equal("Kamera belegt.", failure.Message);
        Assert.True(failure.CanRetry);
    }

    [Fact]
    public void A_failure_for_good_keeps_its_text_and_is_not_worth_another_try()
    {
        Assert.False(new QrScannerUnavailableException("Keine Kamera.", canRetry: false).CanRetry);
        Assert.False(new QrScannerUnavailableException("Keine Kamera.").CanRetry);
    }
}
