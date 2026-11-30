using ValidadeCerta.Domain.Common;

namespace ValidadeCerta.Domain.Entities;

public class PartnerInstitution : Entity
{
    private PartnerInstitution()
    {
        Name = string.Empty;
        Contact = string.Empty;
        Address = string.Empty;
    }

    public PartnerInstitution(string name, string contact, string address)
        : this()
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("O nome da instituição é obrigatório.");
        if (string.IsNullOrWhiteSpace(contact))
            throw new DomainException("O contato da instituição é obrigatório.");
        if (string.IsNullOrWhiteSpace(address))
            throw new DomainException("O endereço da instituição é obrigatório.");

        Name = name.Trim();
        Contact = contact.Trim();
        Address = address.Trim();
    }

    public string Name { get; private set; }

    public string Contact { get; private set; }

    public string Address { get; private set; }

    public bool Approved { get; private set; }

    public void Approve() => Approved = true;

    public void Revoke() => Approved = false;
}
