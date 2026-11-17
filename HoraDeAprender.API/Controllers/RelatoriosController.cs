using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HoraDeAprender.API.Data; // Ajusta para o namespace da tua Data/Context
using HoraDeAprender.API.Models;

namespace HoraDeAprender.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RelatoriosController : ControllerBase
    {
        private readonly AppDbContext _context;

        public RelatoriosController(AppDbContext context)
        {
            _context = context;
        }

        // 1. GET: api/Relatorios
        // Obtém TODOS os relatórios (Utilizado pelo Painel do Professor)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Relatorio>>> GetRelatorios()
        {
            return await _context.Relatorios.ToListAsync();
        }

        // 2. GET: api/Relatorios/aluno/{alunoId}
        // Obtém os relatórios GERAIS (AlunoId == null) + os INDIVIDUAIS do aluno especificado
        [HttpGet("aluno/{alunoId}")]
        public async Task<ActionResult<IEnumerable<Relatorio>>> GetRelatoriosPorAluno(int alunoId)
        {
            var relatorios = await _context.Relatorios
                .Where(r => r.AlunoId == null || r.AlunoId == 0 || r.AlunoId == alunoId)
                .OrderByDescending(r => r.DataEmissao)
                .ToListAsync();

            return Ok(relatorios);
        }

        // 3. GET: api/Relatorios/responsavel/{emailResponsavel}
        // Obtém os relatórios de TODOS os filhos associados a este e-mail + relatórios gerais
        [HttpGet("responsavel/{emailResponsavel}")]
        public async Task<ActionResult<IEnumerable<Relatorio>>> GetRelatoriosPorResponsavel(string emailResponsavel)
        {
            // Busca os IDs de todos os alunos associados a este responsável
            var alunosIds = await _context.Alunos
                .Where(a => a.Email != null && a.Email.ToLower() == emailResponsavel.ToLower())
                .Select(a => a.Id)
                .ToListAsync();

            // Traz relatórios onde AlunoId é null/0 (Gerais) OU pertence à lista de filhos
            var relatorios = await _context.Relatorios
                .Where(r => r.AlunoId == null || r.AlunoId == 0 || alunosIds.Contains(r.AlunoId.Value))
                .OrderByDescending(r => r.DataEmissao)
                .ToListAsync();

            return Ok(relatorios);
        }

        // 4. POST: api/Relatorios
        // Permite ao Professor criar um novo comunicado geral ou relatório individual
        [HttpPost]
        public async Task<ActionResult<Relatorio>> PostRelatorio([FromBody] Relatorio relatorio)
        {
            if (relatorio == null)
            {
                return BadRequest("Dados inválidos.");
            }

            _context.Relatorios.Add(relatorio);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetRelatorios), new { id = relatorio.Id }, relatorio);
        }

        // 5. DELETE: api/Relatorios/{id}
        // Apaga um relatório existente
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRelatorio(int id)
        {
            var relatorio = await _context.Relatorios.FindAsync(id);
            if (relatorio == null)
            {
                return NotFound();
            }

            _context.Relatorios.Remove(relatorio);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}