using System.Collections.Generic;
using System.Threading.Tasks;
using ChatClient.Models;
using ChatClient.Repositories;

namespace ChatClient.Services;

public interface IContactService
{
    void AddContact(Contact contact);
    IEnumerable<Contact> GetContacts();
}

public class ContactService : IContactService
{
    private readonly IContactRepository _contactRepository;
    private readonly Dictionary<string, Contact> _contacts = new();
    public IEnumerable<Contact> Contacts => _contacts.Values;

    public ContactService(IContactRepository contactRepository)
    {
        _contactRepository = contactRepository;
    }

    public async Task<IEnumerable<Contact>> GetAllContactsAsync()
    {
        return await _contactRepository.GetUsersAsync();
    }

    public void AddContact(Contact contact)
    {
        _contacts[contact.Id] = contact;
    }

    public IEnumerable<Contact> GetContacts()
    {
        return Contacts;
    }
}