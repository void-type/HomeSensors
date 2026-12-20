using HomeSensors.Model.Auth;
using HomeSensors.Model.Data;
using HomeSensors.Model.Users.Entities;
using HomeSensors.Model.Users.Models;
using Microsoft.EntityFrameworkCore;
using System.Net.Mail;
using VoidCore.Model.Functional;
using VoidCore.Model.Responses.Messages;

namespace HomeSensors.Model.Users.Repositories;

public class UserRepository(HomeSensorsContext data, BootstrapUsers bootstrapUsers) : RepositoryBase
{
    public async Task<List<UserResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await data.AppUsers
            .TagWith(GetTag())
            .AsNoTracking()
            .OrderBy(u => u.Email)
            .Select(u => new UserResponse(u.Id, u.Email, u.DisplayName, u.LastSignInOn))
            .ToListAsync(cancellationToken);
    }

    public async Task<IResult<EntityMessage<long>>> SaveAsync(UserSaveRequest request, CancellationToken cancellationToken)
    {
        var email = AuthEmail.Normalize(request.Email);

        if (email.Length == 0)
        {
            return Result.Fail<EntityMessage<long>>(new Failure("Email is required.", "email"));
        }

        if (email.Length > 320 || !IsEmailAddress(email))
        {
            return Result.Fail<EntityMessage<long>>(new Failure("Email isn't a valid email address.", "email"));
        }

        var isEmailTaken = await data.AppUsers
            .TagWith(GetTag())
            .AnyAsync(u => u.Email == email && u.Id != request.Id, cancellationToken);

        if (isEmailTaken)
        {
            return Result.Fail<EntityMessage<long>>(new Failure("Email already exists.", "email"));
        }

        var isNew = request.Id < 1;
        AppUser user;

        if (isNew)
        {
            user = new AppUser();
            data.AppUsers.Add(user);
        }
        else
        {
            var existing = await data.AppUsers
                .TagWith(GetTag())
                .FirstOrDefaultAsync(u => u.Id == request.Id, cancellationToken);

            if (existing is null)
            {
                return Result.Fail<EntityMessage<long>>(new Failure("User not found."));
            }

            user = existing;

            // A different email is a different person, so the provider identity they were bound to no longer applies.
            if (!string.Equals(user.Email, email, StringComparison.Ordinal))
            {
                if (bootstrapUsers.Contains(user.Email))
                {
                    return Result.Fail<EntityMessage<long>>(new Failure($"{user.Email} can't be changed because it's in the Authentication:BootstrapEmails setting. Remove it there and restart the app first.", "email"));
                }

                ClearProviderIdentity(user);
            }
        }

        user.Email = email;

        await data.SaveChangesAsync(cancellationToken);

        return Result.Ok(EntityMessage.Create($"User {(isNew ? "added" : "updated")}.", user.Id));
    }

    public async Task<IResult<EntityMessage<long>>> DeleteAsync(long id, CancellationToken cancellationToken)
    {
        var user = await data.AppUsers
            .TagWith(GetTag())
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

        if (user is null)
        {
            return Result.Fail<EntityMessage<long>>(new Failure("User not found."));
        }

        if (bootstrapUsers.Contains(user.Email))
        {
            return Result.Fail<EntityMessage<long>>(new Failure($"{user.Email} can't be deleted because it's in the Authentication:BootstrapEmails setting. Remove it there and restart the app first."));
        }

        if (!await data.AppUsers.AnyAsync(u => u.Id != id, cancellationToken))
        {
            return Result.Fail<EntityMessage<long>>(new Failure("The last user can't be deleted because nobody could sign in."));
        }

        data.AppUsers.Remove(user);

        await data.SaveChangesAsync(cancellationToken);

        return Result.Ok(EntityMessage.Create("User deleted.", user.Id));
    }

    private static void ClearProviderIdentity(AppUser user)
    {
        user.ExternalIssuer = null;
        user.ExternalSubject = null;
        user.DisplayName = null;
    }

    private static bool IsEmailAddress(string value)
    {
        // MailAddress also accepts display names like "Name <a@b.com>", so require the parsed address to be the whole input.
        return MailAddress.TryCreate(value, out var address)
            && string.Equals(address.Address, value, StringComparison.Ordinal);
    }
}
