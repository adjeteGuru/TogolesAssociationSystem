using System.ComponentModel.DataAnnotations;

namespace TogoleseSolidarity.Core.DTOs;

public class MemberLoginRequest
{
    public string Email { get; set; }
    public string Password { get; set; }

    //public MemberLoginRequest(string email, string password)
    //{
    //    Email = email;
    //    Password = password;
    //}
}

