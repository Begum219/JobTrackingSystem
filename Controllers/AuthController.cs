using JobTrackingSystem.Domain.Entities;    // User entity için using
using JobTrackingSystem.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;  // IOptions için ekle
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using JobTrackingSystem.Domain.Enums;

namespace JobTrackingSystem.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly JwtSettings _jwtSettings;  // JWT ayarları için alan

        // IOptions<JwtSettings> ekledik
        public AuthController(AppDbContext context, IOptions<JwtSettings> jwtSettings)
        {
            _context = context;
            _jwtSettings = jwtSettings.Value;  // Ayarları aldık
        }

        // Basit kayıt endpointi
        [HttpPost("register")]
        public IActionResult Register([FromBody] UserRegisterDto dto)
        {
            Console.WriteLine("Veritabanı bağlantısı OK. Kullanıcı sayısı: " + _context.Users.Count());

            if (_context.Users.Any(u => u.Email == dto.Email))
                return BadRequest("Email already exists.");

            // userType string değerini enum UserRole'a çevirelim
            UserRole role;
            switch (dto.UserType.ToLower())
            {
                case "admin":
                    role = UserRole.Admin;
                    break;
                case "otel":
                case "hotel":
                    role = UserRole.Hotel;
                    break;
                default:
                    role = UserRole.Customer;  // "user" veya diğer tüm durumlar için
                    break;
            }

            var user = new User
            {
                Username = dto.Username,
                Email = dto.Email,
                PasswordHash = HashPassword(dto.Password),
                Role = role
            };

            _context.Users.Add(user);
            _context.SaveChanges();

            return Ok("User registered successfully.");
        }

        // Basit giriş endpointi
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] UserLoginDto dto)
        {
            var user = await _context.Users.SingleOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null)
                return Unauthorized("Geçersiz kullanıcı");

            // Şifre doğrulama (hash kullandıysan ona göre kontrol et)
            if (user.PasswordHash != HashPassword(dto.Password))
                return Unauthorized("Geçersiz şifre");

            var token = GenerateJwtToken(user);
            return Ok(new { Token = token, Message = "Login successful.", Role = user.Role.ToString().ToLower() });



        }

        // Güncellenmiş forgot-password endpoint'i
        // Şimdi hem e-posta hem yeni şifre alacak ve şifreyi değiştirecek
        [HttpPost("forgot-password")]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest dto)
        {
            var user = await _context.Users.SingleOrDefaultAsync(u => u.Email == dto.Email);
            if (user == null)
            {
                return BadRequest("E-posta bulunamadı.");
            }

            // Yeni şifreyi hash’le
            user.PasswordHash = HashPassword(dto.NewPassword);

            await _context.SaveChangesAsync();

            return Ok(new { message = "Şifreniz başarıyla güncellendi." });
        }

        private string GenerateJwtToken(User user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_jwtSettings.SecretKey);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Name, user.Username),
                    new Claim(ClaimTypes.Role, user.Role.ToString())  // Rol bilgisi eklendi
                }),
                Expires = DateTime.UtcNow.AddHours(1),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
                Issuer = _jwtSettings.Issuer,
                Audience = _jwtSettings.Audience
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        // Şifreyi hash'lemek için basit fonksiyon (Örnek amaçlı)
        private string HashPassword(string password)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(bytes);
        }
    }

    // Kayıt için DTO (Data Transfer Object)
    public class UserRegisterDto
    {
        public string Username { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;
        public string UserType { get; set; } = "user";  // Bu satır olmalı
    }

    // Giriş için DTO
    public class UserLoginDto
    {
        public string Email { get; set; } = null!;
        public string Password { get; set; } = null!;

    }

    // ForgotPassword için güncellenmiş DTO
    public class ForgotPasswordRequest
    {
        public string Email { get; set; } = null!;
        public string NewPassword { get; set; } = null!;  // Yeni şifre alanı eklendi
    }
}
