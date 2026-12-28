using Nutria.Api.Authentication;

namespace Nutria.Tests.Units.Authentication;

public class LoginOptionsTests
{
    [Fact]
    public void Gives_each_google_account_its_own_stable_id()
    {
        Assert.Equal(GoogleLogin.CreateUserId("123"), GoogleLogin.CreateUserId("123"));
        Assert.NotEqual(GoogleLogin.CreateUserId("123"), GoogleLogin.CreateUserId("124"));
    }
}
