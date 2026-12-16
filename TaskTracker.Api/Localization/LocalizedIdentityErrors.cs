using Microsoft.AspNetCore.Identity;

namespace TaskTracker.Api.Localization;

/// <summary>Identity's refusals of passwords, names and addresses, in the request's language.</summary>
public sealed class LocalizedIdentityErrors : IdentityErrorDescriber
{
    private static IdentityError Worded(IdentityError error, string description)
    {
        error.Description = description;
        return error;
    }

    public override IdentityError DefaultError() => Worded(base.DefaultError(), Messages.IdentityUnknownFailure);

    public override IdentityError ConcurrencyFailure() => Worded(base.ConcurrencyFailure(), Messages.IdentityConcurrencyFailure);

    public override IdentityError PasswordMismatch() => Worded(base.PasswordMismatch(), Messages.IdentityPasswordMismatch);

    public override IdentityError InvalidToken() => Worded(base.InvalidToken(), Messages.IdentityInvalidToken);

    public override IdentityError InvalidUserName(string? userName) =>
        Worded(base.InvalidUserName(userName), Messages.IdentityInvalidUserName(userName ?? ""));

    public override IdentityError InvalidEmail(string? email) => Worded(base.InvalidEmail(email), Messages.IdentityInvalidEmail(email ?? ""));

    public override IdentityError DuplicateUserName(string userName) =>
        Worded(base.DuplicateUserName(userName), Messages.IdentityDuplicateUserName(userName));

    public override IdentityError DuplicateEmail(string email) => Worded(base.DuplicateEmail(email), Messages.IdentityDuplicateEmail(email));

    public override IdentityError PasswordTooShort(int length) => Worded(base.PasswordTooShort(length), Messages.IdentityPasswordTooShort(length));

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars) =>
        Worded(base.PasswordRequiresUniqueChars(uniqueChars), Messages.IdentityPasswordUniqueChars(uniqueChars));

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Worded(base.PasswordRequiresNonAlphanumeric(), Messages.IdentityPasswordNeedsSymbol);

    public override IdentityError PasswordRequiresDigit() => Worded(base.PasswordRequiresDigit(), Messages.IdentityPasswordNeedsDigit);

    public override IdentityError PasswordRequiresLower() => Worded(base.PasswordRequiresLower(), Messages.IdentityPasswordNeedsLower);

    public override IdentityError PasswordRequiresUpper() => Worded(base.PasswordRequiresUpper(), Messages.IdentityPasswordNeedsUpper);
}
