using FluentValidation;

namespace Shop.Application.Modules.Identity;

public class RegisterRequestValidator : AbstractValidator<RegisterRequestDto>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(255);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one number.");

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name is required.")
            .MaximumLength(100);

        RuleFor(x => x.PhoneNumber)
            .MaximumLength(20)
            .When(x => !string.IsNullOrEmpty(x.PhoneNumber));
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequestDto>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.");
    }
}

public class ForgotPasswordValidator : AbstractValidator<ForgotPasswordRequestDto>
{
    public ForgotPasswordValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.");
    }
}

public class ResetPasswordValidator : AbstractValidator<ResetPasswordRequestDto>
{
    public ResetPasswordValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.");

        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Reset token is required.");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one number.");
    }
}

public class ChangePasswordValidator : AbstractValidator<ChangePasswordRequestDto>
{
    public ChangePasswordValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty().WithMessage("Current password is required.");

        RuleFor(x => x.NewPassword)
            .NotEmpty().WithMessage("New password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.")
            .Matches("[A-Z]").WithMessage("Password must contain at least one uppercase letter.")
            .Matches("[a-z]").WithMessage("Password must contain at least one lowercase letter.")
            .Matches("[0-9]").WithMessage("Password must contain at least one number.");
    }
}

public class CreateStaffUserValidator : AbstractValidator<CreateStaffUserDto>
{
    public CreateStaffUserValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("A valid email address is required.")
            .MaximumLength(255);

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password is required.")
            .MinimumLength(8).WithMessage("Password must be at least 8 characters long.");

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name is required.")
            .MaximumLength(100);

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name is required.")
            .MaximumLength(100);

        RuleFor(x => x.RoleIds)
            .NotEmpty().WithMessage("At least one role must be assigned.");
    }
}

public class CreateRoleValidator : AbstractValidator<CreateRoleDto>
{
    public CreateRoleValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Role name is required.")
            .MaximumLength(100);

        RuleFor(x => x.Description)
            .MaximumLength(255);
    }
}

public class UpdateProfileValidator : AbstractValidator<UpdateProfileRequestDto>
{
    public UpdateProfileValidator()
    {
        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("نام الزامی است.")
            .MaximumLength(100).WithMessage("نام نمی‌تواند بیش از ۱۰۰ کاراکتر باشد.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("نام خانوادگی الزامی است.")
            .MaximumLength(100).WithMessage("نام خانوادگی نمی‌تواند بیش از ۱۰۰ کاراکتر باشد.");

        RuleFor(x => x.PhoneNumber)
            .Matches(@"^09\d{9}$").When(x => !string.IsNullOrWhiteSpace(x.PhoneNumber))
            .WithMessage("فرمت شماره همراه وارد شده معتبر نمی‌باشد (مثال: 09121234567).");
    }
}

public class CreateCustomerAddressValidator : AbstractValidator<CreateCustomerAddressRequestDto>
{
    public CreateCustomerAddressValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().WithMessage("نام و نام خانوادگی تحویل‌گیرنده الزامی است.");
        RuleFor(x => x.PhoneNumber).NotEmpty().WithMessage("شماره تماس الزامی است.")
            .Matches(@"^09\d{9}$").WithMessage("فرمت شماره همراه معتبر نمی‌باشد.");
        RuleFor(x => x.StateOrProvince).NotEmpty().WithMessage("استان الزامی است.");
        RuleFor(x => x.City).NotEmpty().WithMessage("شهر الزامی است.");
        RuleFor(x => x.StreetLine1).NotEmpty().WithMessage("آدرس پستی الزامی است.");
        RuleFor(x => x.PostalCode).NotEmpty().WithMessage("کد پستی ۱۰ رقمی الزامی است.")
            .Matches(@"^\d{10}$").WithMessage("کد پستی باید ۱۰ رقم عددی باشد.");
    }
}

public class UpdateCustomerAddressValidator : AbstractValidator<UpdateCustomerAddressRequestDto>
{
    public UpdateCustomerAddressValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().WithMessage("نام و نام خانوادگی تحویل‌گیرنده الزامی است.");
        RuleFor(x => x.PhoneNumber).NotEmpty().WithMessage("شماره تماس الزامی است.")
            .Matches(@"^09\d{9}$").WithMessage("فرمت شماره همراه معتبر نمی‌باشد.");
        RuleFor(x => x.StateOrProvince).NotEmpty().WithMessage("استان الزامی است.");
        RuleFor(x => x.City).NotEmpty().WithMessage("شهر الزامی است.");
        RuleFor(x => x.StreetLine1).NotEmpty().WithMessage("آدرس پستی الزامی است.");
        RuleFor(x => x.PostalCode).NotEmpty().WithMessage("کد پستی ۱۰ رقمی الزامی است.")
            .Matches(@"^\d{10}$").WithMessage("کد پستی باید ۱۰ رقم عددی باشد.");
    }
}
