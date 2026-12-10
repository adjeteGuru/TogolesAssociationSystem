using System.Security.Cryptography;
using System.Text;
using TogoleseSolidarity.Domain.Interfaces;

namespace TogoleseSolidarity.Application.Services;

public class HashingService : IHashingService
{
    public string Hash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToBase64String(bytes);
    }


    //private static string Hash(string value)
    //{
    //    var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(value));
    //    return Convert.ToHexString(bytes);
    //}
}
