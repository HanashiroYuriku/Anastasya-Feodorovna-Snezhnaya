using Anastasya.Shared.Domain.Results;

namespace Anastasya.Modules.Identity.Domain.Users;

public static class UserErrors
{
    public static readonly Error InvalidEmail =
        Error.Validation("user.invalid_email", "The email address is not valid.");

    public static readonly Error InvalidFullName =
        Error.Validation("user.invalid_full_name", $"The full name must have 1 to {User.MaxFullNameLength} characters.");

    public static readonly Error InvalidPassword =
        Error.Validation(
            "user.invalid_password",
            $"The password must have {User.MinPasswordLength} to {User.MaxPasswordLength} characters.");

    public static readonly Error EmailTaken =
        Error.Conflict("user.email_taken", "The email address is already registered.");

    public static readonly Error LastAdmin =
        Error.Conflict("user.last_admin", "This is the last admin. Make someone else admin first.");

    public static readonly Error NotFound =
        Error.NotFound("user.not_found", "The user does not exist.");

    public static readonly Error WrongCurrentPassword =
        Error.Validation("user.wrong_current_password", "The current password is not correct.");

    public static readonly Error InvalidCredentials =
        Error.Unauthorized("user.invalid_credentials", "The email or password is not correct.");

    public static readonly Error LockedOut =
        Error.Unauthorized("user.locked_out", "Too many failed logins. Try again later.");

    public static readonly Error InvalidRefreshToken =
        Error.Unauthorized("user.invalid_refresh_token", "The session is no longer valid. Log in again.");
}
