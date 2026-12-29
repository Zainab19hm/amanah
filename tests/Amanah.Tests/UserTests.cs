namespace Amanah.Tests;

public class UserTests : TestDb
{
    [Fact]
    public void Sign_up_then_login()
    {
        Assert.True(DatabaseHelper.AddUser("أحمد", "secret1"));

        Assert.True(DatabaseHelper.ValidateUser("أحمد", "secret1"));
        Assert.False(DatabaseHelper.ValidateUser("أحمد", "Secret1"));
        Assert.False(DatabaseHelper.ValidateUser("سامر", "secret1"));
    }

    [Fact]
    public void Username_cannot_be_used_twice()
    {
        Assert.True(DatabaseHelper.AddUser("Ahmad", "first"));
        Assert.False(DatabaseHelper.AddUser("ahmad", "second"));

        Assert.True(DatabaseHelper.ValidateUser("ahmad", "first"));
        Assert.False(DatabaseHelper.ValidateUser("ahmad", "second"));
    }

    [Fact]
    public void New_database_has_no_ready_made_account()
    {
        Assert.False(DatabaseHelper.ValidateUser("admin", "123456"));
    }

    [Fact]
    public void Password_is_not_saved_as_text_and_same_password_gives_different_hashes()
    {
        string first = PasswordHelper.HashPassword("secret1");
        string second = PasswordHelper.HashPassword("secret1");

        Assert.DoesNotContain("secret1", first);
        Assert.NotEqual(first, second);
    }
}
