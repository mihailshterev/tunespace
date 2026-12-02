using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using TuneSpace.Core.Entities;

namespace TuneSpace.Infrastructure.Identity;

/// <summary>
/// Allows users without an email address (Spotify no longer shares it with Development Mode apps)
/// while still requiring any email that is set to be valid and unique.
/// Replaces Identity's built-in <c>RequireUniqueEmail</c>, which rejects empty emails.
/// </summary>
public sealed class OptionalUniqueEmailValidator(IdentityErrorDescriber describer) : IUserValidator<User>
{
    private readonly IdentityErrorDescriber _describer = describer;

    public async Task<IdentityResult> ValidateAsync(UserManager<User> manager, User user)
    {
        var email = await manager.GetEmailAsync(user);
        if (string.IsNullOrWhiteSpace(email))
        {
            return IdentityResult.Success;
        }

        if (!new EmailAddressAttribute().IsValid(email))
        {
            return IdentityResult.Failed(_describer.InvalidEmail(email));
        }

        var owner = await manager.FindByEmailAsync(email);
        if (owner is not null && owner.Id != user.Id)
        {
            return IdentityResult.Failed(_describer.DuplicateEmail(email));
        }

        return IdentityResult.Success;
    }
}
