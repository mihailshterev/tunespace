using Microsoft.AspNetCore.Identity;
using NSubstitute;
using TuneSpace.Core.Entities;
using TuneSpace.Infrastructure.Identity;
using Xunit;

namespace TuneSpace.Tests.Unit.Identity;

public class OptionalUniqueEmailValidatorTests
{
    private readonly UserManager<User> _userManager = Substitute.For<UserManager<User>>(
        Substitute.For<IUserStore<User>>(), null, null, null, null, null, null, null, null);
    private readonly OptionalUniqueEmailValidator _validator = new(new IdentityErrorDescriber());

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task ValidateAsync_WithoutEmail_ShouldSucceed(string? email)
    {
        var user = new User { Id = Guid.NewGuid(), Email = email };
        _userManager.GetEmailAsync(user).Returns(email);

        var result = await _validator.ValidateAsync(_userManager, user);

        Assert.True(result.Succeeded);
        await _userManager.DidNotReceiveWithAnyArgs().FindByEmailAsync(default!);
    }

    [Fact]
    public async Task ValidateAsync_WithInvalidEmail_ShouldFail()
    {
        var user = new User { Id = Guid.NewGuid(), Email = "not-an-email" };
        _userManager.GetEmailAsync(user).Returns(user.Email);

        var result = await _validator.ValidateAsync(_userManager, user);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Code == nameof(IdentityErrorDescriber.InvalidEmail));
    }

    [Fact]
    public async Task ValidateAsync_WithEmailOwnedByAnotherUser_ShouldFail()
    {
        var email = "taken@example.com";
        var user = new User { Id = Guid.NewGuid(), Email = email };
        _userManager.GetEmailAsync(user).Returns(email);
        _userManager.FindByEmailAsync(email).Returns(new User { Id = Guid.NewGuid(), Email = email });

        var result = await _validator.ValidateAsync(_userManager, user);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Code == nameof(IdentityErrorDescriber.DuplicateEmail));
    }

    [Fact]
    public async Task ValidateAsync_WithOwnEmail_ShouldSucceed()
    {
        var email = "mine@example.com";
        var user = new User { Id = Guid.NewGuid(), Email = email };
        _userManager.GetEmailAsync(user).Returns(email);
        _userManager.FindByEmailAsync(email).Returns(user);

        var result = await _validator.ValidateAsync(_userManager, user);

        Assert.True(result.Succeeded);
    }
}
