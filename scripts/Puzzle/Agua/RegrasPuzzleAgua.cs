using System;
using System.Collections.Generic;
using System.Linq;
using MissaoBios.scripts.Managers;
using MissaoBios.scripts.Puzzle.Laboratorio;
using MissaoBios.scripts.Puzzle.Enfermaria;

namespace MissaoBios.scripts.Puzzle.Agua
{
    [Flags]
    public enum Contaminacao
    {
        Nenhuma = 0,
        Pesada = 1,
        Fina = 2,
        MicroGrande = 4,
        MicroPequeno = 8,
        Dissolvido = 16,
    }
    
    public static class RegrasPuzzleAgua
    {
        public const float PontosCorreta = 11.34f; // 3 acertos = ~34; com os outros puzzles, o total fecha em 100
        public const float PontosParcial = 5f;
        public const float PontosErrada = -5f;
        public const int MaxDicas = 3;
        public const float CustoPorDica = 2f;

        public static float Pontos(QualidadeResposta q) => q switch
        {
            QualidadeResposta.Correta => PontosCorreta,
            QualidadeResposta.Parcial => PontosParcial,
            _ => PontosErrada,
        };

        // As dicas só descontam do que o jogador ganharia; nunca pioram um erro.
        public static float PontosFinais(QualidadeResposta q, int dicas)
        {
            float pontos = Pontos(q);
            if (pontos <= 0f) return pontos;
            return Math.Max(0f, pontos - dicas * CustoPorDica);
        }

        // 1 correta, 1 parcial e 1 errada. As erradas nunca são métodos que também resolveriam.
        public static List<OpcaoMetodo> GerarOpcoes(AmostraAgua a)
        {
            string correto = a.MetodoCorreto;
            string parcial;
            List<string> errados;

            switch (correto)
            {
                case "decantacao":
                    parcial = "filtracao";
                    errados = new List<string> { "fervura" };
                    break;
                case "filtracao":
                    parcial = "fervura";
                    errados = new List<string> { "decantacao" };
                    break;
                case "fervura":
                    parcial = "destilacao"; // funciona, mas é exagero
                    errados = new List<string> { "filtracao", "decantacao" };
                    break;
                default: // destilacao
                    parcial = "fervura";    // mata os micro-organismos, mas o dissolvido fica
                    errados = new List<string> { "filtracao", "decantacao" };
                    break;
            }

            var rnd = new Random();
            var opcoes = new List<OpcaoMetodo>
            {
                new OpcaoMetodo { Metodo = correto, Qualidade = QualidadeResposta.Correta },
                new OpcaoMetodo { Metodo = parcial, Qualidade = QualidadeResposta.Parcial },
                new OpcaoMetodo { Metodo = errados[rnd.Next(errados.Count)], Qualidade = QualidadeResposta.Errada },
            };

            for (int i = opcoes.Count - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                (opcoes[i], opcoes[j]) = (opcoes[j], opcoes[i]);
            }
            return opcoes;
        }

        public static string NomeAmigavel(string metodo) => metodo switch
        {
            "decantacao" => "Decantar (deixar parada)",
            "filtracao" => "Filtrar a água",
            "fervura" => "Ferver a água",
            "destilacao" => "Destilar a água",
            _ => metodo,
        };

        private static string FraseDoMetodo(string metodo) => metodo switch
        {
            "decantacao" => "Na decantação, a sujeira pesada afunda sozinha quando a água fica parada.",
            "filtracao" => "O filtro prende o que é maior que os furinhos, como microrganismos grandes e sujeirinhas.",
            "fervura" => "O calor da fervura destrói os microrganismos pequeninhos, como bactérias e vírus.",
            "destilacao" => "Na destilação, a água vira vapor e volta a ser líquida, deixando para trás tudo o que estava dissolvido.",
            _ => "",
        };

        public static string Explicacao(AmostraAgua a, QualidadeResposta q)
        {
            string melhor = NomeAmigavel(a.MetodoCorreto).ToLower();
            string frase = FraseDoMetodo(a.MetodoCorreto);
            return q switch
            {
                QualidadeResposta.Correta => $"Isso mesmo! {frase}",
                QualidadeResposta.Parcial => $"Quase! Esse método ajuda, mas o melhor aqui é: {melhor}. {frase}",
                _ => $"Esse método não resolve o problema desta água. O melhor é: {melhor}. {frase}",
            };
        }

        // Dica 1: a regra geral. Dica 2: o problema desta amostra. Dica 3: descarta uma opção (feito na tela).
        public static string TextoDica(AmostraAgua a, int numero) => numero switch
        {
            1 => "Procure primeiro o que é mais difícil de tirar: coisas dissolvidas, depois microrganismos pequenos, depois grandes, e por fim a sujeira pesada.",
            2 => a.MetodoCorreto switch
            {
                "decantacao" => "Nesta água só há sujeira pesada, que afunda sozinha.",
                "filtracao" => "Nesta água há microrganismos grandes e sujeira fininha.",
                "fervura" => "Nesta água há microrganismos bem pequenos, que passam pelo filtro.",
                _ => "Nesta água há coisas dissolvidas, que nem o filtro nem o calor tiram.",
            },
            _ => "Descartei uma opção que não resolve.",
        };

        // O que o jogador lê na tela da amostra.
        public static string Relatorio(AmostraAgua a, PuzzleManager pm)
        {
            string sujeira = a.Sujeira switch
            {
                "pesada" => "pesada (afunda sozinha)",
                "fina" => "fininha (fica boiando)",
                _ => "nenhuma",
            };

            string micro;
            var ids = a.Contaminantes();
            if (a.Desconhecido) micro = "não identificado";
            else if (ids.Count == 0) micro = "nenhum";
            else
                micro = string.Join(" e ", ids.Select(id =>
                {
                    var m = pm.ObterMicrorganismo(id);
                    return m == null ? id : $"{m.Nome} ({RegrasPuzzleEnfermaria.TipoAmigavel(m.Tipo)})";
                }));

            return string.Join("\n", new[]
            {
                a.Descricao,
                $"Sujeira: {sujeira}",
                $"Microrganismos: {micro}",
                $"Dissolvido: {(a.Dissolvido ? "sim" : "não")}",
            });
        }
    
        // O que há de ruim na água, deduzido do relatório do scanner.
        public static Contaminacao Presentes(AmostraAgua a, PuzzleManager pm)
        {
            var c = Contaminacao.Nenhuma;
            if (a.Sujeira == "pesada") c |= Contaminacao.Pesada;
            if (a.Sujeira == "fina") c |= Contaminacao.Fina;
            if (a.Dissolvido) c |= Contaminacao.Dissolvido;
            if (a.Desconhecido) c |= Contaminacao.MicroPequeno;

            foreach (var id in a.Contaminantes())
            {
                var m = pm.ObterMicrorganismo(id);
                if (m == null) continue;
                c |= m.Tipo == "protozoario" ? Contaminacao.MicroGrande : Contaminacao.MicroPequeno;
            }
            return c;
        }

        // O que cada método de fato tira da água.
        public static Contaminacao Removidos(string metodo) => metodo switch
        {
            "decantacao" => Contaminacao.Pesada,
            "filtracao" => Contaminacao.Pesada | Contaminacao.Fina | Contaminacao.MicroGrande,
            "fervura" => Contaminacao.MicroGrande | Contaminacao.MicroPequeno,
            "destilacao" => Contaminacao.Pesada | Contaminacao.Fina | Contaminacao.MicroGrande
                            | Contaminacao.MicroPequeno | Contaminacao.Dissolvido,
            _ => Contaminacao.Nenhuma,
        };

        public static int Contar(Contaminacao c)
        {
            int n = 0;
            foreach (Contaminacao f in Enum.GetValues(typeof(Contaminacao)))
                if (f != Contaminacao.Nenhuma && c.HasFlag(f)) n++;
            return n;
        }

        // 1 = a água ficou limpa; 0 = nada saiu.
        public static float FracaoRemovida(Contaminacao presentes, string metodo)
        {
            int total = Contar(presentes);
            if (total == 0) return 1f;

            int restantes = Contar(presentes & ~Removidos(metodo));
            return (total - restantes) / (float)total;
        }
    }
}