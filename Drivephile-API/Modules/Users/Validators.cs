using FluentValidation;

namespace Drivephile_API.Modules.Users
{
    public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
    {
        public RegisterRequestValidator()
        {
            RuleFor(x => x.Username).NotEmpty().MinimumLength(3).MaximumLength(32);
            RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(254);
            RuleFor(x => x.Password).NotEmpty();
            RuleFor(x => x.IkPublicKey).NotEmpty();
            RuleFor(x => x.SpkPublicKey).NotEmpty();
            RuleFor(x => x.OpksPublic).NotEmpty();
            RuleFor(x => x.SignedPrekeySignature).NotEmpty();
            RuleFor(x => x.Salt).NotEmpty();
            RuleFor(x => x.IkPrivateKeyEncrypted).NotEmpty();
            RuleFor(x => x.SpkPrivateKeyEncrypted).NotEmpty();
            RuleFor(x => x.Opks).NotEmpty().WithMessage("At least one one-time prekey is required.");
        }
    }

    public class LoginRequestValidator : AbstractValidator<LoginRequest>
    {
        public LoginRequestValidator()
        {
            RuleFor(x => x.Email).NotEmpty().EmailAddress();
            RuleFor(x => x.Password).NotEmpty();
        }
    }
}
