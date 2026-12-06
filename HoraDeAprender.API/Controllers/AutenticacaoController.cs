using Microsoft.AspNetCore.Mvc;
using HoraDeAprender.API.Data;
using HoraDeAprender.API.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace HoraDeAprender.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AutenticacaoController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        public AutenticacaoController(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        // POST: api/Autenticacao/registrar
        [HttpPost("registrar")]
        public async Task<IActionResult> Registrar([FromBody] RegistrarUsuarioDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Senha))
            {
                return BadRequest(new { mensagem = "E-mail e senha são obrigatórios." });
            }

            var emailNormalizado = dto.Email.Trim().ToLower();

            var emailJaExiste = await _context.Usuarios
                .AnyAsync(u => u.Email.ToLower() == emailNormalizado);

            if (emailJaExiste)
            {
                return Conflict(new { mensagem = "Já existe um usuário cadastrado com este e-mail." });
            }

            var novoUsuario = new Usuario
            {
                Email = emailNormalizado,
                SenhaHash = GerarHashSenha(dto.Senha),
                Perfil = string.IsNullOrWhiteSpace(dto.Perfil) ? "Responsavel" : dto.Perfil.Trim()
            };

            _context.Usuarios.Add(novoUsuario);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensagem = "Usuário cadastrado com sucesso.",
                usuario = new
                {
                    novoUsuario.Id,
                    novoUsuario.Email,
                    novoUsuario.Perfil
                }
            });
        }

        // POST: api/Autenticacao/login
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginUsuarioDto dto)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.Senha))
            {
                return BadRequest(new { mensagem = "Informe e-mail e senha." });
            }

            var emailNormalizado = dto.Email.Trim().ToLower();
            var senhaHashInformada = GerarHashSenha(dto.Senha);

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Email.ToLower() == emailNormalizado && u.SenhaHash == senhaHashInformada);

            if (usuario == null)
            {
                return Unauthorized(new { mensagem = "E-mail ou senha inválidos." });
            }

            return Ok(new
            {
                mensagem = "Login realizado com sucesso.",
                usuario = new
                {
                    usuario.Id,
                    usuario.Email,
                    usuario.Perfil
                }
            });
        }

        // POST: api/Autenticacao/redefinir-senha-suporte
        // Uso exclusivo dos desenvolvedores/suporte via Swagger, Postman ou cURL
        [HttpPost("redefinir-senha-suporte")]
        public async Task<IActionResult> RedefinirSenhaSuporte(
            [FromHeader(Name = "X-Chave-Suporte")] string? chaveSuporte,
            [FromBody] RedefinirSenhaSuporteDto dto)
        {
            var chaveEsperada = _configuration["SuporteSettings:ChaveSecreta"];

            if (string.IsNullOrEmpty(chaveEsperada) || chaveSuporte != chaveEsperada)
            {
                return Unauthorized(new { mensagem = "Acesso negado. Chave de suporte inválida ou não configurada." });
            }

            if (dto == null || string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.NovaSenha))
            {
                return BadRequest(new { mensagem = "Informe o e-mail do usuário e a nova senha." });
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Email.ToLower() == dto.Email.Trim().ToLower());

            if (usuario == null)
            {
                return NotFound(new { mensagem = "Nenhum usuário encontrado com este e-mail." });
            }

            usuario.SenhaHash = GerarHashSenha(dto.NovaSenha);
            await _context.SaveChangesAsync();

            return Ok(new { mensagem = $"Senha do usuário {usuario.Email} redefinida com sucesso pelo suporte." });
        }

        // Gera hash SHA-256 consistente para cadastro, login e reset do suporte
        private static string GerarHashSenha(string senha)
        {
            using var sha256 = SHA256.Create();
            var bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(senha));
            return Convert.ToBase64String(bytes);
        }
    }

    public class RegistrarUsuarioDto
    {
        public string Email { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
        public string? Perfil { get; set; }
    }

    public class LoginUsuarioDto
    {
        public string Email { get; set; } = string.Empty;
        public string Senha { get; set; } = string.Empty;
    }

    public class RedefinirSenhaSuporteDto
    {
        public string Email { get; set; } = string.Empty;
        public string NovaSenha { get; set; } = string.Empty;
    }
}