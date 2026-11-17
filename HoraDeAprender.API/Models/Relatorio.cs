namespace HoraDeAprender.API.Models
{
    public class Relatorio
    {
        public int Id { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Conteudo { get; set; } = string.Empty;
        public DateTime DataEmissao { get; set; } = DateTime.Now;

        // Se AlunoId for null (ou 0), o relatório é um COMUNICADO GERAL para todos.
        // Se AlunoId tiver valor, é um RELATÓRIO INDIVIDUAL para esse aluno.
        public int? AlunoId { get; set; }
    }
}