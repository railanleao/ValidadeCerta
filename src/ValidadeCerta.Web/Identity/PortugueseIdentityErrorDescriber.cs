using Microsoft.AspNetCore.Identity;

namespace ValidadeCerta.Web.Identity;

public sealed class PortugueseIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DuplicateEmail(string email)
        => Error(nameof(DuplicateEmail), "Já existe uma conta com este e-mail.");

    public override IdentityError DuplicateUserName(string userName)
        => Error(nameof(DuplicateUserName), "Já existe uma conta com este e-mail.");

    public override IdentityError InvalidEmail(string? email)
        => Error(nameof(InvalidEmail), "Informe um e-mail válido.");

    public override IdentityError InvalidUserName(string? userName)
        => Error(nameof(InvalidUserName), "Informe um e-mail válido.");

    public override IdentityError PasswordTooShort(int length)
        => Error(nameof(PasswordTooShort), $"A senha deve ter pelo menos {length} caracteres.");

    public override IdentityError PasswordRequiresDigit()
        => Error(nameof(PasswordRequiresDigit), "A senha deve ter pelo menos um número.");

    public override IdentityError PasswordRequiresLower()
        => Error(nameof(PasswordRequiresLower), "A senha deve ter pelo menos uma letra minúscula.");

    public override IdentityError PasswordRequiresUpper()
        => Error(nameof(PasswordRequiresUpper), "A senha deve ter pelo menos uma letra maiúscula.");

    public override IdentityError PasswordRequiresNonAlphanumeric()
        => Error(nameof(PasswordRequiresNonAlphanumeric), "A senha deve ter pelo menos um símbolo.");

    public override IdentityError PasswordRequiresUniqueChars(int uniqueChars)
        => Error(nameof(PasswordRequiresUniqueChars), $"A senha deve ter pelo menos {uniqueChars} caracteres diferentes.");

    public override IdentityError LoginAlreadyAssociated()
        => Error(nameof(LoginAlreadyAssociated), "Esta conta Google já está vinculada a outro usuário.");

    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };
}
