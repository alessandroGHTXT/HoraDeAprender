using Microsoft.AspNetCore.Mvc;
using HoraDeAprender.API.Data; // Ajusta o namespace conforme o teu projeto
using Microsoft.EntityFrameworkCore;

namespace HoraDeAprender.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AutenticacaoController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AutenticacaoController(AppDbContext context)
        {
            _context = context;
        }

        // POST: api/Autenticacao/esqueci-senha
        [HttpPost("esqueci-senha")]
        public async Task<IActionResult> EsqueciSenha([FromBody] RecuperarSenhaDto dto)
        {
            if (dto == null || string.IsNullOrEmpty(dto.Email))
            {
                return BadRequest(new { mensagem = "E-mail inválido." });
            }

            // Aqui podes validar se o e-mail existe na base de dados (ex: tabela de Alunos, Responsáveis ou Admins)
            // Por enquanto, para testes, vamos retornar sucesso para permitir avançar no frontend
            return Ok(new { mensagem = "Código de recuperação enviado com sucesso." });
        }

        // POST: api/Autenticacao/redefinir-senha
        [HttpPost("redefinir-senha")]
        public async Task<IActionResult> RedefinirSenha([FromBody] RedefinirSenhaDto dto)
        {
            if (dto == null || string.IsNullOrEmpty(dto.Email) || string.IsNullOrEmpty(dto.NovaSenha))
            {
                return BadRequest(new { mensagem = "Dados incompletos." });
            }

            // Aqui podes implementar a lógica para atualizar a senha na base de dados
            return Ok(new { mensagem = "Senha alterada com sucesso." });
        }
    }

    public class RecuperarSenhaDto
    {
        public string Email { get; set; }
    }

    public class RedefinirSenhaDto
    {
        public string Email { get; set; }
        public string TokenOuCodigo { get; set; }
        public string NovaSenha { get; set; }
    }
}