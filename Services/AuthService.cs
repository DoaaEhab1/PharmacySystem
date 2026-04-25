    using global::PharmacySystem.Models;
    using Microsoft.IdentityModel.Tokens;
    using System.IdentityModel.Tokens.Jwt;
    using System.Security.Claims;
    using System.Text;

namespace PharmacySystem.Services
{
        public class AuthService
        {
            private readonly IConfiguration _config;

            // بنسحب الإعدادات من الـ appsettings.json
            public AuthService(IConfiguration config)
            {
                _config = config;
            }

            public string CreateToken(Pharmacist pharmacist)
            {
                // 1. تحديد البيانات اللي هتتخزن جوه التوكن (Claims)
                var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, pharmacist.UserName),
                new Claim(ClaimTypes.NameIdentifier, pharmacist.Id.ToString()),
                new Claim(ClaimTypes.Role, "Pharmacist") 
            };
            return GenerateToken(claims);
        }

        public string CreateToken(Manager manager)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, manager.Name),
                new Claim(ClaimTypes.NameIdentifier, manager.Id.ToString()),
                new Claim(ClaimTypes.Role, "Manager")
            };

            return GenerateToken(claims);
        }

        private string GenerateToken(List<Claim> claims)
        {
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));

            // 3. تحديد نوع التشفير
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            // 4. بناء التوكن بكل تفاصيله
            var tokenDescriptor = new JwtSecurityToken(
                issuer: _config["Jwt:Issuer"],
                audience: _config["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddDays(7), // التوكن هينتهي بعد 7 أيام
                signingCredentials: creds
            );

            // 5. تحويل التوكن لنص (String) عشان نبعته لليوزر
            return new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
        }
        }
  
}

