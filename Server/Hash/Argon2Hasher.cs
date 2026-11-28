using Konscious.Security.Cryptography;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Core.Hash;

namespace Hash
{
    public class Argon2Hasher : IArgon2Hasher
    {

        public string Hash(string data, string saltBase64)
        {
            byte[] passwordBytes = Encoding.UTF8.GetBytes(data);
            byte[] salt = Convert.FromBase64String(saltBase64);

            using (var argon2 = new Argon2i(passwordBytes))
            {
                argon2.Salt = salt;
                argon2.DegreeOfParallelism = 8;
                argon2.MemorySize = 65536;
                argon2.Iterations = 4;

                byte[] hash = argon2.GetBytes(32);
                return Convert.ToBase64String(hash);
            }
        }


        public string GenerateKey()
        {
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }
            return Convert.ToBase64String(salt);
        }

        public bool Verify(string password, string saltBase64, string storedHash)
        {
            string hash_pass = Hash(password, saltBase64);
            
            byte[] calculatedB = Convert.FromBase64String(hash_pass);
            byte[] storedB = Convert.FromBase64String(storedHash);
            
            return CryptographicOperations.FixedTimeEquals(calculatedB, storedB);
        }
    }
}
