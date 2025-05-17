using ArtsakhApp.Application.People.Models;

namespace ArtsakhApp.Application.Identity.Registration.Models;

    public class RegistrationRequest : PersonBasicRequest
    {
        public string Email { get; set; }
        public string Password { get; set; }
        public string PhoneNumber { get; set; }
    }
